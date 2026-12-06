using QuietGrove.Components;
using QuietGrove.Entities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 가려는 방향의 경사로 보폭 비율을 정한다. 오르막과 내리막에 같이 쓴다. 줄이기 시작하는 경사까지는 1이고, 가장 많이 줄이는 경사까지 가장 작은 비율로 비례해 줄인다.
    /// </summary>
    public static class StrideScaleSystem
    {
        /// <summary>
        /// 경사, 경사 보폭 설정, 보폭 비율을 가진 엔티티의 보폭 비율을 정한다.
        /// </summary>
        /// <param name="slopes">경사. 읽기만 한다</param>
        /// <param name="slopeStrideSettings">경사 보폭 설정. 읽기만 한다</param>
        /// <param name="strideScales">보폭 비율. 바꾼다</param>
        public static void Tick(
            IReadOnlyComponentArray<SlopeComponent> slopes,
            IReadOnlyComponentArray<SlopeStrideSettingComponent> slopeStrideSettings,
            ComponentArray<StrideScaleComponent> strideScales)
        {
            for (int scaleIndex = 0; scaleIndex < strideScales.count; scaleIndex++)
            {
                int entity = strideScales.entities[scaleIndex];
                if (!slopes.TryGetIndex(entity, out int slopeIndex)
                    || !slopeStrideSettings.TryGetIndex(entity, out int slopeStrideIndex))
                {
                    continue;
                }

                SetScale(in slopes.GetValue(slopeIndex), in slopeStrideSettings.GetValue(slopeStrideIndex), ref strideScales.values[scaleIndex]);
            }
        }

        private static void SetScale(in SlopeComponent slope, in SlopeStrideSettingComponent slopeStride, ref StrideScaleComponent strideScale)
        {
            float shrink = Mathf.InverseLerp(slopeStride.shrinkStartSlopeDegrees, slopeStride.shrinkFullSlopeDegrees, Mathf.Abs(slope.degrees));
            strideScale.value = Mathf.Lerp(1f, slopeStride.minimumScale, shrink);
        }
    }
}
