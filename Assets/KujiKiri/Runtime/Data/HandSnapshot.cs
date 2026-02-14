using System;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public class HandSnapshot
    {
        public const int JointCount = 26;
        public const int FeatureDim = JointCount * HandJointData.FloatCount; // 182

        [SerializeField] private HandJointData[] _joints;

        public HandJointData[] Joints => _joints;

        public HandSnapshot(HandJointData[] joints)
        {
            if (joints == null || joints.Length != JointCount)
                throw new ArgumentException($"Expected {JointCount} joints, got {joints?.Length ?? 0}");
            _joints = joints;
        }

        // For serialization
        public HandSnapshot()
        {
            _joints = new HandJointData[JointCount];
        }

        public float[] ToFeatureVector()
        {
            var features = new float[FeatureDim];
            for (int i = 0; i < JointCount; i++)
            {
                _joints[i].WriteToArray(features, i * HandJointData.FloatCount);
            }
            return features;
        }

        public static HandSnapshot FromFeatureVector(float[] features)
        {
            if (features == null || features.Length != FeatureDim)
                throw new ArgumentException($"Expected {FeatureDim} features, got {features?.Length ?? 0}");

            var joints = new HandJointData[JointCount];
            for (int i = 0; i < JointCount; i++)
            {
                joints[i] = HandJointData.ReadFromArray(features, i * HandJointData.FloatCount);
            }
            return new HandSnapshot(joints);
        }
    }
}
