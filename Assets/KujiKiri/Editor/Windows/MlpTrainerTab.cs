using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KujiKiri.Editor
{
    public static class MlpTrainerTab
    {
        private static StaticGestureDataset _dataset;
        private static MlpWeightsAsset _weightsAsset;
        private static TrainingConfig _config = new TrainingConfig();
        private static TrainingSession _session;
        private static MlpTrainer _trainer;
        private static MlpModel _bestModel;
        private static bool _isTraining;
        private static Vector2 _scrollPosition;

        // Incremental training state
        private static List<float[]> _trainFeatures;
        private static List<int> _trainLabels;
        private static List<float[]> _valFeatures;
        private static List<int> _valLabels;
        private static float _lr;
        private static int _numClasses;

        public static void OnGUI()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            EditorGUILayout.LabelField("MLP Trainer", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _dataset = (StaticGestureDataset)EditorGUILayout.ObjectField(
                "Training Dataset", _dataset, typeof(StaticGestureDataset), false);
            _weightsAsset = (MlpWeightsAsset)EditorGUILayout.ObjectField(
                "Weights Asset", _weightsAsset, typeof(MlpWeightsAsset), false);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Hyperparameters", EditorStyles.boldLabel);
            _config.LearningRate = EditorGUILayout.FloatField("Learning Rate", _config.LearningRate);
            _config.Momentum = EditorGUILayout.Slider("Momentum", _config.Momentum, 0f, 0.99f);
            _config.BatchSize = EditorGUILayout.IntField("Batch Size", _config.BatchSize);
            _config.MaxEpochs = EditorGUILayout.IntField("Max Epochs", _config.MaxEpochs);
            _config.LrDecayFactor = EditorGUILayout.Slider("LR Decay Factor", _config.LrDecayFactor, 0.1f, 1f);
            _config.LrDecayEvery = EditorGUILayout.IntField("LR Decay Every N Epochs", _config.LrDecayEvery);
            _config.NoiseStd = EditorGUILayout.FloatField("Noise Std", _config.NoiseStd);
            _config.ValidationSplit = EditorGUILayout.Slider("Validation Split", _config.ValidationSplit, 0.05f, 0.5f);
            _config.EarlyStopPatience = EditorGUILayout.IntField("Early Stop Patience", _config.EarlyStopPatience);
            _config.HiddenSize1 = EditorGUILayout.IntField("Hidden Layer 1", _config.HiddenSize1);
            _config.HiddenSize2 = EditorGUILayout.IntField("Hidden Layer 2", _config.HiddenSize2);
            _config.RandomSeed = EditorGUILayout.IntField("Random Seed", _config.RandomSeed);

            EditorGUILayout.Space();

            if (_isTraining)
            {
                DrawTrainingProgress();
                if (GUILayout.Button("Stop Training"))
                    StopTraining();
            }
            else
            {
                EditorGUI.BeginDisabledGroup(_dataset == null || _weightsAsset == null);
                if (GUILayout.Button("Start Training"))
                    StartTraining();
                EditorGUI.EndDisabledGroup();

                if (_dataset == null || _weightsAsset == null)
                    EditorGUILayout.HelpBox("Assign a dataset and weights asset to start training.", MessageType.Info);
            }

            if (_session != null)
            {
                DrawSessionInfo();
                DrawLossCurve();
            }

            EditorGUILayout.EndScrollView();
        }

        private static void StartTraining()
        {
            var labels = _dataset.GetDistinctLabels();
            if (labels.Count < 2)
            {
                Debug.LogError("[KujiKiri] Need at least 2 gesture classes to train.");
                return;
            }

            var labelToIndex = new Dictionary<GestureLabel, int>();
            for (int i = 0; i < labels.Count; i++)
                labelToIndex[labels[i]] = i;

            var allFeatures = new List<float[]>();
            var allLabels = new List<int>();
            foreach (var sample in _dataset.Samples)
            {
                if (labelToIndex.TryGetValue(sample.Label, out int idx))
                {
                    allFeatures.Add(sample.Snapshot.ToFeatureVector());
                    allLabels.Add(idx);
                }
            }

            // Shuffle
            var rng = new System.Random(_config.RandomSeed);
            for (int i = allFeatures.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (allFeatures[i], allFeatures[j]) = (allFeatures[j], allFeatures[i]);
                (allLabels[i], allLabels[j]) = (allLabels[j], allLabels[i]);
            }

            int valCount = Mathf.Max(1, (int)(allFeatures.Count * _config.ValidationSplit));
            int trainCount = allFeatures.Count - valCount;

            _trainFeatures = allFeatures.GetRange(0, trainCount);
            _trainLabels = allLabels.GetRange(0, trainCount);
            _valFeatures = allFeatures.GetRange(trainCount, valCount);
            _valLabels = allLabels.GetRange(trainCount, valCount);
            _numClasses = labels.Count;
            _lr = _config.LearningRate;

            _trainer = new MlpTrainer(_config);
            _trainer.PrepareSession();
            _trainer.PrepareModel(labels);
            _session = _trainer.Session;
            _bestModel = null;
            _isTraining = true;

            EditorApplication.update += TrainStep;
        }

        private static void TrainStep()
        {
            if (_session == null || _session.IsComplete || _session.CurrentEpoch >= _config.MaxEpochs)
            {
                StopTraining();
                return;
            }

            _trainer.TrainOneEpoch(_trainFeatures, _trainLabels, _valFeatures, _valLabels, _numClasses, ref _lr);

            if (_session.EpochsSinceImprovement == 0)
            {
                string json = JsonUtility.ToJson(_trainer.Model);
                _bestModel = new MlpModel();
                JsonUtility.FromJsonOverwrite(json, _bestModel);
            }
        }

        private static void StopTraining()
        {
            _isTraining = false;
            EditorApplication.update -= TrainStep;

            if (_bestModel != null && _weightsAsset != null)
            {
                _weightsAsset.Model = _bestModel;
                EditorUtility.SetDirty(_weightsAsset);
                AssetDatabase.SaveAssets();
                Debug.Log($"[KujiKiri] Training complete. Best val loss: {_session.BestValidationLoss:F4}, " +
                          $"Accuracy: {_session.Accuracy:P1}");
            }

            if (_session != null)
                _session.IsComplete = true;
        }

        private static void DrawTrainingProgress()
        {
            float progress = (float)_session.CurrentEpoch / _config.MaxEpochs;
            EditorGUI.ProgressBar(
                EditorGUILayout.GetControlRect(false, 20),
                progress,
                $"Epoch {_session.CurrentEpoch}/{_config.MaxEpochs}");
        }

        private static void DrawSessionInfo()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Training Results", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Epoch: {_session.CurrentEpoch}");
            EditorGUILayout.LabelField($"Train Loss: {_session.CurrentLoss:F4}");
            EditorGUILayout.LabelField($"Val Loss: {_session.ValidationLoss:F4}");
            EditorGUILayout.LabelField($"Best Val Loss: {_session.BestValidationLoss:F4}");
            EditorGUILayout.LabelField($"Accuracy: {_session.Accuracy:P1}");
            EditorGUILayout.LabelField($"Learning Rate: {_session.CurrentLearningRate:E2}");

            if (_session.WasEarlyStopped)
                EditorGUILayout.LabelField("Status: Early stopped");
            else if (_session.IsComplete)
                EditorGUILayout.LabelField("Status: Complete");
        }

        private static void DrawLossCurve()
        {
            if (_session.TrainingLossHistory.Count < 2) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Loss Curve", EditorStyles.boldLabel);

            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(150));
            if (Event.current.type != EventType.Repaint) return;

            EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f));

            var trainHistory = _session.TrainingLossHistory;
            var valHistory = _session.ValidationLossHistory;
            int count = trainHistory.Count;

            float maxLoss = 0f;
            for (int i = 0; i < count; i++)
            {
                if (trainHistory[i] > maxLoss) maxLoss = trainHistory[i];
                if (i < valHistory.Count && valHistory[i] > maxLoss) maxLoss = valHistory[i];
            }
            if (maxLoss < 0.001f) maxLoss = 1f;

            Handles.BeginGUI();

            // Training loss (blue)
            Handles.color = new Color(0.3f, 0.5f, 1f);
            for (int i = 1; i < count; i++)
            {
                float x0 = rect.x + (i - 1f) / (count - 1) * rect.width;
                float y0 = rect.y + rect.height - trainHistory[i - 1] / maxLoss * rect.height;
                float x1 = rect.x + (float)i / (count - 1) * rect.width;
                float y1 = rect.y + rect.height - trainHistory[i] / maxLoss * rect.height;
                Handles.DrawLine(new Vector2(x0, y0), new Vector2(x1, y1));
            }

            // Validation loss (orange)
            Handles.color = new Color(1f, 0.6f, 0.2f);
            for (int i = 1; i < valHistory.Count; i++)
            {
                float x0 = rect.x + (i - 1f) / (count - 1) * rect.width;
                float y0 = rect.y + rect.height - valHistory[i - 1] / maxLoss * rect.height;
                float x1 = rect.x + (float)i / (count - 1) * rect.width;
                float y1 = rect.y + rect.height - valHistory[i] / maxLoss * rect.height;
                Handles.DrawLine(new Vector2(x0, y0), new Vector2(x1, y1));
            }

            Handles.EndGUI();
        }
    }
}
