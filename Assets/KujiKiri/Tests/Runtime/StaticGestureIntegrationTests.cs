using System.Collections.Generic;
using NUnit.Framework;

namespace KujiKiri.Tests
{
    public class StaticGestureIntegrationTests
    {
        private const int InputDim = HandSnapshot.FeatureDim; // 182
        private const int Hidden1 = 32;
        private const int Hidden2 = 16;
        private const int DetectFrames = 3;
        private const int ReleaseFrames = 2;
        private const int CooldownFrames = 2;
        private const float DeltaTime = 1f / 60f;

        private MlpModel _model;
        private StaticGestureRecognizer _recognizer;
        private GestureStateMachine _stateMachine;
        private List<GestureLabel> _labels;

        [SetUp]
        public void SetUp()
        {
            _labels = new List<GestureLabel>
            {
                new GestureLabel("Rin"),
                new GestureLabel("Pyo"),
                new GestureLabel("Toh")
            };

            // Build model with 3 gesture classes and random weights
            _model = new MlpModel(InputDim, Hidden1, Hidden2, _labels);
            _model.Initialize(seed: 42);

            // Low threshold and no smoothing so any prediction passes through
            _recognizer = new StaticGestureRecognizer(_model, confidenceThreshold: 0f, smoothingFactor: 1f);
            _stateMachine = new GestureStateMachine(DetectFrames, ReleaseFrames, CooldownFrames);
        }

        // -- Helpers --

        /// <summary>
        /// Feeds a snapshot through the recognizer and forwards the result to the state machine.
        /// Returns the recognition result (null if below threshold).
        /// </summary>
        private GestureRecognitionResult? PumpPipeline(HandSnapshot snapshot, bool isLeftHand = false)
        {
            var result = _recognizer.Update(snapshot, isLeftHand);

            string label = result.HasValue ? result.Value.Label.Name : null;
            float confidence = result.HasValue ? result.Value.Confidence : 0f;
            _stateMachine.Update(label, confidence, DeltaTime);

            return result;
        }

        // -- Tests --

        [Test]
        public void Pipeline_RecognizerAlwaysReturnsResult_WhenThresholdIsZero()
        {
            // With confidence threshold 0 and smoothing factor 1, every snapshot
            // should produce a non-null result because softmax always sums to 1.
            var snapshot = new HandSnapshot();
            var result = _recognizer.Update(snapshot, isLeftHand: false);

            Assert.IsTrue(result.HasValue, "Recognizer should return a result when threshold is 0");
            Assert.IsTrue(result.Value.Confidence > 0f, "Confidence should be positive");
            Assert.IsTrue(result.Value.Label.IsValid, "Label should be valid");
        }

        [Test]
        public void Pipeline_ConsistentInput_TransitionsToHolding()
        {
            // Feed the same snapshot repeatedly through the full pipeline.
            // With deterministic weights and identical input, the model always
            // picks the same class, so the state machine should detect it.
            var snapshot = new HandSnapshot();

            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }

            Assert.AreEqual(GestureState.Holding, _stateMachine.CurrentState,
                "State machine should transition to Holding after enough consistent frames");
            Assert.IsNotNull(_stateMachine.CurrentLabel,
                "CurrentLabel should be set during Holding state");
        }

        [Test]
        public void Pipeline_OnStartedFires_AfterDetectFrames()
        {
            HandGestureEventData? startedData = null;
            _stateMachine.OnStarted += data => startedData = data;

            var snapshot = new HandSnapshot();

            // Feed frames; OnStarted should fire on the detect-th frame
            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }

