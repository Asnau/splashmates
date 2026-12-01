using UnityEngine;

// Contacts use the physics pose; rendering may use an interpolated pose. Unity rotations are unit quaternions.
internal static class SplatterAttachmentPose
{
    internal static Vector3 ToVisualPoint(Vector3 point, Vector3 physicsPosition, Quaternion physicsRotation,
        Vector3 visualPosition, Quaternion visualRotation)
    {
        Quaternion inverse = new Quaternion(-physicsRotation.x, -physicsRotation.y, -physicsRotation.z, physicsRotation.w);
        return visualPosition + visualRotation * (inverse * (point - physicsPosition));
    }

    internal static Vector3 ToVisualDirection(Vector3 direction, Quaternion physicsRotation, Quaternion visualRotation)
    {
        Quaternion inverse = new Quaternion(-physicsRotation.x, -physicsRotation.y, -physicsRotation.z, physicsRotation.w);
        return visualRotation * (inverse * direction);
    }
}
