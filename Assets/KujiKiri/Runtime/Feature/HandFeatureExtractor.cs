using UnityEngine;
using UnityEngine.XR.Hands;

namespace KujiKiri
{
    public static class HandFeatureExtractor
    {
        public static bool TryExtract(XRHand hand, out HandSnapshot snapshot)
        {
            snapshot = null;

            XRHandJoint wristJoint = hand.GetJoint(XRHandJointID.Wrist);
            if (!wristJoint.TryGetPose(out Pose wristPose))
                return false;

            Quaternion wristInvRot = Quaternion.Inverse(wristPose.rotation);
            Vector3 wristPos = wristPose.position;

            var joints = new HandJointData[HandSnapshot.JointCount];
            int index = 0;

            for (var jointId = XRHandJointID.BeginMarker; jointId < XRHandJointID.EndMarker; jointId++)
            {
                if (index >= HandSnapshot.JointCount)
                    break;

                XRHandJoint joint = hand.GetJoint(jointId);
                if (!joint.TryGetPose(out Pose pose))
                    return false;

                // Transform to wrist-local coordinate system
                Vector3 localPos = wristInvRot * (pose.position - wristPos);
                Quaternion localRot = wristInvRot * pose.rotation;

                // Force w>0 to eliminate antipodal ambiguity
                localRot = NormalizeQuaternion(localRot);

                joints[index++] = new HandJointData(localPos, localRot);
            }

            snapshot = new HandSnapshot(joints);
            return true;
        }

        public static Quaternion NormalizeQuaternion(Quaternion q)
        {
            if (q.w < 0f)
                return new Quaternion(-q.x, -q.y, -q.z, -q.w);
            return q;
        }
    }
}
