namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 심볼을 쓰는 곳 하나.
    /// </summary>
    public sealed class ReferenceRecord
    {
        // 저장소 루트 기준 경로:줄(1부터)
        public string At { get; init; }

        // read, write, copyWrite, pass, call, type 중 하나. 기준은 README의 "참조의 종류"
        public string Kind { get; init; }

        // 인터페이스나 base 멤버를 거쳐 닿은 참조면 그 멤버, 아니면 null
        public string Through { get; init; }

        public MemberLocation Member { get; init; }

        public string Code { get; init; }
    }
}
