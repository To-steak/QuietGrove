using QuietGrove.Presentation.ViewSystems;
using UnityEngine;

namespace QuietGrove.Core
{
    public partial class World
    {
        /// <summary>
        /// 화면을 그린다. App이 LateUpdate에서 부른다.
        /// </summary>
        public void Render()
        {
            float interpolation = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);

            ModelAttachViewSystem.Render(_storage.modelSettings, _viewContext);
            ModelTransformViewSystem.Render(_storage.positions, _storage.facings, interpolation, _viewContext);
            CameraTargetTurnViewSystem.Render(in _cameraTurnCommand, in _cameraDefinition.turnSpeed, Time.deltaTime, _viewContext);
            CameraTargetMoveViewSystem.Render(_storage.inputReceivers, _storage.positions, interpolation, _viewContext);
            ModelAnimationViewSystem.Render(_storage.velocities, _viewContext);
        }
    }
}
