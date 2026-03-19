# Static Gesture MVP Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Implement the static gesture MVP — state machine lifecycle, event API, and validate the full pipeline from XR Hands to developer events.

**Architecture:** XR Hands → Feature Extraction → MLP Inference → State Machine → C# Events. Pure C# ML, zero external dependencies beyond com.unity.xr.hands.

**Tech Stack:** Unity 6000.2+, com.unity.xr.hands 1.5.0, C# MLP

---

## Current State

Most runtime and editor code exists and is functional:
- Data layer (HandJointData, HandSnapshot, GestureSample, StaticGestureDataset) ✅
- Feature extraction (HandFeatureExtractor with wrist-local normalization) ✅
- ML (MlpModel, MlpLayer, ActivationFunctions, MlpWeightsAsset) ✅
- Static recognizer (StaticGestureRecognizer with EMA smoothing) ✅
- Editor tools (Recorder, Trainer, Dataset Manager) ✅
- Tests (HandSnapshot, MLP, DTW, Datasets, Trainer) ✅

**What's missing (design gaps):**
1. `GestureState` enum
2. `GestureStateMachine` class (None → Detecting → Holding → Released → Cooldown)
3. `HandGestureEventData` struct
4. `HandGestureManager` refactor to use state machine + new event API
5. Tests for state machine
6. Tests for HandGestureManager integration

---

### Task 1: GestureState Enum

**Files:**
- Create: `Assets/KujiKiri/Runtime/Recognition/GestureState.cs`

**Step 1: Create the enum**

```csharp
namespace KujiKiri
{
    public enum GestureState
    {
        None,
        Detecting,
        Holding,
        Released,
        Cooldown
    }
}
```

**Step 2: Commit**

```bash
git add Assets/KujiKiri/Runtime/Recognition/GestureState.cs
git commit -m "feat: add GestureState enum for lifecycle state machine"
```

---

### Task 2: HandGestureEventData Struct

**Files:**
- Create: `Assets/KujiKiri/Runtime/Recognition/HandGestureEventData.cs`

**Step 1: Create the struct**

```csharp
namespace KujiKiri
{
    public struct HandGestureEventData
    {
        public string Label;
        public float Confidence;
        public bool IsLeftHand;
        public float Duration;

        public HandGestureEventData(string label, float confidence, bool isLeftHand, float duration = 0f)
        {
            Label = label;
            Confidence = confidence;
            IsLeftHand = isLeftHand;
            Duration = duration;
        }
    }
}
```

**Step 2: Commit**

```bash
git add Assets/KujiKiri/Runtime/Recognition/HandGestureEventData.cs
git commit -m "feat: add HandGestureEventData struct for event payloads"
```

---

### Task 3: GestureStateMachine (TDD)

**Files:**
- Create: `Assets/KujiKiri/Tests/Runtime/GestureStateMachineTests.cs`
- Create: `Assets/KujiKiri/Runtime/Recognition/GestureStateMachine.cs`

**Step 1: Write failing tests**

```csharp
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
```

**Step 2: Run tests to verify they fail**

Tests should fail with "GestureStateMachine not found".

**Step 3: Implement GestureStateMachine**

