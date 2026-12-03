using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 이동 잠금의 남은 틱이 줄어드는지 확인한다.
    /// </summary>
    public class MoveLockSystemTests
    {
        /// <summary>
        /// 틱마다 1씩 줄고, 0에서 멈춘다.
        /// </summary>
        [Test]
        public void CountsDownToZero()
        {
            EntityStorage storage = new EntityStorage();
            storage.CreateEntity(new EntityTemplate { moveLock = new MoveLockComponent { remainingTicks = 2 } });

            MoveLockSystem.Tick(storage.moveLocks);
            Assert.That(storage.moveLocks.values[0].remainingTicks, Is.EqualTo(1));

            MoveLockSystem.Tick(storage.moveLocks);
            MoveLockSystem.Tick(storage.moveLocks);
            Assert.That(storage.moveLocks.values[0].remainingTicks, Is.EqualTo(0));
        }
    }
}
