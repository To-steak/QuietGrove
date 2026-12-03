using QuietGrove.Authoring;
using QuietGrove.Components;
using QuietGrove.Core;
using QuietGrove.Utilities;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// 몸 모양을 그린다. 흰색은 몸 전체, 노란색은 장애물과 부딪히는 부분이다.
    /// </summary>
    public static class BodyShapeGizmo
    {
        private static readonly Color BODY_COLOR = Color.white;
        private static readonly Color OBSTACLE_COLOR = Color.yellow;
        private const GizmoType ALWAYS = GizmoType.Selected | GizmoType.NonSelected;

        /// <summary>
        /// 몸 전체를 흰색으로 그린다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        public static void DrawBody(Vector3 position, in BodyShapeSettingComponent bodyShape)
        {
            Vector3 bottom = position + Vector3.up * bodyShape.radius;
            Vector3 top = position + Vector3.up * Mathf.Max(bodyShape.radius, bodyShape.height - bodyShape.radius);
            DrawCapsule(bottom, top, bodyShape.radius, BODY_COLOR);
        }

        /// <summary>
        /// 장애물과 부딪히는 부분을 노란색으로 그린다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        public static void DrawObstaclePart(
            Vector3 position,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround)
        {
            BodyShapeUtility.GetObstacleCapsule(position, in bodyShape, in walkableGround, out Vector3 bottom, out Vector3 top);
            DrawCapsule(bottom, top, bodyShape.radius, OBSTACLE_COLOR);
        }

        // 플레이 중에는 캐릭터가 움직이므로 시작 위치에 그리지 않는다
        [DrawGizmo(ALWAYS)]
        private static void DrawAuthoring(PlayerAuthoring authoring, GizmoType gizmoType)
        {
            if (Application.isPlaying || authoring.definition == null)
            {
                return;
            }

            DrawBodyShape(authoring.transform.position, in authoring.definition.bodyShape, in authoring.definition.walkableGround);
        }

        // 보간한 모델의 위치가 아니라 판정하는 위치에 그린다
        [DrawGizmo(ALWAYS)]
        private static void DrawWorld(World world, GizmoType gizmoType)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            for (int positionIndex = 0; positionIndex < world.Positions.Count; positionIndex++)
            {
                int entity = world.Positions.GetEntity(positionIndex);
                if (world.BodyShapeSettings.TryGetIndex(entity, out int bodyShapeIndex)
                    && world.WalkableGroundSettings.TryGetIndex(entity, out int walkableGroundIndex))
                {
                    DrawBodyShape(
                        world.Positions.GetValue(positionIndex).current,
                        in world.BodyShapeSettings.GetValue(bodyShapeIndex),
                        in world.WalkableGroundSettings.GetValue(walkableGroundIndex));
                }
            }
        }

        private static void DrawBodyShape(
            Vector3 position,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround)
        {
            DrawBody(position, in bodyShape);
            DrawObstaclePart(position, in bodyShape, in walkableGround);
        }

        private static void DrawCapsule(Vector3 bottom, Vector3 top, float radius, Color color)
        {
            Handles.color = color;
            Handles.DrawWireDisc(bottom, Vector3.up, radius);
            Handles.DrawWireDisc(top, Vector3.up, radius);
            DrawOutline(bottom, top, radius, Vector3.right, Vector3.forward);
            DrawOutline(bottom, top, radius, Vector3.forward, Vector3.left);
        }

        // 세운 캡슐을 옆에서 본 테두리
        private static void DrawOutline(Vector3 bottom, Vector3 top, float radius, Vector3 side, Vector3 normal)
        {
            Handles.DrawLine(bottom + side * radius, top + side * radius);
            Handles.DrawLine(bottom - side * radius, top - side * radius);
            Handles.DrawWireArc(top, normal, side, 180f, radius);
            Handles.DrawWireArc(bottom, normal, -side, 180f, radius);
        }
    }
}
