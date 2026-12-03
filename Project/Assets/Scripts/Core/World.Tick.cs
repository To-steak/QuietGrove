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
            SavePreviousPositionSystem.Tick(_storage.positions);
            MoveInputSystem.Tick(
                in _moveCommand,
                _storage.inputReceivers,
                _storage.moveSpeedSettings,
                _storage.runSpeedSettings,
                _storage.moveLocks,
                _storage.runs,
                _storage.velocities);
            MoveLockSystem.Tick(_storage.moveLocks);
            TurnSystem.Tick(_storage.velocities, _storage.turnSpeedSettings, _storage.facings);
            MoveSystem.Tick(
                _storage.velocities,
                _storage.bodyShapeSettings,
                _storage.walkableGroundSettings,
                _storage.falls,
                in _terrainLayer,
                _storage.positions);
            FallSystem.Tick(
                _storage.fallSettings,
                _storage.landingSettings,
                _storage.bodyShapeSettings,
                _storage.walkableGroundSettings,
                _storage.Generations,
                in _terrainLayer,
                _storage.falls,
                _storage.moveLocks,
                _storage.positions,
                _landingRecords);
        }
    }
}
