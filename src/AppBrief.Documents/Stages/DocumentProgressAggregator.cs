using AppBrief.Contracts.Pipeline;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Folds the independent progress reports of the document producers into one monotonic stage row.
/// Each producer owns an equal slot, so a producer starting its own "0 of 5" count can no longer
/// pull the stage percentage (and its ETA) backwards.
/// </summary>
internal sealed class DocumentProgressAggregator
{
    private const int UnitsPerProducer = 100;
    private readonly IRunProgressReporter _inner;
    private readonly int[] _fractions;
    private readonly object _gate = new();

    public DocumentProgressAggregator(IRunProgressReporter inner, int producers)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _fractions = new int[Math.Max(producers, 1)];
    }

    public IRunProgressReporter ForProducer(int index) => new Slot(this, index);

    public void Report(int index, RunProgressSnapshot snapshot)
    {
        var fraction = snapshot.TotalUnits > 0
            ? (int)Math.Clamp(snapshot.CompletedUnits * (double)UnitsPerProducer / snapshot.TotalUnits, 0, UnitsPerProducer)
            : 0;
        Advance(index, fraction, snapshot.CurrentItem);
    }

    public void MarkDone(int index, string? item = null) => Advance(index, UnitsPerProducer, item);

    private void Advance(int index, int fraction, string? item)
    {
        if (index < 0 || index >= _fractions.Length)
        {
            return;
        }

        int completed;
        int total;
        lock (_gate)
        {
            if (fraction > _fractions[index])
            {
                _fractions[index] = fraction;
            }

            completed = 0;
            foreach (var value in _fractions)
            {
                completed += value;
            }

            total = _fractions.Length * UnitsPerProducer;
        }

        _inner.ReportProgress(new RunProgressSnapshot(
            DocumentWritingStage.StageName,
            completed,
            total,
            item ?? string.Empty));
    }

    private sealed class Slot : IRunProgressReporter
    {
        private readonly DocumentProgressAggregator _owner;
        private readonly int _index;

        public Slot(DocumentProgressAggregator owner, int index)
        {
            _owner = owner;
            _index = index;
        }

        public void ReportProgress(RunProgressSnapshot snapshot) => _owner.Report(_index, snapshot);
    }
}
