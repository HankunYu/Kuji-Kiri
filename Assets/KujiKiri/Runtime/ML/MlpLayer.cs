using System;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public class MlpLayer
    {
        [SerializeField] private int _inputSize;
        [SerializeField] private int _outputSize;
        [SerializeField] private float[] _weights; // row-major: weights[outIdx * inputSize + inIdx]
        [SerializeField] private float[] _biases;

        public int InputSize => _inputSize;
        public int OutputSize => _outputSize;
        public float[] Weights => _weights;
        public float[] Biases => _biases;

        public MlpLayer(int inputSize, int outputSize)
        {
            _inputSize = inputSize;
            _outputSize = outputSize;
            _weights = new float[outputSize * inputSize];
            _biases = new float[outputSize];
        }

        // For serialization
        public MlpLayer() { }

        public void InitializeHe(System.Random rng)
        {
            float std = (float)Math.Sqrt(2.0 / _inputSize);
            for (int i = 0; i < _weights.Length; i++)
            {
                _weights[i] = (float)NextGaussian(rng) * std;
            }
            Array.Clear(_biases, 0, _biases.Length);
        }

        public float[] Forward(float[] input)
        {
            var output = new float[_outputSize];
            for (int o = 0; o < _outputSize; o++)
            {
                float sum = _biases[o];
                int baseIdx = o * _inputSize;
                for (int i = 0; i < _inputSize; i++)
                {
                    sum += _weights[baseIdx + i] * input[i];
                }
                output[o] = sum;
            }
            return output;
        }

        private static double NextGaussian(System.Random rng)
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        }
    }
}
