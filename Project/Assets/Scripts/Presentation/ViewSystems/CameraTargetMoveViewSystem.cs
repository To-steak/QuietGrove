using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 카메라 대상을 입력을 받는 엔티티의 위치로 옮긴다. 틱 사이는 보간한다.
    /// </summary>
    public static class CameraTargetMoveViewSystem
    {
        /// <summary>
        /// 입력을 받는 첫 엔티티의 위치로 카메라 대상을 옮긴다. 회전은 바꾸지 않는다.
        /// </summary>
        /// <param name="inputReceivers">입력 받기. 읽기만 한다</param>
        /// <param name="positions">위치. 읽기만 한다</param>
        /// <param name="interpolation">이전 틱(0)과 지금 틱(1) 사이의 비율</param>
        /// <param name="viewContext">화면 상태. 카메라 대상의 위치를 바꾼다</param>
        public static void Render(
            IReadOnlyComponentArray<InputReceiverComponent> inputReceivers,
            IReadOnlyComponentArray<PositionComponent> positions,
            float interpolation,
            ViewContext viewContext)
        {
            for (int arrayIndex = 0; arrayIndex < inputReceivers.Count; arrayIndex++)
            {
                if (!positions.TryGetIndex(inputReceivers.GetEntity(arrayIndex), out int positionIndex))
                {
                    continue;
                }

                ref readonly PositionComponent position = ref positions.GetValue(positionIndex);
                viewContext.cameraTarget.position = Vector3.Lerp(position.previous, position.current, interpolation);
                return;
            }
        }
    }
}
