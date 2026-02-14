using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace KujiKiri.Tests.Editor
{
    public class GestureDatasetJsonTests
    {
        [Test]
        public void StaticDataset_ExportImport_RoundTrips()
        {
            var dataset = ScriptableObject.CreateInstance<StaticGestureDataset>();
            var joints = CreateDefaultJoints();
            joints[0] = new HandJointData(new Vector3(1f, 2f, 3f), Quaternion.identity);
            var snapshot = new HandSnapshot(joints);
            dataset.AddSample(new GestureSample(new GestureLabel("Fist"), snapshot));

            string json = GestureDatasetJsonUtility.ExportStaticDataset(dataset);
            var imported = ScriptableObject.CreateInstance<StaticGestureDataset>();
            GestureDatasetJsonUtility.ImportStaticDataset(imported, json);

            Assert.AreEqual(1, imported.SampleCount);
            Assert.AreEqual("Fist", imported.Samples[0].Label.Name);
            Assert.AreEqual(1f, imported.Samples[0].Snapshot.Joints[0].Position.x, 1e-6f);

            Object.DestroyImmediate(dataset);
            Object.DestroyImmediate(imported);
        }

        [Test]
        public void DynamicDataset_ExportImport_RoundTrips()
        {
            var dataset = ScriptableObject.CreateInstance<DynamicGestureDataset>();
            var frames = new List<HandSnapshot>();
            for (int f = 0; f < 5; f++)
            {
                var joints = CreateDefaultJoints();
                joints[0] = new HandJointData(new Vector3(f, 0f, 0f), Quaternion.identity);
                frames.Add(new HandSnapshot(joints));
            }
            dataset.AddSequence(new GestureSequence(new GestureLabel("Wave"), frames));

            string json = GestureDatasetJsonUtility.ExportDynamicDataset(dataset);
            var imported = ScriptableObject.CreateInstance<DynamicGestureDataset>();
            GestureDatasetJsonUtility.ImportDynamicDataset(imported, json);

            Assert.AreEqual(1, imported.SequenceCount);
            Assert.AreEqual("Wave", imported.Sequences[0].Label.Name);
            Assert.AreEqual(5, imported.Sequences[0].FrameCount);
            Assert.AreEqual(3f, imported.Sequences[0].Frames[3].Joints[0].Position.x, 1e-6f);

            Object.DestroyImmediate(dataset);
            Object.DestroyImmediate(imported);
        }

        [Test]
        public void StaticDataset_ImportEmpty_ClearsExisting()
        {
            var dataset = ScriptableObject.CreateInstance<StaticGestureDataset>();
            var joints = CreateDefaultJoints();
            dataset.AddSample(new GestureSample(new GestureLabel("Old"), new HandSnapshot(joints)));

            GestureDatasetJsonUtility.ImportStaticDataset(dataset, "{\"samples\":[]}");

            Assert.AreEqual(0, dataset.SampleCount);

            Object.DestroyImmediate(dataset);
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
