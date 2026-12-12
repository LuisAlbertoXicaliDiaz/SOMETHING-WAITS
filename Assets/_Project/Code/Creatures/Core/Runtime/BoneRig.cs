using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Huesos de un cuerpo articulado y cinemática inversa de dos tramos, en el espacio de la raíz.</summary>
    public sealed class BoneRig
    {
        private readonly Transform root;
        private readonly Transform[] bones;
        private readonly Vector3[] rest;

        public BoneRig(Transform root, Transform[] bones)
        {
            this.root = root;
            this.bones = bones;
            rest = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = root.InverseTransformPoint(bones[i].position);
        }

        public Vector3 Rest(int bone) => rest[bone];
        public Vector3 Local(int bone) => root.InverseTransformPoint(bones[bone].position);
        public void Place(int bone, Vector3 position, Quaternion rotation) => bones[bone].SetPositionAndRotation(root.TransformPoint(position), root.rotation * rotation);
        public void Rotate(int bone, Quaternion rotation) => bones[bone].rotation = root.rotation * rotation;

        /// <summary>Lleva la punta del miembro (hueso, +1, +2) a un punto, doblando hacia pole.</summary>
        public void Solve(int i, Vector3 target, Vector3 pole)
        {
            Vector3 origin = Local(i), upperRest = rest[i + 1] - rest[i], lowerRest = rest[i + 2] - rest[i + 1], to = target - origin;
            float a = upperRest.magnitude, b = lowerRest.magnitude, d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.995f);
            Vector3 dir = to.normalized, bend = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 mid = origin + dir * (a * cos) + bend * (a * Mathf.Sqrt(1f - cos * cos));
            Vector3 restBend = Vector3.ProjectOnPlane(upperRest, rest[i + 2] - rest[i]).normalized;
            Turn(i, upperRest, mid - origin, restBend, bend);
            Turn(i + 1, lowerRest, origin + dir * d - mid, restBend, bend);
        }

        private void Turn(int bone, Vector3 restDir, Vector3 newDir, Vector3 restBend, Vector3 newBend) =>
            bones[bone].rotation = root.rotation * Quaternion.LookRotation(newDir, newBend) * Quaternion.Inverse(Quaternion.LookRotation(restDir, restBend));
    }
}
