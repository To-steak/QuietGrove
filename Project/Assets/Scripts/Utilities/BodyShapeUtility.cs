using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Utilities
{
    /// <summary>
    /// 몸 모양에 대한 계산.
    /// </summary>
    public static class BodyShapeUtility
    {
        /// <summary>
        /// 장애물과 부딪히는 캡슐을 구한다. 턱 높이만큼 바닥을 띄워, 낮은 턱과 완만한 경사가 벽으로 잡히지 않는다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="bottom">캡슐 아래쪽 반구의 중심 (m)</param>
        /// <param name="top">캡슐 위쪽 반구의 중심 (m)</param>
        public static void GetObstacleCapsule(
            Vector3 position,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            out Vector3 bottom,
            out Vector3 top)
        {
            float bottomHeight = walkableGround.stepHeight + bodyShape.radius;
            bottom = position + Vector3.up * bottomHeight;
            top = position + Vector3.up * Mathf.Max(bottomHeight, bodyShape.height - bodyShape.radius);
        }
    }
}
