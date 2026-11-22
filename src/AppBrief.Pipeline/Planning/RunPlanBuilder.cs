using AppBrief.Contracts.Pipeline;

namespace AppBrief.Pipeline.Planning;

/// <summary>
/// Builds and validates deterministic run plans with topological sorting, cycle detection,
/// transitive dependency closure, and parallel wave decomposition (FR-GEN-01, FR-GEN-02, FR-GEN-07, NFR-REL-03).
/// </summary>
public static class RunPlanBuilder
{
    /// <summary>
    /// Builds a deterministic RunPlan from a candidate set of plan steps.
    /// If requestedStepIds is provided, performs subset selection computing the transitive closure
    /// of requested steps and marking dependency-only steps (FR-GEN-02).
    /// </summary>
    public static RunPlan Build(
        RunId runId,
        IEnumerable<PlanStep> candidateSteps,
        IEnumerable<StepId>? requestedStepIds = null)
    {
        ArgumentNullException.ThrowIfNull(candidateSteps);

        // 1. Validate uniqueness of candidate step IDs
        var stepDict = new Dictionary<StepId, PlanStep>();
        foreach (var step in candidateSteps)
        {
            if (stepDict.ContainsKey(step.Id))
            {
                throw new InvalidOperationException(
                    $"Duplicate step ID in candidate steps: '{step.Id.Value}'. " +
                    "What to do: Ensure every step in the pipeline has a unique StepId.");
            }
            stepDict.Add(step.Id, step);
        }

        // 2. Transitive subset selection if requested steps are specified
        HashSet<StepId> selectedIds;
        HashSet<StepId> requestedSet;

        if (requestedStepIds != null)
        {
            requestedSet = new HashSet<StepId>(requestedStepIds);
            foreach (var reqId in requestedSet)
            {
                if (!stepDict.ContainsKey(reqId))
                {
                    throw new InvalidOperationException(
                        $"Requested step '{reqId.Value}' is not present in the candidate steps. " +
                        "What to do: Check that requested step names match defined pipeline steps.");
                }
            }

            selectedIds = new HashSet<StepId>();
            foreach (var reqId in requestedSet)
            {
                CollectDependencies(reqId, stepDict, selectedIds);
            }
        }
        else
        {
            selectedIds = new HashSet<StepId>(stepDict.Keys);
            requestedSet = new HashSet<StepId>(stepDict.Keys);
        }

        // 3. Validate missing dependencies within selected scope
        foreach (var id in selectedIds)
        {
            var step = stepDict[id];
            foreach (var depId in step.DependsOn)
            {
                if (!stepDict.ContainsKey(depId))
                {
                    throw new InvalidOperationException(
                        $"Step '{id.Value}' depends on missing step '{depId.Value}'. " +
                        "What to do: Ensure all required prerequisite steps are declared in the candidate steps.");
                }
            }
        }

        // 4. Cycle detection using Depth-First Search with recursion stack tracking
        DetectCycles(selectedIds, stepDict);

        // 5. Deterministic topological sort with ordinal StepId tie-breaking
        var inDegree = new Dictionary<StepId, int>();
        var dependents = new Dictionary<StepId, List<StepId>>();

        foreach (var id in selectedIds)
        {
            inDegree[id] = 0;
            dependents[id] = new List<StepId>();
        }

        foreach (var id in selectedIds)
        {
            var step = stepDict[id];
            foreach (var depId in step.DependsOn)
            {
                if (selectedIds.Contains(depId))
                {
                    inDegree[id]++;
                    dependents[depId].Add(id);
                }
            }
        }

        // Priority queue / sorted set for deterministic tie-breaking (ordinal comparison)
        var ready = new SortedSet<StepId>(Comparer<StepId>.Create((a, b) =>
            string.Compare(a.Value, b.Value, StringComparison.Ordinal)));

        foreach (var (id, deg) in inDegree)
        {
            if (deg == 0)
            {
                ready.Add(id);
            }
        }

        var sortedSteps = new List<PlanStep>(selectedIds.Count);

        while (ready.Count > 0)
        {
            var current = ready.Min;
            ready.Remove(current);

            var original = stepDict[current];
            var isDepOnly = requestedStepIds != null && !requestedSet.Contains(current);
            var normalizedStep = original with { IsDependencyOnly = isDepOnly };
            sortedSteps.Add(normalizedStep);

            // Sort dependents for determinism
            dependents[current].Sort((a, b) => string.Compare(a.Value, b.Value, StringComparison.Ordinal));
            foreach (var dep in dependents[current])
            {
                inDegree[dep]--;
                if (inDegree[dep] == 0)
                {
                    ready.Add(dep);
                }
            }
        }

        // 6. Compute parallel execution waves
        var waves = ComputeWaves(sortedSteps);

        return new RunPlan(runId, sortedSteps, waves);
    }

