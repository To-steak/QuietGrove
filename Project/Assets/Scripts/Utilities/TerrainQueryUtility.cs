using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Utilities
{
    /// <summary>
    /// 지형에 대한 물리 질의.
    /// </summary>
    public static class TerrainQueryUtility
    {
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
