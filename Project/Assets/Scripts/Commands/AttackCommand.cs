using UnityEngine;

namespace QuietGrove.Commands
{
    /// <summary>
    /// 지금 공격 입력. 칸 하나에 프레임마다 덮어쓰고, 눌렸다는 표시는 틱이 처리할 때까지 남긴다.
    /// </summary>
    public struct AttackCommand
    {
        // 공격 키가 눌렸는지. AttackSystem만 지운다
        public bool isPressed;
        // 마우스가 가리키는 월드 XZ 평면의 점 (m). x는 월드 X, y는 월드 Z다
        public Vector2 aimPoint;
    }
}
