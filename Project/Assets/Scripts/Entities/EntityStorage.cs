using System;
using System.Collections.Generic;
using QuietGrove.Components;

namespace QuietGrove.Entities
{
    /// <summary>
    /// 모든 엔티티 번호와 컴포넌트 배열을 가진 저장소.
    /// </summary>
    public class EntityStorage
    {
        // 위치
        public readonly ComponentArray<PositionComponent> positions = new ComponentArray<PositionComponent>(MAXIMUM_ENTITIES);
        // 속도
        public readonly ComponentArray<VelocityComponent> velocities = new ComponentArray<VelocityComponent>(MAXIMUM_ENTITIES);
        // 바라보는 방향
        public readonly ComponentArray<FacingComponent> facings = new ComponentArray<FacingComponent>(MAXIMUM_ENTITIES);
        // 이동 속도 설정
        public readonly ComponentArray<MoveSpeedSettingComponent> moveSpeedSettings = new ComponentArray<MoveSpeedSettingComponent>(MAXIMUM_ENTITIES);
        // 달리기 속도 설정
        public readonly ComponentArray<RunSpeedSettingComponent> runSpeedSettings = new ComponentArray<RunSpeedSettingComponent>(MAXIMUM_ENTITIES);
        // 달리는 상태
        public readonly ComponentArray<RunComponent> runs = new ComponentArray<RunComponent>(MAXIMUM_ENTITIES);
        // 회전 속도 설정
        public readonly ComponentArray<TurnSpeedSettingComponent> turnSpeedSettings = new ComponentArray<TurnSpeedSettingComponent>(MAXIMUM_ENTITIES);
        // 몸 모양 설정
        public readonly ComponentArray<BodyShapeSettingComponent> bodyShapeSettings = new ComponentArray<BodyShapeSettingComponent>(MAXIMUM_ENTITIES);
        // 걸을 수 있는 땅 설정
        public readonly ComponentArray<WalkableGroundSettingComponent> walkableGroundSettings = new ComponentArray<WalkableGroundSettingComponent>(MAXIMUM_ENTITIES);
        // 떨어지기 설정
        public readonly ComponentArray<FallSettingComponent> fallSettings = new ComponentArray<FallSettingComponent>(MAXIMUM_ENTITIES);
        // 떨어지기
        public readonly ComponentArray<FallComponent> falls = new ComponentArray<FallComponent>(MAXIMUM_ENTITIES);
        // 착지 설정
        public readonly ComponentArray<LandingSettingComponent> landingSettings = new ComponentArray<LandingSettingComponent>(MAXIMUM_ENTITIES);
        // 달리기 경사 설정
        public readonly ComponentArray<RunSlopeSettingComponent> runSlopeSettings = new ComponentArray<RunSlopeSettingComponent>(MAXIMUM_ENTITIES);
        // 경사
        public readonly ComponentArray<SlopeComponent> slopes = new ComponentArray<SlopeComponent>(MAXIMUM_ENTITIES);
        // 경사 보폭 설정
        public readonly ComponentArray<SlopeStrideSettingComponent> slopeStrideSettings = new ComponentArray<SlopeStrideSettingComponent>(MAXIMUM_ENTITIES);
        // 보폭 비율
        public readonly ComponentArray<StrideScaleComponent> strideScales = new ComponentArray<StrideScaleComponent>(MAXIMUM_ENTITIES);
        // 이동 잠금
        public readonly ComponentArray<MoveLockComponent> moveLocks = new ComponentArray<MoveLockComponent>(MAXIMUM_ENTITIES);
        // 입력 받기
        public readonly ComponentArray<InputReceiverComponent> inputReceivers = new ComponentArray<InputReceiverComponent>(MAXIMUM_ENTITIES);
        // 공격 콤보 설정
        public readonly ComponentArray<AttackComboSettingComponent> attackComboSettings = new ComponentArray<AttackComboSettingComponent>(MAXIMUM_ENTITIES);
        // 공격 이동 설정
        public readonly ComponentArray<AttackMoveSettingComponent> attackMoveSettings = new ComponentArray<AttackMoveSettingComponent>(MAXIMUM_ENTITIES);
        // 공격 상태
        public readonly ComponentArray<AttackComponent> attacks = new ComponentArray<AttackComponent>(MAXIMUM_ENTITIES);
        // 모델 설정
        public readonly ComponentArray<ModelSettingComponent> modelSettings = new ComponentArray<ModelSettingComponent>(MAXIMUM_ENTITIES);
        // 엔티티 번호마다의 지금 세대
        public IReadOnlyList<int> Generations => _generations;
        private readonly int[] _generations = new int[MAXIMUM_ENTITIES];
        private int _entityCount;
        private const int MAXIMUM_ENTITIES = 1024;

        /// <summary>
        /// 엔티티를 만들고 컴포넌트를 한 번에 모두 넣는다.
        /// </summary>
        /// <param name="template">넣을 컴포넌트 묶음</param>
        /// <returns>만든 엔티티의 번호와 세대</returns>
        public EntityIdentifier CreateEntity(in EntityTemplate template)
        {
            if (_entityCount >= MAXIMUM_ENTITIES)
            {
                throw new InvalidOperationException($"엔티티를 {MAXIMUM_ENTITIES}개보다 많이 만들 수 없다");
            }

            int entity = _entityCount;
            _entityCount++;

            AddIfPresent(positions, entity, in template.position);
            AddIfPresent(velocities, entity, in template.velocity);
            AddIfPresent(facings, entity, in template.facing);
            AddIfPresent(moveSpeedSettings, entity, in template.moveSpeedSetting);
            AddIfPresent(runSpeedSettings, entity, in template.runSpeedSetting);
            AddIfPresent(runs, entity, in template.run);
            AddIfPresent(turnSpeedSettings, entity, in template.turnSpeedSetting);
            AddIfPresent(bodyShapeSettings, entity, in template.bodyShapeSetting);
            AddIfPresent(walkableGroundSettings, entity, in template.walkableGroundSetting);
            AddIfPresent(fallSettings, entity, in template.fallSetting);
            AddIfPresent(falls, entity, in template.fall);
            AddIfPresent(landingSettings, entity, in template.landingSetting);
            AddIfPresent(runSlopeSettings, entity, in template.runSlopeSetting);
            AddIfPresent(slopes, entity, in template.slope);
            AddIfPresent(slopeStrideSettings, entity, in template.slopeStrideSetting);
            AddIfPresent(strideScales, entity, in template.strideScale);
            AddIfPresent(moveLocks, entity, in template.moveLock);
            AddIfPresent(inputReceivers, entity, in template.inputReceiver);
            AddIfPresent(attackComboSettings, entity, in template.attackComboSetting);
            AddIfPresent(attackMoveSettings, entity, in template.attackMoveSetting);
            AddIfPresent(attacks, entity, in template.attack);
            AddIfPresent(modelSettings, entity, in template.modelSetting);

            return new EntityIdentifier { index = entity, generation = _generations[entity] };
        }

        private static void AddIfPresent<T>(ComponentArray<T> array, int entity, in T? component) where T : struct
        {
            if (component.HasValue)
            {
                array.Add(entity, component.Value);
            }
        }
    }
}
