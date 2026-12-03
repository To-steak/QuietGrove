using System;
using QuietGrove.Components;
using QuietGrove.Definitions;
using UnityEngine;

namespace QuietGrove.Presentation.Audio
{
    /// <summary>
    /// 발밑의 땅에 맞는 FootstepDefinition을 찾는다.
    /// </summary>
    public static class FootstepDefinitionUtility
    {
        // 발바닥에서 위아래로 땅을 찾는 거리 (m)
        private const float GROUND_SEARCH_DISTANCE = 0.5f;

        /// <summary>
        /// 발밑에 가장 진하게 칠해진 레이어를 쓰는 설정을 찾는다. 맞는 설정이 없으면 기본 설정을 쓴다.
        /// </summary>
        /// <param name="position">발바닥 위치 (m)</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="footstepDefinitions">땅 종류마다의 설정</param>
        /// <param name="defaultFootstepDefinition">맞는 종류가 없을 때의 설정. 없으면 null</param>
        /// <param name="definition">찾은 설정. 없으면 null</param>
        /// <returns>쓸 설정이 있으면 true</returns>
        public static bool TryFind(
            Vector3 position,
            in TerrainLayerSingletonComponent terrainLayer,
            FootstepDefinition[] footstepDefinitions,
            FootstepDefinition defaultFootstepDefinition,
            out FootstepDefinition definition)
        {
            TerrainLayer paintedLayer = FindPaintedLayer(position, in terrainLayer);
            definition = GetDefinition(paintedLayer, footstepDefinitions, defaultFootstepDefinition);
            return definition != null;
        }

        // 발밑에 가장 진하게 칠해진 레이어를 찾는다. Terrain이 아니거나 칠한 것이 없으면 null
        private static TerrainLayer FindPaintedLayer(Vector3 position, in TerrainLayerSingletonComponent terrainLayer)
        {
            if (!Physics.Raycast(
                    position + Vector3.up * GROUND_SEARCH_DISTANCE,
                    Vector3.down,
                    out RaycastHit ground,
                    GROUND_SEARCH_DISTANCE * 2f,
                    terrainLayer.layers,
                    QueryTriggerInteraction.Ignore)
                || ground.collider is not TerrainCollider terrainCollider)
            {
                return null;
            }

            TerrainData terrainData = terrainCollider.terrainData;
            TerrainLayer[] paintedLayers = terrainData.terrainLayers;
            if (paintedLayers.Length == 0)
            {
                return null;
            }

            Vector3 localPosition = ground.point - terrainCollider.transform.position;
            int column = Mathf.Clamp(
                (int)(localPosition.x / terrainData.size.x * terrainData.alphamapWidth), 0, terrainData.alphamapWidth - 1);
            int row = Mathf.Clamp(
                (int)(localPosition.z / terrainData.size.z * terrainData.alphamapHeight), 0, terrainData.alphamapHeight - 1);
            // 한 칸만 읽는다. 작은 배열이 생기지만 발이 닿을 때만 부른다
            float[,,] weights = terrainData.GetAlphamaps(column, row, 1, 1);
            int strongest = 0;
            for (int layerIndex = 1; layerIndex < paintedLayers.Length; layerIndex++)
            {
                if (weights[0, 0, layerIndex] > weights[0, 0, strongest])
                {
                    strongest = layerIndex;
                }
            }

            return paintedLayers[strongest];
        }

        private static FootstepDefinition GetDefinition(
            TerrainLayer paintedLayer,
            FootstepDefinition[] footstepDefinitions,
            FootstepDefinition defaultFootstepDefinition)
        {
            if (paintedLayer == null)
            {
                return defaultFootstepDefinition;
            }

            foreach (FootstepDefinition definition in footstepDefinitions)
            {
                if (definition != null && Array.IndexOf(definition.paintedLayers, paintedLayer) >= 0)
                {
                    return definition;
                }
            }

            return defaultFootstepDefinition;
        }
    }
}
