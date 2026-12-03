namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 떨어지는 상태.
    /// </summary>
    public struct FallComponent
    {
        // 떨어지는 속도 (m/s). 아래쪽이 양수이고, 0이면 땅에 서 있다
        public float speed;
        // 떨어지기 시작한 뒤 가장 빨랐던 속도 (m/s). 모서리나 가파른 면에 닿아 느려져도 줄지 않고, 땅에 서면 0이다
        public float highestSpeed;
    }
}
