using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace QuietGrove.Components
{
    /// <summary>
    /// 땅과 장애물이 있는 레이어. World에 하나만 있다.
    /// </summary>
    [Serializable]
    public struct TerrainLayerSingletonComponent
    {
        [FormerlySerializedAs("terrainLayers")]
        // 땅과 장애물로 볼 레이어
        public LayerMask layers;
    }
}
