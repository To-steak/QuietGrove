using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 엔티티의 위치와 방향을 모델에 옮긴다. 틱 사이는 보간한다.
    /// </summary>
    public static class ModelTransformViewSystem
    {
        /// <summary>
        /// 위치와 방향을 가진 엔티티의 모델을 옮긴다.
        /// </summary>
        /// <param name="positions">위치. 읽기만 한다</param>
        /// <param name="facings">바라보는 방향. 읽기만 한다</param>
        /// <param name="interpolation">이전 틱(0)과 지금 틱(1) 사이의 비율</param>
        /// <param name="viewContext">화면 상태. 모델의 Transform을 바꾼다</param>
        public static void Render(
            IReadOnlyComponentArray<PositionComponent> positions,
            IReadOnlyComponentArray<FacingComponent> facings,
            float interpolation,
            ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                if (!positions.TryGetIndex(pair.Key, out int positionIndex)
                    || !facings.TryGetIndex(pair.Key, out int facingIndex))
                {
                    continue;
                }

                ref readonly PositionComponent position = ref positions.GetValue(positionIndex);
                ref readonly FacingComponent facing = ref facings.GetValue(facingIndex);
                pair.Value.transform.SetPositionAndRotation(
                    Vector3.Lerp(position.previous, position.current, interpolation),
                    Quaternion.Euler(0f, Mathf.LerpAngle(facing.previousYaw, facing.currentYaw, interpolation), 0f));
            }
        }
    }
}
