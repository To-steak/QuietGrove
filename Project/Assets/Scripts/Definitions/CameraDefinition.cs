using QuietGrove.Components;
using UnityEngine;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// 카메라의 수치.
    /// </summary>
    [CreateAssetMenu(fileName = "CameraDefinition", menuName = "QuietGrove/Camera Definition")]
    public class CameraDefinition : ScriptableObject
    {
        // 회전 입력을 누르고 있을 때의 회전 속도
        public TurnSpeedSettingComponent turnSpeed = new TurnSpeedSettingComponent { degreesPerSecond = 120f };
    }
}
