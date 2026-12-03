namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 이동 잠금.
    /// </summary>
    public struct MoveLockComponent
    {
        // 움직이지 못하는 남은 틱. 0이면 움직일 수 있다
        public int remainingTicks;
    }
}
