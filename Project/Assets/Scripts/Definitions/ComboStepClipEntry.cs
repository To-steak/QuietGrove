using System;
using UnityEngine;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// 콤보 한 단의 클립과, 판정하는 프레임, 누른 입력을 기억하기 시작하는 프레임, 다음 단 입력이 열리는 프레임. 엔티티를 만들 때 틱으로 바꾸고, 게임 중에는 틱만 쓴다.
    /// </summary>
    [Serializable]
    public struct ComboStepClipEntry
    {
        // 이 단의 공격 클립. 길이와 초당 프레임 수를 틱으로 바꾸는 데만 쓰고, 화면은 애니메이터의 상태를 재생한다
        public AnimationClip clip;
        // 판정하는 프레임. 애니메이션 창에서 보는 프레임 번호이고, 클립 시작이 0이다. 칼이 가장 빠른 순간에 둔다
        [Min(0)] public int hitFrame;
        // 다음 단 입력이 열리기 전에 누른 입력을 기억하기 시작하는 프레임. 그보다 일찍 누른 입력은 버린다. 0이면 단을 시작하자마자 기억하고, 입력이 열리는 프레임보다 뒤면 미리 누른 입력을 기억하지 않는다
        [Min(0)] public int bufferFrame;
        // 다음 단 입력이 열리는 프레임. 이 프레임부터 클립이 끝날 때까지 누르면 다음 단으로 이어진다. 0이거나 판정보다 앞이면 판정 다음 틱부터 열린다
        [Min(0)] public int nextStepInputFrame;
    }
}
