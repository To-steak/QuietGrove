using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Utilities
{
    /// <summary>
    /// 콤보 한 단에 대한 계산.
    /// </summary>
    public static class ComboStepUtility
    {
        /// <summary>
        /// 클립의 길이와 판정 프레임으로 단계가 바뀌는 틱을 만든다. 공격은 클립이 끝나는 틱에 끝난다.
        /// </summary>
        /// <param name="clipSeconds">클립 길이 (초)</param>
        /// <param name="clipFrameRate">클립의 초당 프레임 수</param>
        /// <param name="hitFrame">판정하는 프레임. 애니메이션 창에서 보는 프레임 번호이고, 클립 시작이 0이다</param>
        /// <param name="bufferFrame">다음 단 입력이 열리기 전에 누른 입력을 기억하기 시작하는 프레임. 입력이 열리는 프레임보다 뒤면 열리는 틱으로 줄인다</param>
        /// <param name="nextStepInputFrame">다음 단 입력이 열리는 프레임. 판정보다 앞이거나 0이면 판정 다음 틱부터 열리고, 클립 끝이거나 그보다 뒤면 끝나기 한 틱 전에 열린다</param>
        /// <param name="tickSeconds">한 틱의 길이 (초)</param>
        /// <returns>단계가 바뀌는 틱. 가장 가까운 틱으로 반올림하고, 판정 틱은 끝나는 틱 앞에, 다음 단 입력 틱은 판정 뒤이고 되도록 끝나는 틱 앞에, 기억 시작 틱은 입력이 열리는 틱 앞이나 같은 틱에 둔다</returns>
        public static ComboStepEntry CreateStep(float clipSeconds, float clipFrameRate, int hitFrame, int bufferFrame, int nextStepInputFrame, float tickSeconds)
        {
            int endTicks = Mathf.RoundToInt(clipSeconds / tickSeconds);
            int hitTicks = Mathf.Clamp(Mathf.RoundToInt(hitFrame / clipFrameRate / tickSeconds), 0, Mathf.Max(endTicks - 1, 0));
            int nextStepInputTicks = Mathf.Clamp(
                Mathf.RoundToInt(nextStepInputFrame / clipFrameRate / tickSeconds), hitTicks + 1, Mathf.Max(endTicks - 1, hitTicks + 1));
            int bufferTicks = Mathf.Min(Mathf.RoundToInt(bufferFrame / clipFrameRate / tickSeconds), nextStepInputTicks);
            return new ComboStepEntry
            {
                hitTicks = hitTicks,
                bufferTicks = bufferTicks,
                nextStepInputTicks = nextStepInputTicks,
                endTicks = endTicks
            };
        }
    }
}
