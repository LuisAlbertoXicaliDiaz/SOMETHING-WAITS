#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Una criatura delante de la cámara de las cintas: su animador de siempre y, encima, brazos que solo cogen lo que alcanzan
    /// (si queda lejos se inclina el cuerpo, nunca se estira el brazo), muñeca que acompaña al antebrazo, mordiscos y zarpazos.
    /// </summary>
    [DefaultExecutionOrder(110)]
    internal sealed class TapeCreature : MonoBehaviour
    {
        private Transform[][] arms;
        private Quaternion[] wristRest;
        private Transform[] all;
        private IPuppetAnimator body;
        private Transform head, jaw, neck;
        public Transform Head => head;
        public CreatureState State;
        /// <summary>Adónde va cada mano (0 derecha, 1 izquierda); w = fuerza.</summary>
        public readonly Vector4[] Hand = new Vector4[2];
        public Vector3? Look;
        public float LookLimit = 50f;
        /// <summary>Boca abierta en grados y sacudida de la cabeza, como un perro con una presa.</summary>
        public float Jaw, Shake;
        /// <summary>El tronco se dobla estos grados hacia delante.</summary>
        public float Lean;
        private Transform spine;

        public Vector3 Palm(int side) => arms[side][2].position + (arms[side][2].position - arms[side][1].position).normalized * 0.09f;

        public void Setup()
        {
            var puppet = GetComponent<EscapePuppet>();
            Transform[] Get(string f) => (Transform[])typeof(EscapePuppet).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(puppet);
            arms = new[] { Get("rightArm"), Get("leftArm") };
            puppet.enabled = false;
            body = GetComponent<IPuppetAnimator>();
            all = GetComponentsInChildren<Transform>(true);
            Transform Find(params string[] names) => names.Select(n => all.FirstOrDefault(t => t.name.EndsWith(n, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(t => t != null);
            head = Find("Head", "Cabeza");
            jaw = Find("Jaw", "Mandibula");
            neck = Find("Neck", "Cuello");
            spine = Find("Spine", "Columna");
            wristRest = arms.Select(a => a[2].localRotation).ToArray();
        }

        public void Free()
        {
            Hand[0] = Hand[1] = default;
            Look = null;
            Jaw = Shake = Lean = 0f;
        }

        public void Slam() => body.PuppetSlam();
        private void Update() => body.Puppet(State, Look ?? transform.position + transform.forward * 4f + Vector3.up);

        private void LateUpdate()
        {
            if (Lean != 0f && spine != null) spine.rotation = Quaternion.AngleAxis(Lean, transform.right) * spine.rotation;
            if (Look is { } to && head != null)
            {
                Vector3 dir = to - head.position;
                var turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(transform.forward, dir.normalized), LookLimit);
                if (neck != null) neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck.rotation;
                head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.6f) * head.rotation;
            }
            if (Shake > 0f && head != null)
            {
                float a = Mathf.Sin(Time.time * 26f) * 24f * Shake, b = Mathf.Sin(Time.time * 17f) * 9f * Shake;
                if (neck != null) neck.rotation = Quaternion.AngleAxis(a * 0.5f, transform.up) * neck.rotation;
                head.rotation = Quaternion.AngleAxis(a, transform.up) * Quaternion.AngleAxis(b, transform.right) * head.rotation;
            }
            if (Jaw > 0f && jaw != null) jaw.rotation = Quaternion.AngleAxis(Jaw, head.right) * jaw.rotation;
            for (int i = 0; i < 2; i++)
            {
                Vector4 h = Hand[i];
                if (h.w <= 0f) continue;
                var a = arms[i];
                float length = Vector3.Distance(a[0].position, a[1].position) + Vector3.Distance(a[1].position, a[2].position);
                Vector3 want = h, from = a[0].position, way = want - from;
                want = from + Vector3.ClampMagnitude(way, length * 0.93f); // el codo nunca queda recto del todo
                float side = i == 0 ? 1f : -1f;
                TwoBone.Solve(a[0], a[1], a[2], want, transform.TransformDirection(new Vector3(side * 0.9f, 0.25f, -0.5f)), h.w);
                a[2].localRotation = Quaternion.Slerp(a[2].localRotation, wristRest[i], h.w * 0.7f);
            }
        }
    }
}
#endif
