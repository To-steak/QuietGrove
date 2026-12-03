using QuietGrove.Components;
using QuietGrove.Entities;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 이동 잠금의 남은 틱을 줄인다.
    /// </summary>
    public static class MoveLockSystem
    {
        /// <summary>
        /// 이동 잠금을 가진 엔티티의 남은 틱을 1 줄인다. 이번 틱의 잠금을 읽는 System 다음에 부른다.
        /// </summary>
        /// <param name="moveLocks">이동 잠금. 남은 틱을 줄인다</param>
        public static void Tick(ComponentArray<MoveLockComponent> moveLocks)
        {
            for (int moveLockIndex = 0; moveLockIndex < moveLocks.count; moveLockIndex++)
            {
                CountDown(ref moveLocks.values[moveLockIndex]);
            }
        }

        private static void CountDown(ref MoveLockComponent moveLock)
        {
            if (moveLock.remainingTicks > 0)
            {
                moveLock.remainingTicks--;
            }
        }
    }
}
