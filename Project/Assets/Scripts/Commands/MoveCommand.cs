using UnityEngine;

namespace QuietGrove.Commands
{
    /// <summary>
    /// 지금 이동 입력. 칸 하나에 프레임마다 덮어쓴다.
    /// </summary>
    public struct MoveCommand
    {
        // 월드 XZ 평면의 이동 방향 (x는 월드 X, y는 월드 Z). 입력이 없으면 0이다
        public Vector2 direction;
    }
}
