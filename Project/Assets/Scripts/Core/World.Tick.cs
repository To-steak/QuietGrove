using QuietGrove.Systems;

namespace QuietGrove.Core
{
    public partial class World
    {
        /// <summary>
        /// 게임을 한 틱 진행한다. App이 FixedUpdate에서 부른다.
        /// </summary>
        public void Tick()
        {
            MoveInputSystem.Tick(in _moveCommand, _storage.inputReceivers, _storage.moveSpeedSettings, _storage.velocities);
            TurnSystem.Tick(_storage.velocities, _storage.turnSpeedSettings, _storage.facings);
            MoveSystem.Tick(
                _storage.velocities,
                _storage.bodyShapeSettings,
                _storage.walkableGroundSettings,
                in _terrainLayer,
                _storage.positions);
        }
    }
}
