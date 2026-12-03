using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Presentation.ViewContexts;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 카메라 대상을 회전 입력대로 돌린다. 가속 없이 바로 돌고, 입력을 놓으면 바로 멈춘다.
    /// </summary>
    public static class CameraTargetTurnViewSystem
    {
        /// <summary>
        /// 카메라 대상을 월드 Y축으로 돌린다. 기울기와 위치는 바꾸지 않는다.
        /// </summary>
        /// <param name="cameraTurnCommand">카메라 회전 명령. 읽기만 한다</param>
        /// <param name="turnSpeed">카메라의 회전 속도 설정. 읽기만 한다</param>
        /// <param name="deltaTime">이전 프레임부터 흐른 시간 (초)</param>
        /// <param name="viewContext">화면 상태. 카메라 대상의 회전을 바꾼다</param>
        public static void Render(
            in CameraTurnCommand cameraTurnCommand,
            in TurnSpeedSettingComponent turnSpeed,
            float deltaTime,
            ViewContext viewContext)
        {
            float yaw = cameraTurnCommand.direction * turnSpeed.degreesPerSecond * deltaTime;
            viewContext.cameraTarget.Rotate(0f, yaw, 0f, Space.World);
        }
    }
}