    private static void CollectDependencies(
        StepId current,
        Dictionary<StepId, PlanStep> allSteps,
        HashSet<StepId> collected)
    {
        if (!collected.Add(current))
        {
            return;
        }

        if (allSteps.TryGetValue(current, out var step))
        {
            foreach (var dep in step.DependsOn)
            {
                CollectDependencies(dep, allSteps, collected);
            }
        }
    }

    private static void DetectCycles(HashSet<StepId> selectedIds, Dictionary<StepId, PlanStep> stepDict)
    {
        var visited = new HashSet<StepId>();
        var onStack = new HashSet<StepId>();
        var path = new List<StepId>();

        // Sort starting nodes for deterministic diagnostic path output
        var orderedIds = selectedIds.OrderBy(s => s.Value, StringComparer.Ordinal).ToList();

        foreach (var id in orderedIds)
        {
            if (!visited.Contains(id))
            {
                Dfs(id);
            }
        }

        void Dfs(StepId node)
        {
            visited.Add(node);
            onStack.Add(node);
            path.Add(node);

            var step = stepDict[node];
            var sortedDeps = step.DependsOn.Where(selectedIds.Contains)
                                           .OrderBy(s => s.Value, StringComparer.Ordinal);

            foreach (var dep in sortedDeps)
            {
                if (!visited.Contains(dep))
                {
                    Dfs(dep);
                }
                else if (onStack.Contains(dep))
                {
                    // Cycle detected: format cycle path
                    var cycleStartIdx = path.IndexOf(dep);
                    var cycleNodes = path.Skip(cycleStartIdx).Select(s => s.Value).Concat(new[] { dep.Value });
                    var cyclePathStr = string.Join(" -> ", cycleNodes);

                    throw new InvalidOperationException(
                        $"Dependency cycle detected in pipeline steps: {cyclePathStr}. " +
                        "What to do: Remove circular dependencies between pipeline steps.");
                }
            }

            path.RemoveAt(path.Count - 1);
            onStack.Remove(node);
        }
    }

    private static IReadOnlyList<IReadOnlyList<StepId>> ComputeWaves(IReadOnlyList<PlanStep> sortedSteps)
    {
        var stepWaveMap = new Dictionary<StepId, int>();
        var wavesList = new List<List<StepId>>();

        foreach (var step in sortedSteps)
        {
            int maxDepWave = -1;
            foreach (var dep in step.DependsOn)
            {
                if (stepWaveMap.TryGetValue(dep, out var depWave))
                {
                    if (depWave > maxDepWave)
                    {
                        maxDepWave = depWave;
                    }
                }
            }

            int stepWave = maxDepWave + 1;
            stepWaveMap[step.Id] = stepWave;

            while (wavesList.Count <= stepWave)
            {
                wavesList.Add(new List<StepId>());
            }

            wavesList[stepWave].Add(step.Id);
        }

        // Return waves with deterministic internal ordering
        return wavesList
            .Select(w => (IReadOnlyList<StepId>)w.OrderBy(s => s.Value, StringComparer.Ordinal).ToList())
            .ToList();
    }
}
