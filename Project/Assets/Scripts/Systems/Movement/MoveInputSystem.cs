using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Entities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 이동 명령을 속도로 바꾼다. 가속 없이 바로 최고 속도가 되고, 입력을 놓으면 바로 멈춘다.
    /// </summary>
    public static class MoveInputSystem
    {
        /// <summary>
        /// 입력을 받고 이동 속도와 속도를 가진 엔티티의 속도를 정한다.
        /// </summary>
        /// <param name="moveCommand">이동 명령. 읽기만 한다</param>
        /// <param name="inputReceivers">입력 받기. 읽기만 한다</param>
        /// <param name="moveSpeedSettings">이동 속도 설정. 읽기만 한다</param>
        /// <param name="velocities">속도. 바꾼다</param>
        public static void Tick(
            in MoveCommand moveCommand,
            IReadOnlyComponentArray<InputReceiverComponent> inputReceivers,
            IReadOnlyComponentArray<MoveSpeedSettingComponent> moveSpeedSettings,
            ComponentArray<VelocityComponent> velocities)
        {
            for (int receiverIndex = 0; receiverIndex < inputReceivers.Count; receiverIndex++)
            {
                int entity = inputReceivers.GetEntity(receiverIndex);
                if (!moveSpeedSettings.TryGetIndex(entity, out int moveSpeedIndex)
                    || !velocities.TryGetIndex(entity, out int velocityIndex))
                {
                    continue;
                }

                SetVelocity(in moveCommand, in moveSpeedSettings.GetValue(moveSpeedIndex), ref velocities.values[velocityIndex]);
            }
        }

        private static void SetVelocity(
            in MoveCommand moveCommand,
            in MoveSpeedSettingComponent moveSpeed,
            ref VelocityComponent velocity)
        {
            Vector2 direction = Vector2.ClampMagnitude(moveCommand.direction, 1f);
            velocity.value = new Vector3(direction.x, 0f, direction.y) * moveSpeed.metersPerSecond;
        }
    }
}
