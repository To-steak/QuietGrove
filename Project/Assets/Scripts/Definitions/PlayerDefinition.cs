using QuietGrove.Components;
using UnityEngine;
using UnityEngine.Serialization;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// 입력으로 움직이는 캐릭터의 수치와 모델.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerDefinition", menuName = "QuietGrove/Player Definition")]
    public class PlayerDefinition : ScriptableObject
    {
        // 화면에 보여 줄 프리팹. 루트에 ModelView가 있어야 한다
        public GameObject modelPrefab;
        // 달리지 않을 때의 이동 속도
        public MoveSpeedSettingComponent moveSpeed = new MoveSpeedSettingComponent { metersPerSecond = 5f };
        // 달리기 속도
        public RunSpeedSettingComponent runSpeed = new RunSpeedSettingComponent { metersPerSecond = 6f };
        // 회전 속도
        public TurnSpeedSettingComponent turnSpeed = new TurnSpeedSettingComponent { degreesPerSecond = 720f };
        // 몸 모양
        public BodyShapeSettingComponent bodyShape = new BodyShapeSettingComponent { radius = 0.3f, height = 1.5f };
        [FormerlySerializedAs("groundFollow")]
        // 걸을 수 있는 땅
        public WalkableGroundSettingComponent walkableGround = new WalkableGroundSettingComponent { stepHeight = 0.3f, maximumSlopeDegrees = 45f };
        // 떨어지기
        public FallSettingComponent fall = new FallSettingComponent { acceleration = 20f, maximumSpeed = 30f, slideSpeed = 5f };
        // 착지
        public LandingSettingComponent landing = new LandingSettingComponent { minimumFallSpeed = 6f, moveLockTicks = 30 };
        // 가파른 경사에서 달리기를 막는 경사
        public RunSlopeSettingComponent runSlope = new RunSlopeSettingComponent { blockSlopeDegrees = 25f, releaseSlopeDegrees = 22f };
        // 경사에서 보폭과 이동 속도를 줄이는 정도
        public SlopeStrideSettingComponent slopeStride = new SlopeStrideSettingComponent
        {
            shrinkStartSlopeDegrees = 10f, shrinkFullSlopeDegrees = 35f, minimumScale = 0.6f
        };
        // 기본 공격 콤보의 단. 0번째가 첫 단이다
        public ComboStepClipEntry[] attackComboSteps = new ComboStepClipEntry[0];
        // 공격하는 동안의 이동
        public AttackMoveSettingComponent attackMove = new AttackMoveSettingComponent { speedScale = 0.7f };
    }
}
