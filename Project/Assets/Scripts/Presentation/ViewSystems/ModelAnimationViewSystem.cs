using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 움직이는 동안 달리기, 멈추면 대기 애니메이션이 나오게 한다.
    /// </summary>
    public static class ModelAnimationViewSystem
    {
        private static readonly int IS_MOVING = Animator.StringToHash("IsMoving");

        /// <summary>
        /// 속도를 가진 엔티티의 애니메이터 파라미터를 정한다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다</param>
        /// <param name="viewContext">화면 상태. 모델의 애니메이터를 바꾼다</param>
        public static void Render(IReadOnlyComponentArray<VelocityComponent> velocities, ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                if (velocities.TryGetIndex(pair.Key, out int velocityIndex))
                {
                    pair.Value.animator.SetBool(IS_MOVING, velocities.GetValue(velocityIndex).value != Vector3.zero);
                }
            }
        }
    }
}
