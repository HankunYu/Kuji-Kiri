using System;
using UnityEngine;

namespace KujiKiri
{
    [Serializable]
    public struct HandJointData
    {
        public Vector3 Position;
        public Quaternion Rotation;

        public const int FloatCount = 7;

        public HandJointData(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public void WriteToArray(float[] array, int offset)
        {
            array[offset] = Position.x;
            array[offset + 1] = Position.y;
            array[offset + 2] = Position.z;
            array[offset + 3] = Rotation.x;
            array[offset + 4] = Rotation.y;
            array[offset + 5] = Rotation.z;
            array[offset + 6] = Rotation.w;
        }

        public static HandJointData ReadFromArray(float[] array, int offset)
        {
            return new HandJointData(
                new Vector3(array[offset], array[offset + 1], array[offset + 2]),
                new Quaternion(array[offset + 3], array[offset + 4], array[offset + 5], array[offset + 6])
            );
        }
    }
}
