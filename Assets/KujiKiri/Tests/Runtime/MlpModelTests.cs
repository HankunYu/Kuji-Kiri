using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace KujiKiri.Tests
{
    public class MlpModelTests
    {
        [Test]
        public void Predict_OutputSumsToOne()
        {
            var labels = new List<GestureLabel>
            {
                new GestureLabel("A"),
                new GestureLabel("B"),
                new GestureLabel("C")
            };
            var model = new MlpModel(HandSnapshot.FeatureDim, 128, 64, labels);
            model.Initialize(42);

            var input = new float[HandSnapshot.FeatureDim];
            float[] output = model.Predict(input);

            Assert.AreEqual(3, output.Length);
            float sum = 0f;
            for (int i = 0; i < output.Length; i++) sum += output[i];
            Assert.AreEqual(1f, sum, 1e-5f);
        }

        [Test]
        public void Predict_AllProbabilitiesPositive()
        {
            var labels = new List<GestureLabel>
            {
                new GestureLabel("A"),
                new GestureLabel("B")
            };
            var model = new MlpModel(HandSnapshot.FeatureDim, 128, 64, labels);
            model.Initialize(42);

            var input = new float[HandSnapshot.FeatureDim];
            float[] output = model.Predict(input);

            for (int i = 0; i < output.Length; i++)
            {
                Assert.Greater(output[i], 0f);
            }
        }

        [Test]
        public void PredictLabel_ReturnsValidLabel()
        {
            var labels = new List<GestureLabel>
            {
                new GestureLabel("Fist"),
                new GestureLabel("Open")
            };
            var model = new MlpModel(HandSnapshot.FeatureDim, 128, 64, labels);
            model.Initialize(42);

            var input = new float[HandSnapshot.FeatureDim];
            var (label, confidence) = model.PredictLabel(input);

            Assert.IsTrue(label == labels[0] || label == labels[1]);
            Assert.Greater(confidence, 0f);
            Assert.LessOrEqual(confidence, 1f);
        }

        [Test]
        public void ForwardWithCache_ProducesCorrectLayerCount()
        {
            var labels = new List<GestureLabel>
            {
                new GestureLabel("A"),
                new GestureLabel("B")
            };
            var model = new MlpModel(HandSnapshot.FeatureDim, 128, 64, labels);
            model.Initialize(42);

            var input = new float[HandSnapshot.FeatureDim];
            var (preActs, acts) = model.ForwardWithCache(input);

            Assert.AreEqual(3, preActs.Length);
            Assert.AreEqual(4, acts.Length);
        }

        [Test]
        public void ActivationFunctions_ReLU_ZerosNegatives()
        {
            var values = new float[] { -2f, -1f, 0f, 1f, 2f };
            ActivationFunctions.ReLU(values);

            Assert.AreEqual(0f, values[0]);
            Assert.AreEqual(0f, values[1]);
            Assert.AreEqual(0f, values[2]);
            Assert.AreEqual(1f, values[3]);
            Assert.AreEqual(2f, values[4]);
        }

        [Test]
        public void ActivationFunctions_Softmax_SumsToOne()
        {
            var values = new float[] { 1f, 2f, 3f, 4f };
            ActivationFunctions.Softmax(values);

            float sum = 0f;
            for (int i = 0; i < values.Length; i++) sum += values[i];
            Assert.AreEqual(1f, sum, 1e-5f);
        }

        [Test]
        public void ActivationFunctions_Softmax_PreservesOrder()
        {
            var values = new float[] { 1f, 2f, 3f };
            ActivationFunctions.Softmax(values);

            Assert.Greater(values[2], values[1]);
            Assert.Greater(values[1], values[0]);
        }

        [Test]
        public void ActivationFunctions_Softmax_HandlesLargeValues()
        {
            var values = new float[] { 1000f, 1001f, 1002f };
            ActivationFunctions.Softmax(values);

            float sum = 0f;
            for (int i = 0; i < values.Length; i++) sum += values[i];
            Assert.AreEqual(1f, sum, 1e-5f);

            for (int i = 0; i < values.Length; i++)
            {
                Assert.IsFalse(float.IsNaN(values[i]));
                Assert.IsFalse(float.IsInfinity(values[i]));
            }
        }

        [Test]
        public void MlpLayer_Forward_CorrectOutputSize()
        {
            var layer = new MlpLayer(10, 5);
            layer.InitializeHe(new System.Random(42));

            var input = new float[10];
            var output = layer.Forward(input);

            Assert.AreEqual(5, output.Length);
        }
    }
}
