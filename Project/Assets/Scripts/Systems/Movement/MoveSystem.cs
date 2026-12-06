using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 속도에 보폭 비율을 곱한 만큼 위치를 옮긴다. 장애물에 막히면 미끄러지고, 땅의 높이를 따라간다.
    /// 떨어지기 컴포넌트가 없으면 다닐 수 있는 땅이 없는 곳으로는 가지 않는다. 있으면 그대로 나아가고, 떨어뜨리는 일은 FallSystem이 한다.
    /// </summary>
    public static class MoveSystem
    {
        // 가파른 면이나 벽에서 비켜서는 최대 횟수
        private const int MAXIMUM_AVOIDANCES = 3;

        /// <summary>
        /// 위치, 속도, 몸 모양, 걸을 수 있는 땅 설정을 모두 가진 엔티티를 움직인다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다</param>
        /// <param name="strideScales">보폭 비율. 읽기만 한다. 갖지 않은 엔티티는 속도만큼 옮긴다</param>
        /// <param name="bodyShapeSettings">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGroundSettings">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="falls">떨어지기. 읽기만 한다. 갖지 않은 엔티티도 움직인다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="positions">위치. 지금 위치를 바꾼다</param>
        public static void Tick(
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<StrideScaleComponent> strideScales,
            IReadOnlyComponentArray<BodyShapeSettingComponent> bodyShapeSettings,
            IReadOnlyComponentArray<WalkableGroundSettingComponent> walkableGroundSettings,
            IReadOnlyComponentArray<FallComponent> falls,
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

                bool canFall = falls.TryGetIndex(entity, out int fallIndex);
                bool isFalling = canFall && falls.GetValue(fallIndex).speed > 0f;
                float strideScale = strideScales.TryGetIndex(entity, out int strideScaleIndex) ? strideScales.GetValue(strideScaleIndex).value : 1f;
                Move(
                    in velocities.GetValue(velocityIndex),
                    strideScale,
                    in bodyShapeSettings.GetValue(bodyShapeIndex),
                    in walkableGroundSettings.GetValue(walkableGroundIndex),
                    canFall,
                    isFalling,
                    in terrainLayer,
                    ref positions.values[positionIndex]);
            }
        }

        private static void Move(
            in VelocityComponent velocity,
            float strideScale,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            bool canFall,
            bool isFalling,
            in TerrainLayerSingletonComponent terrainLayer,
            ref PositionComponent position)
        {
            Vector3 displacement = velocity.value * (strideScale * Time.fixedDeltaTime);
            if (displacement.sqrMagnitude < ObstacleQueryUtility.MINIMUM_DISTANCE * ObstacleQueryUtility.MINIMUM_DISTANCE)
            {
                return;
            }

            // 질의는 이미 겹친 벽을 찾지 못한다. 겹쳐 있으면 겹치지 않을 만큼 얇은 몸으로 움직여, 더 파고들지 않고 빠져나오게 한다
            float clearRadius = ObstacleQueryUtility.FindClearRadius(position.current, in bodyShape, in walkableGround, in terrainLayer);

            // 갈 수 있는 자리가 없으면 그 자리에 멈춘다. 실패가 아니라 막힌 것이라 로그를 찍지 않는다
            if (!TryFindTarget(position.current, displacement, clearRadius, canFall, isFalling, in bodyShape, in walkableGround, in terrainLayer, out Vector3 target))
            {
                return;
            }

            // 원래 몸으로 SKIN_WIDTH까지만 겹침을 받아들인다. 얇은 몸을 기준으로 받아들이면 틱마다 겹침이 쌓인다
            float limitRadius = bodyShape.radius - ObstacleQueryUtility.SKIN_WIDTH;
            if (ObstacleQueryUtility.IsOverlapping(position.current, limitRadius, in bodyShape, in walkableGround, in terrainLayer))
            {
                // 이미 더 깊이 겹쳐 있으면 지금보다 파고들지만 않게 한다
                limitRadius = clearRadius;
            }

            // 비켜설 자리가 없어 장애물 안으로 들어가게 되면 멈춘다. 몸의 중심까지 겹쳐 있었다면 빠져나올 수 있게 둔다
            if (ObstacleQueryUtility.IsOverlapping(target, limitRadius, in bodyShape, in walkableGround, in terrainLayer)
                && !ObstacleQueryUtility.IsOverlapping(position.current, limitRadius, in bodyShape, in walkableGround, in terrainLayer))
            {
                return;
            }

            position.current = target;
        }

        // 이번 틱에 설 자리를 찾는다. 비켜서다 출발한 자리보다 뒤로 밀리거나 벽에서 멀어지면 떨거나 튀므로, 벽과 나란한 쪽으로만 다시 움직인다
        private static bool TryFindTarget(
            Vector3 start,
            Vector3 displacement,
            float radius,
            bool canFall,
            bool isFalling,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out Vector3 target)
        {
            Vector3 slideTarget = ObstacleQueryUtility.FindSlideTarget(start, displacement, radius, in bodyShape, in walkableGround, in terrainLayer);
            target = slideTarget;
            if (!TryMoveToGround(displacement, radius, canFall, isFalling, in bodyShape, in walkableGround, in terrainLayer, ref target))
            {
                return false;
            }

            Vector3 avoidance = target - slideTarget;
            Vector3 avoidanceDirection = new Vector3(avoidance.x, 0f, avoidance.z).normalized;
            bool isForward = Vector3.Dot(target - start, displacement) >= 0f;
            if (isForward && Vector3.Dot(target - start, avoidanceDirection) <= ObstacleQueryUtility.SKIN_WIDTH)
            {
                return true;
            }

            Vector3 parallelDisplacement = displacement - avoidanceDirection * Mathf.Min(0f, Vector3.Dot(displacement, avoidanceDirection));
            if (parallelDisplacement.sqrMagnitude < ObstacleQueryUtility.MINIMUM_DISTANCE * ObstacleQueryUtility.MINIMUM_DISTANCE)
            {
                return isForward;
            }

            Vector3 parallelTarget = ObstacleQueryUtility.FindSlideTarget(start, parallelDisplacement, radius, in bodyShape, in walkableGround, in terrainLayer);
            if (TryMoveToGround(parallelDisplacement, radius, canFall, isFalling, in bodyShape, in walkableGround, in terrainLayer, ref parallelTarget)
                && Vector3.Dot(parallelTarget - start, displacement) >= 0f)
            {
                target = parallelTarget;
                return true;
            }

            // 나란히 갈 자리가 없으면, 뒤로 밀리지 않는 한 처음에 찾은 자리로 간다
            return isForward;
        }

        // 땅의 높이로 옮긴다. 발이 너무 가파른 면에 놓이거나 올라가는 길에 기울어진 벽이 있으면 옆으로 비켜서고, 땅을 다시 찾는다.
        // 내려가다 모서리에 닿으면 닿기 전까지만 내려간다. 떨어지는 중이면 아래 땅으로 당겨 내리지 않는다
        private static bool TryMoveToGround(
            Vector3 displacement,
            float radius,
            bool canFall,
            bool isFalling,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            ref Vector3 target)
        {
            float downDistance = isFalling ? 0f : walkableGround.stepHeight;
            for (int avoidanceIndex = 0; ; avoidanceIndex++)
            {
                if (!TerrainQueryUtility.TryFindGround(target, walkableGround.stepHeight, downDistance, in terrainLayer, out RaycastHit ground))
                {
                    return canFall;
                }

                float heightChange = ground.point.y - target.y;
                Vector3 avoidance;
                if (Vector3.Angle(ground.normal, Vector3.up) > walkableGround.maximumSlopeDegrees
                    && !TerrainQueryUtility.IsLowObstacle(target, in ground, heightChange >= 0f, in walkableGround, in terrainLayer))
                {
                    // 발보다 낮은 가파른 면으로는 FallSystem이 미끄러뜨린다
                    if (canFall && heightChange <= 0f)
                    {
                        return true;
                    }

                    // 떨어지지 않는 엔티티가 내려가는 면으로 움직이면 낭떠러지다. 비켜서면 떨어지므로 멈춘다
                    if (avoidanceIndex == MAXIMUM_AVOIDANCES
                        || (!canFall && Vector3.Dot(displacement, ground.normal) > ObstacleQueryUtility.MINIMUM_DISTANCE))
                    {
                        return false;
                    }

                    avoidance = GetSteepGroundAvoidance(ground.normal, heightChange);
                }
                else if (!TryFindWallAvoidance(
                        target, heightChange, radius, in bodyShape, in walkableGround, in terrainLayer, out avoidance, out float clearHeightChange)
                    || avoidanceIndex == MAXIMUM_AVOIDANCES)
                {
                    target.y += clearHeightChange;
                    return true;
                }

                target = ObstacleQueryUtility.FindSlideTarget(target, avoidance, radius, in bodyShape, in walkableGround, in terrainLayer);
            }
        }

        // 가파른 면이 지금 발 높이보다 낮아지는 곳까지 물러나는 수평 이동
        private static Vector3 GetSteepGroundAvoidance(Vector3 groundNormal, float heightChange)
        {
            Vector3 horizontalNormal = new Vector3(groundNormal.x, 0f, groundNormal.z);
            float horizontalLength = horizontalNormal.magnitude;
            float distance = Mathf.Max(0f, heightChange) * groundNormal.y / horizontalLength + ObstacleQueryUtility.SKIN_WIDTH;
            return horizontalNormal / horizontalLength * distance;
        }

        // 올라가다 기울어진 벽에 닿으면, 올라간 뒤에도 벽과 SKIN_WIDTH만큼 떨어지는 수평 이동을 찾는다.
        // clearHeightChange는 비켜서지 않을 때 바꿀 높이다. 내려가다 모서리에 닿으면 닿기 전까지만 내려간다
        private static bool TryFindWallAvoidance(
            Vector3 position,
            float heightChange,
            float radius,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out Vector3 avoidance,
            out float clearHeightChange)
        {
            avoidance = Vector3.zero;
            clearHeightChange = heightChange;
            float distance = Mathf.Abs(heightChange);
            if (distance < ObstacleQueryUtility.MINIMUM_DISTANCE
                || !ObstacleQueryUtility.TryFindObstacle(
                    position, Vector3.up * Mathf.Sign(heightChange), distance + ObstacleQueryUtility.SKIN_WIDTH, radius,
                    in bodyShape, in walkableGround, in terrainLayer, out RaycastHit hit))
            {
                return false;
            }

            if (heightChange < 0f)
            {
                clearHeightChange = -Mathf.Clamp(hit.distance - ObstacleQueryUtility.SKIN_WIDTH, 0f, distance);
                return false;
            }

            // 올라가다 닿은 누운 면은 천장이라 비켜서지 않는다
            Vector3 horizontalNormal = new Vector3(hit.normal.x, 0f, hit.normal.z);
            float horizontalLength = horizontalNormal.magnitude;
            if (horizontalLength <= Mathf.Sin(walkableGround.maximumSlopeDegrees * Mathf.Deg2Rad))
            {
                return false;
            }

            // 높이를 다 바꾼 뒤 벽까지 남는 거리. 벽 안으로 들어가면 음수다
            float gap = (hit.distance - distance) * Mathf.Abs(hit.normal.y);
            avoidance = horizontalNormal / horizontalLength * ((ObstacleQueryUtility.SKIN_WIDTH - gap) / horizontalLength);
            return true;
        }
    }
}
