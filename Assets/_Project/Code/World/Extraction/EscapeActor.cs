using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Copia de un personaje para la cinemática final. Toda su postura sale del instante y de lo que ha andado
    /// (nada acumulado), así todos los equipos ven lo mismo. Los pies se apoyan: no patina.
    /// </summary>
    public sealed class EscapeActor
    {
        private const float FootHeight = 0.10f, Stride = 1.12f;
        private readonly Transform hips, spine, chest, neck, head;
        private readonly Transform[] arm = new Transform[6], leg = new Transform[6]; // izquierda (0–2) y derecha (3–5)
        private readonly Vector3 hipsRest;
        private readonly Vector3[] footRest = new Vector3[2];
        private readonly Transform[] all;

        public Transform Root { get; }
        public Transform Slot { get; }
        public int Order { get; }
        public Vector3 Chest => chest != null ? chest.position : Root.position + Root.up * 1.25f;
        public Vector3 Shoulder(int side) => arm[side * 3] != null ? arm[side * 3].position : Chest;

        private EscapeActor(Transform root, Transform slot, int order)
        {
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
            Neutral();
            if (hips == null || leg[2] == null || leg[5] == null) return;
            // La figura se copia tal como estaba al escapar (agachada, a media zancada…): se pone de pie sobre sus piernas.
            Vector3 h = Root.InverseTransformPoint(hips.position);
            float low = Mathf.Min(Root.InverseTransformPoint(leg[2].position).y, Root.InverseTransformPoint(leg[5].position).y);
            hipsRest = new Vector3(0f, h.y - low + FootHeight, 0f);
            hips.position = Root.TransformPoint(hipsRest);
            for (int s = 0; s < 2; s++) footRest[s] = Root.InverseTransformPoint(leg[s * 3 + 2].position);
        }

        public static EscapeActor Create(Transform player, Transform slot, int order)
        {
            var model = player.Find("Character");
            if (model == null || slot == null) return null;
            var copy = Object.Instantiate(model.gameObject, slot, false);
            copy.name = "Figura_" + order;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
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
            return new EscapeActor(copy.transform, slot, order);
        }

        private Transform Find(string name)
        {
            foreach (var t in Root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private void Neutral()
        {
            foreach (var t in all) if (t != null) t.rotation = Root.rotation;
        }

        /// <summary>De pie en la cabina: respira, mira a los demás y se encoge con cada golpe.</summary>
        public void Stand(float t, float flinch, float glance)
        {
            float breathe = Mathf.Sin(t * 2.4f + Order * 1.37f);
            Body(-0.015f - 0.10f * flinch + breathe * 0.003f, 6f * flinch, breathe * 0.9f + 9f * flinch, 0f);
            Turn(head, 12f * flinch, glance * (1f - flinch), 0f);
            for (int s = 0; s < 2; s++)
            {
                Leg(s, footRest[s] + new Vector3(0f, 0f, s == 0 ? 0.05f : -0.04f), 0f);
                Arm(s, 0f, breathe, flinch * 0.85f);
            }
        }

        /// <param name="walked">Metros andados.</param>
        /// <param name="moving">0 parado, 1 andando.</param>
        /// <param name="limp">0 anda bien; 1 cojea apoyado en alguien.</param>
        public void Walk(float t, float walked, float moving, float limp, float headYaw)
        {
            float phase = walked / Stride, breathe = Mathf.Sin(t * 2.2f + Order * 1.37f), wave = Mathf.Sin(phase * Mathf.PI * 2f) * moving;
            float dip = limp * 0.05f * Mathf.Max(0f, wave);
            Body(-0.035f - Mathf.Cos(phase * Mathf.PI * 4f) * 0.014f * moving - dip, 3f * moving + 9f * limp, 3f * moving + 10f * limp + breathe, -wave * 3f - 6f * limp);
            Turn(chest, 3f * moving + 10f * limp + breathe, -wave * 6f + headYaw * 0.35f, -4f * limp);
            Turn(neck, 12f * limp, headYaw * 0.7f, 0f);
            Turn(head, 16f * limp + 2f, headYaw, 0f);
            for (int s = 0; s < 2; s++)
            {
                float p = Mathf.Repeat(phase + s * 0.5f, 1f), short_ = 1f - limp * (s == 1 ? 0.45f : 0.2f);
                const float duty = 0.60f;
                float reach = Stride * duty * 0.5f, along, lift = 0f, toe;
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
                    lift = Mathf.Sin(u * Mathf.PI) * 0.11f * short_;
                    toe = Mathf.Lerp(32f, -12f, e);
                }
                Leg(s, footRest[s] + new Vector3(0f, (lift + Mathf.Max(0f, Mathf.Sin(toe * Mathf.Deg2Rad)) * 0.09f) * moving, along * moving), toe * moving);
                Arm(s, (s == 0 ? 1f : -1f) * -wave * 0.17f, breathe, 0f);
            }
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

        private void Arm(int s, float swing, float breathe, float guard)
        {
            if (arm[s * 3] == null) return;
            float side = s == 0 ? -1f : 1f;
            Vector3 shoulder = Root.InverseTransformPoint(arm[s * 3].position);
            Vector3 hang = shoulder + new Vector3(side * 0.07f, -0.49f + breathe * 0.004f + Mathf.Abs(swing) * 0.12f, 0.05f + swing);
            Vector3 cover = shoulder + new Vector3(side * -0.06f, 0.02f, 0.30f);
            TwoBone.Solve(arm[s * 3], arm[s * 3 + 1], arm[s * 3 + 2], Root.TransformPoint(Vector3.Lerp(hang, cover, guard)), Root.TransformDirection(new Vector3(side * 0.7f, -0.6f, -0.8f)));
        }
    }
}
