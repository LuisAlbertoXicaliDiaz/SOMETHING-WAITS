using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Huesos de un cuerpo articulado y cinemática inversa de dos tramos, en el espacio de la raíz.</summary>
    public sealed class BoneRig
    {
        private readonly Transform root;
        private readonly Transform[] bones;
        private readonly Vector3[] rest;
        private readonly Quaternion[] held;
        private readonly Vector3[] spin, reached, pull;
        private readonly int[] heldAt, reachedAt;

        public BoneRig(Transform root, Transform[] bones)
        {
            this.root = root;
            this.bones = bones;
            rest = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = root.InverseTransformPoint(bones[i].position);
            held = new Quaternion[bones.Length];
            spin = new Vector3[bones.Length];
            reached = new Vector3[bones.Length];
            pull = new Vector3[bones.Length];
            heldAt = new int[bones.Length];
            reachedAt = new int[bones.Length];
        }

        /// <summary>Cuánto tienen que bajar las caderas para que el pie llegue a <paramref name="reach"/> metros por delante o por detrás sin arrastrarse.</summary>
        public float Sink(int thigh, float reach)
        {
            float leg = ((rest[thigh + 1] - rest[thigh]).magnitude + (rest[thigh + 2] - rest[thigh + 1]).magnitude) * 0.985f;
            return Mathf.Max(0f, rest[thigh].y - rest[thigh + 2].y - Mathf.Sqrt(Mathf.Max(0.01f, leg * leg - reach * reach)));
        }

        public Vector3 Rest(int bone) => rest[bone];
        public Vector3 Local(int bone) => root.InverseTransformPoint(bones[bone].position);
        public void Place(int bone, Vector3 position, Quaternion rotation) => bones[bone].SetPositionAndRotation(root.TransformPoint(position), root.rotation * rotation);
        public void Rotate(int bone, Quaternion rotation) => bones[bone].rotation = root.rotation * rotation;

        /// <summary>
        /// Como Rotate, pero con peso: el hueso llega con un muelle, arrastra y se pasa un poco. Con el tronco más lento que la cabeza,
        /// el movimiento recorre el cuerpo en vez de girar todo a la vez. hz: rapidez; damping: 1 no se pasa.
        /// </summary>
        public Quaternion Swing(int bone, Quaternion rotation, float hz, float damping = 0.62f)
        {
            int frame = Time.frameCount;
            if (heldAt[bone] == 0 || frame - heldAt[bone] > 2) { held[bone] = rotation; spin[bone] = Vector3.zero; } // aparece, o vuelve de otra postura
            else if (heldAt[bone] != frame)
            {
                float left = Mathf.Min(Time.deltaTime, 0.05f), w = hz * Mathf.PI * 2f;
                while (left > 1e-5f)
                {
                    float h = Mathf.Min(left, 1f / 120f);
                    left -= h;
                    var off = rotation * Quaternion.Inverse(held[bone]);
                    if (off.w < 0f) off = new Quaternion(-off.x, -off.y, -off.z, -off.w);
                    off.ToAngleAxis(out float angle, out Vector3 axis);
                    Vector3 far = angle < 0.001f ? Vector3.zero : axis * angle;
                    spin[bone] = (spin[bone] + far * (w * w * h)) / (1f + 2f * damping * w * h + w * w * h * h);
                    float turn = spin[bone].magnitude * h;
                    if (turn > 1e-5f) held[bone] = Quaternion.AngleAxis(turn, spin[bone]) * held[bone];
                }
            }
            heldAt[bone] = frame;
            Rotate(bone, held[bone]);
            return held[bone];
        }

        /// <summary>La mano que no apoya llega con peso a donde va. En el espacio de la raíz.</summary>
        public Vector3 Reach(int bone, Vector3 target, float hz, float damping = 0.70f)
        {
            int frame = Time.frameCount;
            if (reachedAt[bone] == 0 || frame - reachedAt[bone] > 2) { reached[bone] = target; pull[bone] = Vector3.zero; }
            else if (reachedAt[bone] != frame)
            {
                float left = Mathf.Min(Time.deltaTime, 0.05f), w = hz * Mathf.PI * 2f;
                while (left > 1e-5f)
                {
                    float h = Mathf.Min(left, 1f / 120f);
                    left -= h;
                    pull[bone] = (pull[bone] + (target - reached[bone]) * (w * w * h)) / (1f + 2f * damping * w * h + w * w * h * h);
                    reached[bone] += pull[bone] * h;
                }
            }
            reachedAt[bone] = frame;
            return reached[bone];
        }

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
