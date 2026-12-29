using NUnit.Framework;
using AdventuresOfInertia.Core;
using AdventuresOfInertia.Player;

namespace AdventuresOfInertia.Tests.EditMode
{
    public class StateMachineTests
    {
        private sealed class SpyState : IState
        {
            public int EnterCount;
            public int ExitCount;
            public int TickCount;
            public int FixedTickCount;

            public void Enter() => EnterCount++;
            public void Tick(float deltaTime) => TickCount++;
            public void FixedTick(float fixedDeltaTime) => FixedTickCount++;
            public void Exit() => ExitCount++;
        }

        [Test]
        public void ChangeState_CallsExitOnPreviousAndEnterOnNext()
        {
            var sm = new StateMachine();
            var a = new SpyState();
            var b = new SpyState();

            sm.Initialize(a);
            sm.Tick(0.016f);
            sm.ChangeState(b);
            sm.FixedTick(0.02f);

            Assert.AreEqual(1, a.EnterCount);
            Assert.AreEqual(1, a.ExitCount);
            Assert.AreEqual(1, a.TickCount);
            Assert.AreEqual(1, b.EnterCount);
            Assert.AreEqual(1, b.FixedTickCount);
            Assert.AreSame(b, sm.CurrentState);
        }

        [Test]
        public void JumpMath_DerivesConsistentGravityAndLaunchSpeed()
        {
            float height = 3.2f;
            float apex = 0.36f;
            float g = PlayerController.ComputeGravity(height, apex);
            float v0 = PlayerController.ComputeLaunchSpeed(height, apex);
            float computedHeight = (v0 * v0) / (2f * g);

            Assert.AreEqual(height, computedHeight, 0.001f);
        }
    }
}
