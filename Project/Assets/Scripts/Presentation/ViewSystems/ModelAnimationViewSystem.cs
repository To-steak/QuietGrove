using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 멈추면 대기, 움직이면 걷기, 달리면 달리기 애니메이션이 나오게 한다.
    /// </summary>
    public static class ModelAnimationViewSystem
    {
        private static readonly int MOVE_BLEND = Animator.StringToHash("MoveBlend");
        // MoveBlend의 값. 애니메이터 블렌드 트리의 Threshold와 같아야 한다
        private const float STANDING = 0f;
        private const float WALK = 1f;
        private const float RUN = 2f;
        // 동작이 부드럽게 섞이도록 MoveBlend가 늦게 따라가는 시간 (초)
        private const float DAMP_TIME = 0.1f;

        /// <summary>
        /// 속도를 가진 엔티티의 애니메이터 파라미터를 정한다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다</param>
        /// <param name="runs">달리는 상태. 읽기만 한다. 없는 엔티티는 움직이면 걷는다</param>
        /// <param name="deltaTime">지난 프레임부터 흐른 시간 (초)</param>
        /// <param name="viewContext">화면 상태. 모델의 애니메이터를 바꾼다</param>
        public static void Render(
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<RunComponent> runs,
            float deltaTime,
            ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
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
        }
    }
}
