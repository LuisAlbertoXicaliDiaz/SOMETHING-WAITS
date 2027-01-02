using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// La actuación: los movimientos de Blender (Resources/Cine), la mirada, la cara y lo que lleva en las manos. Se encadena en cada fotograma
    /// y todo sale del instante: <c>actor.Act("Alerta", t).Mix("Susto", t - 3f, k).Look(at, 1f).Show(t)</c>.
    /// </summary>
    public sealed partial class EscapeActor
    {
        private const int Spine = 1, ChestBone = 2, Neck = 3, Head = 4, LeftHand = 7, RightHand = 10, LeftFoot = 13, RightFoot = 16;

        private IFilmBody body;
        private readonly FilmPose pose = new(), other = new();
        private SkinnedMeshRenderer face;
        private int blink = -1, sideways = -1, upward = -1, brows = -1;
        private FilmTorch torch;
        private Transform radio;
        private Vector3 gazeAt;
        private float gaze, flinch, nod, turnHead, brow, lids;

        /// <summary>Quién es, en el orden de PlayerLook; 8, Vanesa de niña.</summary>
        public int Person { get; private set; }
        public bool Acts => body != null;
        /// <summary>Entre los ojos, en el mundo: para encuadrar la cara de cada uno, mida lo que mida.</summary>
        public Vector3 Eyes => body == null ? head.position + Vector3.up * 0.1f : Joint(Head) + all[Head].rotation * new Vector3(0f, 0.085f, 0.07f) * (body.Rest[Head].y / 1.55f);

        private void FindBody()
        {
            foreach (var h in hands) if (h is IFilmBody b) body = b;
            if (body != null) Person = body.Person;
            foreach (var r in Root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null || r.sharedMesh.blendShapeCount == 0) continue;
                face = r;
                for (int i = 0; i < r.sharedMesh.blendShapeCount; i++)
                {
                    string n = r.sharedMesh.GetBlendShapeName(i);
                    if (n.EndsWith("Parpadeo")) blink = i;
                    else if (n.EndsWith("MiradaX")) sideways = i;
                    else if (n.EndsWith("MiradaY")) upward = i;
                    else if (n.EndsWith("Cejas")) brows = i;
                }
            }
        }

        // ---------------- La postura ----------------

        /// <summary>Un movimiento, por segundos desde que empieza. Los de una vez se quedan en su último fotograma.</summary>
        public EscapeActor Act(string clip, float seconds) { Sample(clip, seconds, false, pose); return Clean(); }
        /// <summary>Una marcha, por metros andados: los pies no patinan.</summary>
        public EscapeActor Pace(string clip, float metres) { Sample(clip, metres, true, pose); return Clean(); }
        /// <summary>Mezcla otro movimiento encima: 0 nada, 1 del todo.</summary>
        public EscapeActor Mix(string clip, float seconds, float k) => Blend(clip, seconds, false, k);
        public EscapeActor MixPace(string clip, float metres, float k) => Blend(clip, metres, true, k);

        private EscapeActor Clean()
        {
            (gaze, flinch, nod, turnHead, brow, lids) = (0f, 0f, 0f, 0f, 0f, 0f);
            return this;
        }

        private EscapeActor Blend(string clip, float at, bool paced, float k)
        {
            if (k <= 0f || body == null) return this;
            Sample(clip, at, paced, other);
            FilmPose.Mix(pose, other, Mathf.Clamp01(k), pose);
            return this;
        }

        private void Sample(string clip, float at, bool paced, FilmPose to)
        {
            if (body == null || !body.TryClip(clip, out var c)) return;
            at /= paced ? Mathf.Max(0.05f, c.Metres) : Mathf.Max(0.05f, c.Seconds);
            body.Sample(clip, c.Loop ? Mathf.Repeat(at, 1f) : Mathf.Clamp01(at), to);
        }

        /// <summary>Busca un punto del mundo con los ojos, la cabeza y algo de los hombros.</summary>
        public EscapeActor Look(Vector3 at, float weight) { (gazeAt, gaze) = (at, weight); return this; }
        /// <summary>Se encoge de golpe (0–1).</summary>
        public EscapeActor Flinch(float k) { flinch = k; return this; }
        /// <summary>Añade giro de cabeza, en grados: hacia los lados y hacia abajo.</summary>
        public EscapeActor Nod(float yaw, float down) { (turnHead, nod) = (yaw, down); return this; }
        /// <summary>Cejas de miedo y párpados caídos (0–1).</summary>
        public EscapeActor Feel(float fear, float tired = 0f) { (brow, lids) = (fear, tired); return this; }

        /// <summary>Pone la postura en el cuerpo. <see cref="Root"/> tiene que estar ya en su sitio.</summary>
        public EscapeActor Show(float t)
        {
            if (body == null) { Stand(t, flinch, turnHead); return this; }
            foreach (var h in hands) h.Release();
            var r = Root.rotation;
            hips.position = Root.TransformPoint(body.Rest[0] + pose.Hips + Vector3.down * (0.05f * flinch));
            for (int i = 0; i < FilmPose.Bones; i++) if (all[i] != null) all[i].rotation = r * pose.Turn[i];

            Vector3 chestward = Vector3.ProjectOnPlane(all[ChestBone].rotation * Vector3.forward, r * Vector3.up);
            var heading = chestward.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(chestward, r * Vector3.up) : r; // al volverse, el cuerpo gira sobre la raíz

            // La mirada se reparte: los ojos llegan primero y más lejos; la cabeza, luego; los hombros, apenas.
            float yaw = turnHead, pitch = nod, eyeX = 0f, eyeY = 0f;
            if (gaze > 0f)
            {
                Vector3 to = Quaternion.Inverse(all[Head].rotation) * (gazeAt - Joint(Head) - r * (Vector3.up * 0.09f));
                float wantX = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, wantY = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                float headX = Mathf.Clamp(wantX, -72f, 72f) * 0.88f, headY = Mathf.Clamp(wantY, -38f, 42f) * 0.80f;
                (yaw, pitch) = (yaw + headX * gaze, pitch + headY * gaze);
                (eyeX, eyeY) = (Mathf.Clamp(wantX - headX, -20f, 20f) * gaze, Mathf.Clamp(wantY - headY, -15f, 15f) * gaze);
            }
            Add(Spine, 5f * flinch, 0f);
            Add(ChestBone, 9f * flinch + pitch * 0.05f, yaw * 0.10f);
            Add(Neck, 8f * flinch + pitch * 0.40f, yaw * 0.45f);
            Add(Head, 7f * flinch + pitch, yaw);

            body.Close(0, pose.Left);
            body.Close(1, pose.Right);
            body.Toes(Toe(LeftFoot), Toe(RightFoot));
            Express(t, eyeX, eyeY);
            return this;

            void Add(int bone, float down, float side) => all[bone].rotation = Quaternion.AngleAxis(side, r * Vector3.up) * Quaternion.AngleAxis(down, heading * Vector3.right) * all[bone].rotation;
        }

        /// <summary>Solo la cara, para las posturas calculadas de la camioneta: parpadea, mira y teme.</summary>
        public void Alive(float t, float fear)
        {
            (gaze, lids, brow) = (0f, 0f, fear);
            Express(t, 0f, 0f);
        }

        /// <summary>Con el talón levantado, la puntera se queda en el suelo.</summary>
        private float Toe(int foot)
        {
            Vector3 f = Quaternion.Inverse(Root.rotation) * (all[foot].rotation * Vector3.forward);
            float down = -Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg, high = Root.InverseTransformPoint(Joint(foot)).y - body.Rest[foot].y;
            return down <= 0f ? 0f : Mathf.Min(down, 48f) * Mathf.InverseLerp(0.30f, 0.12f, high);
        }

        /// <summary>Una articulación del cuerpo que se ve (sus huesos miden distinto que los del esqueleto del juego).</summary>
        private Vector3 Joint(int i)
        {
            int up = FilmPose.Parent[i];
            return up < 0 ? hips.position : Joint(up) + all[up].rotation * (body.Rest[i] - body.Rest[up]);
        }

        private void Express(float t, float eyeX, float eyeY)
        {
            if (face == null) return;
            // Parpadeo y mirada sin azar acumulado: cada uno con su compás.
            float beat = t * 0.34f + Order * 0.37f + Person * 0.11f, n = Mathf.Floor(beat), into = (beat - n - 0.55f * Hash(n)) / 0.34f;
            float shut = into is > 0f and < 0.17f ? Mathf.Sin(into / 0.17f * Mathf.PI) : 0f;
            float step = Mathf.Floor(t * 1.3f + Order * 0.61f);
            float darts = 1f - 0.7f * gaze;
            eyeX += (Hash(step) - 0.5f) * 9f * darts;
            eyeY += (Hash(step + 31f) - 0.5f) * 5f * darts;
            Shape(blink, Mathf.Max(shut, lids * 0.55f) - 0.12f * brow);
            Shape(sideways, -eyeX / 24f);
            Shape(upward, -eyeY / 18f);
            Shape(brows, brow);

            void Shape(int i, float k) { if (i >= 0) face.SetBlendShapeWeight(i, Mathf.Clamp(k, -1f, 1f) * 100f); }
            float Hash(float x) => Mathf.Repeat(Mathf.Sin(x * 12.9898f + Order * 4.1f + Person * 7.7f) * 43758.55f, 1f);
        }

        // ---------------- Lo que lleva ----------------

        public void GiveTorch(in FilmTorchParts parts, bool shadows)
        {
            torch ??= new FilmTorch(parts, Root, shadows);
            torch.Hide();
        }

        public void GiveRadio()
        {
            if (radio == null) radio = FilmProps.Make("Radio", Root);
        }

        /// <summary>La mano derecha apunta la linterna a un punto del mundo; sin llamarla, la linterna no se ve.</summary>
        public EscapeActor Shine(Vector3 at, Camera eye, float power)
        {
            if (torch == null || body == null) return this;
            Vector3 wrist = Joint(RightHand), aim = (at - wrist).normalized, fwd = Root.forward;
            aim = Vector3.RotateTowards(fwd, aim, 52f * Mathf.Deg2Rad, 0f); // la muñeca no da para más
            Vector3 palm = Vector3.ProjectOnPlane(Root.up - Root.right, aim).normalized;
            Vector3 fingers = aim * 0.766f + Vector3.Cross(aim, palm) * 0.643f; // cruza la palma en diagonal, el pulgar hacia el cristal
            Vector3 point = wrist + fingers * body.Grasp.x + palm * body.Grasp.y;
            foreach (var h in hands) h.Place(1, point, fingers, palm, 0.95f, 1f);
            torch.Place(point, Quaternion.LookRotation(aim, Root.up), eye, power);
            return this;
        }

        public void HideTorch() => torch?.Hide();

        /// <summary>La radio, derecha en la mano izquierda: a la altura del pecho mientras escucha y junto a la boca cuando habla (0–1). Después de <see cref="Show"/>.</summary>
        public EscapeActor HoldRadio(bool on, float talks = 0f)
        {
            FilmProps.Show(radio, on);
            if (!on || radio == null || body == null) return this;
            var r = Root.rotation;
            float size = body.Rest[Head].y / 1.55f;
            Vector3 mouth = Eyes + all[Head].rotation * new Vector3(0f, -0.068f, 0.012f) * size;
            Vector3 listening = Joint(ChestBone) + r * new Vector3(-0.07f, 0.04f, 0.30f) * size, talking = mouth + r * new Vector3(-0.035f, -0.062f, 0.085f) * size;
            Vector3 point = Vector3.Lerp(listening, talking, talks) + r * Vector3.forward * (0.06f * Mathf.Sin(talks * Mathf.PI)); // en arco, sin rozar el pecho
            Vector3 up = r * Vector3.Slerp(new Vector3(0.25f, 1f, 0.45f).normalized, new Vector3(0.22f, 1f, -0.12f).normalized, talks);
            Vector3 fingers = Vector3.ProjectOnPlane(r * new Vector3(0.80f, 0.25f, 0.60f), up).normalized, palm = Vector3.Cross(up, fingers);
            foreach (var h in hands) h.Place(0, point, fingers, palm, 0.9f, 1f);
            radio.SetPositionAndRotation(point, Quaternion.LookRotation(-palm, up));
            return this;
        }
    }
}
