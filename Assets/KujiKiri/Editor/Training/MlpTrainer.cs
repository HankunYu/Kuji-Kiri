using System;
using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri.Editor
{
    public class MlpTrainer
    {
        private readonly TrainingConfig _config;
        private MlpModel _model;
        private TrainingSession _session;
        private System.Random _rng;
        private float[][] _weightMomentum;
        private float[][] _biasMomentum;

        public TrainingSession Session => _session;
        public MlpModel Model => _model;

        public MlpTrainer(TrainingConfig config)
        {
            _config = config;
            _rng = new System.Random(config.RandomSeed);
        }

        // Batch training: runs all epochs at once
        public MlpModel Train(StaticGestureDataset dataset)
        {
            _session = new TrainingSession();

            var labels = dataset.GetDistinctLabels();
            if (labels.Count < 2)
            {
                Debug.LogError("[KujiKiri] Need at least 2 gesture classes to train.");
                _session.IsComplete = true;
                return null;
            }

            var labelToIndex = new Dictionary<GestureLabel, int>();
            for (int i = 0; i < labels.Count; i++)
                labelToIndex[labels[i]] = i;

            var allFeatures = new List<float[]>();
            var allLabels = new List<int>();
            foreach (var sample in dataset.Samples)
            {
                if (labelToIndex.TryGetValue(sample.Label, out int idx))
                {
                    allFeatures.Add(sample.Snapshot.ToFeatureVector());
                    allLabels.Add(idx);
                }
            }

            ShuffleData(allFeatures, allLabels);
            int valCount = Mathf.Max(1, (int)(allFeatures.Count * _config.ValidationSplit));
            int trainCount = allFeatures.Count - valCount;

            var trainFeatures = allFeatures.GetRange(0, trainCount);
            var trainLabels = allLabels.GetRange(0, trainCount);
            var valFeatures = allFeatures.GetRange(trainCount, valCount);
            var valLabels = allLabels.GetRange(trainCount, valCount);

            PrepareModel(labels);

            float lr = _config.LearningRate;
            MlpModel bestModel = null;

            for (int epoch = 0; epoch < _config.MaxEpochs; epoch++)
            {
                TrainOneEpoch(trainFeatures, trainLabels, valFeatures, valLabels, labels.Count, ref lr);

                if (_session.EpochsSinceImprovement == 0)
                    bestModel = CloneModel(_model);

                if (_session.IsComplete)
                    break;
            }

            _session.IsComplete = true;
            return bestModel ?? _model;
        }

        // Incremental mode: prepare model, then call TrainOneEpoch per editor update
        public void PrepareModel(List<GestureLabel> labels)
        {
            _model = new MlpModel(HandSnapshot.FeatureDim, _config.HiddenSize1, _config.HiddenSize2, labels);
            _model.Initialize(_config.RandomSeed);
            InitializeMomentum();
        }

        public void PrepareSession()
        {
            _session = new TrainingSession();
        }

        public void TrainOneEpoch(
            List<float[]> trainFeatures, List<int> trainLabels,
            List<float[]> valFeatures, List<int> valLabels,
            int numClasses, ref float lr)
        {
            if (_session.CurrentEpoch > 0 && _session.CurrentEpoch % _config.LrDecayEvery == 0)
                lr *= _config.LrDecayFactor;

            ShuffleData(trainFeatures, trainLabels);
            float trainLoss = RunEpoch(trainFeatures, trainLabels, numClasses, lr);
            float valLoss = ComputeLoss(valFeatures, valLabels);
            float accuracy = ComputeAccuracy(valFeatures, valLabels);

            _session.RecordEpoch(trainLoss, valLoss, lr, accuracy);

            if (_session.EpochsSinceImprovement >= _config.EarlyStopPatience)
            {
                _session.WasEarlyStopped = true;
                _session.IsComplete = true;
            }
        }

        private float RunEpoch(List<float[]> features, List<int> labels, int numClasses, float lr)
        {
            float totalLoss = 0f;

            for (int batchStart = 0; batchStart < features.Count; batchStart += _config.BatchSize)
            {
                int batchEnd = Mathf.Min(batchStart + _config.BatchSize, features.Count);
                int batchSize = batchEnd - batchStart;

                // Allocate gradient accumulators
                var weightGrads = new float[_model.Layers.Count][];
                var biasGrads = new float[_model.Layers.Count][];
                for (int l = 0; l < _model.Layers.Count; l++)
                {
                    weightGrads[l] = new float[_model.Layers[l].Weights.Length];
                    biasGrads[l] = new float[_model.Layers[l].Biases.Length];
                }

                float batchLoss = 0f;

                for (int b = batchStart; b < batchEnd; b++)
                {
                    float[] input = AddNoise(features[b]);
                    int target = labels[b];

                    var (preActs, acts) = _model.ForwardWithCache(input);
                    float[] output = acts[acts.Length - 1];

                    batchLoss -= (float)Math.Log(Math.Max(output[target], 1e-7f));

                    Backpropagate(preActs, acts, target, weightGrads, biasGrads);
                }

                // SGD + momentum update
                for (int l = 0; l < _model.Layers.Count; l++)
                {
                    var layer = _model.Layers[l];
                    for (int w = 0; w < layer.Weights.Length; w++)
                    {
                        float grad = weightGrads[l][w] / batchSize;
                        _weightMomentum[l][w] = _config.Momentum * _weightMomentum[l][w] + grad;
                        layer.Weights[w] -= lr * _weightMomentum[l][w];
                    }
                    for (int bi = 0; bi < layer.Biases.Length; bi++)
                    {
                        float grad = biasGrads[l][bi] / batchSize;
                        _biasMomentum[l][bi] = _config.Momentum * _biasMomentum[l][bi] + grad;
                        layer.Biases[bi] -= lr * _biasMomentum[l][bi];
                    }
                }

                totalLoss += batchLoss;
            }

            return totalLoss / features.Count;
        }

        private void Backpropagate(float[][] preActs, float[][] acts, int target,
            float[][] weightGrads, float[][] biasGrads)
        {
            int lastLayer = _model.Layers.Count - 1;

            // Output gradient: softmax + cross-entropy => softmax[i] - oneHot[i]
            float[] delta = (float[])acts[acts.Length - 1].Clone();
            delta[target] -= 1f;

            for (int l = lastLayer; l >= 0; l--)
            {
                var layer = _model.Layers[l];
                float[] input = acts[l];

                for (int o = 0; o < layer.OutputSize; o++)
                {
                    int baseIdx = o * layer.InputSize;
                    for (int i = 0; i < layer.InputSize; i++)
                    {
                        weightGrads[l][baseIdx + i] += delta[o] * input[i];
                    }
                    biasGrads[l][o] += delta[o];
                }

                if (l > 0)
                {
                    float[] newDelta = new float[layer.InputSize];
                    for (int i = 0; i < layer.InputSize; i++)
                    {
                        float sum = 0f;
                        for (int o = 0; o < layer.OutputSize; o++)
                        {
                            sum += layer.Weights[o * layer.InputSize + i] * delta[o];
                        }
                        newDelta[i] = sum * ActivationFunctions.ReLUDerivative(preActs[l - 1][i]);
                    }
                    delta = newDelta;
                }
            }
        }

        private float ComputeLoss(List<float[]> features, List<int> labels)
        {
            float totalLoss = 0f;
            for (int i = 0; i < features.Count; i++)
            {
                float[] output = _model.Predict(features[i]);
                totalLoss -= (float)Math.Log(Math.Max(output[labels[i]], 1e-7f));
            }
            return totalLoss / features.Count;
        }

        private float ComputeAccuracy(List<float[]> features, List<int> labels)
        {
            int correct = 0;
            for (int i = 0; i < features.Count; i++)
            {
                float[] output = _model.Predict(features[i]);
                int predicted = 0;
                float maxProb = output[0];
                for (int j = 1; j < output.Length; j++)
                {
                    if (output[j] > maxProb)
                    {
                        maxProb = output[j];
                        predicted = j;
                    }
                }
                if (predicted == labels[i]) correct++;
            }
            return (float)correct / features.Count;
        }

        private float[] AddNoise(float[] input)
        {
            if (_config.NoiseStd <= 0f) return input;
            var noisy = new float[input.Length];
            for (int i = 0; i < input.Length; i++)
            {
                noisy[i] = input[i] + (float)NextGaussian() * _config.NoiseStd;
            }
            return noisy;
        }

        private void ShuffleData<T>(List<T> list1, List<int> list2)
        {
            for (int i = list1.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list1[i], list1[j]) = (list1[j], list1[i]);
                (list2[i], list2[j]) = (list2[j], list2[i]);
            }
        }

        private void InitializeMomentum()
        {
            _weightMomentum = new float[_model.Layers.Count][];
            _biasMomentum = new float[_model.Layers.Count][];
            for (int l = 0; l < _model.Layers.Count; l++)
            {
                _weightMomentum[l] = new float[_model.Layers[l].Weights.Length];
                _biasMomentum[l] = new float[_model.Layers[l].Biases.Length];
            }
        }

        private double NextGaussian()
        {
            double u1 = 1.0 - _rng.NextDouble();
            double u2 = _rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        }

        private static MlpModel CloneModel(MlpModel original)
        {
            string json = JsonUtility.ToJson(original);
            var clone = new MlpModel();
            JsonUtility.FromJsonOverwrite(json, clone);
            return clone;
        }
    }
}
