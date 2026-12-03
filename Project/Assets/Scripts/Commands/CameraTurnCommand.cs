namespace QuietGrove.Commands
{
    /// <summary>
    /// 지금 카메라 회전 입력. 칸 하나에 프레임마다 덮어쓴다.
    /// </summary>
    public struct CameraTurnCommand
    {
        // 도는 방향 (-1~1). 양수면 시야가 오른쪽으로, 음수면 왼쪽으로 돈다. 입력이 없으면 0이다
        public float direction;
    }
}
