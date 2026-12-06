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
            ModelAnimationViewSystem.Render(
                _storage.velocities,
                _storage.runs,
                _storage.falls,
                _storage.landingSettings,
                _landingRecords,
                Time.deltaTime,
                _viewContext);
            AttackAnimationViewSystem.Render(_storage.attacks, _attackStartRecords, _viewContext);
            FootstepSoundViewSystem.Render(
                _storage.positions,
                _storage.velocities,
                _storage.runs,
                _storage.falls,
                in _terrainLayer,
                _footstepDefinitions,
                _defaultFootstepDefinition,
                _viewContext);
            LandingSoundViewSystem.Render(
                _landingRecords,
                _storage.positions,
                in _terrainLayer,
                _footstepDefinitions,
                _defaultFootstepDefinition,
                _viewContext);
            // 애니메이션이 적용된 자세에서 발을 맞추고, SpringBone이 낮아진 몸을 기준으로 흔들리도록 그 앞에 둔다
            FootPlacementViewSystem.Render(
                _storage.strideScales,
                _storage.falls,
                _storage.walkableGroundSettings,
                in _terrainLayer,
                Time.deltaTime,
                _viewContext);
            // 모델이 옮겨지고 애니메이션이 적용된 자세를 기준으로 흔들어야 해서 맨 뒤에 둔다
            SpringBoneViewSystem.Render(Time.deltaTime, _viewContext);

            _landingRecords.Clear();
            _attackStartRecords.Clear();
        }

        // 비어 있어도 게임은 할 수 있어서 시작할 때 한 번 경고만 한다
        private void WarnMissingFootstepSounds()
        {
            if (_defaultFootstepDefinition == null)
            {
                Debug.LogWarning("World의 Default Footstep Definition이 비어 있어, 맞는 설정이 없는 땅에서는 발자국 소리와 착지 소리가 나지 않는다", this);
            }
            else
            {
                WarnMissingSound(_defaultFootstepDefinition);
            }

            for (int definitionIndex = 0; definitionIndex < _footstepDefinitions.Length; definitionIndex++)
            {
                FootstepDefinition definition = _footstepDefinitions[definitionIndex];
                if (definition == null)
                {
                    Debug.LogWarning($"World의 Footstep Definitions {definitionIndex}번 칸이 비어 있어 건너뛴다", this);
                }
                else
                {
                    WarnMissingSound(definition);
                }
            }
        }

        private static void WarnMissingSound(FootstepDefinition definition)
        {
            if (definition.sound == null)
            {
                Debug.LogWarning("FootstepDefinition의 Sound가 비어 있어, 이 설정을 쓰는 땅에서는 걸을 때 발자국 소리가 나지 않는다", definition);
            }

            if (definition.runSound == null)
            {
                Debug.LogWarning("FootstepDefinition의 Run Sound가 비어 있어, 이 설정을 쓰는 땅에서는 달릴 때 발자국 소리가 나지 않는다", definition);
            }

            if (definition.landingSound == null)
            {
                Debug.LogWarning("FootstepDefinition의 Landing Sound가 비어 있어, 이 설정을 쓰는 땅에서는 착지 소리가 나지 않는다", definition);
            }
        }
    }
}
