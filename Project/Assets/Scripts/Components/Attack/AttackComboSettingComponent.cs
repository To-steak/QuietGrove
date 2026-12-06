using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 공격 콤보의 단마다 단계가 바뀌는 틱.
    /// </summary>
    [Serializable]
    public struct AttackComboSettingComponent
    {
        // 콤보의 단. 0번째가 첫 단이고, 마지막 단에서는 다음 단으로 이어지지 않는다
        public ComboStepEntry[] steps;
    }
}
