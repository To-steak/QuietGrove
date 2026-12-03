using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Records;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 발밑에 땅이 없는 엔티티를 떨어뜨리고, 가파른 면이나 모서리에 닿으면 미끄러뜨린다. 빠르게 떨어지다 서면 착지로 남기고 이동을 잠근다.
    /// </summary>
    public static class FallSystem
    {
        // 닿은 면의 반대쪽에서 돌려 보는 각도 (도). 앞에서부터 찾는다
        private static readonly float[] SLIDE_TURN_DEGREES = { 0f, 60f, -60f };
        // 미끄러질 거리를 절반씩 줄여 보는 최대 횟수. 좁은 틈에서 반대쪽으로 지나치지 않게 한다
        private const int MAXIMUM_SLIDE_HALVINGS = 5;
        // 몸이 모서리에 먼저 닿아도 땅까지 남은 거리가 이보다 짧으면 선 것으로 본다 (m)
        private const float LANDING_TOLERANCE = 0.001f;
        // 미끄러질 자리를 비교할 때 아래로 보는 최소 거리 (m). 장애물과 띄워 두는 거리보다 커야 한다
        private const float MINIMUM_SEARCH_DISTANCE = 0.1f;
        // 좁은 틈인지 볼 때 180도를 나누는 방향의 수. 방향마다 양쪽을 본다
        private const int SIDE_DIRECTION_COUNT = 8;

        /// <summary>
        /// 위치, 떨어지기와 그 설정, 몸 모양, 걸을 수 있는 땅 설정을 모두 가진 엔티티를 떨어뜨린다.
        /// </summary>
        /// <param name="fallSettings">떨어지기 설정. 읽기만 한다</param>
        /// <param name="landingSettings">착지 설정. 읽기만 한다. 없는 엔티티는 착지로 남기지 않는다</param>
        /// <param name="bodyShapeSettings">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGroundSettings">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="generations">엔티티 번호마다의 세대. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="falls">떨어지기. 떨어지는 속도와 가장 빨랐던 속도를 바꾼다</param>
        /// <param name="moveLocks">이동 잠금. 착지하면 남은 틱을 채운다. 없는 엔티티는 잠그지 않는다</param>
        /// <param name="positions">위치. 지금 위치를 바꾼다. 이전 위치는 이번 틱에 걸은 거리와 올라서는 중인지를 아는 데 읽는다</param>
        /// <param name="landingRecords">착지 기록. 착지한 엔티티를 더한다</param>
        public static void Tick(
            IReadOnlyComponentArray<FallSettingComponent> fallSettings,
            IReadOnlyComponentArray<LandingSettingComponent> landingSettings,
            IReadOnlyComponentArray<BodyShapeSettingComponent> bodyShapeSettings,
            IReadOnlyComponentArray<WalkableGroundSettingComponent> walkableGroundSettings,
            IReadOnlyList<int> generations,
            in TerrainLayerSingletonComponent terrainLayer,
            ComponentArray<FallComponent> falls,
            ComponentArray<MoveLockComponent> moveLocks,
            ComponentArray<PositionComponent> positions,
            List<LandingRecord> landingRecords)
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

                float previousHighestSpeed = falls.values[fallIndex].highestSpeed;
                Fall(
                    in fallSettings.GetValue(fallSettingIndex),
                    in bodyShapeSettings.GetValue(bodyShapeIndex),
                    in walkableGroundSettings.GetValue(walkableGroundIndex),
                    in terrainLayer,
                    ref falls.values[fallIndex],
                    ref positions.values[positionIndex]);
                UpdateHighestSpeed(ref falls.values[fallIndex]);

                if (!landingSettings.TryGetIndex(entity, out int landingSettingIndex)
                    || !IsLanding(previousHighestSpeed, in falls.values[fallIndex], in landingSettings.GetValue(landingSettingIndex)))
                {
                    continue;
                }

                landingRecords.Add(new LandingRecord
                {
                    entity = new EntityIdentifier { index = entity, generation = generations[entity] }
                });
                if (moveLocks.TryGetIndex(entity, out int moveLockIndex))
                {
                    LockMove(in landingSettings.GetValue(landingSettingIndex), ref moveLocks.values[moveLockIndex]);
                }
            }
        }

        private static void UpdateHighestSpeed(ref FallComponent fall)
        {
            fall.highestSpeed = fall.speed == 0f ? 0f : Mathf.Max(fall.highestSpeed, fall.speed);
        }

        // 서기 바로 전의 속도는 모서리에 닿으면 느려지므로, 가장 빨랐던 속도로 본다
        private static bool IsLanding(float previousHighestSpeed, in FallComponent fall, in LandingSettingComponent landingSetting)
        {
            return previousHighestSpeed > 0f && previousHighestSpeed >= landingSetting.minimumFallSpeed && fall.speed == 0f;
        }

        // 다른 이유로 더 길게 잠겨 있으면 줄이지 않는다
        private static void LockMove(in LandingSettingComponent landingSetting, ref MoveLockComponent moveLock)
        {
            moveLock.remainingTicks = Mathf.Max(moveLock.remainingTicks, landingSetting.moveLockTicks);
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

            // 발밑이 몸보다 좁은 틈이면 양쪽 땅에 걸쳐 선다. 빠지면 모서리에 걸려 나오지 못한다
            if (TryFindGroundOnBothSides(
                    position.current, distance + ObstacleQueryUtility.SKIN_WIDTH, bodyShape.radius, in walkableGround, in terrainLayer, out float groundHeight))
            {
                position.current.y = Mathf.Min(position.current.y, groundHeight);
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

        // 턱 높이 안에 땅이 없을 때, 몸 지름 안에서 마주 보는 양쪽에 걸을 수 있는 땅이 있는지 찾는다.
        // groundHeight는 둘 가운데 높은 쪽의 높이다
        private static bool TryFindGroundOnBothSides(
            Vector3 position,
            float fallDistance,
            float radius,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out float groundHeight)
        {
            groundHeight = 0f;
            float searchDistance = radius * 2f + TerrainQueryUtility.GROUND_SEARCH_INTERVAL * 2f;
            float downDistance = walkableGround.stepHeight + fallDistance;

            // 주위가 비어 있으면 훑지 않는다. 높은 곳에서 떨어지는 동안의 질의를 줄인다
            Vector3 halfExtents = new Vector3(searchDistance, (walkableGround.stepHeight + downDistance) * 0.5f, searchDistance);
            Vector3 center = position + Vector3.up * ((walkableGround.stepHeight - downDistance) * 0.5f);
            if (!Physics.CheckBox(center, halfExtents, Quaternion.identity, terrainLayer.layers, QueryTriggerInteraction.Ignore)
                || TerrainQueryUtility.TryFindGround(position, ObstacleQueryUtility.SKIN_WIDTH, walkableGround.stepHeight, in terrainLayer, out _))
            {
                return false;
            }

            for (int directionIndex = 0; directionIndex < SIDE_DIRECTION_COUNT; directionIndex++)
            {
                Vector3 direction = Quaternion.Euler(0f, 180f / SIDE_DIRECTION_COUNT * directionIndex, 0f) * Vector3.forward;
                if (!TryFindSideGrounds(position, direction, searchDistance, downDistance, in walkableGround, in terrainLayer, out groundHeight)
                    || groundHeight < position.y - fallDistance)
                {
                    continue;
                }

                // 설 높이에서 봐도 발밑이 턱보다 깊어야 한다. 아니면 내려가는 계단이다
                Vector3 groundPosition = new Vector3(position.x, groundHeight, position.z);
                if (TryFindGroundWithinStep(groundPosition, in walkableGround, in terrainLayer))
                {
                    continue;
                }

                // 틈을 따라 앞뒤로 옮겨도 좁아야 한다. 한쪽이 넓어지면 낭떠러지의 안쪽 모서리라 몸이 걸리지 않는다
                Vector3 offset = Vector3.Cross(Vector3.up, direction) * (searchDistance * 0.5f + TerrainQueryUtility.GROUND_SEARCH_INTERVAL);
                if (IsNarrow(groundPosition + offset, direction, searchDistance, in walkableGround, in terrainLayer)
                    && IsNarrow(groundPosition - offset, direction, searchDistance, in walkableGround, in terrainLayer))
                {
                    return true;
                }
            }

            return false;
        }

        // 발밑에 땅이 있거나, 마주 보는 양쪽에 걸을 수 있는 땅이 있는지 확인한다
        private static bool IsNarrow(
            Vector3 position,
            Vector3 direction,
            float searchDistance,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            return TryFindGroundWithinStep(position, in walkableGround, in terrainLayer)
                || TryFindSideGrounds(position, direction, searchDistance, walkableGround.stepHeight, in walkableGround, in terrainLayer, out _);
        }

        private static bool TryFindGroundWithinStep(
            Vector3 position,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            return TerrainQueryUtility.TryFindGround(
                position, walkableGround.stepHeight, walkableGround.stepHeight + ObstacleQueryUtility.SKIN_WIDTH, in terrainLayer, out _);
        }

        // 한 방향과 그 반대쪽에서 걸을 수 있는 땅을 찾는다. 둘의 거리를 더해 searchDistance 안이고, 높이 차이가 턱 높이 안이어야 한다
        private static bool TryFindSideGrounds(
            Vector3 position,
            Vector3 direction,
            float searchDistance,
            float downDistance,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out float groundHeight)
        {
            groundHeight = 0f;
            if (!TryFindSideGround(
                    position, direction, searchDistance, downDistance, in walkableGround, in terrainLayer, out float distance, out float height)
                || !TryFindSideGround(
                    position, -direction, searchDistance - distance, downDistance, in walkableGround, in terrainLayer, out _, out float oppositeHeight))
            {
                return false;
            }

            groundHeight = Mathf.Max(height, oppositeHeight);
            return Mathf.Abs(height - oppositeHeight) <= walkableGround.stepHeight;
        }

        // 한 방향으로 훑어 가장 가까운 걸을 수 있는 땅의 수평 거리와 높이를 찾는다
        private static bool TryFindSideGround(
            Vector3 position,
            Vector3 direction,
            float searchDistance,
            float downDistance,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out float distance,
            out float height)
        {
            for (distance = TerrainQueryUtility.GROUND_SEARCH_INTERVAL; distance <= searchDistance; distance += TerrainQueryUtility.GROUND_SEARCH_INTERVAL)
            {
                if (TerrainQueryUtility.TryFindGround(
                        position + direction * distance, walkableGround.stepHeight, downDistance, in terrainLayer, out RaycastHit ground)
                    && Vector3.Angle(ground.normal, Vector3.up) <= walkableGround.maximumSlopeDegrees)
                {
                    height = ground.point.y;
                    return true;
                }
            }

            height = 0f;
            return false;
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
            float limitDistance = Mathf.Max(movement.magnitude, slideDistance);
            Vector3 slide = horizontalNormal / horizontalLength * (slideDistance * Mathf.Abs(normal.y));
            float currentDistance = FindClearFallDistance(position.current, radius, in bodyShape, in walkableGround, in terrainLayer);

            // 안쪽으로 꺾인 모서리에서는 한 면에서 멀어져도 다른 면에 걸려 있으므로, 옆으로 돌린 방향도 찾는다
            for (int turnIndex = 0; turnIndex < SLIDE_TURN_DEGREES.Length; turnIndex++)
            {
                Vector3 turnedSlide = Quaternion.Euler(0f, SLIDE_TURN_DEGREES[turnIndex], 0f) * slide;
                Vector3 displacement = Vector3.ClampMagnitude(movement + turnedSlide, limitDistance) - movement;
                if (displacement.magnitude < ObstacleQueryUtility.MINIMUM_DISTANCE)
                {
                    // 이미 벗어나는 쪽으로 걷고 있다
                    return true;
                }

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
            }

            return false;
        }

        // 몸이나 발이 닿기 전까지 내려갈 수 있는 거리. 턱 높이까지만 보되, 턱 높이가 낮아도 자리를 비교할 수 있게 조금은 본다
        private static float FindClearFallDistance(
            Vector3 position,
            float radius,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            float distance = Mathf.Max(walkableGround.stepHeight, MINIMUM_SEARCH_DISTANCE);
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
