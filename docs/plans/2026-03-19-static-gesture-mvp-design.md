# Static Gesture MVP Design

## Overview

KujiKiri is a Unity hand gesture recognition plugin based on OpenXR hand tracking data with in-editor ML training. It targets game/app developers who record their own gestures, train models, and deploy to runtime — all within Unity Editor.

Platform compatibility is achieved through `com.unity.xr.hands` abstraction (no direct OpenXR dependency).

## Scope (MVP)

- Static gesture recognition only (dynamic gesture via DTW is Phase 2)
- Left/right hand independent recognition
- Both hands simultaneously
- Full in-editor pipeline: record → train → deploy
- Event-driven API with gesture lifecycle state machine

## Architecture

```
┌─────────────────────────────────────────────────────┐
│                    Editor Tools                      │
│                                                      │
│  ┌─────────────┐  ┌──────────────┐  ┌────────────┐ │
│  │  Recorder    │→│   Dataset     │→│  Trainer    │ │
│  │  (Play Mode) │  │(ScriptableObj)│  │(Editor Only)│ │
│  └─────────────┘  └──────────────┘  └─────┬──────┘ │
│                                            │         │
│                                       Export Weights │
└────────────────────────────────────────│─────────────┘
                                         ▼
┌─────────────────────────────────────────────────────┐
│                   Runtime Pipeline                   │
│                                                      │
│  XR Hands → Feature Extraction → MLP → StateMachine → Events │
│ (Subsystem)  (wrist-local)      (fwd)  (lifecycle)   (C# event) │
└─────────────────────────────────────────────────────┘
```

## Data Layer

### Hand Representation

Each XRHand provides 26 joints. Each joint stores position (Vector3) and rotation (Quaternion).

Normalization pipeline:

```
Raw XRHand data
    │
    ▼
Wrist-local coordinates (all joints relative to wrist pos/rot)
    │
    ▼
Quaternion normalization (ensure w > 0, eliminate antipodal ambiguity)
    │
    ▼
Feature vector: 26 joints × 7 floats (pos3 + rot4) = 182 dims
```

No hand size normalization in MVP. Can be added later if generalization across users is insufficient.

### Dataset

```
StaticGestureDataset (ScriptableObject)
├── samples: List<GestureSample>
│   ├── label: string        // gesture name, e.g. "Rin"
│   └── snapshot: float[182] // normalized feature vector
└── API: Add / Remove / GetLabels / Clear
```

## ML Model

### Implementation: Pure C#

Hand-written MLP in C# with no external dependencies. Reasoning:

- Network is tiny (182→128→64→N), CPU inference < 0.1ms per frame
- Training data is small (hundreds of samples), trains in seconds
- Zero dependency = maximum platform compatibility
- No need for ONNX/Sentis complexity at this scale

Both training (backpropagation) and inference (forward pass) are implemented in C#. Training runs editor-only; inference runs at runtime.

### Architecture: 3-layer MLP

```
Input (182) → Hidden1 (128, ReLU) → Hidden2 (64, ReLU) → Output (N, Softmax)
```

N = number of gesture classes, determined by dataset.

### Training (Editor-only)

- SGD + Momentum
- Cross-entropy loss
- Data augmentation: Gaussian noise
- Train/Validation split
- Early stopping on validation loss plateau
- He initialization
- Best model saved to MlpWeightsAsset (ScriptableObject)

### Training Config Defaults

| Parameter | Default |
|-----------|---------|
| Learning Rate | 0.01 |
| Momentum | 0.9 |
| Batch Size | 32 |
| Max Epochs | 200 |
| Validation Split | 20% |
| Early Stopping Patience | 15 |
| Noise Augmentation std | 0.01 |

## Runtime Recognition

### Pipeline

```
XRHandSubsystem.updatedHands event
    │
    ▼
HandFeatureExtractor.TryExtract(XRHand)
    │
    ▼
MlpModel.Predict(float[182])
    │
    ▼
Confidence smoothing (exponential moving average)
    │
    ▼
GestureStateMachine state transition
    │
    ▼
C# Events
```

### State Machine

```
                     confidence > threshold
         ┌────────────────────────────────┐
         │                                ▼
      [ None ] ─────────────────→ [ Detecting ]
         ▲                             │
         │                        detectFrames confirmed
         │                             │
         │                             ▼
      [ Cooldown ] ←──────────── [ Holding ]
         │                           │
    cooldownFrames elapsed      lost for releaseFrames
         │                           │
         └── back to None       [ Released ] ──→ [ Cooldown ]
```

- **None**: no gesture detected
- **Detecting**: candidate recognized, awaiting confirmation (prevents false triggers)
- **Holding**: gesture confirmed and held
- **Released**: gesture ended, fires once then enters cooldown
- **Cooldown**: same gesture cannot re-trigger during this period; different gestures unaffected

### Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| confidenceThreshold | 0.7 | minimum confidence to recognize |
| detectFrames | 5 | consecutive frames to confirm detection |
| releaseFrames | 10 | consecutive lost frames to trigger release |
| cooldownFrames | 30 | frames before same gesture can re-trigger |

## Public API

### Runtime

```csharp
public class HandGestureManager : MonoBehaviour
{
    // Inspector configuration
    [SerializeField] private MlpWeightsAsset _leftHandWeights;
    [SerializeField] private MlpWeightsAsset _rightHandWeights;
    [SerializeField] private float _confidenceThreshold = 0.7f;
    [SerializeField] private int _detectFrames = 5;
    [SerializeField] private int _releaseFrames = 10;
    [SerializeField] private int _cooldownFrames = 30;

    // Events
    public event Action<HandGestureEventData> OnGestureStarted;
    public event Action<HandGestureEventData> OnGestureHolding;
    public event Action<HandGestureEventData> OnGestureEnded;

    // Runtime weight switching
    public void SetWeights(MlpWeightsAsset weights, bool isLeftHand);
}

public struct HandGestureEventData
{
    public string Label;       // gesture name
    public float Confidence;   // 0-1
    public bool IsLeftHand;    // left or right hand
    public float Duration;     // hold duration in seconds (Holding/Ended only)
}
```

### Internal (not exposed)

- MlpModel, MlpLayer, ActivationFunctions
- HandFeatureExtractor
- GestureStateMachine
- StaticGestureRecognizer

## Editor Tools

### Gesture Studio Window (`Window/KujiKiri/Gesture Studio`)

Three tabs:

**Tab 1 - Recorder**
- Hand selection (left / right / both)
- Gesture label input
- Target dataset selector
- Record button (Play Mode only)
- Configurable frames per sample (default 30)
- Per-label sample count display

**Tab 2 - Training**
- Dataset and weight asset selectors
- Collapsible advanced parameters
- Train button with progress bar
- Live metrics: epoch, loss, validation loss, accuracy, learning rate
- Loss curve visualization (training + validation)

**Tab 3 - Dataset Manager**
- Per-label sample counts with delete buttons
- Hand pose preview (bone skeleton visualization)
- JSON export/import
- Clear with confirmation

## Developer Workflow

1. Import KujiKiri package
2. Right-click Create → KujiKiri → StaticGestureDataset + MlpWeightsAsset
3. Open Window → KujiKiri → Gesture Studio
4. In Play Mode, record gesture samples via Recorder tab
5. Switch to Training tab, train model
6. Add HandGestureManager component to scene GameObject, assign weight assets
7. Subscribe to events in script, done

## File Structure

```
Assets/KujiKiri/
├── package.json
├── Runtime/
│   ├── KujiKiri.asmdef
│   ├── Data/
│   │   ├── HandJointData.cs
│   │   ├── HandSnapshot.cs
│   │   ├── GestureLabel.cs
│   │   ├── GestureSample.cs
│   │   └── StaticGestureDataset.cs
│   ├── Feature/
│   │   └── HandFeatureExtractor.cs
│   ├── ML/
│   │   ├── ActivationFunctions.cs
│   │   ├── MlpLayer.cs
│   │   ├── MlpModel.cs
│   │   └── MlpWeightsAsset.cs
│   └── Recognition/
│       ├── GestureState.cs
│       ├── GestureStateMachine.cs
│       ├── HandGestureEventData.cs
│       ├── StaticGestureRecognizer.cs
│       └── HandGestureManager.cs
├── Editor/
│   ├── KujiKiri.Editor.asmdef
│   ├── Training/
│   │   ├── TrainingConfig.cs
│   │   ├── TrainingSession.cs
│   │   └── MlpTrainer.cs
│   └── Windows/
│       ├── GestureStudioWindow.cs
│       ├── GestureRecorderTab.cs
│       ├── MlpTrainerTab.cs
│       └── DatasetManagerTab.cs
├── Tests/
│   ├── Runtime/
│   │   ├── KujiKiri.Tests.Runtime.asmdef
│   │   ├── HandSnapshotTests.cs
│   │   └── MlpModelTests.cs
│   └── Editor/
│       ├── KujiKiri.Tests.Editor.asmdef
│       ├── GestureDatasetTests.cs
│       └── MlpTrainerTests.cs
└── Samples~/
```

## Phase 2 (Future)

- Dynamic gesture recognition (DTW-based temporal matching)
- DynamicGestureDataset, DtwAlgorithm, SlidingWindowBuffer
- Dynamic gesture recorder and template editor
- Hand size normalization if cross-user generalization is needed
