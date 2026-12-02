using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 속도만큼 위치를 옮긴다. 장애물에 막히면 미끄러지고, 땅의 높이를 따라간다.
    /// 중력은 없고, 다닐 수 있는 땅이 없는 곳으로는 가지 않는다.
    /// </summary>
    public static class MoveSystem
    {
        // 벽을 만나 방향을 바꾸는 최대 횟수. 모서리에서는 벽 두 개를 잇달아 만난다
        private const int MAXIMUM_SLIDES = 3;
        // 벽과 띄워 두는 거리 (m). 붙어 버리면 다음 질의가 그 벽을 찾지 못한다
        private const float SKIN_WIDTH = 0.02f;
        // 남은 거리가 이보다 짧으면 다 움직인 것으로 본다 (m)
        private const float MINIMUM_DISTANCE = 0.0001f;

        /// <summary>
        /// 위치, 속도, 몸 모양, 걸을 수 있는 땅 설정을 모두 가진 엔티티를 움직인다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다</param>
        /// <param name="bodyShapeSettings">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGroundSettings">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="positions">위치. 이전 위치와 지금 위치를 바꾼다</param>
        public static void Tick(
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<BodyShapeSettingComponent> bodyShapeSettings,
            IReadOnlyComponentArray<WalkableGroundSettingComponent> walkableGroundSettings,
            in TerrainLayerSingletonComponent terrainLayer,
            ComponentArray<PositionComponent> positions)
        {
            for (int positionIndex = 0; positionIndex < positions.count; positionIndex++)
            {
                int entity = positions.entities[positionIndex];
                if (!velocities.TryGetIndex(entity, out int velocityIndex)
                    || !bodyShapeSettings.TryGetIndex(entity, out int bodyShapeIndex)
                    || !walkableGroundSettings.TryGetIndex(entity, out int walkableGroundIndex))
                {
                    continue;
                }

                Move(
                    in velocities.GetValue(velocityIndex),
                    in bodyShapeSettings.GetValue(bodyShapeIndex),
                    in walkableGroundSettings.GetValue(walkableGroundIndex),
                    in terrainLayer,
                    ref positions.values[positionIndex]);
            }
        }

        private static void Move(
            in VelocityComponent velocity,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            ref PositionComponent position)
        {
            position.previous = position.current;

            Vector3 displacement = velocity.value * Time.fixedDeltaTime;
            if (displacement.sqrMagnitude < MINIMUM_DISTANCE * MINIMUM_DISTANCE)
            {
                return;
            }

            Vector3 target = Slide(position.current, displacement, in bodyShape, in walkableGround, in terrainLayer);

            // 땅을 찾지 못하거나 너무 가파르면 그 자리에 멈춘다. 실패가 아니라 막힌 것이라 로그를 찍지 않는다
            if (!TerrainQueryUtility.TryFindGround(target, walkableGround.stepHeight, walkableGround.stepHeight, in terrainLayer, out RaycastHit ground)
                || Vector3.Angle(ground.normal, Vector3.up) > walkableGround.maximumSlopeDegrees)
            {
                return;
            }

            target.y = ground.point.y;

            // 높이를 맞추다 장애물 안으로 들어가게 되면 멈춘다. 이미 겹쳐 있었다면 빠져나올 수 있게 둔다
            if (IsOverlapping(target, in bodyShape, in walkableGround, in terrainLayer)
                && !IsOverlapping(position.current, in bodyShape, in walkableGround, in terrainLayer))
            {
                return;
            }

            position.current = target;
        }

        // 수평으로 움직이고, 벽을 만나면 남은 거리를 벽과 나란한 방향으로 돌린다
        private static Vector3 Slide(
            Vector3 start,
            Vector3 displacement,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            Vector3 target = start;
            Vector3 remaining = displacement;

            for (int slideIndex = 0; slideIndex < MAXIMUM_SLIDES; slideIndex++)
            {
                float distance = remaining.magnitude;
                if (distance < MINIMUM_DISTANCE)
                {
                    break;
                }

                Vector3 direction = remaining / distance;
                GetCapsule(target, in bodyShape, in walkableGround, out Vector3 bottom, out Vector3 top);
                if (!Physics.CapsuleCast(
                        bottom, top, bodyShape.radius, direction, out RaycastHit hit, distance + SKIN_WIDTH,
                        terrainLayer.layers, QueryTriggerInteraction.Ignore))
                {
                    target += remaining;
                    break;
                }

                float movableDistance = Mathf.Clamp(hit.distance - SKIN_WIDTH, 0f, distance);
                target += direction * movableDistance;
                remaining = direction * (distance - movableDistance);

                Vector3 wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                remaining -= wallNormal * Mathf.Min(0f, Vector3.Dot(remaining, wallNormal));
            }

            return target;
        }

        private static bool IsOverlapping(
            Vector3 position,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            GetCapsule(position, in bodyShape, in walkableGround, out Vector3 bottom, out Vector3 top);
            return Physics.CheckCapsule(
                bottom, top, bodyShape.radius - SKIN_WIDTH, terrainLayer.layers, QueryTriggerInteraction.Ignore);
        }

        // 턱 높이만큼 바닥을 띄운 캡슐. 낮은 턱과 완만한 경사가 벽으로 잡히지 않는다
        private static void GetCapsule(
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
