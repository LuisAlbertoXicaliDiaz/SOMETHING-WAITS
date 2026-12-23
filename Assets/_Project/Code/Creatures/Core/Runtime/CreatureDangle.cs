using System;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Lo que le cuelga a una criatura (baba, sangre, mechones, tiras de piel, la lengua): va detrás del cuerpo con su peso y se balancea.
    /// Solo dibujo, en cada equipo. Va después de la animación, el aturdimiento y el susto, y no mueve ningún hueso del cuerpo.
    /// </summary>
    [DefaultExecutionOrder(130)]
    [DisallowMultipleComponent]
    public sealed class CreatureDangle : MonoBehaviour
    {
        /// <summary>Los huesos que cuelgan empiezan así; las posturas del cuerpo no los cuentan.</summary>
        public const string Prefix = "Colgante_";

        [Serializable]
        public struct Strand
        {
            [Tooltip("De arriba abajo.")] public Transform[] Bones;
            [Tooltip("Punta libre, respecto al último hueso.")] public Vector3 Tip;
            [Tooltip("0: cuelga del todo. 1: rígido."), Range(0f, 1f)] public float Stiff;
            [Tooltip("Cuánto puede doblarse cada tramo (grados).")] public float Limit;
        }

        [SerializeField] private Strand[] strands = Array.Empty<Strand>();
        [SerializeField] private SkinnedMeshRenderer skin;

        private const float Step = 1f / 60f, Gravity = 9.8f, Drag = 9f, Jump = 1.2f;
        /// <summary>En el susto la criatura da tirones enormes: los hilos la acompañan en parte, o quedarían tiesos cruzando la pantalla.</summary>
        private const float ScareCarry = 0.8f;
        private Vector3[][] now, before, hang;
        private Vector3[] roots;
        private float owed;
        private bool asleep = true;

        private void Awake()
        {
            now = Array.ConvertAll(strands, s => new Vector3[s.Bones.Length]);
            before = Array.ConvertAll(strands, s => new Vector3[s.Bones.Length]);
            roots = new Vector3[strands.Length];
            hang = Array.ConvertAll(strands, s => Array.ConvertAll(s.Bones, b => b.localPosition)); // en reposo ningún hueso gira
        }

        private void OnDisable() => asleep = true;

        private void LateUpdate()
        {
            if (skin != null && !skin.isVisible) { asleep = true; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            owed = Mathf.Min(owed + dt, 3f * Step);
            int steps = Mathf.FloorToInt(owed / Step);
            owed -= steps * Step;
            for (int k = 0; k < strands.Length; k++) Hang(strands[k], hang[k], now[k], before[k], steps, ref roots[k]);
            asleep = false;
        }

        /// <summary>
        /// Cada hueso se desplaza sin girar: lleva consigo el final de su tramo. Así varios hilos que nacen separados comparten huesos
        /// y cada uno cae desde donde nace.
        /// </summary>
        private void Hang(in Strand s, Vector3[] rest, Vector3[] at, Vector3[] was, int steps, ref Vector3 root)
        {
            var body = s.Bones[0].parent;
            Vector3 joint = rest[0], above = body.TransformPoint(joint), carried = ThreatSense.IsScaring ? (above - root) * ScareCarry : Vector3.zero;
            root = above;
            for (int i = 0; i < s.Bones.Length; i++)
            {
                Vector3 start = body.TransformPoint(joint);
                joint += i + 1 < rest.Length ? rest[i + 1] : s.Tip;
                Vector3 end = body.TransformPoint(joint), along = end - start, rigid = above + along;
                float length = along.magnitude;
                if (asleep || (at[i] - rigid).sqrMagnitude > Jump * Jump) at[i] = was[i] = rigid; // aparece o salta de sitio
                at[i] += carried;
                was[i] += carried;
                for (int n = 0; n < steps; n++)
                {
                    Vector3 speed = (at[i] - was[i]) * Mathf.Exp(-Drag * Step);
                    was[i] = at[i];
                    at[i] += speed + Vector3.down * (Gravity * Step * Step);
                    at[i] = Vector3.Lerp(at[i], rigid, s.Stiff);
                    at[i] = above + (at[i] - above).normalized * length;
                }
                at[i] = above + Vector3.RotateTowards(along, at[i] - above, s.Limit * Mathf.Deg2Rad, 0f).normalized * length;
                above = at[i];
                s.Bones[i].SetPositionAndRotation(start + (at[i] - end), body.rotation);
            }
        }
    }
}
