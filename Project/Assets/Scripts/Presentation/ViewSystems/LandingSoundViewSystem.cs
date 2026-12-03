using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.Audio;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Records;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 엔티티가 착지하면 발밑에 맞는 착지 소리를 낸다.
    /// </summary>
    public static class LandingSoundViewSystem
    {
        /// <summary>
        /// 착지 기록마다 소리를 한 번 낸다.
        /// </summary>
        /// <param name="landingRecords">착지 기록. 읽기만 한다</param>
        /// <param name="positions">위치. 읽기만 한다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="footstepDefinitions">땅 종류마다의 착지 소리</param>
        /// <param name="defaultFootstepDefinition">맞는 종류가 없을 때의 착지 소리. 없으면 null이고 소리를 내지 않는다</param>
        /// <param name="viewContext">화면 상태. 모델의 소리를 낸다</param>
        public static void Render(
            IReadOnlyList<LandingRecord> landingRecords,
            IReadOnlyComponentArray<PositionComponent> positions,
            in TerrainLayerSingletonComponent terrainLayer,
            FootstepDefinition[] footstepDefinitions,
            FootstepDefinition defaultFootstepDefinition,
            ViewContext viewContext)
        {
            for (int recordIndex = 0; recordIndex < landingRecords.Count; recordIndex++)
            {
                int entity = landingRecords[recordIndex].entity.index;
                // 빈 설정과 빈 소리는 World가 시작할 때 경고한다
                if (!viewContext.models.TryGetValue(entity, out ModelView model)
                    || model.audioSource == null
                    || !positions.TryGetIndex(entity, out int positionIndex)
                    || !FootstepDefinitionUtility.TryFind(
                        positions.GetValue(positionIndex).current,
                        in terrainLayer,
                        footstepDefinitions,
                        defaultFootstepDefinition,
                        out FootstepDefinition definition)
                    || definition.landingSound == null)
                {
                    continue;
                }

                // 같은 컨테이너를 다시 넣으면 바로 앞의 소리를 피하는 기록이 지워질 수 있어, 낼 소리가 바뀔 때만 넣는다
                if (model.audioSource.resource != definition.landingSound)
                {
                    model.audioSource.resource = definition.landingSound;
                }

                model.audioSource.Play();
            }
        }
    }
}
