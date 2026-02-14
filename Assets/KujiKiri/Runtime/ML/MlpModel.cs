using System;
using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public class MlpModel
    {
        [SerializeField] private List<MlpLayer> _layers;
        [SerializeField] private List<GestureLabel> _labels;

        public List<MlpLayer> Layers => _layers;
        public List<GestureLabel> Labels => _labels;
        public int ClassCount => _labels?.Count ?? 0;

        public MlpModel(int inputDim, int hiddenSize1, int hiddenSize2, List<GestureLabel> labels)
        {
            _labels = new List<GestureLabel>(labels);
            int numClasses = labels.Count;
            _layers = new List<MlpLayer>
            {
                new MlpLayer(inputDim, hiddenSize1),
                new MlpLayer(hiddenSize1, hiddenSize2),
                new MlpLayer(hiddenSize2, numClasses)
            };
        }

        // For serialization
        public MlpModel()
        {
            _layers = new List<MlpLayer>();
            _labels = new List<GestureLabel>();
        }

        public void Initialize(int seed = 42)
        {
            var rng = new System.Random(seed);
            foreach (var layer in _layers)
            {
                layer.InitializeHe(rng);
            }
        }

        public float[] Predict(float[] input)
        {
            float[] current = input;

            // Hidden layers with ReLU
            for (int i = 0; i < _layers.Count - 1; i++)
            {
                current = _layers[i].Forward(current);
                ActivationFunctions.ReLU(current);
            }

            // Output layer with Softmax
            current = _layers[_layers.Count - 1].Forward(current);
            ActivationFunctions.Softmax(current);

            return current;
        }

        public (GestureLabel label, float confidence) PredictLabel(float[] input)
        {
            float[] probs = Predict(input);
            int bestIdx = 0;
            float bestProb = probs[0];
            for (int i = 1; i < probs.Length; i++)
            {
                if (probs[i] > bestProb)
                {
                    bestProb = probs[i];
                    bestIdx = i;
                }
            }
            return (_labels[bestIdx], bestProb);
        }

        // Forward pass that caches intermediate activations (for training)
        public (float[][] preActivations, float[][] activations) ForwardWithCache(float[] input)
        {
            var preActs = new float[_layers.Count][];
            var acts = new float[_layers.Count + 1][];
            acts[0] = input;

            for (int i = 0; i < _layers.Count; i++)
            {
                preActs[i] = _layers[i].Forward(acts[i]);

                if (i < _layers.Count - 1)
                {
                    acts[i + 1] = (float[])preActs[i].Clone();
                    ActivationFunctions.ReLU(acts[i + 1]);
                }
                else
                {
                    acts[i + 1] = (float[])preActs[i].Clone();
                    ActivationFunctions.Softmax(acts[i + 1]);
                }
            }

            return (preActs, acts);
        }
    }
}
