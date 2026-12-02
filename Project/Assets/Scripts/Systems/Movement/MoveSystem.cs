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
        // 겹친 몸을 얇게 할 때 반지름을 맞추는 정밀도 (m)
        private const float RADIUS_PRECISION = 0.001f;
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

            // 질의는 이미 겹친 벽을 찾지 못한다. 겹쳐 있으면 겹치지 않을 만큼 얇은 몸으로 움직여, 더 파고들지 않고 빠져나오게 한다
            float clearRadius = FindClearRadius(position.current, in bodyShape, in walkableGround, in terrainLayer);

            // 갈 수 있는 자리가 없으면 그 자리에 멈춘다. 실패가 아니라 막힌 것이라 로그를 찍지 않는다
            if (!TryFindTarget(position.current, displacement, clearRadius, in bodyShape, in walkableGround, in terrainLayer, out Vector3 target))
            {
                return;
            }

            // 원래 몸으로 SKIN_WIDTH까지만 겹침을 받아들인다. 얇은 몸을 기준으로 받아들이면 틱마다 겹침이 쌓인다
            float limitRadius = bodyShape.radius - SKIN_WIDTH;
            if (IsOverlapping(position.current, limitRadius, in bodyShape, in walkableGround, in terrainLayer))
            {
                // 이미 더 깊이 겹쳐 있으면 지금보다 파고들지만 않게 한다
                limitRadius = clearRadius;
            }

            // 비켜설 자리가 없어 장애물 안으로 들어가게 되면 멈춘다. 몸의 중심까지 겹쳐 있었다면 빠져나올 수 있게 둔다
            if (IsOverlapping(target, limitRadius, in bodyShape, in walkableGround, in terrainLayer)
                && !IsOverlapping(position.current, limitRadius, in bodyShape, in walkableGround, in terrainLayer))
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
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out Vector3 target)
        {
            Vector3 slideTarget = Slide(start, displacement, radius, in bodyShape, in walkableGround, in terrainLayer);
            target = slideTarget;
            if (!TryMoveToGround(start, displacement, radius, in bodyShape, in walkableGround, in terrainLayer, ref target))
            {
                return false;
            }

            Vector3 avoidance = target - slideTarget;
            Vector3 avoidanceDirection = new Vector3(avoidance.x, 0f, avoidance.z).normalized;
            bool isForward = Vector3.Dot(target - start, displacement) >= 0f;
            if (isForward && Vector3.Dot(target - start, avoidanceDirection) <= SKIN_WIDTH)
            {
                return true;
            }

            Vector3 parallelDisplacement = displacement - avoidanceDirection * Mathf.Min(0f, Vector3.Dot(displacement, avoidanceDirection));
            if (parallelDisplacement.sqrMagnitude < MINIMUM_DISTANCE * MINIMUM_DISTANCE)
            {
                return isForward;
            }

            Vector3 parallelTarget = Slide(start, parallelDisplacement, radius, in bodyShape, in walkableGround, in terrainLayer);
            if (TryMoveToGround(start, parallelDisplacement, radius, in bodyShape, in walkableGround, in terrainLayer, ref parallelTarget)
                && Vector3.Dot(parallelTarget - start, displacement) >= 0f)
            {
                target = parallelTarget;
                return true;
            }

            // 나란히 갈 자리가 없으면, 뒤로 밀리지 않는 한 처음에 찾은 자리로 간다
            return isForward;
        }

        // 캡슐의 자리를 그대로 두었을 때 장애물과 겹치지 않는 가장 큰 반지름. 몸의 중심까지 겹쳐 있으면 원래 반지름을 그대로 돌려준다.
        // 키를 그대로 두고 줄이면 기울어진 천장에 조금만 겹쳐도 몸이 크게 얇아져 옆벽을 찾지 못한다
        private static float FindClearRadius(
            Vector3 position,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            if (!IsOverlapping(position, bodyShape.radius, in bodyShape, in walkableGround, in terrainLayer))
            {
                return bodyShape.radius;
            }

            float clearRadius = 0f;
            float overlappingRadius = bodyShape.radius;
            while (overlappingRadius - clearRadius > RADIUS_PRECISION)
            {
                float middleRadius = (clearRadius + overlappingRadius) * 0.5f;
                if (IsOverlapping(position, middleRadius, in bodyShape, in walkableGround, in terrainLayer))
                {
                    overlappingRadius = middleRadius;
                }
                else
                {
                    clearRadius = middleRadius;
                }
            }

            return clearRadius > SKIN_WIDTH ? clearRadius : bodyShape.radius;
        }

        // 수평으로 움직이고, 벽을 만나면 남은 거리를 벽과 나란한 방향으로 돌린다
        private static Vector3 Slide(
            Vector3 start,
            Vector3 displacement,
            float radius,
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
                if (!TryFindObstacle(target, direction, distance + SKIN_WIDTH, radius, in bodyShape, in walkableGround, in terrainLayer, out RaycastHit hit))
                {
                    target += remaining;
                    break;
                }

                // 벽에 비스듬히 다가갈수록 더 일찍 멈춰 벽과 바짝 붙지 않게 한다. 벽이 질의 거리 바로 밖에 있던 틱에는 SKIN_WIDTH보다 가까워질 수 있다.
                // 면의 위아래 기울기는 빼고 본다. 넣으면 캡슐의 둥근 아래쪽이 계단 모서리에 닿을 때 너무 멀리 멈춘다
                Vector3 wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                float approach = Mathf.Max(MINIMUM_DISTANCE, -Vector3.Dot(direction, wallNormal));
                float movableDistance = Mathf.Clamp(hit.distance - SKIN_WIDTH / approach, 0f, distance);
                target += direction * movableDistance;
                remaining = direction * (distance - movableDistance);
                remaining -= wallNormal * Mathf.Min(0f, Vector3.Dot(remaining, wallNormal));
            }

            return target;
        }

        // 땅의 높이로 옮긴다. 발이 너무 가파른 면에 놓이거나 그 길에 기울어진 벽이 있으면 옆으로 비켜서고, 땅을 다시 찾는다.
        // 내려가다 비켜선 자리에 땅이 없으면, 비켜서기 전 자리에서 모서리에 닿기 전까지만 내려간다. 이동을 버리면 계단에서 발이 뜬 채 갇힌다
        private static bool TryMoveToGround(
            Vector3 start,
            Vector3 displacement,
            float radius,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            ref Vector3 target)
        {
            bool hasClearTarget = false;
            Vector3 clearTarget = target;
            for (int slideIndex = 0; ; slideIndex++)
            {
                if (!TerrainQueryUtility.TryFindGround(target, walkableGround.stepHeight, walkableGround.stepHeight, in terrainLayer, out RaycastHit ground))
                {
                    target = clearTarget;
                    return hasClearTarget;
                }

                float heightChange = ground.point.y - target.y;
                Vector3 avoidance;
                if (Vector3.Angle(ground.normal, Vector3.up) > walkableGround.maximumSlopeDegrees
                    && !IsLowObstacle(target, in ground, in walkableGround, in terrainLayer))
                {
                    // 움직이는 쪽으로 내려가는 면이면 낭떠러지다. 비켜서면 떨어지므로 멈춘다
                    if (slideIndex == MAXIMUM_SLIDES
                        || Vector3.Dot(displacement, ground.normal) > MINIMUM_DISTANCE)
                    {
                        return false;
                    }

                    avoidance = GetSteepGroundAvoidance(ground.normal, heightChange);
                }
                else if (!TryFindWallAvoidance(
                        target, heightChange, target - start, displacement.magnitude, radius, in bodyShape, in walkableGround, in terrainLayer,
                        out avoidance, out float clearHeightChange))
                {
                    target.y += clearHeightChange;
                    return true;
                }
                else if (slideIndex == MAXIMUM_SLIDES)
                {
                    // 끝까지 비켜서지 못했으면 땅까지 옮겨, 장애물과 겹치면 Move의 겹침 검사에서 멈추게 한다.
                    // 닿기 전까지만 내려가면 좁은 홈의 양쪽 모서리에 얹혀 좌우로 떤다
                    target.y += heightChange;
                    return true;
                }
                else if (heightChange < 0f && !hasClearTarget)
                {
                    hasClearTarget = true;
                    clearTarget = target + Vector3.up * clearHeightChange;
                }

                target = Slide(target, avoidance, radius, in bodyShape, in walkableGround, in terrainLayer);
            }
        }

        // 발이 놓인 가파른 면이 턱 높이 안에서 끝나는지 확인한다. 올라가는 쪽과 내려가는 쪽이 모두 끝나야 낮은 장애물이다
        private static bool IsLowObstacle(
            Vector3 position,
            in RaycastHit ground,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            float distance = TerrainQueryUtility.GetHorizontalGroundSearchDistance(in walkableGround);
            Vector3 downhill = new Vector3(ground.normal.x, 0f, ground.normal.z).normalized;

            // 턱 높이에서 오르막 쪽을 본다. 가파른 면이 또 있는데 그 앞에 디딤판이 없으면 턱보다 높다
            if (Physics.Raycast(
                    position + Vector3.up * walkableGround.stepHeight, -downhill, out RaycastHit uphillHit, distance,
                    terrainLayer.layers, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(uphillHit.normal, Vector3.up) > walkableGround.maximumSlopeDegrees
                && !HasWalkableGround(position, -downhill, uphillHit.distance - SKIN_WIDTH, in walkableGround, in terrainLayer))
            {
                return false;
            }

            // 발보다 낮은 면이면 내려설 땅이 턱 높이 안에 있어야 한다. 없으면 낭떠러지다
            return ground.point.y >= position.y
                || HasWalkableGround(position, downhill, distance, in walkableGround, in terrainLayer);
        }

        // 한 방향으로 거리 안을 훑어, 턱 높이 안에 걸을 수 있는 땅이 있는지 확인한다
        private static bool HasWalkableGround(
            Vector3 position,
            Vector3 direction,
            float distance,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            int searchCount = Mathf.CeilToInt(distance / TerrainQueryUtility.GROUND_SEARCH_INTERVAL);
            for (int searchIndex = 1; searchIndex <= searchCount; searchIndex++)
            {
                float searchDistance = Mathf.Min(searchIndex * TerrainQueryUtility.GROUND_SEARCH_INTERVAL, distance);
                if (TerrainQueryUtility.TryFindGround(
                        position + direction * searchDistance, walkableGround.stepHeight, walkableGround.stepHeight, in terrainLayer, out RaycastHit ground)
                    && Vector3.Angle(ground.normal, Vector3.up) <= walkableGround.maximumSlopeDegrees)
                {
                    return true;
                }
            }

            return false;
        }

        // 가파른 면이 지금 발 높이보다 낮아지는 곳까지 물러나는 수평 이동
        private static Vector3 GetSteepGroundAvoidance(Vector3 groundNormal, float heightChange)
        {
            Vector3 horizontalNormal = new Vector3(groundNormal.x, 0f, groundNormal.z);
            float horizontalLength = horizontalNormal.magnitude;
            float distance = Mathf.Max(0f, heightChange) * groundNormal.y / horizontalLength + SKIN_WIDTH;
            return horizontalNormal / horizontalLength * distance;
        }

        // 높이를 바꾸다 벽에 닿으면, 바꾼 뒤에도 벽과 SKIN_WIDTH만큼 떨어지는 수평 이동을 찾는다.
        // clearHeightChange는 비켜서지 않을 때 바꿀 높이다. 내려가다 모서리에 닿으면 닿기 전까지만 내려간다
        private static bool TryFindWallAvoidance(
            Vector3 position,
            float heightChange,
            Vector3 movement,
            float maximumDistance,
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
            if (distance < MINIMUM_DISTANCE)
            {
                return false;
            }

            if (!TryFindObstacle(
                    position, Vector3.up * Mathf.Sign(heightChange), distance + SKIN_WIDTH, radius, in bodyShape, in walkableGround, in terrainLayer,
                    out RaycastHit hit))
            {
                return false;
            }

            Vector3 horizontalNormal = new Vector3(hit.normal.x, 0f, hit.normal.z);
            float horizontalLength = horizontalNormal.magnitude;
            bool isFlat = horizontalLength <= Mathf.Sin(walkableGround.maximumSlopeDegrees * Mathf.Deg2Rad);

            // 올라가다 닿은 누운 면은 천장이라 비켜서지 않는다
            if (isFlat && heightChange > 0f)
            {
                return false;
            }

            // 모서리나 벽에서 멀어지는 쪽으로 이번 틱에 이미 움직인 거리
            float movedDistance = horizontalLength < MINIMUM_DISTANCE ? 0f : Vector3.Dot(movement, horizontalNormal) / horizontalLength;
            bool isLimited = heightChange < 0f && (isFlat || movedDistance > MINIMUM_DISTANCE);
            if (heightChange < 0f)
            {
                clearHeightChange = -Mathf.Clamp(hit.distance - SKIN_WIDTH, 0f, distance);
            }

            if (horizontalLength < MINIMUM_DISTANCE)
            {
                return false;
            }

            // 높이를 다 바꾼 뒤 벽까지 남는 거리. 벽 안으로 들어가면 음수다
            float gap = (hit.distance - distance) * Mathf.Abs(hit.normal.y);
            float avoidanceDistance = (SKIN_WIDTH - gap) / horizontalLength;

            // 내려가다 단의 모서리가 몸의 둥근 아래쪽에 닿으면 다 비켜서기에 너무 멀 수 있다. 한 틱에 움직이는 거리까지만 비켜선다.
            // 이미 모서리에서 멀어지고 있으면 움직인 거리와 합친 수평 이동이 그 거리를 넘지 않게 한다.
            // 넘으면 계단을 내려갈 때 등 뒤의 모서리에 떠밀려 설정 속도보다 빨라진다
            if (isLimited)
            {
                float limitDistance = maximumDistance;
                if (movedDistance > MINIMUM_DISTANCE)
                {
                    float remainingSquare = maximumDistance * maximumDistance - movement.sqrMagnitude;
                    limitDistance = Mathf.Sqrt(Mathf.Max(0f, movedDistance * movedDistance + remainingSquare)) - movedDistance;
                }

                avoidanceDistance = Mathf.Min(avoidanceDistance, limitDistance);
                if (avoidanceDistance < MINIMUM_DISTANCE)
                {
                    return false;
                }
            }

            avoidance = horizontalNormal / horizontalLength * avoidanceDistance;
            return true;
        }

        // 주어진 반지름의 몸이 움직이다 처음 닿는 장애물을 찾는다
        private static bool TryFindObstacle(
            Vector3 position,
            Vector3 direction,
            float distance,
            float radius,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer,
            out RaycastHit hit)
        {
            BodyShapeUtility.GetObstacleCapsule(position, in bodyShape, in walkableGround, out Vector3 bottom, out Vector3 top);
            bool hasHit = Physics.CapsuleCast(
                bottom, top, radius, direction, out hit, distance, terrainLayer.layers, QueryTriggerInteraction.Ignore);
            if (radius >= bodyShape.radius)
            {
                return hasHit;
            }

            // 몸이 얇아지면 맨 아래가 들려 턱보다 높은 장애물을 놓친다. 맨 아래를 턱 높이까지 내린 몸으로도 찾아 더 가까운 것을 쓴다.
            // 내린 몸은 모서리와 겹쳐 그 장애물을 찾지 못할 수 있어, 앞의 질의를 대신하지는 못한다
            Vector3 loweredBottom = bottom + Vector3.down * (bodyShape.radius - radius);
            if (Physics.CapsuleCast(
                    loweredBottom, top, radius, direction, out RaycastHit loweredHit, hasHit ? hit.distance : distance,
                    terrainLayer.layers, QueryTriggerInteraction.Ignore))
            {
                hit = loweredHit;
                return true;
            }

            return hasHit;
        }

        // 캡슐의 자리는 그대로 두고, 주어진 반지름으로 겹치는지 확인한다
        private static bool IsOverlapping(
            Vector3 position,
            float radius,
            in BodyShapeSettingComponent bodyShape,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            BodyShapeUtility.GetObstacleCapsule(position, in bodyShape, in walkableGround, out Vector3 bottom, out Vector3 top);
            return Physics.CheckCapsule(bottom, top, radius, terrainLayer.layers, QueryTriggerInteraction.Ignore);
        }
    }
}
