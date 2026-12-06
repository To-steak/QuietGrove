namespace QuietGrove.Components
{
    /// <summary>
    /// 가려는 방향의 경사. 틱마다 가려는 방향 앞뒤 땅의 높이 차이로 잰다.
    /// </summary>
    public struct SlopeComponent
    {
        // 가려는 방향의 경사 각도 (도). 오르막은 양수, 내리막은 음수이고, 멈췄거나 떨어지는 중이거나 땅을 찾지 못하면 0이다
        public float degrees;
    }
}
