using NUnit.Framework;
using QuietGrove.Presentation.Animation;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 허벅지·무릎·발목 세 본을 돌려 발목이 목표에 닿는지 확인한다.
    /// </summary>
    public class LegBendUtilityTests
    {
        private Transform _upperLeg;
        private Transform _lowerLeg;
        private Transform _foot;
        // 허벅지와 정강이 길이의 합 (m). 무릎이 앞(+Z)으로 조금 굽은 자세다
        private static readonly float LEG_LENGTH = 2f * Mathf.Sqrt(0.5f * 0.5f + 0.05f * 0.05f);
        private const float TOLERANCE = 0.0001f;

        /// <summary>
        /// 허벅지 (0, 1, 0), 무릎 (0, 0.5, 0.05), 발목 (0, 0, 0)인 다리를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _upperLeg = new GameObject("UpperLeg").transform;
            _upperLeg.position = new Vector3(0f, 1f, 0f);
            _lowerLeg = new GameObject("LowerLeg").transform;
            _lowerLeg.SetParent(_upperLeg, false);
            _lowerLeg.localPosition = new Vector3(0f, -0.5f, 0.05f);
            _foot = new GameObject("Foot").transform;
            _foot.SetParent(_lowerLeg, false);
            _foot.localPosition = new Vector3(0f, -0.5f, -0.05f);
        }

        /// <summary>
        /// 만든 오브젝트를 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_upperLeg.gameObject);
        }

        /// <summary>
        /// 닿을 수 있는 목표면 발목이 목표에 놓인다.
        /// </summary>
        [Test]
        public void FootReachesTarget()
        {
            Vector3 target = new Vector3(0.05f, 0.15f, 0.1f);

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, target, Vector3.forward);

            Assert.That(Vector3.Distance(_foot.position, target), Is.LessThan(TOLERANCE));
        }

        /// <summary>
        /// 허벅지 위치와 두 본의 길이는 바뀌지 않는다.
        /// </summary>
        [Test]
        public void KeepsBoneLengths()
        {
            Vector3 upperPosition = _upperLeg.position;
            float upperLength = Vector3.Distance(_upperLeg.position, _lowerLeg.position);
            float lowerLength = Vector3.Distance(_lowerLeg.position, _foot.position);

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, new Vector3(0f, 0.2f, 0f), Vector3.forward);

            Assert.That(Vector3.Distance(_upperLeg.position, upperPosition), Is.LessThan(TOLERANCE));
            Assert.That(Vector3.Distance(_upperLeg.position, _lowerLeg.position), Is.EqualTo(upperLength).Within(TOLERANCE));
            Assert.That(Vector3.Distance(_lowerLeg.position, _foot.position), Is.EqualTo(lowerLength).Within(TOLERANCE));
        }

        /// <summary>
        /// 발목의 월드 회전은 굽히기 전 그대로다.
        /// </summary>
        [Test]
        public void KeepsFootWorldRotation()
        {
            _foot.rotation = Quaternion.Euler(10f, 20f, 30f);
            Quaternion footRotation = _foot.rotation;

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, new Vector3(0f, 0.2f, 0f), Vector3.forward);

            Assert.That(Quaternion.Angle(_foot.rotation, footRotation), Is.LessThan(0.01f));
        }

        /// <summary>
        /// 더 굽혀도 무릎은 원래 굽은 쪽(앞)으로 나온다.
        /// </summary>
        [Test]
        public void KneeBendsOnSameSide()
        {
            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, new Vector3(0f, 0.3f, 0f), Vector3.forward);

            Assert.That(_lowerLeg.position.z, Is.GreaterThan(0.05f));
        }

        /// <summary>
        /// 곧게 편 다리는 무릎 앞 방향으로 굽는다.
        /// </summary>
        [Test]
        public void StraightLegBendsTowardKneeForward()
        {
            _lowerLeg.localPosition = new Vector3(0f, -0.5f, 0f);
            _foot.localPosition = new Vector3(0f, -0.5f, 0f);

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, new Vector3(0f, 0.2f, 0f), Vector3.forward);

            Assert.That(Vector3.Distance(_foot.position, new Vector3(0f, 0.2f, 0f)), Is.LessThan(TOLERANCE));
            Assert.That(_lowerLeg.position.z, Is.GreaterThan(0.01f));
        }

        /// <summary>
        /// 거의 펴진 다리의 무릎이 애니메이션에서 살짝 뒤로 젖혀져 있어도, 더 굽힐 때는 무릎이 앞으로 나온다.
        /// </summary>
        [Test]
        public void HyperextendedKneeBendsForward()
        {
            _lowerLeg.localPosition = new Vector3(0f, -0.5f, -0.005f);
            _foot.localPosition = new Vector3(0f, -0.5f, 0.005f);
            Vector3 target = new Vector3(0f, 0.3f, 0f);

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, target, Vector3.forward);

            Assert.That(Vector3.Distance(_foot.position, target), Is.LessThan(TOLERANCE));
            Assert.That(_lowerLeg.position.z, Is.GreaterThan(0.1f), "살짝 뒤로 젖혀진 무릎이 뒤로 꺾였다");
        }

        /// <summary>
        /// 거의 펴진 다리의 무릎이 애니메이션에서 살짝 옆으로 굽어 있어도, 더 굽힐 때는 무릎이 주로 앞으로 나온다.
        /// </summary>
        [Test]
        public void SidewaysBentKneeBendsForward()
        {
            _lowerLeg.localPosition = new Vector3(0.005f, -0.5f, 0f);
            _foot.localPosition = new Vector3(-0.005f, -0.5f, 0f);
            Vector3 target = new Vector3(0f, 0.3f, 0f);

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, target, Vector3.forward);

            Assert.That(Vector3.Distance(_foot.position, target), Is.LessThan(TOLERANCE));
            Assert.That(
                _lowerLeg.position.z,
                Is.GreaterThan(Mathf.Abs(_lowerLeg.position.x) * 2f),
                "살짝 옆으로 굽은 무릎이 앞이 아니라 옆으로 꺾였다");
        }

        /// <summary>
        /// 닿을 수 없는 목표면 다리를 펴서 목표 쪽으로 뻗는다.
        /// </summary>
        [Test]
        public void StretchesTowardUnreachableTarget()
        {
            Vector3 target = new Vector3(0f, -1f, 0f);

            LegBendUtility.Bend(_upperLeg, _lowerLeg, _foot, target, Vector3.forward);

            Vector3 direction = (target - _upperLeg.position).normalized;
            Vector3 footDirection = (_foot.position - _upperLeg.position).normalized;
            Assert.That(Vector3.Angle(footDirection, direction), Is.LessThan(0.1f));
            Assert.That(Vector3.Distance(_foot.position, _upperLeg.position), Is.EqualTo(LEG_LENGTH).Within(0.01f));
        }
    }
}
