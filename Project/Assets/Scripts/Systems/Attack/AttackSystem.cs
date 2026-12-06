using System.Collections.Generic;
using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Records;
using UnityEngine;

namespace QuietGrove.Systems
{
    /// <summary>
    /// 공격 입력으로 콤보의 단을 시작하고, 시전·판정·마무리를 틱으로 센다. 판정은 한 틱이다. 판정 뒤 다음 단 입력이 열린 뒤에 누르면 그 틱에 다음 단으로 이어지고, 열리기 전에 누른 입력은 기억하기 시작하는 틱부터만 기억했다가 열리는 틱에 이어지고, 그보다 일찍 누른 입력은 버린다. 마지막 단은 이어지지 않는다. 발이 땅에 붙어 있을 때만 공격하고, 떨어지기 시작하면 하던 공격을 끊는다. 공격하는 동안에는 바라보는 방향을 이 System이 맡는다.
    /// </summary>
    public static class AttackSystem
    {
        private const int NOT_ATTACKING = -1;

        /// <summary>
        /// 공격 상태와 공격 콤보 설정을 가진 엔티티의 공격을 한 틱 진행한다. 이동 입력을 읽는 System보다 먼저 부른다.
        /// </summary>
        /// <param name="attackCommand">공격 명령. 눌렸다는 표시를 읽고 지운다</param>
        /// <param name="inputReceivers">입력 받기. 읽기만 한다. 없는 엔티티는 공격을 시작하지 않는다</param>
        /// <param name="attackComboSettings">공격 콤보 설정. 읽기만 한다</param>
        /// <param name="positions">위치. 읽기만 한다. 마우스 쪽 방향을 잰다</param>
        /// <param name="falls">떨어지는 상태. 읽기만 한다. 떨어지는 중에는 공격하지 않고, 하던 공격은 그 틱에 끊는다</param>
        /// <param name="moveLocks">이동 잠금. 읽기만 한다. 잠긴 동안에는 공격하지 않고, 하던 공격은 그 틱에 끊는다</param>
        /// <param name="generations">엔티티 번호마다의 지금 세대. 읽기만 한다</param>
        /// <param name="attacks">공격 상태. 바꾼다</param>
        /// <param name="facings">바라보는 방향. 공격하는 동안 바꾼다</param>
        /// <param name="attackStartRecords">단을 시작한 기록. 더한다</param>
        public static void Tick(
            ref AttackCommand attackCommand,
            IReadOnlyComponentArray<InputReceiverComponent> inputReceivers,
            IReadOnlyComponentArray<AttackComboSettingComponent> attackComboSettings,
            IReadOnlyComponentArray<PositionComponent> positions,
            IReadOnlyComponentArray<FallComponent> falls,
            IReadOnlyComponentArray<MoveLockComponent> moveLocks,
            IReadOnlyList<int> generations,
            ComponentArray<AttackComponent> attacks,
            ComponentArray<FacingComponent> facings,
            List<AttackStartRecord> attackStartRecords)
        {
            for (int attackIndex = 0; attackIndex < attacks.count; attackIndex++)
            {
                int entity = attacks.entities[attackIndex];
                if (!attackComboSettings.TryGetIndex(entity, out int settingIndex))
                {
                    continue;
                }

                ref readonly AttackComboSettingComponent setting = ref attackComboSettings.GetValue(settingIndex);
                // 단이 없는 설정은 엔티티를 만들 때 한 번 경고했으므로 여기서는 조용히 건너뛴다
                if (setting.steps == null || setting.steps.Length == 0)
                {
                    continue;
                }

                ref AttackComponent attack = ref attacks.values[attackIndex];
                bool isPressed = attackCommand.isPressed && inputReceivers.TryGetIndex(entity, out _);
                bool canAttack = !IsFalling(falls, entity) && !IsMoveLocked(moveLocks, entity);
                bool hasStarted = Advance(in setting, isPressed, canAttack, ref attack);
                if (!facings.TryGetIndex(entity, out int facingIndex))
                {
                    continue;
                }

                ref FacingComponent facing = ref facings.values[facingIndex];
                if (attack.stepIndex != NOT_ATTACKING)
                {
                    // 공격하는 동안에는 TurnSystem이 돌리지 않으므로, 화면 보간에 쓰는 이전 각도를 여기서 넘긴다
                    facing.previousYaw = facing.currentYaw;
                }

                if (!hasStarted)
                {
                    continue;
                }

                if (positions.TryGetIndex(entity, out int positionIndex))
                {
                    TurnToAim(in positions.GetValue(positionIndex), attackCommand.aimPoint, ref facing);
                }

                attackStartRecords.Add(new AttackStartRecord
                {
                    entity = new EntityIdentifier { index = entity, generation = generations[entity] },
                    stepIndex = attack.stepIndex
                });
            }

            attackCommand.isPressed = false;
        }

        // 틱을 세고, 공격을 끝내거나 다음 단을 시작한다. 공격할 수 없으면 하던 공격도 끊는다. 이번 틱에 단을 시작했으면 true다
        private static bool Advance(in AttackComboSettingComponent setting, bool isPressed, bool canAttack, ref AttackComponent attack)
        {
            if (!canAttack)
            {
                EndAttack(ref attack);
                return false;
            }

            if (attack.stepIndex != NOT_ATTACKING)
            {
                attack.elapsedTicks++;
                if (attack.elapsedTicks >= setting.steps[attack.stepIndex].endTicks)
                {
                    EndAttack(ref attack);
                }
            }

            if (attack.stepIndex == NOT_ATTACKING)
            {
                if (!isPressed)
                {
                    return false;
                }

                StartStep(0, ref attack);
                return true;
            }

            bool isLastStep = attack.stepIndex == setting.steps.Length - 1;
            if (isLastStep)
            {
                return false;
            }

            ref readonly ComboStepEntry step = ref setting.steps[attack.stepIndex];
            bool isNextStepInputOpen = attack.elapsedTicks > step.hitTicks && attack.elapsedTicks >= step.nextStepInputTicks;
            if (!isNextStepInputOpen)
            {
                attack.isNextBuffered |= isPressed && attack.elapsedTicks >= step.bufferTicks;
                return false;
            }

            if (!isPressed && !attack.isNextBuffered)
            {
                return false;
            }

            StartStep(attack.stepIndex + 1, ref attack);
            return true;
        }

        private static void EndAttack(ref AttackComponent attack)
        {
            attack.stepIndex = NOT_ATTACKING;
            attack.isNextBuffered = false;
        }

        private static void StartStep(int stepIndex, ref AttackComponent attack)
        {
            attack.stepIndex = stepIndex;
            attack.elapsedTicks = 0;
            attack.isNextBuffered = false;
        }

        // 마우스가 발밑을 가리켜 방향을 정할 수 없으면 지금 방향을 유지한다
        private static void TurnToAim(in PositionComponent position, Vector2 aimPoint, ref FacingComponent facing)
        {
            Vector2 direction = aimPoint - new Vector2(position.current.x, position.current.z);
            if (direction.sqrMagnitude <= 0f)
            {
                return;
            }

            facing.currentYaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        }

        private static bool IsFalling(IReadOnlyComponentArray<FallComponent> falls, int entity)
        {
            return falls.TryGetIndex(entity, out int fallIndex) && falls.GetValue(fallIndex).speed > 0f;
        }

        private static bool IsMoveLocked(IReadOnlyComponentArray<MoveLockComponent> moveLocks, int entity)
        {
            return moveLocks.TryGetIndex(entity, out int moveLockIndex) && moveLocks.GetValue(moveLockIndex).remainingTicks > 0;
        }
    }
}
