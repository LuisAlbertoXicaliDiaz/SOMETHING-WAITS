using System;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Melena suelta con peso: varias cadenas de huesos que cuelgan de la cabeza y siguen con retraso sus giros, los pasos y las carreras,
    /// con un poco de aire en reposo. Cae hacia abajo al agachar la cabeza y no atraviesa cuello ni hombros. Solo presentación:
    /// cada equipo la calcula por su cuenta y nada va por la red. Los huesos y los pesos los pone CharacterHairRig en el editor.
    /// </summary>
    [DefaultExecutionOrder(115)] // después del esqueleto (110), antes del espejo (200)
    public sealed class HairSwing : MonoBehaviour
    {
        public const int Joints = 3; // huesos por cadena; la punta es un punto más

        [Tooltip("Huesos de todas las cadenas seguidos: Joints por cadena, de la raíz a la punta.")]
        public Transform[] Bones;
        [Tooltip("Punta de cada cadena, en el espacio de su último hueso.")]
        public Vector3[] Tips;
        public Transform Head, Neck, Spine, LeftShoulder, RightShoulder;
        [Tooltip("Raíz del cuerpo: hacia abajo de ella cae el pelo.")]
        public Transform Body;
        [Tooltip("Fuerza con la que vuelve a su sitio (1/s²) y amortiguado (1 = sin rebote).")]
        public float Stiffness = 150f, Damping = 0.42f;
        [Tooltip("Lo que lo frena el aire al correr (1/s) y la brisa en reposo (m/s²).")]
        public float Drag = 0.9f, Breeze = 1.3f;
        [Tooltip("Cuánto cae cada tramo por su peso en vez de seguir el giro de la cabeza.")]
        public Vector3 Sag = new(0.35f, 0.7f, 0.88f);
        [Tooltip("Grosor del cuello, de los hombros y de la espalda (m).")]
        public float NeckRadius = 0.062f, ShoulderRadius = 0.085f, BackRadius = 0.15f;
        [Tooltip("Parte del movimiento de la cabeza que el pelo acompaña sin retraso: con menos, al frenar en seco se pone de punta.")]
        [Range(0f, 1f)] public float Follow = 0.7f;

        private const float MaxBend = 42f, Teleport = 0.6f, Step = 1f / 90f, CutSpeed = 5f, CutTurn = 24f;

        private bool follower, ready;
        private int chains;
        private Quaternion[] restTurn;             // giro de cada hueso respecto a la cabeza
        private Vector3[] headDir, bodyDir, root;  // dirección de cada tramo respecto a la cabeza y al cuerpo; nacimiento de cada cadena
        private float[] length, neckGap, shoulderGap, backGap;
        private bool[] behind; // en reposo cae por detrás de la línea de los hombros
        private Vector3[] at, speed;               // puntos simulados: (Joints + 1) por cadena
        private Vector3 lastHead;
        private Quaternion lastTurn;
        private float pace; // velocidad de la cabeza, suavizada (m/s)

        private void Awake()
        {
            if (Bones == null || Bones.Length == 0) return; // seguidor recién creado: aún sin datos
            if (GetComponentInParent<HandRig>(true) != null) return;
            // Copia de la cinemática final: sus scripts se borran. Un objeto aparte sigue moviendo el pelo mientras exista (como CharacterSkeleton).
            var f = new GameObject("Seguidor_Pelo_" + name).AddComponent<HairSwing>();
            (f.Bones, f.Tips, f.Head, f.Neck, f.Spine, f.LeftShoulder, f.RightShoulder, f.Body) = (Bones, Tips, Head, Neck, Spine, LeftShoulder, RightShoulder, Body);
            (f.Stiffness, f.Damping, f.Drag, f.Breeze, f.Sag, f.NeckRadius, f.ShoulderRadius, f.BackRadius, f.Follow) = (Stiffness, Damping, Drag, Breeze, Sag, NeckRadius, ShoulderRadius, BackRadius, Follow);
            f.RestTurn = RestTurn;
            f.RestHeadDir = RestHeadDir;
            f.RestBodyDir = RestBodyDir;
            f.follower = true;
            enabled = false;
        }

        [HideInInspector] public Quaternion[] RestTurn;
        [HideInInspector] public Vector3[] RestHeadDir, RestBodyDir;

        private void Prepare()
        {
            ready = true;
            chains = Bones.Length / Joints;
            restTurn = RestTurn;
            headDir = RestHeadDir;
            bodyDir = RestBodyDir;
            int n = Bones.Length;
            root = new Vector3[chains];
            length = new float[n];
            neckGap = new float[n];
            shoulderGap = new float[n];
            backGap = new float[n];
            behind = new bool[n];
            at = new Vector3[chains * (Joints + 1)];
            speed = new Vector3[at.Length];
            float scale = Head.lossyScale.x;
            for (int c = 0; c < chains; c++)
            {
                root[c] = Bones[c * Joints].localPosition;
                for (int j = 0; j < Joints; j++)
                    length[c * Joints + j] = (j < Joints - 1 ? Bones[c * Joints + j + 1].localPosition : Tips[c]).magnitude * scale;
            }
            Rest();
            // En reposo ya puede ir más pegado al cuerpo que el grosor de los topes: no se le empuja más allá de donde nació.
            for (int c = 0; c < chains; c++)
                for (int j = 0; j < Joints; j++)
                {
                    Vector3 p = at[c * (Joints + 1) + j + 1];
                    neckGap[c * Joints + j] = Mathf.Min(NeckRadius, Vector3.Distance(p, Nearest(Neck.position, Head.position, p)) - 0.003f);
                    shoulderGap[c * Joints + j] = Mathf.Min(ShoulderRadius, Vector3.Distance(p, Nearest(LeftShoulder.position, RightShoulder.position, p)) - 0.003f);
                    behind[c * Joints + j] = Vector3.Dot(p - Nearest(LeftShoulder.position, RightShoulder.position, p), Body.forward) < 0.01f;
                    backGap[c * Joints + j] = Mathf.Min(BackRadius, Vector3.Distance(p, Nearest(Spine.position, Neck.position, p)) - 0.003f);
                }
        }

        private Vector3 Goal(int c, int j)
        {
            int i = c * Joints + j;
            return Vector3.Slerp(Head.rotation * headDir[i], Body.rotation * bodyDir[i], Sag[j]).normalized;
        }

        private void Rest()
        {
            for (int c = 0; c < chains; c++)
            {
                int p = c * (Joints + 1);
                at[p] = Head.TransformPoint(root[c]);
                speed[p] = Vector3.zero;
                for (int j = 0; j < Joints; j++)
                {
                    at[p + j + 1] = at[p + j] + Goal(c, j) * length[c * Joints + j];
                    speed[p + j + 1] = Vector3.zero;
                }
            }
            lastHead = Head.position;
            lastTurn = Head.rotation;
        }

        private static Vector3 Nearest(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            return a + ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
        }

        private static void Out(ref Vector3 p, Vector3 a, Vector3 b, float radius)
        {
            Vector3 near = Nearest(a, b, p), away = p - near;
            float d = away.magnitude;
            if (d < radius && d > 1e-5f) p = near + away * (radius / d);
        }

        private void LateUpdate()
        {
            if (follower && Head == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f || Head == null) return;
            if (!Head.gameObject.activeInHierarchy) { ready = false; return; } // un actor fuera de plano: al volver, el pelo empieza en su sitio
            if (!ready) { Prepare(); Settle(); }
            // En una película, cada corte de plano coloca al actor de golpe: sin esto el pelo recibe un latigazo y se rasga.
            bool cut = follower && ((Head.position - lastHead).magnitude > Mathf.Max(0.06f, CutSpeed * dt) || Quaternion.Angle(Head.rotation, lastTurn) > CutTurn);
            if (cut || (Head.position - lastHead).sqrMagnitude > Teleport * Teleport || dt > 0.25f) { Rest(); Settle(); }
            lastTurn = Head.rotation;

            pace = Mathf.Lerp(pace, (Head.position - lastHead).magnitude / dt, 1f - Mathf.Exp(-8f * dt));
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / Step), 1, 8);
            Simulate(steps, Mathf.Min(dt, 0.1f) / steps);
            lastHead = Head.position;

            for (int c = 0; c < chains; c++)
                for (int j = 0; j < Joints; j++)
                {
                    int i = c * Joints + j, p = c * (Joints + 1) + j;
                    Bones[i].rotation = Quaternion.FromToRotation(Head.rotation * headDir[i], at[p + 1] - at[p]) * (Head.rotation * restTurn[i]);
                }
        }

        /// <summary>Lo deja caer hasta que se queda quieto: así el primer fotograma tras un corte ya está en su sitio.</summary>
        private void Settle()
        {
            pace = 0f;
            Simulate(60, Step);
            Array.Clear(speed, 0, speed.Length);
        }

        private void Simulate(int steps, float h)
        {
            bool settling = pace < 0.7f;
            Vector3 ahead = Body.forward;
            float damp = 2f * Damping * Mathf.Sqrt(Stiffness), t = Time.time;
            for (int s = 1; s <= steps; s++)
                for (int c = 0; c < chains; c++)
                {
                    int p = c * (Joints + 1);
                    Vector3 to = Head.TransformPoint(root[c]);
                    Vector3 from = at[p];
                    at[p] = Vector3.Lerp(from, to, 1f / (steps - s + 1));
                    // Las velocidades son respecto a un marco que ya se mueve con la mayor parte del paso.
                    Vector3 shift = (at[p] - from) * Follow, wind = shift / h, carried = speed[p] = (at[p] - from - shift) / h;
                    // La brisa: despacio, y cada mechón un poco a su aire.
                    float n = t * 0.55f + c * 0.23f;
                    Vector3 air = new Vector3(Mathf.PerlinNoise(n, 3.1f) - 0.47f, 0f, Mathf.PerlinNoise(7.7f, n) - 0.47f) * (2f * Breeze);
                    for (int j = 0; j < Joints; j++)
                    {
                        int i = c * Joints + j, k = p + j + 1;
                        Vector3 goal = Goal(c, j), was = at[k] + shift;
                        Vector3 push = (at[k - 1] + goal * length[i] - was) * Stiffness - (speed[k] - carried) * damp - (speed[k] + wind) * Drag + air * (0.5f + 0.5f * j);
                        speed[k] += push * h;
                        Vector3 now = was + speed[k] * h;
                        Out(ref now, Neck.position, Head.position, neckGap[i]);
                        Out(ref now, Spine.position, Neck.position, backGap[i]);
                        // Corriendo hacia atrás un mechón puede acabar por delante del hombro; al pararse vuelve a su lado en vez de quedarse enganchado.
                        Vector3 left = LeftShoulder.position, right = RightShoulder.position;
                        bool astray = settling && behind[i] && Vector3.Dot(now - Nearest(left, right, now), ahead) > 0f;
                        if (!astray) Out(ref now, left, right, shoulderGap[i]);
                        Vector3 dir = Vector3.RotateTowards(goal, (now - at[k - 1]).normalized, MaxBend * Mathf.Deg2Rad, 0f);
                        at[k] = at[k - 1] + dir * length[i];
                        speed[k] = Vector3.ClampMagnitude((at[k] - was) / h, 14f);
                    }
                }
        }

        private void OnEnable() => ready = false; // al cambiar de personaje empieza en su sitio
    }
}
