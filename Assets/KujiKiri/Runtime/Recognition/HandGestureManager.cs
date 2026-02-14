using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace KujiKiri
{
    public class HandGestureManager : MonoBehaviour
    {
        [Header("Static Gesture Recognition")]
        [SerializeField] private MlpWeightsAsset _leftStaticWeights;
        [SerializeField] private MlpWeightsAsset _rightStaticWeights;
        [SerializeField] private float _staticConfidenceThreshold = 0.7f;
        [SerializeField] private float _staticSmoothingFactor = 0.3f;

        [Header("Dynamic Gesture Recognition")]
        [SerializeField] private DynamicGestureDataset _leftDynamicDataset;
        [SerializeField] private DynamicGestureDataset _rightDynamicDataset;
        [SerializeField] private int _dynamicBufferCapacity = 90;
        [SerializeField] private float _dynamicDistanceThreshold = 50f;
        [SerializeField] private int _dynamicCheckInterval = 5;

        public event Action<GestureRecognitionResult> OnStaticGestureRecognized;
        public event Action<GestureRecognitionResult> OnDynamicGestureRecognized;
        public event Action<GestureRecognitionResult> OnStaticGestureChanged;

        private XRHandSubsystem _handSubsystem;
        private StaticGestureRecognizer _leftStaticRecognizer;
        private StaticGestureRecognizer _rightStaticRecognizer;
        private DynamicGestureRecognizer _leftDynamicRecognizer;
        private DynamicGestureRecognizer _rightDynamicRecognizer;
        private GestureLabel _lastLeftStaticLabel;
        private GestureLabel _lastRightStaticLabel;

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
            if (_leftStaticWeights != null && _leftStaticWeights.Model != null)
            {
                _leftStaticRecognizer = new StaticGestureRecognizer(
                    _leftStaticWeights.Model, _staticConfidenceThreshold, _staticSmoothingFactor);
            }

            if (_rightStaticWeights != null && _rightStaticWeights.Model != null)
            {
                _rightStaticRecognizer = new StaticGestureRecognizer(
                    _rightStaticWeights.Model, _staticConfidenceThreshold, _staticSmoothingFactor);
            }

            // Dynamic recognizers
            if (_leftDynamicDataset != null && _leftDynamicDataset.SequenceCount > 0)
            {
                var templates = BuildTemplates(_leftDynamicDataset);
                _leftDynamicRecognizer = new DynamicGestureRecognizer(
                    templates, _dynamicBufferCapacity, _dynamicDistanceThreshold, _dynamicCheckInterval);
            }

            if (_rightDynamicDataset != null && _rightDynamicDataset.SequenceCount > 0)
            {
                var templates = BuildTemplates(_rightDynamicDataset);
                _rightDynamicRecognizer = new DynamicGestureRecognizer(
                    templates, _dynamicBufferCapacity, _dynamicDistanceThreshold, _dynamicCheckInterval);
            }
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

            // Static recognition
            var staticRecognizer = isLeftHand ? _leftStaticRecognizer : _rightStaticRecognizer;
            if (staticRecognizer != null)
            {
                var result = staticRecognizer.Update(snapshot, isLeftHand);
                if (result.HasValue)
                {
                    OnStaticGestureRecognized?.Invoke(result.Value);

                    GestureLabel prevLabel = isLeftHand ? _lastLeftStaticLabel : _lastRightStaticLabel;
                    if (result.Value.Label != prevLabel)
                    {
                        if (isLeftHand)
                            _lastLeftStaticLabel = result.Value.Label;
                        else
                            _lastRightStaticLabel = result.Value.Label;
                        OnStaticGestureChanged?.Invoke(result.Value);
                    }
                }
            }

            // Dynamic recognition
            var dynamicRecognizer = isLeftHand ? _leftDynamicRecognizer : _rightDynamicRecognizer;
            if (dynamicRecognizer != null)
            {
                var result = dynamicRecognizer.Update(snapshot, isLeftHand);
                if (result.HasValue)
                {
                    OnDynamicGestureRecognized?.Invoke(result.Value);
                }
            }
        }

        private static List<DtwTemplate> BuildTemplates(DynamicGestureDataset dataset)
        {
            var templates = new List<DtwTemplate>();
            foreach (var seq in dataset.Sequences)
            {
                templates.Add(DtwTemplate.FromGestureSequence(seq));
            }
            return templates;
        }

        private static XRHandSubsystem GetHandSubsystem()
        {
            var subsystems = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            return subsystems.Count > 0 ? subsystems[0] : null;
        }

        // Runtime API for reconfiguration
        public void SetStaticWeights(MlpWeightsAsset weights, bool isLeftHand)
        {
            if (isLeftHand)
            {
                _leftStaticWeights = weights;
                _leftStaticRecognizer = weights?.Model != null
                    ? new StaticGestureRecognizer(weights.Model, _staticConfidenceThreshold, _staticSmoothingFactor)
                    : null;
            }
            else
            {
                _rightStaticWeights = weights;
                _rightStaticRecognizer = weights?.Model != null
                    ? new StaticGestureRecognizer(weights.Model, _staticConfidenceThreshold, _staticSmoothingFactor)
                    : null;
            }
        }

        public void SetDynamicDataset(DynamicGestureDataset dataset, bool isLeftHand)
        {
            if (isLeftHand)
            {
                _leftDynamicDataset = dataset;
                _leftDynamicRecognizer = dataset != null && dataset.SequenceCount > 0
                    ? new DynamicGestureRecognizer(BuildTemplates(dataset), _dynamicBufferCapacity, _dynamicDistanceThreshold, _dynamicCheckInterval)
                    : null;
            }
            else
            {
                _rightDynamicDataset = dataset;
                _rightDynamicRecognizer = dataset != null && dataset.SequenceCount > 0
                    ? new DynamicGestureRecognizer(BuildTemplates(dataset), _dynamicBufferCapacity, _dynamicDistanceThreshold, _dynamicCheckInterval)
                    : null;
            }
        }
    }
}
