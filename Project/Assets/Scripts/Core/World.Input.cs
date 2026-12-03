using UnityEngine;

namespace QuietGrove.Core
{
    public partial class World
    {
        /// <summary>
        /// 입력을 읽어 명령으로 바꾼다. App이 Update에서 부른다.
        /// </summary>
        public void ReadInput()
        {
            Vector2 input = _inputActions.General.Move.ReadValue<Vector2>();

            // 카메라가 기울어져 있어도 속도가 줄지 않게, 카메라의 Y축 회전만 쓴다
            Quaternion cameraYaw = Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f);
            Vector3 direction = cameraYaw * new Vector3(input.x, 0f, input.y);
            _moveCommand.direction = new Vector2(direction.x, direction.z);
            _moveCommand.isRunHeld = _inputActions.General.Run.IsPressed();

            _cameraTurnCommand.direction = _inputActions.General.CameraTurn.ReadValue<float>();
        }
    }
}
