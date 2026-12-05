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
        // 허벅지와 정강이 사이 각의 사인이 이보다 작으면 곧게 펴진 것으로 본다
        private const float STRAIGHT_SINE = 0.001f;

        /// <summary>
        /// 무릎을 굽히거나 펴서 허벅지에서 발목까지의 거리를 맞추고, 허벅지를 돌려 발목을 목표 쪽에 놓는다.
        /// 무릎은 지금 굽은 쪽으로 굽고, 닿을 수 없는 목표면 그쪽으로 다리를 편다. 허벅지 위치와 발목의 월드 회전은 그대로 둔다.
        /// </summary>
        /// <param name="upperLeg">허벅지 본. 무릎 본의 부모여야 한다</param>
        /// <param name="lowerLeg">무릎 본. 발목 본의 부모여야 한다</param>
        /// <param name="foot">발목 본</param>
        /// <param name="target">발목을 놓을 월드 위치 (m)</param>
        /// <param name="kneeForward">다리가 곧게 펴져 있을 때 무릎이 나갈 월드 방향</param>
        public static void Bend(Transform upperLeg, Transform lowerLeg, Transform foot, Vector3 target, Vector3 kneeForward)
        {
            Quaternion footRotation = foot.rotation;
            Vector3 hipPosition = upperLeg.position;
            Vector3 kneeToHip = hipPosition - lowerLeg.position;
            Vector3 kneeToAnkle = foot.position - lowerLeg.position;
            float upperLength = kneeToHip.magnitude;
            float lowerLength = kneeToAnkle.magnitude;
            if (upperLength < MINIMUM_DISTANCE || lowerLength < MINIMUM_DISTANCE)
            {
                return;
            }

            // 이 축으로 양의 각도만큼 돌리면 무릎이 펴진다
            Vector3 bendAxis = Vector3.Cross(kneeToHip, kneeToAnkle);
            float straightCrossLength = STRAIGHT_SINE * upperLength * lowerLength;
            if (bendAxis.sqrMagnitude < straightCrossLength * straightCrossLength)
            {
                bendAxis = Vector3.Cross(kneeToHip, -kneeForward);
            }

            float reach = Mathf.Clamp(
                Vector3.Distance(hipPosition, target),
                Mathf.Abs(upperLength - lowerLength) + MINIMUM_DISTANCE,
                (upperLength + lowerLength) * MAXIMUM_STRETCH);
            float kneeCosine = (upperLength * upperLength + lowerLength * lowerLength - reach * reach) / (2f * upperLength * lowerLength);
            float kneeDegrees = Mathf.Acos(Mathf.Clamp(kneeCosine, -1f, 1f)) * Mathf.Rad2Deg;
            lowerLeg.rotation = Quaternion.AngleAxis(kneeDegrees - Vector3.Angle(kneeToHip, kneeToAnkle), bendAxis.normalized) * lowerLeg.rotation;

            Vector3 hipToTarget = target - hipPosition;
            if (hipToTarget.sqrMagnitude >= MINIMUM_DISTANCE * MINIMUM_DISTANCE)
            {
                upperLeg.rotation = Quaternion.FromToRotation(foot.position - hipPosition, hipToTarget) * upperLeg.rotation;
            }

            foot.rotation = footRotation;
        }
    }
}
