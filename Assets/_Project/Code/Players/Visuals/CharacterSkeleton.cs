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
    public sealed partial class CharacterSkeleton : MonoBehaviour, IEscapeHands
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

        /// <summary>Cómo coge la mano izquierda un objeto concreto, respecto al punto donde cuelga.</summary>
        [Serializable]
        public struct HeldPose
        {
            public string Item;
            public Vector3 Wrist;
            public Quaternion Hand;
            public float Bend; // lo que puede quedar doblada la muñeca en el cuerpo (grados); 0 = el objeto no gira, apunta
            public Vector3 Lift; // cuánto más arriba, adentro y atrás la lleva el cuerpo, en sus ejes: en la vista propia no cambia
            public Quaternion[] Fingers; // en el orden de los dedos izquierdos de Fingers
        }

        /// <summary>Algo rígido que cuelga de la cadera o del muslo (botiquín, bolsas, fundas): la mano libre lo rodea.</summary>
        [Serializable]
        public struct Gear
        {
            public Transform Bone;
            public Vector3 Center, Half; // el centro, en el espacio del hueso; el tamaño, en metros
            public Quaternion Turn;      // del hueso a los ejes del cuerpo
        }

        [Tooltip("Equipo que las manos no pueden atravesar, medido en el editor.")]
        public Gear[] Gears = Array.Empty<Gear>();
        [Tooltip("La mano sobre cada objeto, calculada en el editor. Sin la suya, se usa el puño genérico.")]
        public HeldPose[] Held = Array.Empty<HeldPose>();
        [Tooltip("Los 17 huesos del juego, en el orden de CharacterBone.")]
        public Transform[] Logic;
        [Tooltip("Los mismos huesos en el modelo.")]
        public Transform[] Real;
        public Quaternion[] Offset;
        [Tooltip("Pose de reposo del modelo respecto a la raíz del jugador, para CharacterAnimator.SetRestPose.")]
        public Vector3[] RestPose;
        [Tooltip("Movimientos animados en Blender (mover.py).")]
        public TextAsset Motion;
        [Tooltip("Punteras, izquierda y derecha: se doblan al despegar el talón.")]
        public Transform[] Toes = new Transform[2];
        public Quaternion[] ToeRest = new Quaternion[2];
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

        /// <summary>La cápsula de «El traslado» a dos manos, posada en Blender (llevar_capsula.py) y preparada en el editor.</summary>
        [Serializable]
        public struct CapsulePose
        {
            public Vector3 At;              // respecto al pecho
            public Quaternion Turn;
            public float Lean;              // lo que la espalda se echa atrás por el peso (grados)
            public Quaternion ChestRest;    // inverso del giro del pecho en reposo
            public Transform[] Bones;       // brazo, antebrazo, mano y dedos: primero la izquierda
            public int[] From;              // de qué hueso de la lista cuelga cada uno; −1, del pecho
            public Quaternion[] Turns;
            public Quaternion[] Rests;
        }

        public CapsulePose Capsule;
        private Quaternion[] capsuleTurns;
        private float lifting;

        private HandRig hands;
        private PlayerHiding hiding;
        private CharacterAnimator animator;
        private float right, left, pinch;

        private void Awake()
        {
            if (Real == null || Real.Length == 0) return; // seguidor recién creado: aún sin datos
            hands = GetComponentInParent<HandRig>(true);
            hiding = hands != null ? hands.GetComponent<PlayerHiding>() : null;
            animator = hands != null ? hands.GetComponent<CharacterAnimator>() : null;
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
            f.PalmNormal = PalmNormal; f.FingerDirection = FingerDirection; f.PalmReach = PalmReach; f.PalmDepth = PalmDepth;
            f.follower = true;
            f.RestPose = RestPose; f.Motion = Motion; f.Toes = Toes; f.ToeRest = ToeRest;
            // Lo que se guarda en Closed es la mano sobre la linterna, casi abierta: para cerrarla sobre algo fino hace falta un puño.
            f.fist = Array.ConvertAll(Fingers, x => x.Bone.name.Contains("Thumb") ? 30f : x.Bone.name[^1] switch { '1' => 66f, '2' => 82f, _ => 46f });
            heir = f;
        }

        private bool follower;
        private CharacterSkeleton heir;
        private float[] fist;

        // ---- Cinemática final: qué coge cada mano (solo el seguidor de la copia) ----
        private struct Placed { public Vector3 Point, Fingers, Palm; public float Closed, Weight; }
        private readonly Placed[] placed = new Placed[2];

        IEscapeHands IEscapeHands.Follower => heir;
        void IEscapeHands.Release()
        {
            placed[0] = placed[1] = default;
            closing[0] = closing[1] = 0f;
        }

        void IEscapeHands.Place(int side, Vector3 point, Vector3 fingers, Vector3 palm, float closed, float weight) =>
            placed[side] = new Placed { Point = point, Fingers = fingers.normalized, Palm = Vector3.ProjectOnPlane(palm, fingers).normalized, Closed = closed, Weight = weight };

        private void Reach(int side)
        {
            var p = placed[side];
            if (p.Weight <= 0f) return;
            int i = side == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
            Transform a = Real[i], b = Real[i + 1], c = Real[i + 2];
            Quaternion hand = Quaternion.LookRotation(p.Fingers, p.Palm) * Quaternion.Inverse(Quaternion.LookRotation(FingerDirection[side], PalmNormal[side]));
            hand = Quaternion.Slerp(c.rotation, hand, p.Weight);
            Vector3 pole = b.position - (a.position + c.position) * 0.5f; // el codo, donde ya lo puso el esqueleto del juego
            if (pole.sqrMagnitude < 1e-6f) return;
            TwoBone.Solve(a, b, c, p.Point - p.Fingers * PalmReach - p.Palm * PalmDepth, pole, p.Weight);
            c.rotation = hand;
        }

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
            for (int i = 0; (animator != null || follower) && i < 2; i++)
            {
                if (Toes[i] == null) continue;
                int foot = i == 0 ? (int)CharacterBone.LeftFoot : (int)CharacterBone.RightFoot;
                Toes[i].rotation = Quaternion.AngleAxis(-(follower ? toeBend[i] : animator.ToeBend(i)), Logic[foot].right) * (Real[foot].rotation * ToeRest[i]);
            }

            Vector3 torch = default, item = default;
            bool holdsTorch = false, holdsItem = false, free = hands != null && (hiding == null || hiding.Depth <= 0f);
            if (free && hands.ShowsTorch)
            {
                torch = hands.BodyTorch;
                // Caído o soltándola, la mano no vuelve a cerrarse aunque pase cerca de donde estaría la linterna.
                holdsTorch = (animator == null || animator.HoldsTorch) && Near(CharacterBone.RightHand, torch, right);
            }
            if (free && hands.ItemGrip != null && Palm() != null)
            {
                item = hands.ToBody(palm.position);
                holdsItem = Near(CharacterBone.LeftHand, hands.ToBody(hands.ItemGrip.position), left); // la muñeca que el juego pide para ese objeto
            }
            right = Mathf.MoveTowards(right, holdsTorch ? 1f : 0f, dt * 6f);
            left = Mathf.MoveTowards(left, holdsItem ? 1f : 0f, dt * 6f);
            lifting = hands != null && hands.HoldsCapsule && Capsule.Bones is { Length: > 0 } ? Mathf.MoveTowards(lifting, 1f, dt * 3.2f) : Mathf.MoveTowards(lifting, 0f, dt * 5f);
            if (HumanGrip && free && right > 0f && hands.ShowsTorch) Hold(1, torch, hands.Body.forward, Mathf.SmoothStep(0f, 1f, right));
            if (hands != null && hands.ItemName != turned)
            {
                turned = hands.ItemName;
                hands.ItemTurn = Quaternion.identity;
                int pose = Array.FindIndex(Held, h => h.Item == turned);
                hands.ItemRaise = pose >= 0 ? Held[pose].Lift : Vector3.zero;
            }
            if (holdsItem) grasp = Array.FindIndex(Held, h => h.Item == hands.ItemName);
            else if (left <= 0f) grasp = -1;
            if (HumanGrip && holdsItem && grasp >= 0)
            {
                Grasp(Held[grasp], Mathf.SmoothStep(0f, 1f, left));
                if (Held[grasp].Bend > 0f && left >= 1f) FollowForearm(Held[grasp].Bend, dt);
            }
            else if (HumanGrip && holdsItem) Hold(0, item, hands.ToBody(palm.rotation) * Vector3.forward, left);
            // Apuntando sin linterna, la derecha abraza el puño que lleva el arma.
            // Con un arma larga la sujeta siempre, por el guardamanos.
            float longGun = HumanGrip && free && holdsItem ? hands.SupportAt(out fore) : 0f;
            float support = HumanGrip && free && holdsItem ? Mathf.Max(hands.Raised, longGun) * left * (1f - right) : 0f;
            if (support > 0f) Support(Mathf.SmoothStep(0f, 1f, support), longGun > 0f);
            if (free)
            {
                Clear(0, 1f - Mathf.SmoothStep(0f, 1f, left), dt);
                Clear(1, 1f - Mathf.SmoothStep(0f, 1f, right), dt);
            }
            pinch = Mathf.MoveTowards(pinch, free && hands.Battery != null && hands.Battery.Carrying ? 1f : 0f, dt * 6f);
            if (free && hands.Battery != null && hands.Changing > 0f) ChangeBattery();
            for (int i = 0; follower && i < 2; i++) Reach(i);
            RollForearm(CharacterBone.LeftUpperArm, 0);
            RollForearm(CharacterBone.RightUpperArm, 1);
            if (follower)
            {
                for (int i = 0; i < Fingers.Length; i++)
                {
                    var p = placed[Fingers[i].Right ? 1 : 0];
                    Fingers[i].Bone.localRotation = Fingers[i].Rest * Quaternion.AngleAxis(Mathf.Lerp(Fingers[i].Relaxed, fist[i], Mathf.Max(p.Closed * p.Weight, closing[Fingers[i].Right ? 1 : 0] * (1f - p.Weight))), Fingers[i].Axis);
                }
                return;
            }
            int n = 0;
            foreach (var f in Fingers)
            {
                bool own = !f.Right && grasp >= 0 && n < Held[grasp].Fingers.Length;
                f.Bone.localRotation = own
                    ? Quaternion.Slerp(f.Rest * Quaternion.AngleAxis(f.Relaxed, f.Axis), Held[grasp].Fingers[n], left)
                    : f.Rest * Quaternion.AngleAxis(Mathf.Lerp(f.Relaxed, f.Closed, f.Right ? Mathf.Max(right, support * 0.72f) : left), f.Axis);
                if (f.Right && longGun > 0f && support > 0f)
                {
                    // Los dedos abrazan el guardamanos, que es más grueso que la linterna.
                    string part = f.Bone.name;
                    float curl = part.Contains("Thumb") ? 24f : part[^1] switch { '1' => 40f, '2' => 58f, _ => 34f };
                    f.Bone.localRotation = Quaternion.Slerp(f.Bone.localRotation, f.Rest * Quaternion.AngleAxis(curl, f.Axis), Mathf.SmoothStep(0f, 1f, support));
                }
                if (!f.Right && pinch > 0f)
                {
                    string part = f.Bone.name;
                    float curl = part.Contains("Thumb") ? 18f : part[^1] switch { '1' => 30f, '2' => 34f, _ => 14f };
                    f.Bone.localRotation = Quaternion.Slerp(f.Bone.localRotation, f.Rest * Quaternion.AngleAxis(curl, f.Axis), Mathf.SmoothStep(0f, 1f, pinch));
                }
                if (!f.Right) n++;
            }
            if (hands == null) return;
            if (lifting > 0f) HoldCapsule(Mathf.SmoothStep(0f, 1f, lifting));
            else hands.CapsuleOutside = null;
        }

        /// <summary>
        /// La cápsula va fija al pecho y los brazos salen de él, así que las manos no se despegan al andar.
        /// Todo son giros respecto a la postura de reposo: D[pecho] = giro · reposo⁻¹; D[hueso] = D[anterior] · turns; giro = D · reposo.
        /// </summary>
        private void HoldCapsule(float weight)
        {
            var c = Capsule;
            Transform spine = Real[(int)CharacterBone.Spine], chest = Real[(int)CharacterBone.Chest], head = Real[(int)CharacterBone.Head];
            Quaternion gaze = head.rotation, back = Quaternion.AngleAxis(-c.Lean * 0.5f * weight, hands.transform.right);
            spine.rotation = back * spine.rotation;
            chest.rotation = back * chest.rotation;
            head.rotation = gaze; // sigue mirando adonde miraba
            hands.CapsuleOutside = PoseCapsule(chest, weight);
        }

        /// <summary>Pone los brazos en la cápsula y devuelve dónde queda. También lo usa el editor para recortar los de la vista propia.</summary>
        public Pose PoseCapsule(Transform chest, float weight)
        {
            var c = Capsule;
            Quaternion body = chest.rotation * c.ChestRest;
            capsuleTurns ??= new Quaternion[c.Bones.Length];
            for (int i = 0; i < c.Bones.Length; i++)
            {
                capsuleTurns[i] = (c.From[i] < 0 ? body : capsuleTurns[c.From[i]]) * c.Turns[i];
                c.Bones[i].rotation = Quaternion.Slerp(c.Bones[i].rotation, capsuleTurns[i] * c.Rests[i], weight);
            }
            return new Pose(chest.position + body * c.At, body * c.Turn);
        }

        /// <summary>Cambiando la pila: las yemas llegan de verdad a la tapa y a la boca de la linterna, y la nueva va entre ellas, a lo largo de los dedos.</summary>
        private void ChangeBattery()
        {
            const int i = (int)CharacterBone.LeftUpperArm;
            Transform a = Real[i], b = Real[i + 1], c = Real[i + 2];
            Vector3 fingers = c.rotation * FingerDirection[0], inPalm = c.rotation * PalmNormal[0];
            Vector3 center = c.position + fingers * 0.125f + inPalm * 0.036f;
            float weight = hands.Battery.FingersAt(out var point) * (1f - left);
            Vector3 pole = b.position - (a.position + c.position) * 0.5f;
            if (weight > 0f && pole.sqrMagnitude > 1e-6f)
            {
                Vector3 off = Vector3.ClampMagnitude(hands.Body.position + hands.Body.rotation * point - center, 0.26f) * weight, was = c.position;
                Quaternion keep = c.rotation;
                TwoBone.Solve(a, b, c, c.position + off, pole.normalized, 1f);
                c.rotation = keep;
                center += c.position - was;
            }
            hands.CarryInBody(center, (fingers + inPalm * 0.12f).normalized);
        }

        private int grasp = -1;
        private string turned;
        private const float HandRadius = 0.032f, ThighRadius = 0.088f;

        /// <summary>Lo más deprisa que se aparta la mano (m/s): con la cadera girada, el estorbo puede aparecer de golpe.</summary>
        private const float ClearSpeed = 1.2f;

        private readonly Vector3[] aside = new Vector3[2], asideSpeed = new Vector3[2], carried = new Vector3[2]; // lo apartada que va cada mano, en el espacio del cuerpo
        private float striding = 1f;
        private readonly float[] loose = new float[2], looseSpeed = new float[2]; // cuánto cuelga suelta cada mano

        /// <summary>
        /// La mano libre se aparta hacia fuera de lo que cuelga de la cadera y de los muslos. Sin saltos: el empuje nace antes de tocar,
        /// cada obstáculo empuja siempre hacia el mismo lado, se mezclan en vez de elegir uno y el total va amortiguado.
        /// </summary>
        private void Clear(int side, float weight, float dt)
        {
            if (weight <= 0f) { aside[side] = asideSpeed[side] = carried[side] = Vector3.zero; return; }
            int i = side == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
            Transform a = Real[i], b = Real[i + 1], c = Real[i + 2], root = hands.transform;
            // Al andar el brazo solo se balancea y hay que seguirlo sin retraso; en gestos, agachado o con la batería, sin tirones.
            if (side == 0) striding = Mathf.MoveTowards(striding, animator == null || animator.ArmsJustSwing ? 1f : 0f, dt * 8f);
            float s = side == 0 ? -1f : 1f, room = HandRadius + 0.01f * striding; // 1 cm más al andar: lo que se retrasa el amortiguado
            int leg = side == 0 ? (int)CharacterBone.LeftUpperLeg : (int)CharacterBone.RightUpperLeg;
            // La mano que solo cuelga baja recta: con los dedos hacia dentro habría que separar todo el brazo para no tocar la bolsa.
            Vector3 fingers = c.rotation * FingerDirection[side];
            float inward = -s * Vector3.Dot(fingers, root.right), falls = Mathf.SmoothStep(0f, 1f, -Vector3.Dot(fingers, root.up) * 1.2f);
            // Entra y sale poco a poco: al empezar un gesto la mano no debe dar un tirón.
            loose[side] = Mathf.SmoothDamp(loose[side], striding * falls, ref looseSpeed[side], 0.22f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
            float hangs = loose[side] * weight * falls;
            if (inward > -0.12f && hangs > 0f)
            {
                Vector3 straight = Vector3.ProjectOnPlane(fingers, root.right).normalized + root.right * (s * 0.12f);
                c.rotation = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.FromToRotation(fingers, Vector3.RotateTowards(fingers, straight.normalized, 35f * Mathf.Deg2Rad, 0f)), hangs) * c.rotation;
            }
            // Y con la palma hacia el muslo: el pulgar queda delante, no clavado contra la cadera.
            if (hangs > 0f) c.rotation = Quaternion.AngleAxis(s * 38f * hangs, root.up) * c.rotation;
            Vector3 hip = Real[leg].position, bone = Real[leg + 1].position - hip;
            // De pie, hacia fuera; agachado, con el muslo tumbado, también hacia arriba.
            Vector3 away = Vector3.ProjectOnPlane(root.right * s + root.up * 0.6f, bone).normalized;
            Vector3 moved = Vector3.zero;
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 sum = Vector3.zero;
                float total = 0f, most = 0f;
                for (int k = -2; k < Fingers.Length; k++) // antebrazo, muñeca y cada articulación de los dedos
                {
                    if (k >= 0 && Fingers[k].Right != (side == 1)) continue;
                    Vector3 p = k == -2 ? Vector3.Lerp(b.position, c.position, 0.7f) + moved * 0.7f : (k == -1 ? c.position : Fingers[k].Bone.position) + moved;
                    foreach (var g in Gears)
                    {
                        Quaternion axes = g.Bone.rotation * g.Turn;
                        Vector3 center = g.Bone.TransformPoint(g.Center), d = Quaternion.Inverse(axes) * (p - center);
                        if (Mathf.Sign(Vector3.Dot(axes * Vector3.right, center - Real[0].position)) != s) continue; // lo del otro lado
                        Add(axes * Vector3.right * s, (g.Half.x + room - s * d.x) * Near01(Mathf.Abs(d.z) - g.Half.z) * Near01(Mathf.Abs(d.y) - g.Half.y)
                            * Mathf.SmoothStep(0f, 1f, 1f + (s * d.x + g.Half.x) / 0.10f)); // pasado por el otro lado (la mano cruza por delante), ya no se rodea
                    }
                    float t = Mathf.Clamp01(Vector3.Dot(p - hip, bone) / bone.sqrMagnitude), radius = Mathf.Lerp(ThighRadius, ThighRadius * 0.75f, t) + HandRadius * 0.6f;
                    Vector3 off = p - (hip + bone * t);
                    float along = Vector3.Dot(off, away), beside = (off - away * along).magnitude / radius;
                    // Pasado el muslo por el otro lado ya no se rodea.
                    Add(away, (radius * (1f - Mathf.SmoothStep(0f, 1f, beside)) - along) * Mathf.SmoothStep(0f, 1f, 1.6f + along / radius) * Mathf.SmoothStep(1f, 0f, beside));
                }
                if (total < 1e-12f) break;
                moved += sum.normalized * most; // la dirección se mezcla; la distancia es la del que más empuja

                void Add(Vector3 way, float need)
                {
                    if (need <= 0f) return;
                    float w = need * need * need;
                    sum += way * w;
                    most = Mathf.Max(most, need);
                    total += w;
                }
            }
            // Al andar el brazo se queda separado de una zancada a otra, como quien lleva equipo en la cadera; no se aparta y vuelve en cada una.
            Vector3 wanted = root.InverseTransformDirection(moved);
            carried[side] = wanted.sqrMagnitude >= carried[side].sqrMagnitude ? wanted : Vector3.Lerp(carried[side], wanted, 1f - Mathf.Exp(-dt / 1.2f));
            wanted = Vector3.Lerp(wanted, carried[side], striding);
            aside[side] = Vector3.SmoothDamp(aside[side], wanted, ref asideSpeed[side], Mathf.Lerp(0.05f, 0.03f, striding), ClearSpeed, Mathf.Max(dt, 1e-4f));
            if (aside[side].sqrMagnitude < 1e-8f) return;
            Vector3 pole = b.position - (a.position + c.position) * 0.5f;
            if (pole.sqrMagnitude < 1e-6f) return;
            Quaternion keep = c.rotation;
            TwoBone.Solve(a, b, c, c.position + root.TransformDirection(aside[side]) * weight, pole.normalized, 1f);
            c.rotation = keep;
        }

        /// <summary>1 dentro, 0 a partir de 11 cm: para que la mano se aparte y vuelva sin tirones al balancear el brazo.</summary>
        private static float Near01(float outside) => Mathf.SmoothStep(1f, 0f, (outside - HandRadius * 0.5f) / 0.11f);

        /// <summary>La mano izquierda va exactamente a donde coge ese objeto; el brazo la sigue con el codo caído.</summary>
        private void Grasp(in HeldPose pose, float weight)
        {
            const int i = (int)CharacterBone.LeftUpperArm;
            Transform a = Real[i], b = Real[i + 1], c = Real[i + 2], root = hands.transform;
            Quaternion hand = Quaternion.Slerp(c.rotation, hands.ToBody(palm.rotation) * pose.Hand, weight);
            Vector3 pole = b.position - (a.position + c.position) * 0.5f;
            if (pole.sqrMagnitude < 1e-6f) return;
            // Codo caído, pegado al costado y algo por detrás: como se lleva algo en la mano, no como un ala.
            Vector3 down = root.TransformDirection(Vector3.Lerp(new Vector3(-0.20f, -0.60f, -0.80f), HandRig.TriggerElbow, hands.Mounted)).normalized;
            TwoBone.Solve(a, b, c, hands.ToBody(palm.TransformPoint(pose.Wrist)), Vector3.Lerp(pole.normalized, down, weight), weight);
            c.rotation = hand;
        }

        /// <summary>Gira mano y objeto juntos, poco a poco, hasta que la muñeca queda casi en línea con el antebrazo.</summary>
        private void FollowForearm(float bend, float dt)
        {
            const int i = (int)CharacterBone.LeftUpperArm;
            Quaternion body = Quaternion.Inverse(hands.transform.rotation);
            Vector3 arm = body * (Real[i + 2].position - Real[i + 1].position).normalized;
            Vector3 hand = Quaternion.Inverse(hands.ItemTurn) * (body * (Real[i + 2].rotation * FingerDirection[0]));
            Quaternion to = Quaternion.FromToRotation(hand, Vector3.RotateTowards(arm, hand, bend * Mathf.Deg2Rad, 0f));
            hands.ItemTurn = Quaternion.Slerp(hands.ItemTurn, to, 1f - Mathf.Exp(-9f * dt));
        }

        /// <summary>Reparte el giro de la muñeca, como hacen cúbito y radio. No mueve ninguna articulación.</summary>
        public void RollForearm(CharacterBone upper, int side)
        {
            int i = (int)upper;
            Transform b = Real[i + 1], c = Real[i + 2];
            Vector3 axis = (c.position - b.position).normalized;
            Quaternion hand = c.rotation, straight = b.rotation * Quaternion.Inverse(Offset[i + 1]) * Offset[i + 2];
            Quaternion turn = hand * Quaternion.Inverse(straight);
            float along = Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), axis);
            WristTwist[side] = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(along, turn.w) * Mathf.Rad2Deg);
            if (ForearmRoll <= 0f) return;
            float share = side == 0 ? Mathf.Lerp(ForearmRoll, Mathf.Max(ForearmRoll, 0.75f), left) : ForearmRoll; // cogiendo algo, casi todo lo gira el antebrazo
            b.rotation = Quaternion.AngleAxis(WristTwist[side] * share, axis) * b.rotation;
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
            // La linterna siempre se coge con el pulgar hacia el cristal, también mirando al suelo: con esto la mano daba media vuelta de golpe al pasar de 45°.
            if (side == 0 && Vector3.Dot(axis, root.forward + root.up) < 0f) axis = -axis;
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

        /// <summary>La mano derecha rodea por delante los dedos de la izquierda, como al empuñar una pistola con las dos.</summary>
        private Vector3 fore;

        private void Support(float weight, bool longGun)
        {
            const int i = (int)CharacterBone.RightUpperArm;
            Transform a = Real[i], b = Real[i + 1], c = Real[i + 2], fist = Real[(int)CharacterBone.LeftHand], root = hands.transform;
            Vector3 centre = fist.position + fist.rotation * FingerDirection[0] * PalmReach;
            Vector3 inward = (-root.right + root.up * 0.20f - root.forward * 0.35f).normalized; // los dedos cierran por delante
            Vector3 along = Vector3.ProjectOnPlane(root.forward + root.up * 0.45f - root.right * 0.15f, inward).normalized;
            if (longGun)
            {
                // La palma por debajo, los dedos hacia el otro lado y hacia delante.
                centre = fore;
                Quaternion gun = hands.GunTurn;
                inward = gun * new Vector3(-0.42f, 0.91f, 0f);
                along = Vector3.ProjectOnPlane(gun * new Vector3(-0.72f, 0f, 0.70f), inward).normalized;
            }
            Quaternion hand = Quaternion.LookRotation(along, inward) * Quaternion.Inverse(Quaternion.LookRotation(FingerDirection[1], PalmNormal[1]));
            hand = Quaternion.Slerp(c.rotation, hand, weight);
            Vector3 wrist = centre - inward * (PalmDepth - 0.010f) - along * PalmReach * 0.8f - root.up * 0.012f;
            Vector3 pole = root.TransformDirection(longGun ? Vector3.Lerp(new Vector3(0.45f, -0.9f, -0.2f), HandRig.ForeElbow, hands.Mounted) : new Vector3(0.45f, -0.9f, -0.2f)).normalized;
            TwoBone.Solve(a, b, c, wrist, pole, weight);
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
