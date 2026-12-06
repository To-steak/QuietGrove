using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Utilities;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 클립의 판정 프레임과 길이가 콤보 한 단의 틱으로 바뀌는지 확인한다.
    /// </summary>
    public class ComboStepUtilityTests
    {
        private const float FRAME_RATE = 60f;
        private const float TICK_SECONDS = 0.02f;

        /// <summary>
        /// 60fps 클립의 12프레임은 0.2초라 10틱에 판정하고, 1초 클립은 50틱에 끝난다.
        /// </summary>
        [Test]
        public void HitFrameBecomesTicks()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 0, 0, TICK_SECONDS);

            Assert.That(step.hitTicks, Is.EqualTo(10));
            Assert.That(step.endTicks, Is.EqualTo(50));
        }

        /// <summary>
        /// 틱에 딱 맞지 않는 때는 가장 가까운 틱으로 반올림한다. slash1은 0.583초라 29틱에 끝나고, 17프레임은 0.283초라 14틱이다.
        /// </summary>
        [Test]
        public void RoundsToNearestTick()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(0.5833333f, FRAME_RATE, 17, 0, 0, TICK_SECONDS);

            Assert.That(step.endTicks, Is.EqualTo(29));
            Assert.That(step.hitTicks, Is.EqualTo(14));
        }

        /// <summary>
        /// 판정 프레임이 클립 끝이거나 그보다 뒤여도 판정 틱은 끝나는 틱 앞에 둔다. 끝나는 틱에는 공격이 이미 끝나 판정할 수 없다.
        /// </summary>
        [Test]
        public void HitIsBeforeEnd()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 90, 0, 0, TICK_SECONDS);

            Assert.That(step.hitTicks, Is.EqualTo(step.endTicks - 1));
        }

        /// <summary>
        /// 다음 단 입력 프레임이 0이면 판정 다음 틱부터 입력이 열린다.
        /// </summary>
        [Test]
        public void ZeroNextStepInputFrameOpensAfterHit()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 0, 0, TICK_SECONDS);

            Assert.That(step.nextStepInputTicks, Is.EqualTo(step.hitTicks + 1));
        }

        /// <summary>
        /// 다음 단 입력 프레임도 틱으로 바꾼다. 60fps의 30프레임은 0.5초라 25틱이다.
        /// </summary>
        [Test]
        public void NextStepInputFrameBecomesTicks()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 0, 30, TICK_SECONDS);

            Assert.That(step.nextStepInputTicks, Is.EqualTo(25));
        }

        /// <summary>
        /// 다음 단 입력 프레임이 판정보다 앞이면 판정 다음 틱부터 열린다. 판정 전에 다음 단으로 넘어가면 판정이 빠진다.
        /// </summary>
        [Test]
        public void NextStepInputIsAfterHit()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 30, 0, 12, TICK_SECONDS);

            Assert.That(step.nextStepInputTicks, Is.EqualTo(step.hitTicks + 1));
        }

        /// <summary>
        /// 다음 단 입력 프레임이 클립 끝보다 뒤여도 입력은 끝나는 틱 앞에 열린다. 끝나는 틱에는 공격이 이미 끝나 다음 단으로 이어질 수 없다.
        /// </summary>
        [Test]
        public void NextStepInputIsBeforeEnd()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 0, 90, TICK_SECONDS);

            Assert.That(step.nextStepInputTicks, Is.LessThan(step.endTicks),
                $"다음 단 입력이 {step.nextStepInputTicks}틱에 열리는데 공격이 {step.endTicks}틱에 끝나, 다음 단으로 이어지는 틱이 없다");
        }

        /// <summary>
        /// 기억 시작 프레임이 0이면 단을 시작한 틱부터 누른 입력을 기억한다.
        /// </summary>
        [Test]
        public void ZeroBufferFrameBuffersFromStart()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 0, 30, TICK_SECONDS);

            Assert.That(step.bufferTicks, Is.EqualTo(0));
        }

        /// <summary>
        /// 기억 시작 프레임도 틱으로 바꾼다. 60fps의 18프레임은 0.3초라 15틱이다.
        /// </summary>
        [Test]
        public void BufferFrameBecomesTicks()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 18, 30, TICK_SECONDS);

            Assert.That(step.bufferTicks, Is.EqualTo(15));
        }

        /// <summary>
        /// 기억 시작 프레임이 다음 단 입력이 열리는 프레임보다 뒤면 열리는 틱으로 줄인다. 열린 뒤에는 누르는 대로 이어지므로 기억할 일이 없다.
        /// </summary>
        [Test]
        public void BufferIsNotAfterNextStepInput()
        {
            ComboStepEntry step = ComboStepUtility.CreateStep(1f, FRAME_RATE, 12, 40, 30, TICK_SECONDS);

            Assert.That(step.bufferTicks, Is.EqualTo(step.nextStepInputTicks));
        }
    }
}
