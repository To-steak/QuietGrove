using QuietGrove.Components;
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

            // 눌렸다는 표시는 AttackSystem이 처리할 때까지 지우지 않는다
            if (_inputActions.General.Attack.WasPressedThisFrame())
            {
                _attackCommand.isPressed = true;
            }

            _attackCommand.aimPoint = FindAimPoint(_inputActions.General.Aim.ReadValue<Vector2>(), _attackCommand.aimPoint);
        }

        // 카메라에서 마우스 쪽으로 쏜 선이 플레이어 발 높이의 수평면과 만나는 점. 만나지 않으면 이전 점을 그대로 쓴다
        private Vector2 FindAimPoint(Vector2 screenPosition, Vector2 previousAimPoint)
        {
            if (_storage.inputReceivers.Count == 0
                || !_storage.positions.TryGetIndex(_storage.inputReceivers.GetEntity(0), out int positionIndex))
            {
                return previousAimPoint;
            }

            ref readonly PositionComponent position = ref _storage.positions.GetValue(positionIndex);
            Plane ground = new Plane(Vector3.up, position.current);
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            if (!ground.Raycast(ray, out float distance))
            {
                return previousAimPoint;
            }

            Vector3 point = ray.GetPoint(distance);
            return new Vector2(point.x, point.z);
        }
    }
}
