using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Roles
{
    /// <summary>
    /// «Ojo de venado»: lo que ve cada jugador cuando la vigía avisa. Una onda sale de ella y, al pasar por cada cosa que se mueve,
    /// levanta una luz roja que la sigue unos segundos a través de paredes y niebla. La niebla se abre mientras tanto.
    /// Solo presentación: el host dice dónde había algo y cada equipo lo sigue con lo que ya se replica. No dice qué es.
    /// </summary>
    public sealed class WatchView : MonoBehaviour
    {
        /// <summary>Metros por segundo de la onda: la misma cifra que en el sombreador.</summary>
        private const float WaveSpeed = 30f;
        private const float Height = 13f, Join = 5f;
        private static readonly int Clock = Shader.PropertyToID("_Clock"), Origin = Shader.PropertyToID("_Origin");
        private static WatchView current;
        private static readonly List<Vector3> marks = new();

        private readonly List<(Transform light, Transform follows, float delay)> lights = new();
        private Material material;
        private Mesh column, wave;
        private float born, life;

        /// <summary>Dónde está ahora cada cosa ya señalada; vacío si no hay aviso en marcha.</summary>
        public static IReadOnlyList<Vector3> Marks => marks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { current = null; marks.Clear(); }

        public static void Show(Vector3 from, Vector3[] at, float radius, float seconds)
        {
            if (current != null) Destroy(current.gameObject);
            current = null;
            marks.Clear();
            var shader = Resources.Load<Shader>("Shaders/WatchLight");
            if (shader == null || at == null) return;
            current = new GameObject("Aviso_Vigia").AddComponent<WatchView>();
            current.Build(shader, from, at, radius, at.Length > 0 ? Mathf.Max(2f, seconds) : radius / WaveSpeed + 0.4f);
            if (at.Length > 0) FogBanks.Thin(seconds);
        }

        private void Build(Shader shader, Vector3 from, Vector3[] at, float radius, float seconds)
        {
            born = Time.time;
            life = seconds;
            material = new Material(shader) { hideFlags = HideFlags.DontSave };
            material.SetVector(Origin, new Vector4(from.x, from.y, from.z, radius));

            wave = Wave();
            Part("Onda", wave).position = from;
            if (at.Length > 0) column = Column();
            var taken = new HashSet<Transform>();
            foreach (var p in at)
            {
                Transform nearest = null;
                float best = Join;
                foreach (var body in CreaturePresenceRegistry.All)
                {
                    if (body == null || taken.Contains(body)) continue;
                    float d = Vector3.Distance(body.position, p);
                    if (d >= best) continue;
                    best = d;
                    nearest = body;
                }
                if (nearest != null) taken.Add(nearest);
                var light = Part("Luz", column);
                light.position = nearest != null ? nearest.position : p;
                lights.Add((light, nearest, Vector3.Distance(from, p) / WaveSpeed));
            }
            LateUpdate();
        }

        private Transform Part(string label, Mesh mesh)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.allowOcclusionWhenDynamic = false; // se ve a través de todo
            return go.transform;
        }

        // En el sombreador: uv = (ancho −1…1, alto 0…1); uv2.x = 0 columna, 1 cerco del suelo, 2 onda.

        private static Mesh Column()
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var kind = new List<Vector2>();
            foreach (var (x, y) in new[] { (-1f, 0f), (1f, 0f), (1f, 1f), (-1f, 1f) }) { v.Add(new Vector3(0f, y * Height, 0f)); uv.Add(new Vector2(x, y)); kind.Add(Vector2.zero); }
            foreach (var (x, y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }) { v.Add(new Vector3(x * 1.5f, 0.06f, y * 1.5f)); uv.Add(new Vector2(x, y)); kind.Add(Vector2.right); }
            var mesh = Make("Aviso_Luz", v, uv, kind, new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 });
            mesh.bounds = new Bounds(Vector3.up * Height * 0.5f, new Vector3(12f, Height + 1f, 12f)); // mira siempre a la cámara
            return mesh;
        }

        private static Mesh Wave()
        {
            const int sides = 72;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var kind = new List<Vector2>();
            var tris = new int[sides * 6];
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                for (int k = 0; k < 2; k++) { v.Add(new Vector3(Mathf.Cos(a), k, Mathf.Sin(a))); uv.Add(new Vector2((float)i / sides, k)); kind.Add(new Vector2(2f, 0f)); }
            }
            for (int i = 0; i < sides; i++)
            {
                int q = i * 2;
                (tris[i * 6], tris[i * 6 + 1], tris[i * 6 + 2], tris[i * 6 + 3], tris[i * 6 + 4], tris[i * 6 + 5]) = (q, q + 1, q + 2, q + 2, q + 1, q + 3);
            }
            var mesh = Make("Aviso_Onda", v, uv, kind, tris);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            return mesh;
        }

        private static Mesh Make(string label, List<Vector3> v, List<Vector2> uv, List<Vector2> kind, int[] tris)
        {
            var mesh = new Mesh { name = label, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, kind);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        private void LateUpdate()
        {
            float age = Time.time - born;
            if (age >= life) { Destroy(gameObject); return; }
            material.SetVector(Clock, new Vector4(age, life, AccessibilityPreferences.ReduceFlicker ? 0f : 1f, 0f));
            marks.Clear();
            foreach (var (light, follows, delay) in lights)
            {
                if (follows != null) light.position = follows.position;
                if (age >= delay) marks.Add(light.position);
            }
        }

        private void OnDestroy()
        {
            if (current == this || current == null) { current = null; marks.Clear(); }
            foreach (var o in new Object[] { material, column, wave }) if (o != null) Destroy(o);
        }
    }
}
