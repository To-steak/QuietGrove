using QuietGrove.Components;
using QuietGrove.Entities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 움직이는 방향으로 몸을 돌린다. 멈추면 마지막 방향을 유지한다.
    /// </summary>
    public static class TurnSystem
    {
        /// <summary>
        /// 방향, 속도, 회전 속도 설정을 모두 가진 엔티티를 돌린다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다</param>
        /// <param name="turnSpeedSettings">회전 속도 설정. 읽기만 한다</param>
        /// <param name="facings">바라보는 방향. 이전 각도와 지금 각도를 바꾼다</param>
        public static void Tick(
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<TurnSpeedSettingComponent> turnSpeedSettings,
            ComponentArray<FacingComponent> facings)
        {
            for (int facingIndex = 0; facingIndex < facings.count; facingIndex++)
            {
                int entity = facings.entities[facingIndex];
                if (!velocities.TryGetIndex(entity, out int velocityIndex)
                    || !turnSpeedSettings.TryGetIndex(entity, out int turnSpeedIndex))
                {
                    continue;
                }

                Turn(
                    in velocities.GetValue(velocityIndex),
                    in turnSpeedSettings.GetValue(turnSpeedIndex),
                    ref facings.values[facingIndex]);
            }
        }

        private static void Turn(in VelocityComponent velocity, in TurnSpeedSettingComponent turnSpeed, ref FacingComponent facing)
        {
            facing.previousYaw = facing.currentYaw;
            if (velocity.value == Vector3.zero)
            {
                return;
            }

            float targetYaw = Mathf.Atan2(velocity.value.x, velocity.value.z) * Mathf.Rad2Deg;
            facing.currentYaw = Mathf.MoveTowardsAngle(
                facing.currentYaw, targetYaw, turnSpeed.degreesPerSecond * Time.fixedDeltaTime);
        }
    }
}
