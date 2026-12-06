using QuietGrove.Entities;

namespace QuietGrove.Records
{
    /// <summary>
    /// 엔티티가 콤보의 한 단을 시작한 일.
    /// </summary>
    public struct AttackStartRecord
    {
        // 공격을 시작한 엔티티
        public EntityIdentifier entity;
        // 시작한 콤보의 단. 0이 첫 단이다
        public int stepIndex;
    }
}
