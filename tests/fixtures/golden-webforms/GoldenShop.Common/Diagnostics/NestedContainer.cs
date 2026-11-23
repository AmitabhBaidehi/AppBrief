namespace GoldenShop.Common.Diagnostics
{
    public static class DiagnosticsRoot
    {
        public class MetricLogger
        {
            public class MetricBucket
            {
                public int Count { get; set; }
            }
            public void LogMetric() { }
        }
    }
}
