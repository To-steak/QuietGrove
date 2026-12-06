using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 경사로 보폭 비율을 정하는지 확인한다.
    /// </summary>
    public class StrideScaleSystemTests
    {
        private EntityStorage _storage;
        private const float TOLERANCE = 0.001f;

        /// <summary>
        /// 10°부터 줄여 35°에서 0.6이 되는 엔티티 하나를 만든다. 보폭 비율은 아직 정해지지 않았다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                slope = new SlopeComponent(),
                slopeStrideSetting = new SlopeStrideSettingComponent
                {
                    shrinkStartSlopeDegrees = 10f, shrinkFullSlopeDegrees = 35f, minimumScale = 0.6f
                },
                strideScale = new StrideScaleComponent { value = -1f }
            });
        }

        /// <summary>
        /// 줄이기 시작하는 경사 이하에서는 1이다.
        /// </summary>
        /// <param name="slopeDegrees">가려는 방향의 경사 (도)</param>
        [TestCase(0f)]
        [TestCase(10f)]
        public void IsOneUpToShrinkStart(float slopeDegrees)
        {
            Tick(slopeDegrees);

            Assert.That(Scale(), Is.EqualTo(1f).Within(TOLERANCE));
        }

        /// <summary>
        /// 가장 많이 줄이는 경사 이상에서는 가장 작은 비율이다.
        /// </summary>
        /// <param name="slopeDegrees">가려는 방향의 경사 (도)</param>
        [TestCase(35f)]
        [TestCase(40f)]
        [TestCase(-35f)]
        public void IsMinimumFromShrinkFull(float slopeDegrees)
        {
            Tick(slopeDegrees);

            Assert.That(Scale(), Is.EqualTo(0.6f).Within(TOLERANCE));
        }

        /// <summary>
        /// 두 경사 사이에서는 경사에 비례해 줄인다. 22.5°는 10°와 35°의 가운데라 0.8이다.
        /// </summary>
        [Test]
        public void ShrinksInProportionBetweenSlopes()
        {
            Tick(22.5f);

            Assert.That(Scale(), Is.EqualTo(0.8f).Within(TOLERANCE));
        }

        private void Tick(float slopeDegrees)
        {
            _storage.slopes.values[0].degrees = slopeDegrees;
            StrideScaleSystem.Tick(_storage.slopes, _storage.slopeStrideSettings, _storage.strideScales);
        }

        private float Scale()
        {
            return _storage.strideScales.values[0].value;
        }
    }
}
