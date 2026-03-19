using NUnit.Framework;

namespace KujiKiri.Tests
{
    public class GestureStateMachineTests
    {
        private GestureStateMachine _sm;

        [SetUp]
        public void SetUp()
        {
            _sm = new GestureStateMachine(
                detectFrames: 3,
                releaseFrames: 4,
                cooldownFrames: 5
            );
        }

        [Test]
        public void InitialState_IsNone()
        {
            Assert.AreEqual(GestureState.None, _sm.CurrentState);
            Assert.IsNull(_sm.CurrentLabel);
        }

        [Test]
        public void SingleFrame_DoesNotTransitionToHolding()
        {
            _sm.Update("Rin", 0.9f);
            Assert.AreEqual(GestureState.Detecting, _sm.CurrentState);
        }

        [Test]
        public void DetectFrames_TransitionsToHolding()
        {
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);

            Assert.AreEqual(GestureState.Holding, _sm.CurrentState);
            Assert.AreEqual("Rin", _sm.CurrentLabel);
        }

        [Test]
        public void LostDuringDetecting_ResetsToNone()
        {
            _sm.Update("Rin", 0.9f);
            _sm.Update(null, 0f);

            Assert.AreEqual(GestureState.None, _sm.CurrentState);
        }

        [Test]
        public void LabelChangeDuringDetecting_Resets()
        {
            _sm.Update("Rin", 0.9f);
            _sm.Update("Rin", 0.9f);
            _sm.Update("Pyo", 0.9f);

            Assert.AreEqual(GestureState.Detecting, _sm.CurrentState);
            Assert.AreEqual("Pyo", _sm.CurrentLabel);
        }

        [Test]
        public void ReleaseFrames_TransitionsToReleased()
        {
            // Enter Holding
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);
            Assert.AreEqual(GestureState.Holding, _sm.CurrentState);

            // Lose signal for releaseFrames
            for (int i = 0; i < 4; i++)
                _sm.Update(null, 0f);

            Assert.AreEqual(GestureState.Cooldown, _sm.CurrentState);
        }

        [Test]
        public void HoldingRecovers_WhenSignalReturnsBeforeReleaseFrames()
        {
            // Enter Holding
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);

            // Lose for less than releaseFrames
            _sm.Update(null, 0f);
            _sm.Update(null, 0f);
            _sm.Update("Rin", 0.9f);

            Assert.AreEqual(GestureState.Holding, _sm.CurrentState);
        }

        [Test]
        public void Cooldown_BlocksSameGesture()
        {
            // Enter Holding then Released
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);
            for (int i = 0; i < 4; i++)
                _sm.Update(null, 0f);

            // Now in Cooldown, try same gesture
            _sm.Update("Rin", 0.9f);
            Assert.AreEqual(GestureState.Cooldown, _sm.CurrentState);
        }

        [Test]
        public void Cooldown_AllowsDifferentGesture()
        {
            // Enter Holding then Released
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);
            for (int i = 0; i < 4; i++)
                _sm.Update(null, 0f);

            // Now in Cooldown, try different gesture
            _sm.Update("Pyo", 0.9f);
            Assert.AreEqual(GestureState.Detecting, _sm.CurrentState);
        }

        [Test]
        public void Cooldown_ExpiresAfterFrames()
        {
            // Enter Holding then Released
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);
            for (int i = 0; i < 4; i++)
                _sm.Update(null, 0f);

            // Wait out cooldown
            for (int i = 0; i < 5; i++)
                _sm.Update(null, 0f);

            Assert.AreEqual(GestureState.None, _sm.CurrentState);
        }

        [Test]
        public void Cooldown_SameGestureAllowedAfterExpiry()
        {
            // Enter Holding then Released
            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f);
            for (int i = 0; i < 4; i++)
                _sm.Update(null, 0f);

            // Wait out cooldown
            for (int i = 0; i < 5; i++)
                _sm.Update(null, 0f);

            // Same gesture now allowed
            _sm.Update("Rin", 0.9f);
            Assert.AreEqual(GestureState.Detecting, _sm.CurrentState);
        }

        [Test]
        public void Duration_TracksHoldingTime()
        {
            float dt = 1f / 60f;

            for (int i = 0; i < 3; i++)
                _sm.Update("Rin", 0.9f, dt);

            // Now Holding, accumulate duration
            _sm.Update("Rin", 0.9f, dt);
            _sm.Update("Rin", 0.9f, dt);

            Assert.Greater(_sm.HoldDuration, 0f);
        }

        [Test]
        public void Events_FireAtCorrectTransitions()
        {
            bool started = false;
            bool holding = false;
            bool ended = false;

            _sm.OnStarted += (data) => started = true;
            _sm.OnHolding += (data) => holding = true;
            _sm.OnEnded += (data) => ended = true;

            // Detecting phase
            _sm.Update("Rin", 0.9f);
            _sm.Update("Rin", 0.9f);
            Assert.IsFalse(started);

            // Enter Holding -> fires Started
            _sm.Update("Rin", 0.9f);
            Assert.IsTrue(started);

            // Holding frame -> fires Holding
            _sm.Update("Rin", 0.9f);
            Assert.IsTrue(holding);

            // Release -> fires Ended
            for (int i = 0; i < 4; i++)
                _sm.Update(null, 0f);
            Assert.IsTrue(ended);
        }
    }
}
