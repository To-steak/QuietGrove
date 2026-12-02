using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 모델이 아직 없는 엔티티에 모델을 만들어 붙인다.
    /// </summary>
    public static class ModelAttachViewSystem
    {
        /// <summary>
        /// 모델 설정을 가진 엔티티에 모델을 붙인다.
        /// </summary>
        /// <param name="modelSettings">모델 설정. 읽기만 한다</param>
        /// <param name="viewContext">화면 상태. 붙인 모델을 더한다</param>
        public static void Render(IReadOnlyComponentArray<ModelSettingComponent> modelSettings, ViewContext viewContext)
        {
            for (int arrayIndex = 0; arrayIndex < modelSettings.Count; arrayIndex++)
            {
                int entity = modelSettings.GetEntity(arrayIndex);
                if (viewContext.models.ContainsKey(entity))
                {
                    continue;
                }

                ModelView model = Object.Instantiate(viewContext.modelPrefabs[modelSettings.GetValue(arrayIndex).prefabIndex]);
                viewContext.models.Add(entity, model);
            }
        }
    }
}
