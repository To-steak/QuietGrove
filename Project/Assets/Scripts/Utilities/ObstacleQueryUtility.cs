using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Utilities
{
    /// <summary>
    /// 몸과 부딪히는 장애물에 대한 물리 질의.
    /// </summary>
    public static class ObstacleQueryUtility
    {
        // 벽과 띄워 두는 거리 (m). 붙어 버리면 다음 질의가 그 벽을 찾지 못한다
        public const float SKIN_WIDTH = 0.02f;
        // 남은 거리가 이보다 짧으면 다 움직인 것으로 본다 (m)
        public const float MINIMUM_DISTANCE = 0.0001f;
        // 벽을 만나 방향을 바꾸는 최대 횟수. 모서리에서는 벽 두 개를 잇달아 만난다
        private const int MAXIMUM_SLIDES = 3;
        // 겹친 몸을 얇게 할 때 반지름을 맞추는 정밀도 (m)
        private const float RADIUS_PRECISION = 0.001f;

        /// <summary>
        /// 캡슐의 자리를 그대로 두었을 때 장애물과 겹치지 않는 가장 큰 반지름. 몸의 중심까지 겹쳐 있으면 원래 반지름을 그대로 돌려준다.
        /// 키를 그대로 두고 줄이면 기울어진 천장에 조금만 겹쳐도 몸이 크게 얇아져 옆벽을 찾지 못한다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <returns>겹치지 않는 반지름 (m)</returns>
        public static float FindClearRadius(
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

        /// <summary>
        /// 수평으로 움직이고, 벽을 만나면 남은 거리를 벽과 나란한 방향으로 돌린다.
        /// </summary>
        /// <param name="start">출발하는 위치 (m)</param>
        /// <param name="displacement">수평으로 움직일 거리와 방향 (m)</param>
        /// <param name="radius">부딪히는 몸의 반지름 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <returns>움직인 뒤의 위치 (m)</returns>
        public static Vector3 FindSlideTarget(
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

        /// <summary>
        /// 주어진 반지름의 몸이 움직이다 처음 닿는 장애물을 찾는다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="direction">방향. 길이는 1이다</param>
        /// <param name="distance">거리 (m)</param>
        /// <param name="radius">부딪히는 몸의 반지름 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="hit">찾은 장애물</param>
        /// <returns>장애물을 찾았으면 true</returns>
        public static bool TryFindObstacle(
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

        /// <summary>
        /// 캡슐의 자리는 그대로 두고, 주어진 반지름으로 겹치는지 확인한다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="radius">부딪히는 몸의 반지름 (m)</param>
        /// <param name="bodyShape">몸 모양 설정. 읽기만 한다</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <returns>겹치면 true</returns>
        public static bool IsOverlapping(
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
