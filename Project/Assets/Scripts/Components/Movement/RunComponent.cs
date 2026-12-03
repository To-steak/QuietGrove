namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 달리는 상태.
    /// </summary>
    public struct RunComponent
    {
        // 지금 달리고 있는지. 장애물에 막혀도 달리려 하면 true다
        public bool isRunning;
    }
}
