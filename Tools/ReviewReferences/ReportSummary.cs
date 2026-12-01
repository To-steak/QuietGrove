namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 결과의 개수 요약.
    /// </summary>
    public sealed class ReportSummary
    {
        // diff에서만 쓴다. 바뀐 심볼 수(상한을 넘은 것 포함)
        public int? ChangedCount { get; init; }

        public int ReferenceCount { get; init; }

        // diff에서만 쓴다. 바뀐 심볼이 상한을 넘어 일부만 냈으면 true
        public bool? Truncated { get; init; }
    }
}
