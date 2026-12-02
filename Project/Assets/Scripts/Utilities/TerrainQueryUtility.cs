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
    }
}
