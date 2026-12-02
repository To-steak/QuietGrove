using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 발밑에 땅이 없는 엔티티를 떨어뜨리고, 가파른 면이나 모서리에 닿으면 미끄러뜨린다.
    /// </summary>
    public static class FallSystem
    {
        // 미끄러질 거리를 절반씩 줄여 보는 최대 횟수. 좁은 틈에서 반대쪽으로 지나치지 않게 한다
        private const int MAXIMUM_SLIDE_HALVINGS = 5;
        // 몸이 모서리에 먼저 닿아도 땅까지 남은 거리가 이보다 짧으면 선 것으로 본다 (m)
        private const float LANDING_TOLERANCE = 0.001f;

        /// <summary>
        /// 위치, 떨어지기와 그 설정, 몸 모양, 걸을 수 있는 땅 설정을 모두 가진 엔티티를 떨어뜨린다.
        /// </summary>
        /// <param name="fallSettings">떨어지기 설정. 읽기만 한다</param>
        /// <param name="bodyShapeSettings">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGroundSettings">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="falls">떨어지기. 떨어지는 속도를 바꾼다</param>
        /// <param name="positions">위치. 지금 위치를 바꾼다. 이전 위치는 이번 틱에 걸은 거리를 아는 데 읽는다</param>
        public static void Tick(
            IReadOnlyComponentArray<FallSettingComponent> fallSettings,
            IReadOnlyComponentArray<BodyShapeSettingComponent> bodyShapeSettings,
            IReadOnlyComponentArray<WalkableGroundSettingComponent> walkableGroundSettings,
            in TerrainLayerSingletonComponent terrainLayer,
            ComponentArray<FallComponent> falls,
            ComponentArray<PositionComponent> positions)
        {
            for (int fallIndex = 0; fallIndex < falls.count; fallIndex++)
            {
                int entity = falls.entities[fallIndex];
                if (!positions.TryGetIndex(entity, out int positionIndex)
                    || !fallSettings.TryGetIndex(entity, out int fallSettingIndex)
                    || !bodyShapeSettings.TryGetIndex(entity, out int bodyShapeIndex)
                    || !walkableGroundSettings.TryGetIndex(entity, out int walkableGroundIndex))
                {
                    continue;
                }

                Fall(
                    in fallSettings.GetValue(fallSettingIndex),
                    in bodyShapeSettings.GetValue(bodyShapeIndex),
                    in walkableGroundSettings.GetValue(walkableGroundIndex),
                    in terrainLayer,
                    ref falls.values[fallIndex],
                    ref positions.values[positionIndex]);
            }
        }

        private static void Fall(
            in FallSettingComponent fallSetting,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            ref FallComponent fall,
            ref PositionComponent position)
        {
            float speed = Mathf.Min(fallSetting.maximumSpeed, fall.speed + fallSetting.acceleration * Time.fixedDeltaTime);
            float distance = speed * Time.fixedDeltaTime;
            float radius = ObstacleQueryUtility.FindClearRadius(position.current, in bodyShape, in walkableGround, in terrainLayer);

            // 장애물과 띄워 두는 거리만큼 더 찾는다. 더 찾지 않으면 그 거리 안에 남은 땅을 두고 모서리에 낀 것으로 본다
            bool hasGround = TerrainQueryUtility.TryFindGround(
                position.current, ObstacleQueryUtility.SKIN_WIDTH, distance + ObstacleQueryUtility.SKIN_WIDTH, in terrainLayer, out RaycastHit ground);
            float groundDistance = hasGround ? position.current.y - ground.point.y : distance;
            bool hasObstacle = ObstacleQueryUtility.TryFindObstacle(
                position.current, Vector3.down, Mathf.Max(0f, groundDistance) + ObstacleQueryUtility.SKIN_WIDTH, radius,
                in bodyShape, in walkableGround, in terrainLayer, out RaycastHit hit);

            // 몸이 걸리지 않고 땅에 닿으면 선다
            bool isBlocked = hasObstacle && hit.distance < groundDistance - LANDING_TOLERANCE;
            // 이번 틱에 걸어 올라왔으면 올라서는 중이다. 멈추면 가파른 면에서 미끄러진다
            bool isClimbing = position.current.y > position.previous.y;
            bool isWalkable = hasGround
                && (Vector3.Angle(ground.normal, Vector3.up) <= walkableGround.maximumSlopeDegrees
                    || TerrainQueryUtility.IsLowObstacle(position.current, in ground, isClimbing, in walkableGround, in terrainLayer));
            if (!isBlocked && isWalkable)
            {
                position.current.y = ground.point.y;
                fall.speed = 0f;
                return;
            }

            float fallDistance = Mathf.Min(distance, groundDistance);
            float clearDistance = hasObstacle
                ? Mathf.Clamp(hit.distance - ObstacleQueryUtility.SKIN_WIDTH, 0f, Mathf.Max(0f, fallDistance))
                : fallDistance;
            position.current.y -= clearDistance;
            fall.speed = speed;
            if (!hasObstacle && !hasGround)
            {
                return;
            }

            // 걸린 채로는 빨라지지 않게 하고, 미끄러질 곳이 없으면 선 것으로 본다
            Vector3 normal = hasObstacle ? hit.normal : ground.normal;
            fall.speed = Mathf.Min(speed, fallSetting.slideSpeed);
            if (!TrySlide(normal, radius, in fallSetting, in bodyShape, in walkableGround, in terrainLayer, ref position))
            {
                fall.speed = 0f;
            }
        }

        // 닿은 면에서 멀어지는 쪽으로 미끄러진다. 더 내려갈 수 있는 자리로만 옮겨, 좁은 틈에서 좌우로 떨지 않게 한다
        private static bool TrySlide(
            Vector3 normal,
            float radius,
            in FallSettingComponent fallSetting,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            ref PositionComponent position)
        {
            Vector3 horizontalNormal = new Vector3(normal.x, 0f, normal.z);
            float horizontalLength = horizontalNormal.magnitude;
            if (horizontalLength < ObstacleQueryUtility.MINIMUM_DISTANCE)
            {
                return false;
            }

            // 걸은 거리와 합쳐 한 틱에 움직이는 거리를 넘지 않게 자른다. 넘으면 계단을 내려갈 때 설정 속도보다 빨라진다
            float slideDistance = fallSetting.slideSpeed * Time.fixedDeltaTime;
            Vector3 movement = position.current - position.previous;
            movement.y = 0f;
            Vector3 slide = horizontalNormal / horizontalLength * (slideDistance * Mathf.Abs(normal.y));
            Vector3 displacement = Vector3.ClampMagnitude(movement + slide, Mathf.Max(movement.magnitude, slideDistance)) - movement;
            if (displacement.magnitude < ObstacleQueryUtility.MINIMUM_DISTANCE)
            {
                // 이미 벗어나는 쪽으로 걷고 있다
                return true;
            }

            float currentDistance = FindClearFallDistance(position.current, radius, in bodyShape, in walkableGround, in terrainLayer);
            for (int halvingIndex = 0; halvingIndex <= MAXIMUM_SLIDE_HALVINGS; halvingIndex++)
            {
                Vector3 target = ObstacleQueryUtility.FindSlideTarget(
                    position.current, displacement, radius, in bodyShape, in walkableGround, in terrainLayer);
                float targetDistance = FindClearFallDistance(target, radius, in bodyShape, in walkableGround, in terrainLayer);
                if (targetDistance > currentDistance + ObstacleQueryUtility.MINIMUM_DISTANCE)
                {
                    position.current = target;
                    return true;
                }

                displacement *= 0.5f;
            }

            return false;
        }

        // 몸이나 발이 닿기 전까지 내려갈 수 있는 거리. 턱 높이까지만 본다
        private static float FindClearFallDistance(
            Vector3 position,
            float radius,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            float distance = walkableGround.stepHeight;
            if (ObstacleQueryUtility.TryFindObstacle(
                    position, Vector3.down, distance, radius, in bodyShape, in walkableGround, in terrainLayer, out RaycastHit hit))
            {
                distance = hit.distance;
            }

            return TerrainQueryUtility.TryFindGround(position, walkableGround.stepHeight, distance, in terrainLayer, out RaycastHit ground)
                ? Mathf.Min(distance, position.y - ground.point.y)
                : distance;
        }
    }
}
