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
    /// 멈추면 대기, 움직이면 걷기, 달리면 달리기, 떨어지면 낙하, 착지하면 착지 애니메이션이 나오게 한다.
    /// </summary>
    public static class ModelAnimationViewSystem
    {
        private static readonly int MOVE_BLEND = Animator.StringToHash("MoveBlend");
        private static readonly int IS_FALLING = Animator.StringToHash("IsFalling");
        private static readonly int LANDING = Animator.StringToHash("Landing");
        // MoveBlend의 값. 애니메이터 블렌드 트리의 Threshold와 같아야 한다
        private const float STANDING = 0f;
        private const float WALK = 1f;
        private const float RUN = 2f;
        // 동작이 부드럽게 섞이도록 MoveBlend가 늦게 따라가는 시간 (초)
        private const float DAMP_TIME = 0.1f;

        /// <summary>
        /// 모델이 붙은 엔티티의 애니메이터 파라미터를 정한다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다</param>
        /// <param name="runs">달리는 상태. 읽기만 한다. 없는 엔티티는 움직이면 걷는다</param>
        /// <param name="falls">떨어지는 상태. 가장 빨랐던 속도를 읽는다. 없는 엔티티는 낙하 동작을 하지 않는다</param>
        /// <param name="landingSettings">착지 설정. 낙하로 보는 최소 속도를 읽는다. 없는 엔티티는 낙하 동작을 하지 않는다</param>
        /// <param name="landingRecords">착지 기록. 읽기만 한다</param>
        /// <param name="deltaTime">지난 프레임부터 흐른 시간 (초)</param>
        /// <param name="viewContext">화면 상태. 모델의 애니메이터를 바꾼다</param>
        public static void Render(
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<RunComponent> runs,
            IReadOnlyComponentArray<FallComponent> falls,
            IReadOnlyComponentArray<LandingSettingComponent> landingSettings,
            IReadOnlyList<LandingRecord> landingRecords,
            float deltaTime,
            ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                bool isFalling = falls.TryGetIndex(pair.Key, out int fallIndex)
                    && landingSettings.TryGetIndex(pair.Key, out int landingSettingIndex)
                    && falls.GetValue(fallIndex).highestSpeed > 0f
                    && falls.GetValue(fallIndex).highestSpeed >= landingSettings.GetValue(landingSettingIndex).minimumFallSpeed;
                pair.Value.animator.SetBool(IS_FALLING, isFalling);
                if (isFalling)
                {
                    // 낙하 동작이 나오기 전에 착지해 쓰이지 않은 표시가 남아 있으면, 떨어지자마자 착지 동작이 나온다
                    pair.Value.animator.ResetTrigger(LANDING);
                }

                if (!velocities.TryGetIndex(pair.Key, out int velocityIndex))
                {
                    continue;
                }

                float moveBlend = STANDING;
                if (velocities.GetValue(velocityIndex).value != Vector3.zero)
                {
                    bool isRunning = runs.TryGetIndex(pair.Key, out int runIndex) && runs.GetValue(runIndex).isRunning;
                    moveBlend = isRunning ? RUN : WALK;
                }

                pair.Value.animator.SetFloat(MOVE_BLEND, moveBlend, DAMP_TIME, deltaTime);
            }

            for (int recordIndex = 0; recordIndex < landingRecords.Count; recordIndex++)
            {
                if (viewContext.models.TryGetValue(landingRecords[recordIndex].entity.index, out ModelView model))
                {
                    model.animator.SetTrigger(LANDING);
                }
            }
        }
    }
}
