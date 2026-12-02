namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티가 바라보는 방향.
    /// </summary>
    public struct FacingComponent
    {
        // 이전 틱의 Y축 회전 각도 (도). 화면 보간에 쓴다
        public float previousYaw;
        // 지금 틱의 Y축 회전 각도 (도). 0이면 +Z를 본다
        public float currentYaw;
    }
}
