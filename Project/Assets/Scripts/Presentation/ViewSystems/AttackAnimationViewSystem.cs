using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Records;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 콤보의 단을 시작하면 그 단의 공격 동작으로 섞어 넘어가고, 공격이 끝나면 이동 동작으로 돌아가게 한다.
    /// </summary>
    public static class AttackAnimationViewSystem
    {
        private static readonly int IS_ATTACKING = Animator.StringToHash("IsAttacking");
        // 콤보의 단마다 재생할 애니메이터 상태. 0번째가 첫 단이다
        private static readonly int[] STEP_STATES =
        {
            Animator.StringToHash("Attack1"),
            Animator.StringToHash("Attack2"),
            Animator.StringToHash("Attack3"),
            Animator.StringToHash("Attack4"),
            Animator.StringToHash("Attack5")
        };
        // 앞 동작에서 공격 동작으로 섞어 넘어가는 시간 (초)
        private const float CROSS_FADE_SECONDS = 0.1f;
        private const int BASE_LAYER = 0;

        /// <summary>
        /// 모델이 붙은 엔티티의 공격 동작을 정한다.
        /// </summary>
        /// <param name="attacks">공격 상태. 읽기만 한다. 없는 엔티티는 공격하지 않는다</param>
        /// <param name="attackStartRecords">단을 시작한 기록. 읽기만 한다</param>
        /// <param name="viewContext">화면 상태. 모델의 애니메이터를 바꾼다</param>
        public static void Render(
            IReadOnlyComponentArray<AttackComponent> attacks,
            IReadOnlyList<AttackStartRecord> attackStartRecords,
            ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                bool isAttacking = attacks.TryGetIndex(pair.Key, out int attackIndex) && attacks.GetValue(attackIndex).stepIndex >= 0;
                pair.Value.animator.SetBool(IS_ATTACKING, isAttacking);
            }

            for (int recordIndex = 0; recordIndex < attackStartRecords.Count; recordIndex++)
            {
                AttackStartRecord record = attackStartRecords[recordIndex];
                if (!viewContext.models.TryGetValue(record.entity.index, out ModelView model))
                {
                    continue;
                }

                if (record.stepIndex < 0 || record.stepIndex >= STEP_STATES.Length)
                {
                    Debug.LogWarning($"공격 동작이 {STEP_STATES.Length}단까지만 있어 {record.stepIndex}번째 단의 동작을 재생하지 않았다", model);
                    continue;
                }

                // 같은 상태로 다시 넘어갈 때도 처음부터 재생하도록 시작 시점을 0으로 준다
                model.animator.CrossFadeInFixedTime(STEP_STATES[record.stepIndex], CROSS_FADE_SECONDS, BASE_LAYER, 0f);
            }
        }
    }
}
