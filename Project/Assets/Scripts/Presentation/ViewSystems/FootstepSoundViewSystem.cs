using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.Audio;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;
using UnityEngine.Audio;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 걷거나 달리는 모델의 발이 땅에 닿으면 발밑에 맞는 소리를 낸다.
    /// </summary>
    public static class FootstepSoundViewSystem
    {
        // 애니메이션이 섞이는 동안, 비중이 이보다 작은 동작의 발은 소리를 내지 않는다
        private const float MINIMUM_WEIGHT = 0.5f;

        /// <summary>
        /// 발이 닿은 표시를 읽고 지운 뒤, 땅에서 움직이는 엔티티면 소리를 낸다.
        /// </summary>
        /// <param name="positions">위치. 읽기만 한다</param>
        /// <param name="velocities">속도. 읽기만 한다. 0이거나 없는 엔티티는 소리를 내지 않는다</param>
        /// <param name="runs">달리는 상태. 읽기만 한다. 없는 엔티티는 걷는 소리를 낸다</param>
        /// <param name="falls">떨어지는 상태. 읽기만 한다. 없는 엔티티는 땅에 선 것으로 본다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="footstepDefinitions">땅 종류마다의 발자국 소리</param>
        /// <param name="defaultFootstepDefinition">맞는 종류가 없을 때의 발자국 소리. 없으면 null이고 소리를 내지 않는다</param>
        /// <param name="viewContext">화면 상태. 모델의 표시를 지우고 소리를 낸다</param>
        public static void Render(
            IReadOnlyComponentArray<PositionComponent> positions,
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<RunComponent> runs,
            IReadOnlyComponentArray<FallComponent> falls,
            in TerrainLayerSingletonComponent terrainLayer,
            FootstepDefinition[] footstepDefinitions,
            FootstepDefinition defaultFootstepDefinition,
            ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                ModelView model = pair.Value;
                float weight = model.footstepWeight;
                model.footstepWeight = 0f;
                if (weight < MINIMUM_WEIGHT
                    || model.audioSource == null
                    || !positions.TryGetIndex(pair.Key, out int positionIndex)
                    // 멈춘 뒤에도 동작이 섞이는 동안 걷기나 달리기의 발이 닿을 수 있다
                    || !velocities.TryGetIndex(pair.Key, out int velocityIndex)
                    || velocities.GetValue(velocityIndex).value == Vector3.zero
                    || (falls.TryGetIndex(pair.Key, out int fallIndex) && falls.GetValue(fallIndex).speed != 0f))
                {
                    continue;
                }

                // 빈 설정은 World가 시작할 때 경고한다
                if (!FootstepDefinitionUtility.TryFind(
                        positions.GetValue(positionIndex).current,
                        in terrainLayer,
                        footstepDefinitions,
                        defaultFootstepDefinition,
                        out FootstepDefinition definition))
                {
                    continue;
                }

                bool isRunning = runs.TryGetIndex(pair.Key, out int runIndex) && runs.GetValue(runIndex).isRunning;
                AudioResource sound = isRunning ? definition.runSound : definition.sound;
                if (sound != null)
                {
                    // 같은 컨테이너를 다시 넣으면 바로 앞의 소리를 피하는 기록이 지워질 수 있어, 낼 소리가 바뀔 때만 넣는다
                    if (model.audioSource.resource != sound)
                    {
                        model.audioSource.resource = sound;
                    }

                    model.audioSource.Play();
                }
            }
        }
    }
}
