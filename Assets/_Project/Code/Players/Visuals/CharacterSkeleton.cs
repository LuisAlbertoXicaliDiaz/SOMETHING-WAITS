using System;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Copia la postura del esqueleto lógico del juego al de un
    /// modelo de Blender. Solo lee los huesos lógicos y solo escribe en los del modelo:
    ///   giro real = giro lógico × diferencia en reposo;  posición: solo la cadera.
    /// Todo se calcula al montar el prefab (Docs/CHARACTER_3D_PIPELINE.md, 4.2). No envía nada por la red.
    /// </summary>
    [DefaultExecutionOrder(110)] // después de la cinemática final (95), el animador (100) y el espectador (105)
    public sealed class CharacterSkeleton : MonoBehaviour
    {
        [Serializable]
        public struct Finger
        {
            public Transform Bone;
            public Quaternion Rest;
            public Vector3 Axis;
            public float Relaxed, Closed;
            public bool Right;
        }

        [Tooltip("Los 17 huesos del juego, en el orden de CharacterBone.")]
        public Transform[] Logic;
        [Tooltip("Los mismos huesos en el modelo.")]
        public Transform[] Real;
        public Quaternion[] Offset;
        [Tooltip("Pose de reposo del modelo respecto a la raíz del jugador, para CharacterAnimator.SetRestPose.")]
        public Vector3[] RestPose;
        public Finger[] Fingers;
        [Tooltip("Hacia dónde mira la palma, en el espacio de cada mano (izquierda, derecha).")]
        public Vector3[] PalmNormal = new Vector3[2];
        [Tooltip("Hacia dónde salen los dedos, en el espacio de cada mano (izquierda, derecha).")]
        public Vector3[] FingerDirection = new Vector3[2];
        [Tooltip("Agarre humano: gira y coloca la mano para que el objeto cruce la palma. Apagado = copia exacta del puño actual.")]
        public bool HumanGrip = true;
        [Tooltip("De la muñeca al punto de la palma por donde cruza el objeto, y del centro de la mano al eje del objeto (m).")]
        public float PalmReach = 0.085f, PalmDepth = 0.035f;
        [Tooltip("Ángulo entre los dedos y el objeto. 90 = puño de martillo; menos = en diagonal, con la muñeca más recta.")]
        public float GripAngle = 40f;
        [Tooltip("Cuánto mira la palma hacia arriba en vez de hacia dentro.")]
        public float PalmUp = 1f;
        [Tooltip("Parte del giro de la muñeca que asume el antebrazo rodando sobre su eje. Sin esto la muñeca se estrangula.")]
        [Range(0f, 1f)] public float ForearmRoll = 0.5f;
        /// <summary>Giro de cada muñeca sobre el eje del antebrazo en este fotograma, en grados (izquierda, derecha).</summary>
        public readonly float[] WristTwist = new float[2];

        private HandRig hands;
        private PlayerHiding hiding;
        private float right, left;

        private void Awake()
        {
            if (Real == null || Real.Length == 0) return; // seguidor recién creado: aún sin datos
            hands = GetComponentInParent<HandRig>(true);
            hiding = hands != null ? hands.GetComponent<PlayerHiding>() : null;
            if (hands == null) Follow();
        }

        /// <summary>
        /// La cinemática final copia la figura y borra sus scripts: sin esto el cuerpo quedaría congelado.
        /// Un objeto aparte, fuera de la copia, sigue pasando la postura mientras la copia exista.
        /// </summary>
        private void Follow()
        {
            var f = new GameObject("Seguidor_" + name).AddComponent<CharacterSkeleton>();
            f.Logic = Logic; f.Real = Real; f.Offset = Offset; f.Fingers = Fingers; f.ForearmRoll = ForearmRoll;
            f.follower = true;
        }

        private bool follower;

        private void LateUpdate()
        {
            if (follower && Real[0] == null) { Destroy(gameObject); return; }
            Copy(Time.deltaTime);
        }

        public void Copy(float dt)
        {
            if (Logic == null || Real == null || Logic.Length == 0) return;
            Real[0].position = Logic[0].position;
            for (int i = 0; i < Real.Length; i++) Real[i].rotation = Logic[i].rotation * Offset[i]; // los padres van antes que los hijos

            Vector3 torch = default, item = default;
            bool holdsTorch = false, holdsItem = false, free = hands != null && (hiding == null || hiding.Depth <= 0f);
            if (free && hands.ShowsTorch)
            {
                torch = hands.Grip.parent.TransformPoint(0f, 0f, hands.Grip.localPosition.z);
                holdsTorch = Near(CharacterBone.RightHand, torch, right);
            }
            if (free && hands.ItemGrip != null && Palm() != null)
            {
                item = palm.position;
                holdsItem = Near(CharacterBone.LeftHand, hands.ItemGrip.position, left); // la muñeca que el juego pide para ese objeto
            }
            right = Mathf.MoveTowards(right, holdsTorch ? 1f : 0f, dt * 6f);
            left = Mathf.MoveTowards(left, holdsItem ? 1f : 0f, dt * 6f);
            if (HumanGrip && holdsTorch) Hold(1, torch, hands.Grip.parent.forward, right);
            if (HumanGrip && holdsItem) Hold(0, item, palm.forward, left);
            RollForearm(CharacterBone.LeftUpperArm, 0);
            RollForearm(CharacterBone.RightUpperArm, 1);
            foreach (var f in Fingers)
                f.Bone.localRotation = f.Rest * Quaternion.AngleAxis(Mathf.Lerp(f.Relaxed, f.Closed, f.Right ? right : left), f.Axis);
        }

        /// <summary>Reparte el giro de la muñeca, como hacen cúbito y radio. No mueve ninguna articulación.</summary>
        private void RollForearm(CharacterBone upper, int side)
        {
            int i = (int)upper;
            Transform b = Real[i + 1], c = Real[i + 2];
            Vector3 axis = (c.position - b.position).normalized;
            Quaternion hand = c.rotation, straight = b.rotation * Quaternion.Inverse(Offset[i + 1]) * Offset[i + 2];
            Quaternion turn = hand * Quaternion.Inverse(straight);
            float along = Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), axis);
            WristTwist[side] = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(along, turn.w) * Mathf.Rad2Deg);
            if (ForearmRoll <= 0f) return;
            b.rotation = Quaternion.AngleAxis(WristTwist[side] * ForearmRoll, axis) * b.rotation;
            c.rotation = hand;
        }

        /// <summary>
        /// El juego orienta un puño cerrado, que admite cualquier giro (pide la muñeca a unos 150° de giro y 83° de flexión).
        /// Una mano con dedos necesita su propio agarre: palma hacia dentro, objeto cruzándola en diagonal y pulgar hacia la punta.
        /// Mueve solo el brazo del modelo: ni el objeto, ni la luz, ni el esqueleto lógico cambian.
        /// </summary>
        private void Hold(int side, Vector3 point, Vector3 axis, float weight)
        {
            float s = side == 0 ? -1f : 1f;
            Transform root = hands.transform;
            if (Vector3.Dot(axis, root.forward + root.up) < 0f) axis = -axis;
            Vector3 inward = Vector3.ProjectOnPlane(-s * root.right + PalmUp * root.up, axis);
            if (inward.sqrMagnitude < 0.01f) return; // objeto atravesado: se deja la copia exacta
            inward.Normalize();
            Vector3 across = Vector3.Cross(axis, inward) * s;
            float angle = GripAngle * Mathf.Deg2Rad;
            Vector3 along = axis * Mathf.Cos(angle) + across * Mathf.Sin(angle);

            int i = side == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
            Transform a = Real[i], b = Real[i + 1], c = Real[i + 2];
            Quaternion hand = Quaternion.LookRotation(along, inward) * Quaternion.Inverse(Quaternion.LookRotation(FingerDirection[side], PalmNormal[side]));
            hand = Quaternion.Slerp(c.rotation, hand, weight);
            Vector3 pole = b.position - (a.position + c.position) * 0.5f;
            if (pole.sqrMagnitude < 1e-6f) return;
            pole = pole.normalized + (s * 0.3f * root.right - root.up) * weight; // el codo cae, no se levanta como un ala
            TwoBone.Solve(a, b, c, point - along * PalmReach - inward * PalmDepth, pole, weight);
            c.rotation = hand;
        }

        /// <summary>
        /// Al esconderse o reanimar, el juego aparta la mano y deja la linterna en su soporte: entonces no hay que perseguirla.
        /// </summary>
        private bool Near(CharacterBone hand, Vector3 point, float now) =>
            Vector3.Distance(Logic[(int)hand].position, point) < (now > 0f ? 0.16f : 0.13f);

        private Transform palm;
        /// <summary>Punto de agarre del objeto de la mano izquierda: el padre de los modelos «EnMano_» (dedos alrededor de su eje Z).</summary>
        private Transform Palm()
        {
            if (palm != null || hands.ItemGrip == null) return palm;
            foreach (var t in hands.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("EnMano_", StringComparison.Ordinal)) return palm = t.parent;
            return null;
        }
    }
}
