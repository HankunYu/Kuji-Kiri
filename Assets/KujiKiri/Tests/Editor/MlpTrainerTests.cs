using KujiKiri.Editor;
using NUnit.Framework;
using UnityEngine;

namespace KujiKiri.Tests.Editor
{
    public class MlpTrainerTests
    {
        [Test]
        public void Train_ReducesLoss()
        {
            var dataset = ScriptableObject.CreateInstance<StaticGestureDataset>();

            // Create simple separable data
            var rng = new System.Random(42);
            for (int i = 0; i < 50; i++)
            {
                var jointsA = CreateJointsWithOffset(1f + (float)(rng.NextDouble() * 0.1 - 0.05));
                dataset.AddSample(new GestureSample(new GestureLabel("A"), new HandSnapshot(jointsA)));

                var jointsB = CreateJointsWithOffset(-1f + (float)(rng.NextDouble() * 0.1 - 0.05));
                dataset.AddSample(new GestureSample(new GestureLabel("B"), new HandSnapshot(jointsB)));
            }

            var config = new TrainingConfig
            {
                LearningRate = 0.01f,
                MaxEpochs = 20,
                BatchSize = 16,
                ValidationSplit = 0.2f,
                EarlyStopPatience = 100,
                NoiseStd = 0f,
                HiddenSize1 = 32,
                HiddenSize2 = 16,
                RandomSeed = 42
            };

            var trainer = new MlpTrainer(config);
            var model = trainer.Train(dataset);

            Assert.IsNotNull(model);
            Assert.IsTrue(trainer.Session.IsComplete);

            var history = trainer.Session.TrainingLossHistory;
            Assert.Greater(history[0], history[history.Count - 1]);

            Object.DestroyImmediate(dataset);
        }

        [Test]
        public void Train_ReturnsNullForInsufficientClasses()
        {
            var dataset = ScriptableObject.CreateInstance<StaticGestureDataset>();
            var joints = CreateJointsWithOffset(0f);
            dataset.AddSample(new GestureSample(new GestureLabel("OnlyOne"), new HandSnapshot(joints)));

            var config = new TrainingConfig { MaxEpochs = 5 };
            var trainer = new MlpTrainer(config);
            var model = trainer.Train(dataset);

            Assert.IsNull(model);

            Object.DestroyImmediate(dataset);
        }

        [Test]
        public void Train_EarlyStopsWhenPatient()
        {
            var dataset = ScriptableObject.CreateInstance<StaticGestureDataset>();

            // Create non-separable random data to trigger early stopping
            var rng = new System.Random(42);
            for (int i = 0; i < 40; i++)
            {
                float offset = (float)(rng.NextDouble() * 2 - 1);
                var joints = CreateJointsWithOffset(offset);
                string label = i % 2 == 0 ? "A" : "B";
                dataset.AddSample(new GestureSample(new GestureLabel(label), new HandSnapshot(joints)));
            }

            var config = new TrainingConfig
            {
                LearningRate = 0.001f,
                MaxEpochs = 500,
                BatchSize = 8,
                ValidationSplit = 0.3f,
                EarlyStopPatience = 5,
                NoiseStd = 0f,
                HiddenSize1 = 16,
                HiddenSize2 = 8,
                RandomSeed = 42
            };

            var trainer = new MlpTrainer(config);
            trainer.Train(dataset);

            // Should stop well before MaxEpochs
            Assert.Less(trainer.Session.CurrentEpoch, config.MaxEpochs);

            Object.DestroyImmediate(dataset);
        }

        private static HandJointData[] CreateJointsWithOffset(float xOffset)
        {
            var joints = new HandJointData[HandSnapshot.JointCount];
            for (int i = 0; i < joints.Length; i++)
            {
                joints[i] = new HandJointData(
                    new Vector3(xOffset, 0f, 0f),
                    Quaternion.identity);
            }
            return joints;
        }
    }
}