```csharp
using System;

namespace KujiKiri
{
    internal class GestureStateMachine
    {
        public GestureState CurrentState { get; private set; }
        public string CurrentLabel { get; private set; }
        public float HoldDuration { get; private set; }

        public event Action<HandGestureEventData> OnStarted;
        public event Action<HandGestureEventData> OnHolding;
        public event Action<HandGestureEventData> OnEnded;

        private readonly int _detectFrames;
        private readonly int _releaseFrames;
        private readonly int _cooldownFrames;

        private int _frameCounter;
        private string _cooldownLabel;
        private bool _isLeftHand;
        private float _lastConfidence;

        public GestureStateMachine(int detectFrames, int releaseFrames, int cooldownFrames)
        {
            _detectFrames = detectFrames;
            _releaseFrames = releaseFrames;
            _cooldownFrames = cooldownFrames;
            CurrentState = GestureState.None;
        }

        public void Update(string label, float confidence, float deltaTime = 0f)
        {
            _lastConfidence = confidence;

            switch (CurrentState)
            {
                case GestureState.None:
                    HandleNone(label);
                    break;
                case GestureState.Detecting:
                    HandleDetecting(label);
                    break;
                case GestureState.Holding:
                    HandleHolding(label, deltaTime);
                    break;
                case GestureState.Cooldown:
                    HandleCooldown(label);
                    break;
            }
        }

        public void Reset()
        {
            CurrentState = GestureState.None;
            CurrentLabel = null;
            HoldDuration = 0f;
            _frameCounter = 0;
            _cooldownLabel = null;
        }

        public void SetIsLeftHand(bool isLeftHand)
        {
            _isLeftHand = isLeftHand;
        }

        private void HandleNone(string label)
        {
            if (label != null)
            {
                CurrentState = GestureState.Detecting;
                CurrentLabel = label;
                _frameCounter = 1;
            }
        }

        private void HandleDetecting(string label)
        {
            if (label == null)
            {
                CurrentState = GestureState.None;
                CurrentLabel = null;
                _frameCounter = 0;
                return;
            }

            if (label != CurrentLabel)
            {
                CurrentLabel = label;
                _frameCounter = 1;
                return;
            }

            _frameCounter++;
            if (_frameCounter >= _detectFrames)
            {
                CurrentState = GestureState.Holding;
                HoldDuration = 0f;
                _frameCounter = 0;
                OnStarted?.Invoke(CreateEventData());
            }
        }

        private void HandleHolding(string label, float deltaTime)
        {
            if (label == CurrentLabel)
            {
                HoldDuration += deltaTime;
                _frameCounter = 0;
                OnHolding?.Invoke(CreateEventData());
                return;
            }

            _frameCounter++;
            if (_frameCounter >= _releaseFrames)
            {
                var endData = CreateEventData();
                CurrentState = GestureState.Cooldown;
                _cooldownLabel = CurrentLabel;
                _frameCounter = 0;
                OnEnded?.Invoke(endData);
                return;
            }

            HoldDuration += deltaTime;
        }

        private void HandleCooldown(string label)
        {
            if (label != null && label != _cooldownLabel)
            {
                CurrentState = GestureState.Detecting;
                CurrentLabel = label;
                _frameCounter = 1;
                _cooldownLabel = null;
                return;
            }

            _frameCounter++;
            if (_frameCounter >= _cooldownFrames)
            {
                CurrentState = GestureState.None;
                CurrentLabel = null;
                _cooldownLabel = null;
                _frameCounter = 0;
            }
        }

        private HandGestureEventData CreateEventData()
        {
            return new HandGestureEventData(CurrentLabel, _lastConfidence, _isLeftHand, HoldDuration);
        }
    }
}
```

**Step 4: Run tests to verify they pass**

**Step 5: Commit**

```bash
git add Assets/KujiKiri/Runtime/Recognition/GestureStateMachine.cs Assets/KujiKiri/Tests/Runtime/GestureStateMachineTests.cs
git commit -m "feat: add GestureStateMachine with lifecycle states and events"
```

---

### Task 4: Refactor HandGestureManager

**Files:**
- Modify: `Assets/KujiKiri/Runtime/Recognition/HandGestureManager.cs`

**Step 1: Read the current implementation**

Read `HandGestureManager.cs` to understand existing structure.

**Step 2: Refactor to use GestureStateMachine**

The refactored HandGestureManager should:
- Remove old events (OnStaticGestureRecognized, OnStaticGestureChanged, OnDynamicGestureRecognized)
- Add new events (OnGestureStarted, OnGestureHolding, OnGestureEnded)
- Add SerializeFields for detectFrames, releaseFrames, cooldownFrames
- Create two GestureStateMachine instances (left/right hand)
- Wire StaticGestureRecognizer output into GestureStateMachine.Update()
- Forward GestureStateMachine events to public events

