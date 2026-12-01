namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// git diff의 바뀐 줄 묶음 하나. commit 쪽 줄 번호다.
    /// </summary>
    public sealed class ChangedHunk
    {
        // 저장소 루트 기준 경로
        public string FilePath { get; init; }

        // 1부터 센다
        public int StartLine { get; init; }

        // 0이면 StartLine 다음에서 줄이 지워지기만 했다
        public int LineCount { get; init; }
    }
}
