using QuietGrove.Definitions;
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
            FootstepSoundViewSystem.Render(
                _storage.positions, _storage.falls, in _terrainLayer, _footstepDefinitions, _defaultFootstepDefinition, _viewContext);
        }

        // 비어 있어도 게임은 할 수 있어서 시작할 때 한 번 경고만 한다
        private void WarnMissingFootstepSounds()
        {
            WarnMissingFootstepSound(_defaultFootstepDefinition);
            foreach (FootstepDefinition definition in _footstepDefinitions)
            {
                WarnMissingFootstepSound(definition);
            }
        }

        private void WarnMissingFootstepSound(FootstepDefinition definition)
        {
            if (definition == null)
            {
                Debug.LogWarning("World의 Footstep Definition 칸이 비어 있어 발자국 소리가 나지 않는 땅이 있다", this);
            }
            else if (definition.sound == null)
            {
                Debug.LogWarning("FootstepDefinition의 Sound가 비어 있어 발자국 소리가 나지 않는 땅이 있다", definition);
            }
        }
    }
}
