namespace QuietGrove.Components
{
    /// <summary>
    /// 이번 틱의 보폭 비율. 옮기는 거리에 곱하고, 화면은 같은 비율로 보폭을 줄여 걸음 빠르기를 평지와 같게 둔다.
    /// </summary>
    public struct StrideScaleComponent
    {
        // 평지 보폭에 대한 비율. 평지와 완만한 경사에서 1이고, 가파른 경사일수록 작다
        public float value;
    }
}
