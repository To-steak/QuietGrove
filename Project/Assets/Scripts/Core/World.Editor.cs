#if UNITY_EDITOR
using QuietGrove.Components;
using QuietGrove.Entities;

namespace QuietGrove.Core
{
    public partial class World
    {
        /// <summary>
        /// Gizmo가 읽는 위치.
        /// </summary>
        public IReadOnlyComponentArray<PositionComponent> Positions => _storage.positions;

        /// <summary>
        /// Gizmo가 읽는 몸 모양 설정.
        /// </summary>
        public IReadOnlyComponentArray<BodyShapeSettingComponent> BodyShapeSettings => _storage.bodyShapeSettings;

        /// <summary>
        /// Gizmo가 읽는 걸을 수 있는 땅 설정.
        /// </summary>
        public IReadOnlyComponentArray<WalkableGroundSettingComponent> WalkableGroundSettings => _storage.walkableGroundSettings;
    }
}
#endif
