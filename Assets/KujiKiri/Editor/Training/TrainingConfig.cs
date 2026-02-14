using System;
using UnityEngine;

namespace KujiKiri.Editor
{
    [Serializable]
    public class TrainingConfig
    {
        public float LearningRate = 0.01f;
        public float Momentum = 0.9f;
        public int BatchSize = 32;
        public int MaxEpochs = 200;
        public float LrDecayFactor = 0.5f;
        public int LrDecayEvery = 50;
        public float NoiseStd = 0.01f;
        public float ValidationSplit = 0.2f;
        public int EarlyStopPatience = 10;
        public int HiddenSize1 = 128;
        public int HiddenSize2 = 64;
        public int RandomSeed = 42;
    }
}