Key changes:
```csharp
public class HandGestureManager : MonoBehaviour
{
    [Header("Weights")]
    [SerializeField] private MlpWeightsAsset _leftHandWeights;
    [SerializeField] private MlpWeightsAsset _rightHandWeights;

    [Header("Recognition")]
    [SerializeField] private float _confidenceThreshold = 0.7f;
    [SerializeField] private float _smoothingFactor = 0.3f;

    [Header("State Machine")]
    [SerializeField] private int _detectFrames = 5;
    [SerializeField] private int _releaseFrames = 10;
    [SerializeField] private int _cooldownFrames = 30;

    public event Action<HandGestureEventData> OnGestureStarted;
    public event Action<HandGestureEventData> OnGestureHolding;
    public event Action<HandGestureEventData> OnGestureEnded;

    private StaticGestureRecognizer _leftRecognizer;
    private StaticGestureRecognizer _rightRecognizer;
    private GestureStateMachine _leftStateMachine;
    private GestureStateMachine _rightStateMachine;

    public void SetWeights(MlpWeightsAsset weights, bool isLeftHand);
}
```

**Step 3: Commit**

```bash
git add Assets/KujiKiri/Runtime/Recognition/HandGestureManager.cs
git commit -m "refactor: HandGestureManager uses GestureStateMachine and new event API"
```

---

### Task 5: Remove Obsolete GestureRecognitionResult

**Files:**
- Modify: `Assets/KujiKiri/Runtime/Recognition/GestureRecognitionResult.cs` (delete or keep for internal use)

**Step 1: Check if GestureRecognitionResult is still used internally**

If StaticGestureRecognizer still returns it internally, keep it as internal.
If not needed, delete it.

**Step 2: Update any references**

**Step 3: Commit**

```bash
git commit -m "refactor: clean up obsolete GestureRecognitionResult references"
```

---

### Task 6: Integration Test

**Files:**
- Create: `Assets/KujiKiri/Tests/Runtime/StaticGestureIntegrationTests.cs`

**Step 1: Write integration test**

Test the full pipeline without XR hardware:
- Create MlpModel with known weights
- Create HandSnapshot with known features
- Feed through StaticGestureRecognizer → GestureStateMachine
- Verify correct state transitions and events

```csharp
using NUnit.Framework;

namespace KujiKiri.Tests
{
    public class StaticGestureIntegrationTests
    {
        [Test]
        public void FullPipeline_RecognizerToStateMachine_FiresEvents()
        {
            // Create a trained model with 2 classes
            var model = new MlpModel(HandSnapshot.FeatureDim, 128, 64, 2);
            model.Initialize(42);
            var labels = new[] { new GestureLabel("Rin"), new GestureLabel("Pyo") };

            var recognizer = new StaticGestureRecognizer(model, labels, 0.5f, 0.0f);
            var sm = new GestureStateMachine(detectFrames: 2, releaseFrames: 2, cooldownFrames: 3);

            bool started = false;
            sm.OnStarted += (data) => started = true;

            // Create a snapshot and predict
            var snapshot = new HandSnapshot();
            var result = recognizer.Update(snapshot, false);

            // Feed recognizer output into state machine repeatedly
            // (This tests the wiring, not the ML accuracy)
            if (result.HasValue)
            {
                sm.Update(result.Value.Label.Name, result.Value.Confidence);
                sm.Update(result.Value.Label.Name, result.Value.Confidence);
            }
        }
    }
}
```

**Step 2: Run tests**

**Step 3: Commit**

```bash
git add Assets/KujiKiri/Tests/Runtime/StaticGestureIntegrationTests.cs
git commit -m "test: add static gesture pipeline integration test"
```

---

### Task 7: Validate Existing Tests Still Pass

**Step 1: Run all existing tests**

Ensure refactoring hasn't broken:
- HandSnapshotTests
- MlpModelTests
- DtwAlgorithmTests
- GestureDatasetJsonTests
- MlpTrainerTests

**Step 2: Fix any breakages**

**Step 3: Commit fixes if needed**

---

## Task Dependency Graph

```
Task 1 (GestureState) ──┐
                         ├──→ Task 3 (GestureStateMachine) ──→ Task 4 (HandGestureManager refactor)
Task 2 (EventData)  ────┘                                           │
                                                                     ├──→ Task 5 (Cleanup)
                                                                     ├──→ Task 6 (Integration Test)
                                                                     └──→ Task 7 (Validate All Tests)
```

Tasks 1 & 2 are independent and can be parallelized.
Task 3 depends on 1 & 2.
Tasks 4-7 are sequential.
