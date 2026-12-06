using System;
using UnityEngine.Serialization;

namespace QuietGrove.Components
{
    /// <summary>
    /// 콤보 한 단의 단계가 바뀌는 틱. 단을 시작한 틱이 0이다.
    /// </summary>
    [Serializable]
    public struct ComboStepEntry
    {
        // 판정하는 틱. 그 전은 시전이고, 다음 틱부터 마무리다
        [FormerlySerializedAs("hitStartTicks")] public int hitTicks;
        // 다음 단 입력이 열리기 전에 누른 입력을 기억하기 시작하는 틱. 그보다 일찍 누른 입력은 버린다. 다음 단 입력이 열리는 틱보다 뒤가 아니다
        public int bufferTicks;
        // 다음 단 입력이 열리는 틱. 판정 뒤이고, 이 틱부터 끝날 때까지 누르면 그 틱에 다음 단으로 이어진다
        public int nextStepInputTicks;
        // 공격이 끝나는 틱
        public int endTicks;
    }
}
