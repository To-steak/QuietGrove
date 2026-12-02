using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Utilities
{
    /// <summary>
    /// 지형에 대한 물리 질의.
    /// </summary>
    public static class TerrainQueryUtility
    {
        // 가파른 면 너머의 디딤판을 찾는 간격 (m). 이보다 좁은 디딤판은 지나칠 수 있다
        public const float GROUND_SEARCH_INTERVAL = 0.05f;

        /// <summary>
        /// 가파른 면 너머의 디딤판을 찾는 수평 거리를 구한다. 최대 경사보다 가파른 면은 이 거리 안에서 턱 높이만큼 오르내린다.
        /// </summary>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <returns>수평 거리 (m)</returns>
        public static float GetHorizontalGroundSearchDistance(in WalkableGroundSettingComponent walkableGround)
        {
            return walkableGround.stepHeight / Mathf.Tan(walkableGround.maximumSlopeDegrees * Mathf.Deg2Rad);
        }

        /// <summary>
        /// 한 지점의 위아래 범위 안에서 가장 높은 땅을 찾는다.
        /// </summary>
        /// <param name="position">기준 위치 (m)</param>
        /// <param name="upDistance">기준보다 위로 찾을 거리 (m)</param>
        /// <param name="downDistance">기준보다 아래로 찾을 거리 (m)</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="ground">찾은 땅</param>
        /// <returns>땅을 찾았으면 true</returns>
        public static bool TryFindGround(
            Vector3 position,
            float upDistance,
            float downDistance,
            in TerrainLayerSingletonComponent terrainLayer,
            out RaycastHit ground)
        {
            return Physics.Raycast(
                position + Vector3.up * upDistance,
                Vector3.down,
                out ground,
                upDistance + downDistance,
                terrainLayer.layers,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// 발이 놓인 가파른 면이 턱 높이 안에서 끝나는지 확인한다. 올라가는 쪽과 내려가는 쪽이 모두 끝나야 낮은 장애물이다.
        /// 올라서는 중이면 올라가는 쪽만 본다.
        /// </summary>
        /// <param name="position">발바닥의 위치 (m)</param>
        /// <param name="ground">발이 놓인 가파른 면</param>
        /// <param name="isClimbing">올라서는 중이면 true</param>
        /// <param name="walkableGround">걸을 수 있는 땅 설정. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <returns>낮은 장애물이면 true</returns>
        public static bool IsLowObstacle(
            Vector3 position,
            in RaycastHit ground,
            bool isClimbing,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            float distance = GetHorizontalGroundSearchDistance(in walkableGround);
            Vector3 downhill = new Vector3(ground.normal.x, 0f, ground.normal.z).normalized;

            // 턱 높이에서 오르막 쪽을 본다. 가파른 면이 또 있는데 그 앞에 디딤판이 없으면 턱보다 높다
            if (Physics.Raycast(
                    position + Vector3.up * walkableGround.stepHeight, -downhill, out RaycastHit uphillHit, distance,
                    terrainLayer.layers, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(uphillHit.normal, Vector3.up) > walkableGround.maximumSlopeDegrees
                && !HasWalkableGround(position, -downhill, uphillHit.distance - ObstacleQueryUtility.SKIN_WIDTH, in walkableGround, in terrainLayer))
            {
                return false;
            }

            // 내려설 땅도 턱 높이 안에 있어야 한다. 없으면 높은 비탈의 맨 위나 낭떠러지다
            return isClimbing || HasWalkableGround(position, downhill, distance, in walkableGround, in terrainLayer);
        }

        // 한 방향으로 거리 안을 훑어, 턱 높이 안에 걸을 수 있는 땅이 있는지 확인한다
        private static bool HasWalkableGround(
            Vector3 position,
            Vector3 direction,
            float distance,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            int searchCount = Mathf.CeilToInt(distance / GROUND_SEARCH_INTERVAL);
            for (int searchIndex = 1; searchIndex <= searchCount; searchIndex++)
            {
                float searchDistance = Mathf.Min(searchIndex * GROUND_SEARCH_INTERVAL, distance);
                if (TryFindGround(
                        position + direction * searchDistance, walkableGround.stepHeight, walkableGround.stepHeight, in terrainLayer, out RaycastHit ground)
                    && Vector3.Angle(ground.normal, Vector3.up) <= walkableGround.maximumSlopeDegrees)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
