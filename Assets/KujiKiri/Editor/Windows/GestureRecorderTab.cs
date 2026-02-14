using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace KujiKiri.Editor
{
    public class GestureRecorderTab
    {
        private enum RecordingMode
        {
            Static,
            Dynamic
        }

        private StaticGestureDataset _staticDataset;
        private DynamicGestureDataset _dynamicDataset;
        private string _labelName = "NewGesture";
        private RecordingMode _mode = RecordingMode.Static;
        private bool _isRecording;
        private int _staticFrameCount = 30;
        private int _recordedFrames;
        private List<HandSnapshot> _dynamicBuffer = new List<HandSnapshot>();
        private bool _useLeftHand = true;
        private bool _useRightHand;
        private XRHandSubsystem _handSubsystem;

        public void OnGUI()
        {
            EditorGUILayout.LabelField("Gesture Recorder", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _staticDataset = (StaticGestureDataset)EditorGUILayout.ObjectField(
                "Static Dataset", _staticDataset, typeof(StaticGestureDataset), false);
            _dynamicDataset = (DynamicGestureDataset)EditorGUILayout.ObjectField(
                "Dynamic Dataset", _dynamicDataset, typeof(DynamicGestureDataset), false);

            EditorGUILayout.Space();
            _labelName = EditorGUILayout.TextField("Gesture Label", _labelName);
            _mode = (RecordingMode)EditorGUILayout.EnumPopup("Recording Mode", _mode);

            if (_mode == RecordingMode.Static)
            {
                _staticFrameCount = EditorGUILayout.IntSlider("Frames to Capture", _staticFrameCount, 10, 120);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Hand Selection", EditorStyles.miniLabel);
            _useLeftHand = EditorGUILayout.Toggle("Left Hand", _useLeftHand);
            _useRightHand = EditorGUILayout.Toggle("Right Hand", _useRightHand);

            EditorGUILayout.Space();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to record gestures.", MessageType.Info);
                return;
            }

            if (_isRecording)
            {
                EditorGUILayout.HelpBox($"Recording... {_recordedFrames} frames captured", MessageType.Warning);
                if (GUILayout.Button("Stop Recording"))
                {
                    StopRecording();
                }
            }
            else
            {
                bool canRecord = (_mode == RecordingMode.Static && _staticDataset != null) ||
                                 (_mode == RecordingMode.Dynamic && _dynamicDataset != null);

                EditorGUI.BeginDisabledGroup(!canRecord || string.IsNullOrEmpty(_labelName));
                if (GUILayout.Button("Start Recording"))
                {
                    StartRecording();
                }
                EditorGUI.EndDisabledGroup();

                if (!canRecord)
                {
                    EditorGUILayout.HelpBox("Assign a dataset to start recording.", MessageType.Warning);
                }
            }

            DrawDatasetStatus();
        }

        private void DrawDatasetStatus()
        {
            if (_staticDataset != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Static Dataset", EditorStyles.miniLabel);
                EditorGUILayout.LabelField($"  Total samples: {_staticDataset.SampleCount}");
                foreach (var label in _staticDataset.GetDistinctLabels())
                {
                    EditorGUILayout.LabelField($"    {label.Name}: {_staticDataset.GetSampleCountForLabel(label)}");
                }
            }

            if (_dynamicDataset != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Dynamic Dataset", EditorStyles.miniLabel);
                EditorGUILayout.LabelField($"  Total sequences: {_dynamicDataset.SequenceCount}");
                foreach (var label in _dynamicDataset.GetDistinctLabels())
                {
                    EditorGUILayout.LabelField($"    {label.Name}: {_dynamicDataset.GetSequenceCountForLabel(label)}");
                }
            }
        }

        private void StartRecording()
        {
            _handSubsystem = GetHandSubsystem();
            if (_handSubsystem == null)
            {
                Debug.LogError("[KujiKiri] No XRHandSubsystem found. Ensure XR Hands is configured.");
                return;
            }

            _isRecording = true;
            _recordedFrames = 0;
            _dynamicBuffer.Clear();
            EditorApplication.update += OnEditorUpdate;
        }

        private void StopRecording()
        {
            _isRecording = false;
            EditorApplication.update -= OnEditorUpdate;

            if (_mode == RecordingMode.Dynamic && _dynamicBuffer.Count > 0)
            {
                var sequence = new GestureSequence(
                    new GestureLabel(_labelName),
                    new List<HandSnapshot>(_dynamicBuffer));
                _dynamicDataset.AddSequence(sequence);
                EditorUtility.SetDirty(_dynamicDataset);
                Debug.Log($"[KujiKiri] Recorded dynamic gesture '{_labelName}' with {_dynamicBuffer.Count} frames.");
            }
            else if (_mode == RecordingMode.Static)
            {
                Debug.Log($"[KujiKiri] Recorded {_recordedFrames} static samples for '{_labelName}'.");
            }

            _dynamicBuffer.Clear();
        }

        private void OnEditorUpdate()
        {
            if (!_isRecording || _handSubsystem == null || !Application.isPlaying)
            {
                StopRecording();
                return;
            }

            CaptureFromHand(_useLeftHand, _handSubsystem.leftHand);
            CaptureFromHand(_useRightHand, _handSubsystem.rightHand);

            if (_mode == RecordingMode.Static && _recordedFrames >= _staticFrameCount)
            {
                StopRecording();
            }
        }

        private void CaptureFromHand(bool enabled, XRHand hand)
        {
            if (!enabled)
                return;

            if (!HandFeatureExtractor.TryExtract(hand, out HandSnapshot snapshot))
                return;

            if (_mode == RecordingMode.Static)
            {
                var sample = new GestureSample(new GestureLabel(_labelName), snapshot);
                _staticDataset.AddSample(sample);
                EditorUtility.SetDirty(_staticDataset);
            }
            else
            {
                _dynamicBuffer.Add(snapshot);
            }

            _recordedFrames++;
        }

        private static XRHandSubsystem GetHandSubsystem()
        {
            var subsystems = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            return subsystems.Count > 0 ? subsystems[0] : null;
        }

        public void OnDestroy()
        {
            if (_isRecording)
            {
                _isRecording = false;
                EditorApplication.update -= OnEditorUpdate;
            }
        }
    }
}
