using UnityEngine;

namespace QuietGrove.Presentation.Animation
{
    /// <summary>
    /// 허벅지·무릎·발목 세 본을 돌려 발목을 목표 위치에 닿게 한다.
    /// </summary>
    public static class LegBendUtility
    {
        // 다리를 펴는 최대 비율. 끝까지 펴면 무릎이 휘는 방향을 잃는다
        private const float MAXIMUM_STRETCH = 0.9999f;
        // 이보다 짧은 거리는 0으로 본다 (m)
        private const float MINIMUM_DISTANCE = 0.00001f;
        // 애니메이션의 무릎 굽음에 더하는 앞쪽 굽음 (허벅지 길이에 대한 비율). 거의 펴진 다리가 살짝 옆이나 뒤로 굽어 있어도 무릎이 앞으로 굽게 한다
        private const float KNEE_FORWARD_BIAS = 0.1f;

        /// <summary>
        /// 무릎을 굽히거나 펴서 허벅지에서 발목까지의 거리를 맞추고, 허벅지를 돌려 발목을 목표 쪽에 놓는다.
        /// 무릎은 애니메이션에서 굽은 쪽에 앞쪽 굽음을 조금 더한 쪽으로 굽어서, 거의 펴진 다리도 앞으로 굽는다.
        /// 닿을 수 없는 목표면 그쪽으로 다리를 편다. 허벅지 위치와 발목의 월드 회전은 그대로 둔다.
        /// </summary>
        /// <param name="upperLeg">허벅지 본. 무릎 본의 부모여야 한다</param>
        /// <param name="lowerLeg">무릎 본. 발목 본의 부모여야 한다</param>
        /// <param name="foot">발목 본</param>
        /// <param name="target">발목을 놓을 월드 위치 (m)</param>
        /// <param name="kneeForward">무릎이 굽어 나가는 앞쪽 월드 방향</param>
        public static void Bend(Transform upperLeg, Transform lowerLeg, Transform foot, Vector3 target, Vector3 kneeForward)
        {
            Quaternion footRotation = foot.rotation;
            Vector3 hipPosition = upperLeg.position;
            Vector3 hipToKnee = lowerLeg.position - hipPosition;
            Vector3 hipToAnkle = foot.position - hipPosition;
            float upperLength = hipToKnee.magnitude;
            float lowerLength = Vector3.Distance(lowerLeg.position, foot.position);
            if (upperLength < MINIMUM_DISTANCE || lowerLength < MINIMUM_DISTANCE || hipToAnkle.sqrMagnitude < MINIMUM_DISTANCE * MINIMUM_DISTANCE)
            {
                return;
            }

            Vector3 hipToTarget = target - hipPosition;
            Vector3 reachDirection = hipToTarget.sqrMagnitude < MINIMUM_DISTANCE * MINIMUM_DISTANCE ? hipToAnkle.normalized : hipToTarget.normalized;
            // 허벅지-발목 선에서 무릎이 벗어난 쪽에 앞쪽 굽음을 더하고, 목표 쪽 선에 수직인 방향만 남긴다
            Vector3 animatedBend = Vector3.ProjectOnPlane(hipToKnee, hipToAnkle.normalized);
            Vector3 bendDirection = Vector3.ProjectOnPlane(animatedBend + kneeForward.normalized * (upperLength * KNEE_FORWARD_BIAS), reachDirection);
            if (bendDirection.sqrMagnitude < MINIMUM_DISTANCE * MINIMUM_DISTANCE)
            {
                return;
            }

            float reach = Mathf.Clamp(
                hipToTarget.magnitude,
                Mathf.Abs(upperLength - lowerLength) + MINIMUM_DISTANCE,
                (upperLength + lowerLength) * MAXIMUM_STRETCH);
            // 무릎에서 목표 쪽 선에 내린 수선이 닿는 곳까지 허벅지에서 잰 거리와, 그 선에서 무릎까지의 높이 (코사인 법칙)
            float kneeAlong = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2f * reach);
            float kneeHeight = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - kneeAlong * kneeAlong));
            Vector3 kneePosition = hipPosition + reachDirection * kneeAlong + bendDirection.normalized * kneeHeight;
            Vector3 anklePosition = hipPosition + reachDirection * reach;

            upperLeg.rotation = Quaternion.FromToRotation(hipToKnee, kneePosition - hipPosition) * upperLeg.rotation;
            lowerLeg.rotation = Quaternion.FromToRotation(foot.position - lowerLeg.position, anklePosition - lowerLeg.position) * lowerLeg.rotation;
            foot.rotation = footRotation;
        }
    }
}
