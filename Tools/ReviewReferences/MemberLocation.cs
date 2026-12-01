namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 참조가 든 멤버(메서드, 프로퍼티, 필드 등). <c>at</c>과 <c>name</c>을 그대로 <c>refs</c>에 넘기면 한 단계 더 따라간다.
    /// </summary>
    public sealed class MemberLocation
    {
        public string Symbol { get; init; }

        public string Name { get; init; }

        // 멤버 이름이 선언된 곳. 저장소 루트 기준 경로:줄(1부터)
        public string At { get; init; }
    }
}
