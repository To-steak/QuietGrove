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
            AttackSystem.Tick(
                ref _attackCommand,
                _storage.inputReceivers,
                _storage.attackComboSettings,
                _storage.positions,
                _storage.falls,
                _storage.moveLocks,
                _storage.Generations,
                _storage.attacks,
                _storage.facings,
                _attackStartRecords);
            MoveInputSystem.Tick(
                in _moveCommand,
                _storage.inputReceivers,
                _storage.moveSpeedSettings,
                _storage.runSpeedSettings,
                _storage.runSlopeSettings,
                _storage.slopes,
                _storage.moveLocks,
                _storage.attacks,
                _storage.attackMoveSettings,
                _storage.runs,
                _storage.velocities);
            MoveLockSystem.Tick(_storage.moveLocks);
            TurnSystem.Tick(_storage.velocities, _storage.turnSpeedSettings, _storage.attacks, _storage.facings);
            SlopeSystem.Tick(
                _storage.positions,
                _storage.velocities,
                _storage.walkableGroundSettings,
                _storage.falls,
                in _terrainLayer,
                _storage.slopes);
            StrideScaleSystem.Tick(_storage.slopes, _storage.slopeStrideSettings, _storage.strideScales);
            MoveSystem.Tick(
                _storage.velocities,
                _storage.strideScales,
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
