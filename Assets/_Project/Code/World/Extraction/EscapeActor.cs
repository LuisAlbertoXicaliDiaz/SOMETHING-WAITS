using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Copia de un personaje para la cinemática final. Toda su postura sale del instante y de lo que ha andado
    /// (nada acumulado), así todos los equipos ven lo mismo. Los pies se apoyan: no patina. Los movimientos de Blender, en EscapeActor.Motion.cs;
    /// aquí, el montaje y las posturas calculadas de la camioneta.
    /// </summary>
    public sealed partial class EscapeActor
    {
        private const float FootHeight = 0.10f, Stride = 1.12f;
        private readonly Transform hips, spine, chest, neck, head;
        private readonly Transform[] arm = new Transform[6], leg = new Transform[6]; // izquierda (0–2) y derecha (3–5)
        private readonly Vector3 hipsRest;
        private readonly Vector3[] footRest = new Vector3[2];
        private readonly Transform[] all;
        private readonly IEscapeHands[] hands;
        /// <summary>De la articulación de la cabeza a lo más alto que lleva encima (pelo, casco, sombrero).</summary>
        private readonly float crown;

        public Transform Root { get; }
        public Transform Slot { get; }
        public int Order { get; }
        public Vector3 Chest => chest != null ? chest.position : Root.position + Root.up * 1.25f;
        public Vector3 Shoulder(int side) => arm[side * 3] != null ? arm[side * 3].position : Chest;

        private EscapeActor(Transform root, Transform slot, int order, IEscapeHands[] hands)
        {
            this.hands = hands;
            crown = CrownOf(root);
            Root = root;
            Slot = slot;
            Order = order;
            hips = Find("Hips"); spine = Find("Spine"); chest = Find("Chest"); neck = Find("Neck"); head = Find("Head");
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "Left" : "Right";
                arm[s * 3] = Find(side + "UpperArm"); arm[s * 3 + 1] = Find(side + "LowerArm"); arm[s * 3 + 2] = Find(side + "Hand");
                leg[s * 3] = Find(side + "UpperLeg"); leg[s * 3 + 1] = Find(side + "LowerLeg"); leg[s * 3 + 2] = Find(side + "Foot");
            }
            all = new[] { hips, spine, chest, neck, head, arm[0], arm[1], arm[2], arm[3], arm[4], arm[5], leg[0], leg[1], leg[2], leg[3], leg[4], leg[5] };
            FindBody();
            Neutral();
            if (hips == null || leg[2] == null || leg[5] == null) return;
            // La figura se copia tal como estaba al escapar (agachada, a media zancada…): se pone de pie sobre sus piernas.
            Vector3 h = Root.InverseTransformPoint(hips.position);
            float low = Mathf.Min(Root.InverseTransformPoint(leg[2].position).y, Root.InverseTransformPoint(leg[5].position).y);
            hipsRest = new Vector3(0f, h.y - low + FootHeight, 0f);
            hips.position = Root.TransformPoint(hipsRest);
            for (int s = 0; s < 2; s++) footRest[s] = Root.InverseTransformPoint(leg[s * 3 + 2].position);
        }

        /// <param name="look">Nombre en PlayerLook para que lo interprete otro personaje (Andrés, aunque nadie lo lleve); null, el que lleva.</param>
        public static EscapeActor Create(Transform player, Transform slot, int order, string look = null)
        {
            var model = player.Find("Character");
            if (model == null || slot == null) return null;
            var copy = Object.Instantiate(model.gameObject, slot, false);
            copy.name = "Figura_" + order;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            if (look != null)
                foreach (Transform t in copy.transform)
                    if (t.name.StartsWith("Look_")) t.gameObject.SetActive(t.name == "Look_" + look);
            var hands = new System.Collections.Generic.List<IEscapeHands>();
            foreach (var h in copy.GetComponentsInChildren<IEscapeHands>()) if (h.Follower != null) hands.Add(h.Follower);
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.Destroy(b);
            var from = model.GetComponentsInChildren<Renderer>(true);
            var to = copy.GetComponentsInChildren<Renderer>(true);
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < to.Length; i++)
            {
                if (i < from.Length)
                {
                    from[i].GetPropertyBlock(block);
                    to[i].SetPropertyBlock(block);
                }
                to[i].enabled = true;
                to[i].forceRenderingOff = false; // a quien juega se le oculta su propia cabeza
                to[i].shadowCastingMode = ShadowCastingMode.On;
                if (to[i] is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            }
            return new EscapeActor(copy.transform, slot, order, hands.ToArray());
        }

        /// <summary>Se mide en la pose de reposo de la malla: así da igual cómo estuviera la cabeza al escapar.</summary>
        private static float CrownOf(Transform root)
        {
            float top = 0.2f;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = skin.sharedMesh;
                int head = System.Array.FindIndex(skin.bones, b => b != null && b.name == "SW_Head"), hips = System.Array.FindIndex(skin.bones, b => b != null && b.name == "SW_Hips");
                if (mesh == null || head < 0 || hips < 0) continue;
                Vector3 at = mesh.bindposes[head].inverse.GetPosition(), up = (at - mesh.bindposes[hips].inverse.GetPosition()).normalized, size = mesh.bounds.extents;
                up = Mathf.Abs(up.y) > Mathf.Abs(up.z) ? Vector3.up * Mathf.Sign(up.y) : Vector3.forward * Mathf.Sign(up.z); // según de dónde venga la malla
                float reach = Vector3.Dot(mesh.bounds.center - at, up) + Mathf.Abs(size.x * up.x) + Mathf.Abs(size.y * up.y) + Mathf.Abs(size.z * up.z);
                top = Mathf.Max(top, reach * skin.transform.lossyScale.y);
            }
            return Mathf.Min(top, 0.5f);
        }

        private Transform Find(string name)
        {
            foreach (var t in Root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private void Neutral()
        {
            foreach (var t in all) if (t != null) t.rotation = Root.rotation;
            foreach (var h in hands) h.Release();
        }

        /// <summary>De pie en la cabina: respira, mira a los demás y se encoge con cada golpe.</summary>
        public void Stand(float t, float flinch, float glance, float up = 0f)
        {
            float breathe = Mathf.Sin(t * 2.4f + Order * 1.37f);
            Body(-0.015f - 0.10f * flinch + breathe * 0.003f, 6f * flinch, breathe * 0.9f + 9f * flinch, 0f);
            Turn(neck, breathe * 0.4f + 4f * flinch - 14f * up, glance * 0.3f, 0f);
            Turn(head, 12f * flinch - 26f * up, glance * (1f - flinch), 0f);
            for (int s = 0; s < 2; s++)
            {
                Leg(s, footRest[s] + new Vector3(0f, 0f, s == 0 ? 0.05f : -0.04f), 0f);
                Arm(s, 0f, breathe, flinch * 0.85f);
            }
        }

        /// <param name="walked">Metros andados.</param>
        /// <param name="moving">0 parado, 1 andando.</param>
        /// <param name="limp">0 anda bien; 1 cojea apoyado en alguien.</param>
        /// <param name="hurry">0 anda; 1 corre.</param>
        public void Walk(float t, float walked, float moving, float limp, float headYaw, float hurry = 0f)
        {
            float stride = Mathf.Lerp(Stride, 2.5f, hurry), run = hurry * moving, phase = walked / stride, breathe = Mathf.Sin(t * 2.2f + Order * 1.37f), wave = Mathf.Sin(phase * Mathf.PI * 2f) * moving;
            float dip = limp * 0.05f * Mathf.Max(0f, wave);
            Body(-0.035f - 0.06f * run - Mathf.Cos(phase * Mathf.PI * 4f) * Mathf.Lerp(0.014f, 0.045f, hurry) * moving - dip, 3f * moving + 9f * limp + 13f * run, 3f * moving + 10f * limp + 12f * run + breathe, -wave * 3f - 6f * limp);
            Turn(chest, 3f * moving + 10f * limp + 12f * run + breathe, -wave * 6f + headYaw * 0.35f, -4f * limp);
            Turn(neck, 12f * limp, headYaw * 0.7f, 0f);
            Turn(head, 16f * limp + 2f, headYaw, 0f);
            for (int s = 0; s < 2; s++)
            {
                float p = Mathf.Repeat(phase + s * 0.5f, 1f), short_ = 1f - limp * (s == 1 ? 0.45f : 0.2f);
                float duty = Mathf.Lerp(0.60f, 0.36f, hurry);
                float reach = stride * duty * 0.5f, along, lift = 0f, toe;
                if (p < duty)
                {
                    float u = p / duty;
                    along = Mathf.Lerp(reach, -reach, u);
                    toe = Mathf.Lerp(-12f, 0f, Mathf.Clamp01(u * 5f)) + Mathf.Lerp(0f, 26f, Mathf.Clamp01((u - 0.7f) / 0.3f));
                }
                else
                {
                    float u = (p - duty) / (1f - duty), e = u * u * (3f - 2f * u);
                    along = Mathf.Lerp(-reach, reach, e);
                    lift = Mathf.Sin(u * Mathf.PI) * Mathf.Lerp(0.11f, 0.30f, hurry) * short_;
                    toe = Mathf.Lerp(32f, -12f, e);
                }
                Leg(s, footRest[s] + new Vector3(0f, (lift + Mathf.Max(0f, Mathf.Sin(toe * Mathf.Deg2Rad)) * 0.09f) * moving, along * moving), toe * moving);
                Arm(s, (s == 0 ? 1f : -1f) * -wave * Mathf.Lerp(0.17f, 0.27f, hurry), breathe, 0f, run);
            }
        }

        /// <summary>
        /// Sentado o agachado (la camioneta del bosque). Todo en metros desde <see cref="Root"/>: la cadera y los dos tobillos.
        /// Las manos quedan sobre las rodillas; <see cref="Hold"/>, después, las lleva a otro sitio.
        /// </summary>
        public void Seat(float t, Vector3 hip, Vector3 leftFoot, Vector3 rightFoot, float lean, float headYaw, float flinch)
        {
            float breathe = Mathf.Sin(t * 2.4f + Order * 1.37f);
            Neutral();
            if (hips != null) hips.position = Root.TransformPoint(hip + Vector3.down * (0.07f * flinch));
            lean += 14f * flinch;
            Turn(hips, lean * 0.6f, 0f, 0f);
            Turn(spine, lean * 0.85f, headYaw * 0.08f, 0f);
            Turn(chest, lean + breathe * 0.9f, headYaw * 0.22f, 0f);
            Turn(neck, lean * 0.6f + 6f * flinch, headYaw * 0.6f, 0f);
            Turn(head, 12f * flinch, headYaw, 0f);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Vector3 foot = s == 0 ? leftFoot : rightFoot;
                TwoBone.Solve(leg[s * 3], leg[s * 3 + 1], leg[s * 3 + 2], Root.TransformPoint(foot), Root.TransformDirection(new Vector3(side * 0.22f, 0.8f, 0.6f)));
                Turn(leg[s * 3 + 2], 0f, side * 8f, 0f);
                Hold(s, Root.TransformPoint(hip + new Vector3(side * 0.17f, 0.13f, 0.34f)), 1f);
            }
        }

        /// <summary>
        /// En el asiento de la cabina, echado hacia delante. Quien no cabe bajo el techo (el sombrero del guardabosques) se hunde y se encorva
        /// lo justo; la cabeza sigue mirando al frente. Las manos quedan sobre los muslos; <see cref="Grip"/>, después, las lleva a otro sitio.
        /// </summary>
        /// <param name="roof">Altura del techo por dentro, en metros desde <see cref="Root"/>.</param>
        public void Sit(float t, Vector3 hip, Vector3 leftFoot, Vector3 rightFoot, float roof, float headYaw, float flinch)
        {
            float breathe = Mathf.Sin(t * 2.4f + Order * 1.37f), low = 0f, high = 1f;
            Bend(0f);
            if (Top() > roof)
                for (int i = 0; i < 7; i++)
                {
                    float half = (low + high) * 0.5f;
                    Bend(half);
                    if (Top() > roof) low = half; else high = half;
                }
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Transform a = leg[s * 3], b = leg[s * 3 + 1], c = leg[s * 3 + 2];
                TwoBone.Solve(a, b, c, Root.TransformPoint(s == 0 ? leftFoot : rightFoot), Root.TransformDirection(new Vector3(side * 0.30f, 0.8f, 0.5f)));
                Turn(c, -14f, side * 8f, 0f);
                Vector3 thigh = (b.position - a.position).normalized, over = Vector3.ProjectOnPlane(Root.up, thigh).normalized;
                Grip(s, Vector3.Lerp(a.position, b.position, 0.74f) + over * 0.088f, thigh - Root.right * (side * 0.35f), -over, 0.12f, 1f);
            }

            float Top() => Root.InverseTransformPoint(head.position).y + crown;

            void Bend(float h)
            {
                foreach (var b in all) if (b != null) b.rotation = Root.rotation;
                hips.position = Root.TransformPoint(hip + Vector3.down * (0.045f * h + 0.03f * flinch));
                Turn(hips, 5f + 5f * h, 0f, 0f);
                Turn(spine, 7f + 21f * h + 5f * flinch, headYaw * 0.08f, 0f);
                Turn(chest, 9f + 33f * h + 8f * flinch + breathe * 0.8f, headYaw * 0.22f, 0f);
                Turn(neck, 9f + 24f * h + 5f * flinch, headYaw * 0.6f, 0f);
                Turn(head, 2f + 3f * h + 8f * flinch, headYaw, 0f);
            }
        }

        /// <summary>Cierra una mano (0 izquierda, 1 derecha) sobre algo: el centro de lo que coge, hacia dónde salen los dedos y hacia dónde mira la palma (mundo).</summary>
        public void Grip(int side, Vector3 at, Vector3 fingers, Vector3 palm, float closed, float weight)
        {
            float s = side == 0 ? -1f : 1f;
            fingers.Normalize();
            palm = Vector3.ProjectOnPlane(palm, fingers).normalized;
            TwoBone.Solve(arm[side * 3], arm[side * 3 + 1], arm[side * 3 + 2], at - fingers * 0.085f - palm * 0.035f, Root.TransformDirection(new Vector3(s * 0.55f, -0.9f, -0.25f)), weight);
            foreach (var h in hands) h.Place(side, at, fingers, palm, closed, weight);
        }

        /// <summary>Lleva una mano (0 izquierda, 1 derecha) a un punto del mundo.</summary>
        public void Hold(int side, Vector3 at, float weight)
        {
            float s = side == 0 ? -1f : 1f;
            TwoBone.Solve(arm[side * 3], arm[side * 3 + 1], arm[side * 3 + 2], at, Root.TransformDirection(new Vector3(s * 0.8f, -0.6f, -0.3f)), weight);
        }

        private void Body(float drop, float lean, float chestLean, float roll)
        {
            Neutral();
            if (hips != null) hips.position = Root.TransformPoint(hipsRest + Vector3.up * drop);
            Turn(hips, lean * 0.3f, 0f, roll * 0.3f);
            Turn(spine, lean * 0.7f, 0f, roll * 0.6f);
            Turn(chest, chestLean, 0f, roll);
            Turn(neck, chestLean * 0.4f, 0f, 0f);
            Turn(head, 0f, 0f, 0f);
        }

        private void Turn(Transform bone, float pitch, float yaw, float roll)
        {
            if (bone != null) bone.rotation = Root.rotation * Quaternion.Euler(pitch, yaw, roll);
        }

        private void Leg(int s, Vector3 foot, float toe)
        {
            TwoBone.Solve(leg[s * 3], leg[s * 3 + 1], leg[s * 3 + 2], Root.TransformPoint(foot), Root.TransformDirection(new Vector3(s == 0 ? -0.1f : 0.1f, 0.1f, 1f)));
            Turn(leg[s * 3 + 2], toe, s == 0 ? -7f : 7f, 0f);
        }

        private void Arm(int s, float swing, float breathe, float guard, float bent = 0f)
        {
            if (arm[s * 3] == null) return;
            float side = s == 0 ? -1f : 1f;
            Vector3 shoulder = Root.InverseTransformPoint(arm[s * 3].position);
            Vector3 hang = shoulder + new Vector3(side * 0.07f, -0.49f + breathe * 0.004f + Mathf.Abs(swing) * 0.12f, 0.05f + swing);
            hang = Vector3.Lerp(hang, shoulder + new Vector3(side * 0.05f, -0.27f + swing * 0.45f, 0.17f + swing), bent); // corriendo, codos doblados
            Vector3 cover = shoulder + new Vector3(side * -0.06f, 0.02f, 0.30f);
            TwoBone.Solve(arm[s * 3], arm[s * 3 + 1], arm[s * 3 + 2], Root.TransformPoint(Vector3.Lerp(hang, cover, guard)), Root.TransformDirection(new Vector3(side * 0.7f, -0.6f, -0.8f)));
        }
    }
}
