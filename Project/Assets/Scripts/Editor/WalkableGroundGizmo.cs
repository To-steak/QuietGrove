using QuietGrove.Components;
using QuietGrove.Core;
using QuietGrove.Utilities;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// 플레이 중에 바라보는 쪽의 땅을 점으로 그린다. 초록은 걸을 수 있는 땅, 빨강은 가파르거나 턱 높이 안에 땅이 없는 곳이다.
    /// MoveSystem이 디딤판을 찾는 간격과 거리를 쓰지만, 판정 결과를 읽는 것이 아니라 지금 위치에서 다시 찾는다.
    /// </summary>
    public static class WalkableGroundGizmo
    {
        private static readonly Color WALKABLE_COLOR = Color.green;
        private static readonly Color BLOCKED_COLOR = Color.red;
        private const GizmoType ALWAYS = GizmoType.Selected | GizmoType.NonSelected;
        // 점의 반지름 (m)
        private const float POINT_RADIUS = 0.02f;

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
                if (world.Facings.TryGetIndex(entity, out int facingIndex)
                    && world.WalkableGroundSettings.TryGetIndex(entity, out int walkableGroundIndex))
                {
                    DrawGround(
                        world.Positions.GetValue(positionIndex).current,
                        Quaternion.Euler(0f, world.Facings.GetValue(facingIndex).currentYaw, 0f) * Vector3.forward,
                        in world.WalkableGroundSettings.GetValue(walkableGroundIndex),
                        in world.TerrainLayer);
                }
            }
        }

        private static void DrawGround(
            Vector3 position,
            Vector3 direction,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            float distance = TerrainQueryUtility.GetHorizontalGroundSearchDistance(in walkableGround);
            // 턱보다 높은 면 너머는 벽 속이라 그리지 않는다
            if (Physics.Raycast(
                    position + Vector3.up * walkableGround.stepHeight, direction, out RaycastHit wall, distance,
                    terrainLayer.layers, QueryTriggerInteraction.Ignore))
            {
                distance = wall.distance;
            }

            for (int searchIndex = 1; searchIndex * TerrainQueryUtility.GROUND_SEARCH_INTERVAL <= distance; searchIndex++)
            {
                Vector3 searchPosition = position + direction * (searchIndex * TerrainQueryUtility.GROUND_SEARCH_INTERVAL);
                if (TerrainQueryUtility.TryFindGround(
                        searchPosition, walkableGround.stepHeight, walkableGround.stepHeight, in terrainLayer, out RaycastHit ground))
                {
                    bool isWalkable = Vector3.Angle(ground.normal, Vector3.up) <= walkableGround.maximumSlopeDegrees;
                    DrawPoint(ground.point, ground.normal, isWalkable ? WALKABLE_COLOR : BLOCKED_COLOR);
                }
                else
                {
                    DrawPoint(searchPosition, Vector3.up, BLOCKED_COLOR);
                }
            }
        }

        private static void DrawPoint(Vector3 point, Vector3 normal, Color color)
        {
            Handles.color = color;
            Handles.DrawSolidDisc(point, normal, POINT_RADIUS);
        }
    }
}