            Assert.IsTrue(startedData.HasValue, "OnStarted should have fired");
            Assert.IsNotNull(startedData.Value.Label, "Event data should carry a label");
            Assert.Greater(startedData.Value.Confidence, 0f, "Event data should carry confidence");
        }

        [Test]
        public void Pipeline_OnHoldingFires_WhileHolding()
        {
            int holdingCount = 0;
            _stateMachine.OnHolding += _ => holdingCount++;

            var snapshot = new HandSnapshot();

            // Reach Holding state
            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }

            // Feed additional frames while holding
            PumpPipeline(snapshot);
            PumpPipeline(snapshot);

            Assert.AreEqual(2, holdingCount,
                "OnHolding should fire once per frame while in Holding state");
        }

        [Test]
        public void Pipeline_OnEndedFires_AfterSignalLost()
        {
            HandGestureEventData? endedData = null;
            _stateMachine.OnEnded += data => endedData = data;

            var snapshot = new HandSnapshot();

            // Reach Holding state via recognizer pipeline
            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }
            Assert.AreEqual(GestureState.Holding, _stateMachine.CurrentState);

            // Simulate signal loss by feeding null directly to state machine
            // (as if recognizer returned null because of high threshold)
            for (int i = 0; i < ReleaseFrames; i++)
            {
                _stateMachine.Update(null, 0f, DeltaTime);
            }

            Assert.IsTrue(endedData.HasValue, "OnEnded should have fired");
            Assert.AreEqual(GestureState.Cooldown, _stateMachine.CurrentState,
                "State machine should be in Cooldown after ending");
        }

        [Test]
        public void Pipeline_ModelLabelsMatchRecognizerOutput()
        {
            // Verify that the label returned by the recognizer is one of the
            // labels we defined on the model.
            var snapshot = new HandSnapshot();
            var result = _recognizer.Update(snapshot, isLeftHand: false);

            Assert.IsTrue(result.HasValue);
            Assert.Contains(result.Value.Label, _labels,
                "Recognized label should be one of the model's known labels");
        }

        [Test]
        public void Pipeline_DeterministicModel_ProducesSameLabel()
        {
            // Two models initialized with the same seed should produce identical results.
            var model2 = new MlpModel(InputDim, Hidden1, Hidden2, _labels);
            model2.Initialize(seed: 42);
            var recognizer2 = new StaticGestureRecognizer(model2, confidenceThreshold: 0f, smoothingFactor: 1f);

            var snapshot = new HandSnapshot();

            var result1 = _recognizer.Update(snapshot, isLeftHand: false);
            var result2 = recognizer2.Update(snapshot, isLeftHand: false);

            Assert.IsTrue(result1.HasValue && result2.HasValue);
            Assert.AreEqual(result1.Value.Label, result2.Value.Label,
                "Same seed should produce identical label");
            Assert.AreEqual(result1.Value.Confidence, result2.Value.Confidence, 1e-6f,
                "Same seed should produce identical confidence");
        }

        [Test]
        public void Pipeline_HoldDurationAccumulates()
        {
            var snapshot = new HandSnapshot();

            // Reach Holding state
            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }

            int extraFrames = 5;
            for (int i = 0; i < extraFrames; i++)
            {
                PumpPipeline(snapshot);
            }

            float expectedDuration = extraFrames * DeltaTime;
            Assert.AreEqual(expectedDuration, _stateMachine.HoldDuration, 1e-4f,
                "Hold duration should accumulate delta time for each holding frame");
        }

        [Test]
        public void Pipeline_FullLifecycle_NoneToHoldingToCooldown()
        {
            // Verify the complete lifecycle: None -> Detecting -> Holding -> Cooldown -> None
            var snapshot = new HandSnapshot();

            // 1. Starts at None
            Assert.AreEqual(GestureState.None, _stateMachine.CurrentState);

            // 2. First frame -> Detecting
            PumpPipeline(snapshot);
            Assert.AreEqual(GestureState.Detecting, _stateMachine.CurrentState);

            // 3. Enough frames -> Holding
            for (int i = 1; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }
            Assert.AreEqual(GestureState.Holding, _stateMachine.CurrentState);

            // 4. Lose signal -> Cooldown
            for (int i = 0; i < ReleaseFrames; i++)
            {
                _stateMachine.Update(null, 0f, DeltaTime);
            }
            Assert.AreEqual(GestureState.Cooldown, _stateMachine.CurrentState);

            // 5. Wait out cooldown -> None
            for (int i = 0; i < CooldownFrames; i++)
            {
                _stateMachine.Update(null, 0f, DeltaTime);
            }
            Assert.AreEqual(GestureState.None, _stateMachine.CurrentState);
        }

        [Test]
        public void Pipeline_IsLeftHandFlag_PropagatesThrough()
        {
            HandGestureEventData? startedData = null;
            _stateMachine.OnStarted += data => startedData = data;
            _stateMachine.SetIsLeftHand(true);

            var snapshot = new HandSnapshot();

            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot, isLeftHand: true);
            }

            Assert.IsTrue(startedData.HasValue);
            Assert.IsTrue(startedData.Value.IsLeftHand,
                "IsLeftHand flag should propagate through the state machine event");
        }

        [Test]
        public void Pipeline_ResetClearsBothComponents()
        {
            var snapshot = new HandSnapshot();

            // Drive into Holding state
            for (int i = 0; i < DetectFrames; i++)
            {
                PumpPipeline(snapshot);
            }
            Assert.AreEqual(GestureState.Holding, _stateMachine.CurrentState);

            // Reset both
            _recognizer.Reset();
            _stateMachine.Reset();

            Assert.AreEqual(GestureState.None, _stateMachine.CurrentState);
            Assert.IsNull(_stateMachine.CurrentLabel);
            Assert.AreEqual(0f, _stateMachine.HoldDuration);
        }
    }
}
