using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Entities
{
    /// <summary>
    /// 엔티티 종류마다 어떤 컴포넌트를 갖는지 모아 둔 곳.
    /// </summary>
    public static class EntityKinds
    {
        /// <summary>
        /// 입력으로 움직이는 캐릭터의 컴포넌트 묶음을 만든다.
        /// </summary>
        /// <param name="position">시작 위치 (m). 발바닥 기준</param>
        /// <param name="yaw">시작 방향 (도)</param>
        /// <param name="moveSpeedSetting">이동 속도 설정</param>
        /// <param name="runSpeedSetting">달리기 속도 설정</param>
        /// <param name="turnSpeedSetting">회전 속도 설정</param>
        /// <param name="bodyShapeSetting">몸 모양 설정</param>
        /// <param name="walkableGroundSetting">걸을 수 있는 땅 설정</param>
        /// <param name="fallSetting">떨어지기 설정</param>
        /// <param name="landingSetting">착지 설정</param>
        /// <param name="runSlopeSetting">달리기 경사 설정</param>
        /// <param name="slopeStrideSetting">경사 보폭 설정</param>
        /// <param name="attackComboSetting">공격 콤보 설정</param>
        /// <param name="attackMoveSetting">공격 이동 설정</param>
        /// <param name="modelSetting">모델 설정</param>
        /// <returns>컴포넌트 묶음</returns>
        public static EntityTemplate CreatePlayerTemplate(
            Vector3 position,
            float yaw,
            in MoveSpeedSettingComponent moveSpeedSetting,
            in RunSpeedSettingComponent runSpeedSetting,
            in TurnSpeedSettingComponent turnSpeedSetting,
            in BodyShapeSettingComponent bodyShapeSetting,
            in WalkableGroundSettingComponent walkableGroundSetting,
            in FallSettingComponent fallSetting,
            in LandingSettingComponent landingSetting,
            in RunSlopeSettingComponent runSlopeSetting,
            in SlopeStrideSettingComponent slopeStrideSetting,
            in AttackComboSettingComponent attackComboSetting,
            in AttackMoveSettingComponent attackMoveSetting,
            in ModelSettingComponent modelSetting)
        {
            return new EntityTemplate
            {
                position = new PositionComponent { previous = position, current = position },
                velocity = new VelocityComponent(),
                facing = new FacingComponent { previousYaw = yaw, currentYaw = yaw },
                moveSpeedSetting = moveSpeedSetting,
                runSpeedSetting = runSpeedSetting,
                run = new RunComponent(),
                turnSpeedSetting = turnSpeedSetting,
                bodyShapeSetting = bodyShapeSetting,
                walkableGroundSetting = walkableGroundSetting,
                fallSetting = fallSetting,
                fall = new FallComponent(),
                landingSetting = landingSetting,
                runSlopeSetting = runSlopeSetting,
                slope = new SlopeComponent(),
                slopeStrideSetting = slopeStrideSetting,
                strideScale = new StrideScaleComponent { value = 1f },
                moveLock = new MoveLockComponent(),
                attackComboSetting = attackComboSetting,
                attackMoveSetting = attackMoveSetting,
                attack = new AttackComponent { stepIndex = -1 },
                inputReceiver = new InputReceiverComponent(),
                modelSetting = modelSetting
            };
        }
    }
}
