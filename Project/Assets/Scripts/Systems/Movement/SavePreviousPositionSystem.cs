using QuietGrove.Components;
using QuietGrove.Entities;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 틱을 시작할 때의 위치를 남긴다. 위치를 바꾸는 System보다 먼저 돈다.
    /// </summary>
    public static class SavePreviousPositionSystem
    {
        /// <summary>
        /// 위치를 가진 모든 엔티티의 이전 위치를 지금 위치로 맞춘다.
        /// </summary>
        /// <param name="positions">위치. 이전 위치를 바꾼다</param>
        public static void Tick(ComponentArray<PositionComponent> positions)
        {
            for (int positionIndex = 0; positionIndex < positions.count; positionIndex++)
            {
                ref PositionComponent position = ref positions.values[positionIndex];
                position.previous = position.current;
            }
        }
    }
}
