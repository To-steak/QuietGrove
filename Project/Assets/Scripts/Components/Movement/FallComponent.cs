namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 떨어지는 상태.
    /// </summary>
    public struct FallComponent
    {
        // 떨어지는 속도 (m/s). 아래쪽이 양수이고, 0이면 땅에 서 있다
        public float speed;
    }
}
