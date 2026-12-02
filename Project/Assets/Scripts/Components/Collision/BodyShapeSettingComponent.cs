using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 장애물과 부딪히는 몸의 모양(세운 캡슐) 설정.
    /// </summary>
    [Serializable]
    public struct BodyShapeSettingComponent
    {
        // 캡슐의 반지름 (m)
        public float radius;
        // 발바닥에서 머리끝까지의 높이 (m)
        public float height;
    }
}
