namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 달리는 상태.
    /// </summary>
    public struct RunComponent
    {
        // 지금 달리고 있는지. 장애물에 막혀도 달리려 하면 true다
        public bool isRunning;
        // 가파른 경사 때문에 달리기가 막혀 있는지. 막는 경사를 넘으면 true가 되고, 푸는 경사 이하가 되면 false가 된다
        public bool isBlockedBySlope;
    }
}
