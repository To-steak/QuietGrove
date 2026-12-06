namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 공격 상태.
    /// </summary>
    public struct AttackComponent
    {
        // 지금 공격 중인 콤보의 단. -1이면 공격하고 있지 않다
        public int stepIndex;
        // 지금 단을 시작한 뒤 지난 틱. 시작한 틱이 0이다
        public int elapsedTicks;
        // 다음 단 입력이 열리기 전에 누른 입력을 기억하고 있는지. 입력이 열리는 틱에 다음 단으로 이어진다
        public bool isNextBuffered;
    }
}
