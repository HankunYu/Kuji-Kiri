using NUnit.Framework;
using UnityEngine;

namespace KujiKiri.Tests
{
    public class HandSnapshotTests
    {
        [Test]
        public void ToFeatureVector_ReturnsCorrectDimension()
        {
            var joints = CreateDefaultJoints();
            var snapshot = new HandSnapshot(joints);

            float[] features = snapshot.ToFeatureVector();

            Assert.AreEqual(HandSnapshot.FeatureDim, features.Length);
        }

        [Test]
        public void ToFeatureVector_CorrectlyPacksData()
        {
            var joints = CreateDefaultJoints();
            joints[0] = new HandJointData(
                new Vector3(1f, 2f, 3f),
                new Quaternion(0.1f, 0.2f, 0.3f, 0.9f)
            );
            var snapshot = new HandSnapshot(joints);

            float[] features = snapshot.ToFeatureVector();

            Assert.AreEqual(1f, features[0], 1e-6f);
            Assert.AreEqual(2f, features[1], 1e-6f);
            Assert.AreEqual(3f, features[2], 1e-6f);
            Assert.AreEqual(0.1f, features[3], 1e-6f);
            Assert.AreEqual(0.2f, features[4], 1e-6f);
            Assert.AreEqual(0.3f, features[5], 1e-6f);
            Assert.AreEqual(0.9f, features[6], 1e-6f);
        }

        [Test]
        public void FromFeatureVector_RoundTrips()
        {
            var joints = CreateDefaultJoints();
            joints[5] = new HandJointData(
                new Vector3(0.5f, -0.3f, 0.8f),
                new Quaternion(0f, 0f, 0f, 1f)
            );
            var original = new HandSnapshot(joints);

            float[] features = original.ToFeatureVector();
            var restored = HandSnapshot.FromFeatureVector(features);

            for (int i = 0; i < HandSnapshot.JointCount; i++)
            {
                Assert.AreEqual(original.Joints[i].Position.x, restored.Joints[i].Position.x, 1e-6f);
                Assert.AreEqual(original.Joints[i].Position.y, restored.Joints[i].Position.y, 1e-6f);
                Assert.AreEqual(original.Joints[i].Position.z, restored.Joints[i].Position.z, 1e-6f);
                Assert.AreEqual(original.Joints[i].Rotation.x, restored.Joints[i].Rotation.x, 1e-6f);
                Assert.AreEqual(original.Joints[i].Rotation.y, restored.Joints[i].Rotation.y, 1e-6f);
                Assert.AreEqual(original.Joints[i].Rotation.z, restored.Joints[i].Rotation.z, 1e-6f);
                Assert.AreEqual(original.Joints[i].Rotation.w, restored.Joints[i].Rotation.w, 1e-6f);
            }
        }

        [Test]
        public void Constructor_ThrowsOnNullJoints()
        {
            Assert.Throws<System.ArgumentException>(() => new HandSnapshot(null));
        }

        [Test]
        public void Constructor_ThrowsOnWrongJointCount()
        {
            var joints = new HandJointData[10];
            Assert.Throws<System.ArgumentException>(() => new HandSnapshot(joints));
        }

        [Test]
        public void FromFeatureVector_ThrowsOnWrongDimension()
        {
            var features = new float[100];
            Assert.Throws<System.ArgumentException>(() => HandSnapshot.FromFeatureVector(features));
        }

        [Test]
        public void NormalizeQuaternion_FlipsWhenWNegative()
        {
            var q = new Quaternion(0.1f, 0.2f, 0.3f, -0.9f);
            var normalized = HandFeatureExtractor.NormalizeQuaternion(q);

            Assert.Greater(normalized.w, 0f);
            Assert.AreEqual(-q.x, normalized.x, 1e-6f);
            Assert.AreEqual(-q.y, normalized.y, 1e-6f);
            Assert.AreEqual(-q.z, normalized.z, 1e-6f);
            Assert.AreEqual(-q.w, normalized.w, 1e-6f);
        }

        [Test]
        public void NormalizeQuaternion_PreservesWhenWPositive()
        {
            var q = new Quaternion(0.1f, 0.2f, 0.3f, 0.9f);
            var normalized = HandFeatureExtractor.NormalizeQuaternion(q);

            Assert.AreEqual(q.x, normalized.x, 1e-6f);
            Assert.AreEqual(q.y, normalized.y, 1e-6f);
            Assert.AreEqual(q.z, normalized.z, 1e-6f);
            Assert.AreEqual(q.w, normalized.w, 1e-6f);
        }

        [Test]
        public void FeatureDim_Is182()
        {
            Assert.AreEqual(182, HandSnapshot.FeatureDim);
        }

        [Test]
        public void JointCount_Is26()
        {
            Assert.AreEqual(26, HandSnapshot.JointCount);
        }

        private static HandJointData[] CreateDefaultJoints()
        {
            var joints = new HandJointData[HandSnapshot.JointCount];
            for (int i = 0; i < joints.Length; i++)
            {
                joints[i] = new HandJointData(Vector3.zero, Quaternion.identity);
            }
            return joints;
        }
    }
}
