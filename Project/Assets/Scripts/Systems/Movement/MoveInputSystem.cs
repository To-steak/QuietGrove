using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Entities;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 이동 명령을 속도로 바꾼다. 달리기 키를 누르고 있으면 달리기 속도를 쓰되, 가파른 경사에서는 달리기를 막는다. 가속 없이 바로 그 속도가 되고, 입력을 놓으면 바로 멈춘다. 이동이 잠긴 동안에는 멈춰 있다. 공격하는 동안에는 달리지 않고 걷기 속도에 공격 이동 비율을 곱한다.
    /// </summary>
    public static class MoveInputSystem
    {
        /// <summary>
        /// 입력을 받고 이동 속도와 속도를 가진 엔티티의 속도와 달리는 상태를 정한다.
        /// </summary>
        /// <param name="moveCommand">이동 명령. 읽기만 한다</param>
        /// <param name="inputReceivers">입력 받기. 읽기만 한다</param>
        /// <param name="moveSpeedSettings">이동 속도 설정. 읽기만 한다</param>
        /// <param name="runSpeedSettings">달리기 속도 설정. 읽기만 한다. 없는 엔티티는 달리지 않는다</param>
        /// <param name="runSlopeSettings">달리기 경사 설정. 읽기만 한다. 없는 엔티티는 경사와 상관없이 달린다</param>
        /// <param name="slopes">경사. 읽기만 한다. 경사 시스템보다 먼저 돌므로 한 틱 전에 잰 경사다. 그 틱에 멈춰 있었으면 재지 않은 값이라 보지 않는다. 없는 엔티티는 경사와 상관없이 달린다</param>
        /// <param name="moveLocks">이동 잠금. 읽기만 한다. 없는 엔티티는 잠기지 않는다</param>
        /// <param name="attacks">공격 상태. 읽기만 한다. 없는 엔티티는 공격하지 않는다</param>
        /// <param name="attackMoveSettings">공격 이동 설정. 읽기만 한다. 없는 엔티티는 공격하는 동안에도 느려지지 않는다</param>
        /// <param name="runs">달리는 상태. 바꾼다. 없는 엔티티는 달리지 않는다</param>
        /// <param name="velocities">속도. 바꾼다</param>
        public static void Tick(
            in MoveCommand moveCommand,
            IReadOnlyComponentArray<InputReceiverComponent> inputReceivers,
            IReadOnlyComponentArray<MoveSpeedSettingComponent> moveSpeedSettings,
            IReadOnlyComponentArray<RunSpeedSettingComponent> runSpeedSettings,
            IReadOnlyComponentArray<RunSlopeSettingComponent> runSlopeSettings,
            IReadOnlyComponentArray<SlopeComponent> slopes,
            IReadOnlyComponentArray<MoveLockComponent> moveLocks,
            IReadOnlyComponentArray<AttackComponent> attacks,
            IReadOnlyComponentArray<AttackMoveSettingComponent> attackMoveSettings,
            ComponentArray<RunComponent> runs,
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

                // 잠긴 동안에는 아무것도 누르지 않은 것으로 본다
                bool isLocked = moveLocks.TryGetIndex(entity, out int moveLockIndex) && moveLocks.GetValue(moveLockIndex).remainingTicks > 0;
                MoveCommand command = isLocked ? default : moveCommand;
                bool isAttacking = attacks.TryGetIndex(entity, out int attackIndex) && attacks.GetValue(attackIndex).stepIndex >= 0;
                float metersPerSecond = moveSpeedSettings.GetValue(moveSpeedIndex).metersPerSecond;
                if (runSpeedSettings.TryGetIndex(entity, out int runSpeedIndex)
                    && runs.TryGetIndex(entity, out int runIndex))
                {
                    // 아직 덮어쓰지 않은 속도는 경사 시스템이 경사를 잴 때 본 속도다. 0이면 경사를 재지 않았으므로 막힌 상태를 이어 간다
                    bool isSlopeMeasured = velocities.values[velocityIndex].value != Vector3.zero;
                    if (isSlopeMeasured
                        && runSlopeSettings.TryGetIndex(entity, out int runSlopeIndex)
                        && slopes.TryGetIndex(entity, out int slopeIndex))
                    {
                        SetSlopeBlock(in slopes.GetValue(slopeIndex), in runSlopeSettings.GetValue(runSlopeIndex), ref runs.values[runIndex]);
                    }

                    SetRun(in command, isAttacking, ref runs.values[runIndex]);
                    if (runs.values[runIndex].isRunning)
                    {
                        metersPerSecond = runSpeedSettings.GetValue(runSpeedIndex).metersPerSecond;
                    }
                }

                if (isAttacking && attackMoveSettings.TryGetIndex(entity, out int attackMoveIndex))
                {
                    metersPerSecond *= attackMoveSettings.GetValue(attackMoveIndex).speedScale;
                }

                SetVelocity(in command, metersPerSecond, ref velocities.values[velocityIndex]);
            }
        }

        // 막는 경사를 넘으면 막고, 푸는 경사 이하가 되면 푼다. 그 사이에서는 이전 상태를 이어 간다. 오르막과 내리막에 같이 쓴다
        private static void SetSlopeBlock(in SlopeComponent slope, in RunSlopeSettingComponent runSlope, ref RunComponent run)
        {
            float slopeDegrees = Mathf.Abs(slope.degrees);
            if (slopeDegrees > runSlope.blockSlopeDegrees)
            {
                run.isBlockedBySlope = true;
            }
            else if (slopeDegrees <= runSlope.releaseSlopeDegrees)
            {
                run.isBlockedBySlope = false;
            }
        }

        // 제자리에서 달리기 키만 누르고 있으면 달리는 것이 아니다. 경사 때문에 막혀 있거나 공격하는 동안에는 달리지 않는다
        private static void SetRun(in MoveCommand moveCommand, bool isAttacking, ref RunComponent run)
        {
            run.isRunning = moveCommand.isRunHeld && moveCommand.direction != Vector2.zero && !run.isBlockedBySlope && !isAttacking;
        }

        private static void SetVelocity(in MoveCommand moveCommand, float metersPerSecond, ref VelocityComponent velocity)
        {
            Vector2 direction = Vector2.ClampMagnitude(moveCommand.direction, 1f);
            velocity.value = new Vector3(direction.x, 0f, direction.y) * metersPerSecond;
        }
    }
}
