using QuietGrove.Components;

namespace QuietGrove.Entities
{
    /// <summary>
    /// 엔티티를 만들 때 넣을 컴포넌트 묶음. null인 컴포넌트는 갖지 않는다.
    /// </summary>
    public struct EntityTemplate
    {
        // 위치. null이면 없음
        public PositionComponent? position;
        // 속도. null이면 없음
        public VelocityComponent? velocity;
        // 바라보는 방향. null이면 없음
        public FacingComponent? facing;
        // 이동 속도 설정. null이면 없음
        public MoveSpeedSettingComponent? moveSpeedSetting;
        // 달리기 속도 설정. null이면 없음
        public RunSpeedSettingComponent? runSpeedSetting;
        // 달리는 상태. null이면 없음
        public RunComponent? run;
        // 회전 속도 설정. null이면 없음
        public TurnSpeedSettingComponent? turnSpeedSetting;
        // 몸 모양 설정. null이면 없음
        public BodyShapeSettingComponent? bodyShapeSetting;
        // 걸을 수 있는 땅 설정. null이면 없음
        public WalkableGroundSettingComponent? walkableGroundSetting;
        // 떨어지기 설정. null이면 없음
        public FallSettingComponent? fallSetting;
        // 떨어지기. null이면 없음
        public FallComponent? fall;
        // 착지 설정. null이면 없음
        public LandingSettingComponent? landingSetting;
        // 달리기 경사 설정. null이면 없음
        public RunSlopeSettingComponent? runSlopeSetting;
        // 경사. null이면 없음
        public SlopeComponent? slope;
        // 경사 보폭 설정. null이면 없음
        public SlopeStrideSettingComponent? slopeStrideSetting;
        // 보폭 비율. null이면 없음
        public StrideScaleComponent? strideScale;
        // 이동 잠금. null이면 없음
        public MoveLockComponent? moveLock;
        // 입력 받기. null이면 없음
        public InputReceiverComponent? inputReceiver;
        // 공격 콤보 설정. null이면 없음
        public AttackComboSettingComponent? attackComboSetting;
        // 공격 이동 설정. null이면 없음
        public AttackMoveSettingComponent? attackMoveSetting;
        // 공격 상태. null이면 없음
        public AttackComponent? attack;
        // 모델 설정. null이면 없음
        public ModelSettingComponent? modelSetting;
    }
}
