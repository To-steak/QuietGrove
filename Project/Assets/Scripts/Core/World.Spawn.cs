using QuietGrove.Authoring;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.Views;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Core
{
    public partial class World
    {
        // 씬에 놓은 위치에서 땅을 찾는 거리 (m)
        private const float SPAWN_GROUND_UP_DISTANCE = 1f;
        private const float SPAWN_GROUND_DOWN_DISTANCE = 10f;
        // 판정 틱 하나와 다음 단 입력 틱 하나가 들어가는 가장 짧은 공격 길이
        private const int MINIMUM_CONTINUABLE_END_TICKS = 2;

        private void CreatePlayers()
        {
            foreach (PlayerAuthoring authoring in FindObjectsByType<PlayerAuthoring>(FindObjectsSortMode.None))
            {
                CreatePlayer(authoring);
            }
        }

        private void CreatePlayer(PlayerAuthoring authoring)
        {
            PlayerDefinition definition = authoring.definition;
            if (definition == null)
            {
                Debug.LogError("PlayerAuthoring의 Definition이 비어 있어 엔티티를 만들지 않는다", authoring);
                return;
            }

            if (!TryAddModelPrefab(definition.modelPrefab, out int prefabIndex))
            {
                Debug.LogError("PlayerDefinition의 Model Prefab이 비어 있거나, 루트에 ModelView가 없거나, ModelView의 Animator가 비어 있어 엔티티를 만들지 않는다", definition);
                return;
            }

            if (_viewContext.modelPrefabs[prefabIndex].audioSource == null)
            {
                Debug.LogWarning("ModelView의 Audio Source가 비어 있어 발자국 소리와 착지 소리가 나지 않는다", definition.modelPrefab);
            }

            Vector3 position = authoring.transform.position;
            if (TerrainQueryUtility.TryFindGround(
                    position, SPAWN_GROUND_UP_DISTANCE, SPAWN_GROUND_DOWN_DISTANCE, in _terrainLayer, out RaycastHit ground))
            {
                position = ground.point;
            }
            else
            {
                Debug.LogWarning("PlayerAuthoring 아래에 땅이 없다. Terrain Layer와 땅의 콜라이더를 확인한다", authoring);
            }

            _storage.CreateEntity(EntityKinds.CreatePlayerTemplate(
                position,
                authoring.transform.eulerAngles.y,
                in definition.moveSpeed,
                in definition.runSpeed,
                in definition.turnSpeed,
                in definition.bodyShape,
                in definition.walkableGround,
                in definition.fall,
                in definition.landing,
                in definition.runSlope,
                in definition.slopeStride,
                CreateAttackComboSetting(definition),
                in definition.attackMove,
                new ModelSettingComponent { prefabIndex = prefabIndex }));
        }

        private static AttackComboSettingComponent CreateAttackComboSetting(PlayerDefinition definition)
        {
            if (definition.attackComboSteps.Length == 0)
            {
                Debug.LogWarning("PlayerDefinition의 Attack Combo Steps가 비어 있어 공격하지 않는다", definition);
            }

            ComboStepEntry[] steps = new ComboStepEntry[definition.attackComboSteps.Length];
            for (int stepIndex = 0; stepIndex < steps.Length; stepIndex++)
            {
                AnimationClip clip = definition.attackComboSteps[stepIndex].clip;
                if (clip == null)
                {
                    Debug.LogWarning($"PlayerDefinition의 Attack Combo Steps {stepIndex}번 칸의 Clip이 비어 있어 공격하지 않는다", definition);
                    return new AttackComboSettingComponent { steps = new ComboStepEntry[0] };
                }

                steps[stepIndex] = ComboStepUtility.CreateStep(
                    clip.length,
                    clip.frameRate,
                    definition.attackComboSteps[stepIndex].hitFrame,
                    definition.attackComboSteps[stepIndex].bufferFrame,
                    definition.attackComboSteps[stepIndex].nextStepInputFrame,
                    Time.fixedDeltaTime);
                // 판정 뒤에 다음 단 입력을 받을 틱이 없으면 이어지지 않는다. 마지막 단은 원래 이어지지 않는다
                bool isLastStep = stepIndex == steps.Length - 1;
                if (!isLastStep && steps[stepIndex].nextStepInputTicks >= steps[stepIndex].endTicks)
                {
                    WarnCannotContinue(definition, stepIndex, in steps[stepIndex]);
                }
            }

            return new AttackComboSettingComponent { steps = steps };
        }

        // 판정 틱과 다음 단 입력 틱이 함께 들어가려면 클립이 두 틱 이상이어야 한다. 그보다 짧으면 Hit Frame과 상관없이 이어지지 않는다
        private static void WarnCannotContinue(PlayerDefinition definition, int stepIndex, in ComboStepEntry step)
        {
            if (step.endTicks < MINIMUM_CONTINUABLE_END_TICKS)
            {
                Debug.LogWarning($"PlayerDefinition의 Attack Combo Steps {stepIndex}번 칸의 Clip이 {step.endTicks}틱으로 너무 짧아(판정과 다음 단 입력에 {MINIMUM_CONTINUABLE_END_TICKS}틱 필요) 다음 단으로 이어지지 않는다", definition);
                return;
            }

            Debug.LogWarning($"PlayerDefinition의 Attack Combo Steps {stepIndex}번 칸의 Hit Frame이 클립 끝에 있어 다음 단으로 이어지지 않는다", definition);
        }

        private bool TryAddModelPrefab(GameObject modelPrefab, out int prefabIndex)
        {
            prefabIndex = -1;
            if (modelPrefab == null || !modelPrefab.TryGetComponent(out ModelView modelView) || modelView.animator == null)
            {
                return false;
            }

            prefabIndex = _viewContext.modelPrefabs.IndexOf(modelView);
            if (prefabIndex < 0)
            {
                prefabIndex = _viewContext.modelPrefabs.Count;
                _viewContext.modelPrefabs.Add(modelView);
            }

            return true;
        }
    }
}
