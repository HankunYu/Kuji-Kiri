using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace KujiKiri
{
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

        private XRHandSubsystem _handSubsystem;
        private StaticGestureRecognizer _leftStaticRecognizer;
        private StaticGestureRecognizer _rightStaticRecognizer;
        private GestureStateMachine _leftStateMachine;
        private GestureStateMachine _rightStateMachine;

        private void OnEnable()
        {
            _handSubsystem = GetHandSubsystem();
            if (_handSubsystem == null)
            {
                Debug.LogWarning("[KujiKiri] No XRHandSubsystem found. HandGestureManager will retry on update.");
            }
            else
            {
                SubscribeToHands();
            }

            InitializeRecognizers();
        }

        private void OnDisable()
        {
            UnsubscribeFromHands();
            UnsubscribeStateMachines();
        }

        private void Update()
        {
            if (_handSubsystem == null)
            {
                _handSubsystem = GetHandSubsystem();
                if (_handSubsystem != null)
                    SubscribeToHands();
            }
        }

        private void InitializeRecognizers()
        {
            // Static recognizers
            if (_leftHandWeights != null && _leftHandWeights.Model != null)
            {
                _leftStaticRecognizer = new StaticGestureRecognizer(
                    _leftHandWeights.Model, _confidenceThreshold, _smoothingFactor);
            }

            if (_rightHandWeights != null && _rightHandWeights.Model != null)
            {
                _rightStaticRecognizer = new StaticGestureRecognizer(
                    _rightHandWeights.Model, _confidenceThreshold, _smoothingFactor);
            }

            // State machines
            _leftStateMachine = new GestureStateMachine(_detectFrames, _releaseFrames, _cooldownFrames);
            _leftStateMachine.SetIsLeftHand(true);

            _rightStateMachine = new GestureStateMachine(_detectFrames, _releaseFrames, _cooldownFrames);
            _rightStateMachine.SetIsLeftHand(false);

            SubscribeStateMachines();
        }

        private void SubscribeStateMachines()
        {
            _leftStateMachine.OnStarted += HandleGestureStarted;
            _leftStateMachine.OnHolding += HandleGestureHolding;
            _leftStateMachine.OnEnded += HandleGestureEnded;

            _rightStateMachine.OnStarted += HandleGestureStarted;
            _rightStateMachine.OnHolding += HandleGestureHolding;
            _rightStateMachine.OnEnded += HandleGestureEnded;
        }

        private void UnsubscribeStateMachines()
        {
            if (_leftStateMachine != null)
            {
                _leftStateMachine.OnStarted -= HandleGestureStarted;
                _leftStateMachine.OnHolding -= HandleGestureHolding;
                _leftStateMachine.OnEnded -= HandleGestureEnded;
            }

            if (_rightStateMachine != null)
            {
                _rightStateMachine.OnStarted -= HandleGestureStarted;
                _rightStateMachine.OnHolding -= HandleGestureHolding;
                _rightStateMachine.OnEnded -= HandleGestureEnded;
            }
        }

        private void HandleGestureStarted(HandGestureEventData data)
        {
            OnGestureStarted?.Invoke(data);
        }

        private void HandleGestureHolding(HandGestureEventData data)
        {
            OnGestureHolding?.Invoke(data);
        }

        private void HandleGestureEnded(HandGestureEventData data)
        {
            OnGestureEnded?.Invoke(data);
        }

        private void SubscribeToHands()
        {
            if (_handSubsystem != null)
                _handSubsystem.updatedHands += OnUpdatedHands;
        }

        private void UnsubscribeFromHands()
        {
            if (_handSubsystem != null)
                _handSubsystem.updatedHands -= OnUpdatedHands;
        }

        private void OnUpdatedHands(XRHandSubsystem subsystem,
            XRHandSubsystem.UpdateSuccessFlags updateSuccessFlags,
            XRHandSubsystem.UpdateType updateType)
        {
            if (updateType != XRHandSubsystem.UpdateType.Dynamic)
                return;

            // Left hand
            if ((updateSuccessFlags & XRHandSubsystem.UpdateSuccessFlags.LeftHandJoints) != 0)
            {
                ProcessHand(subsystem.leftHand, true);
            }

            // Right hand
            if ((updateSuccessFlags & XRHandSubsystem.UpdateSuccessFlags.RightHandJoints) != 0)
            {
                ProcessHand(subsystem.rightHand, false);
            }
        }

        private void ProcessHand(XRHand hand, bool isLeftHand)
        {
            if (!HandFeatureExtractor.TryExtract(hand, out HandSnapshot snapshot))
                return;

            var recognizer = isLeftHand ? _leftStaticRecognizer : _rightStaticRecognizer;
            var stateMachine = isLeftHand ? _leftStateMachine : _rightStateMachine;

            string label = null;
            float confidence = 0f;

            if (recognizer != null)
            {
                var result = recognizer.Update(snapshot, isLeftHand);
                if (result.HasValue)
                {
                    label = result.Value.Label.Name;
                    confidence = result.Value.Confidence;
                }
            }

            stateMachine.Update(label, confidence, Time.deltaTime);
        }

        private static XRHandSubsystem GetHandSubsystem()
        {
            var subsystems = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            return subsystems.Count > 0 ? subsystems[0] : null;
        }

        // Runtime API for reconfiguration
        public void SetWeights(MlpWeightsAsset weights, bool isLeftHand)
        {
            if (isLeftHand)
            {
                _leftHandWeights = weights;
                _leftStaticRecognizer = weights?.Model != null
                    ? new StaticGestureRecognizer(weights.Model, _confidenceThreshold, _smoothingFactor)
                    : null;
                _leftStateMachine?.Reset();
            }
            else
            {
                _rightHandWeights = weights;
                _rightStaticRecognizer = weights?.Model != null
                    ? new StaticGestureRecognizer(weights.Model, _confidenceThreshold, _smoothingFactor)
                    : null;
                _rightStateMachine?.Reset();
            }
        }
    }
}
