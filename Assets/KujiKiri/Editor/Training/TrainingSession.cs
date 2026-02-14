using System.Collections.Generic;

namespace KujiKiri.Editor
{
    public class TrainingSession
    {
        public int CurrentEpoch;
        public float CurrentLoss;
        public float ValidationLoss;
        public float BestValidationLoss = float.MaxValue;
        public int EpochsSinceImprovement;
        public bool IsComplete;
        public bool WasEarlyStopped;
        public List<float> TrainingLossHistory = new List<float>();
        public List<float> ValidationLossHistory = new List<float>();
        public float CurrentLearningRate;
        public float Accuracy;

        public void RecordEpoch(float trainLoss, float valLoss, float lr, float accuracy)
        {
            CurrentEpoch++;
            CurrentLoss = trainLoss;
            ValidationLoss = valLoss;
            CurrentLearningRate = lr;
            Accuracy = accuracy;

            TrainingLossHistory.Add(trainLoss);
            ValidationLossHistory.Add(valLoss);

            if (valLoss < BestValidationLoss)
            {
                BestValidationLoss = valLoss;
                EpochsSinceImprovement = 0;
            }
            else
            {
                EpochsSinceImprovement++;
            }
        }
    }
}
