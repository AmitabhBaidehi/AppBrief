using AppBrief.Core.Security;

namespace AppBrief.Pipeline.Diagnostics;

/// <summary>
/// Category of operational or pipeline failure.
/// </summary>
public enum FailureCategory
{
    DiskFull,
    CorruptWorkspaceOrState,
    StoreBusy,
    Cancellation,
    Unknown
}

/// <summary>
/// Actionable diagnostic classification and message structure (FR-REC-03, SRS 18.8).
/// </summary>
/// <param name="Category">Identified failure category.</param>
/// <param name="WhatHappened">Clear, non-technical explanation of the occurrence.</param>
/// <param name="WhatIsPreserved">Assurance of which artifacts and data remain intact.</param>
/// <param name="WhatToDo">Actionable recommendations for recovery.</param>
public sealed record ActionableDiagnostic(
    FailureCategory Category,
    string WhatHappened,
    string WhatIsPreserved,
    string WhatToDo)
{
    public override string ToString()
    {
        return $"What happened: {WhatHappened}\nWhat is preserved: {WhatIsPreserved}\nWhat to do: {WhatToDo}";
    }
}

/// <summary>
/// Classifies exceptions into actionable diagnostics preserving previously completed outputs (FR-REC-03).
/// </summary>
public static class PipelineDiagnosticClassifier
{
    private const int HResultDiskFull = unchecked((int)0x80070070); // ERROR_DISK_FULL
    private const int HResultHandleDiskFull = unchecked((int)0x80070027); // ERROR_HANDLE_DISK_FULL

    public static ActionableDiagnostic Classify(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException)
        {
            return new ActionableDiagnostic(
                FailureCategory.Cancellation,
                "The pipeline run was cancelled by user request or timeout.",
                "All units completed prior to cancellation are safely persisted and remain intact in the workspace.",
                "You can safely resume the run from the last completed work unit when ready.");
        }

        if (exception is IOException ioEx && (ioEx.HResult == HResultDiskFull || ioEx.HResult == HResultHandleDiskFull || ioEx.Message.Contains("disk full", StringComparison.OrdinalIgnoreCase)))
        {
            return new ActionableDiagnostic(
                FailureCategory.DiskFull,
                $"The storage device is out of disk space: {SecretMasker.Mask(ioEx.Message)}",
                "All completed database facts, reports, and diagram exports generated before the disk became full are safely preserved.",
                "Free up disk space on the target drive and resume the run without losing earlier progress.");
        }

        if (exception is InvalidOperationException invEx && invEx.Message.Contains("locked", StringComparison.OrdinalIgnoreCase))
        {
            return new ActionableDiagnostic(
                FailureCategory.StoreBusy,
                "The workspace state store is currently locked by another active process.",
                "All previously generated data remains untouched and uncorrupted.",
                "Ensure no other instance of AppBrief is running against this workspace folder, or wait for the active run to conclude.");
        }

        if (exception is InvalidDataException || exception.Message.Contains("corrupt", StringComparison.OrdinalIgnoreCase) || exception.Message.Contains("integrity", StringComparison.OrdinalIgnoreCase))
        {
            return new ActionableDiagnostic(
                FailureCategory.CorruptWorkspaceOrState,
                $"A corruption or integrity violation was detected: {SecretMasker.Mask(exception.Message)}",
                "Uncorrupted facts and external artifacts in outputs/ are preserved.",
                "Check the workspace integrity log or restore the workspace from a known backup.");
        }

        return new ActionableDiagnostic(
            FailureCategory.Unknown,
            $"An unexpected error occurred: {SecretMasker.Mask(exception.Message)}",
            "Completed work units and artifacts remain safely persisted in the workspace.",
            "Inspect the run log for details and retry or report the issue.");
    }
}
