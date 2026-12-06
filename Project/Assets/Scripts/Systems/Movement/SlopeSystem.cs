using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 가려는 방향의 경사를 잰다. 땅이 울퉁불퉁하므로 발밑 한 점이 아니라 가려는 방향 앞뒤 땅의 높이 차이로 잰다.
    /// </summary>
    public static class SlopeSystem
    {
        // 경사를 잴 때 위치에서 앞과 뒤로 떨어지는 거리 (m). 앞뒤를 합쳐 1m다
        private const float SAMPLE_HALF_DISTANCE = 0.5f;

        /// <summary>
        /// 위치, 속도, 걸을 수 있는 땅 설정, 경사를 가진 엔티티의 경사를 잰다.
        /// 멈췄거나, 떨어지는 중이거나, 앞뒤 땅을 찾지 못하면 0이다.
        /// </summary>
        /// <param name="positions">위치. 읽기만 한다</param>
        /// <param name="velocities">속도. 읽기만 한다. 가려는 방향을 정한다</param>
        /// <param name="walkableGroundSettings">걸을 수 있는 땅 설정. 땅을 찾는 범위(턱 높이와 최대 경사)를 읽는다</param>
        /// <param name="falls">떨어지기. 읽기만 한다. 갖지 않은 엔티티는 떨어지지 않는 것으로 본다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="slopes">경사. 바꾼다</param>
        public static void Tick(
            IReadOnlyComponentArray<PositionComponent> positions,
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<WalkableGroundSettingComponent> walkableGroundSettings,
            IReadOnlyComponentArray<FallComponent> falls,
            in TerrainLayerSingletonComponent terrainLayer,
            ComponentArray<SlopeComponent> slopes)
        {
            for (int slopeIndex = 0; slopeIndex < slopes.count; slopeIndex++)
            {
                int entity = slopes.entities[slopeIndex];
                if (!positions.TryGetIndex(entity, out int positionIndex)
                    || !velocities.TryGetIndex(entity, out int velocityIndex)
                    || !walkableGroundSettings.TryGetIndex(entity, out int walkableGroundIndex))
                {
                    continue;
                }

                bool isFalling = falls.TryGetIndex(entity, out int fallIndex) && falls.GetValue(fallIndex).speed > 0f;
                Measure(
                    in positions.GetValue(positionIndex),
                    in velocities.GetValue(velocityIndex),
                    in walkableGroundSettings.GetValue(walkableGroundIndex),
                    isFalling,
                    in terrainLayer,
                    ref slopes.values[slopeIndex]);
            }
        }

        private static void Measure(
            in PositionComponent position,
            in VelocityComponent velocity,
            in WalkableGroundSettingComponent walkableGround,
            bool isFalling,
            in TerrainLayerSingletonComponent terrainLayer,
            ref SlopeComponent slope)
        {
            slope.degrees = 0f;
            if (isFalling || velocity.value == Vector3.zero)
            {
                return;
            }

            Vector3 direction = velocity.value.normalized;
            // 걸을 수 있는 가장 가파른 경사에서도 앞뒤 땅이 찾는 범위 안에 들게 한다
            float searchDistance = walkableGround.stepHeight
                + SAMPLE_HALF_DISTANCE * Mathf.Tan(walkableGround.maximumSlopeDegrees * Mathf.Deg2Rad);
            if (!TerrainQueryUtility.TryFindGround(
                    position.current + direction * SAMPLE_HALF_DISTANCE, searchDistance, searchDistance, in terrainLayer, out RaycastHit frontGround)
                || !TerrainQueryUtility.TryFindGround(
                    position.current - direction * SAMPLE_HALF_DISTANCE, searchDistance, searchDistance, in terrainLayer, out RaycastHit backGround))
            {
                return;
            }

            float rise = frontGround.point.y - backGround.point.y;
            slope.degrees = Mathf.Atan(rise / (SAMPLE_HALF_DISTANCE * 2f)) * Mathf.Rad2Deg;
        }
    }
}
