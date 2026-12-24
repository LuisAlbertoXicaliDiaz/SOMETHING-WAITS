using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Roles
{
    /// <summary>Las huellas que ve el Investigador al usar su aparato. Solo presentación y solo en su equipo: el host le manda las que tiene cerca.</summary>
    public sealed class TrailView : MonoBehaviour
    {
        private const int Skip = ~((1 << 1) | (1 << 2));
        private static readonly int Clock = Shader.PropertyToID("_Clock");
        private static TrailView current;

        private Material material;
        private Mesh mesh;
        private float born, life;

        /// <summary>Cuántas huellas se están dibujando ahora (para pruebas).</summary>
        public static int Shown { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { current = null; Shown = 0; }

        /// <param name="at">Dónde pisó.</param>
        /// <param name="marks">x: rumbo en grados; y: lo reciente que es, de 0 a 1.</param>
        /// <param name="kinds">Quién la dejó, según <see cref="TrailPrints.KindOf"/>.</param>
        public static void Show(Vector3 feet, float radius, float seconds, float spacing, Vector3[] at, Vector2[] marks, byte[] kinds)
        {
            if (current != null) Destroy(current.gameObject);
            current = null;
            Shown = 0;
            var shader = Resources.Load<Shader>("Shaders/CreatureTrail");
            if (shader == null || at == null || marks == null || kinds == null || marks.Length != at.Length || kinds.Length != at.Length) return;
            var go = new GameObject("Rastro_Revelado");
            current = go.AddComponent<TrailView>();
            current.Build(shader, feet, radius, Mathf.Max(3f, seconds), spacing, at, marks, kinds);
        }

        private void Build(Shader shader, Vector3 feet, float radius, float seconds, float spacing, Vector3[] at, Vector2[] marks, byte[] kinds)
        {
            born = Time.time;
            life = seconds;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var data = new List<Vector2>();
            var triangles = new List<int>();

            void Quad(Vector3 center, Quaternion turn, float half, Rect uv, bool flip, Vector2 info)
            {
                int first = points.Count;
                for (int i = 0; i < 4; i++)
                {
                    float x = i is 1 or 2 ? 1f : -1f, y = i >= 2 ? 1f : -1f;
                    points.Add(center + turn * new Vector3(x * half, 0f, y * half));
                    uvs.Add(new Vector2(uv.x + uv.width * ((flip ? -x : x) * 0.5f + 0.5f), uv.y + uv.height * (y * 0.5f + 0.5f)));
                    data.Add(info);
                }
                triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }

            Quad(Ground(feet, out var under) + under * 0.02f, Quaternion.FromToRotation(Vector3.up, under), radius, default, false, new Vector2(-1f, 0f));
            int foot = 0;
            for (int i = 0; i < at.Length; i++)
            {
                var gait = TrailPrints.Of(kinds[i]);
                var uv = TrailPrints.Uv(kinds[i]);
                var turn = Quaternion.Euler(0f, marks[i].x, 0f);
                Vector3 floor = Ground(at[i], out var normal);
                var tilt = Quaternion.FromToRotation(Vector3.up, normal);
                for (int k = 0; k < gait.PerStep; k++, foot++)
                {
                    float side = foot % 2 == 0 ? -1f : 1f;
                    var step = tilt * turn * new Vector3(side * gait.Side, 0f, spacing * k / gait.PerStep);
                    Quad(floor + step + normal * 0.018f, tilt * turn * Quaternion.Euler(0f, side * 7f, 0f), gait.Size * 0.5f, uv, side > 0f, new Vector2(Mathf.Clamp01(marks[i].y), foot));
                }
            }
            Shown = at.Length;

            mesh = new Mesh { name = "Huellas", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, data);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(shader) { hideFlags = HideFlags.DontSave, mainTexture = TrailPrints.Atlas };
            material.SetVector("_Origin", new Vector4(feet.x, feet.y, feet.z, radius));
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.allowOcclusionWhenDynamic = false; // detrás de una pared también se adivinan
            Update();
        }

        /// <summary>El suelo bajo ese punto. Quien va por dentro de una pared no tiene: se queda a la altura que traía.</summary>
        private static Vector3 Ground(Vector3 at, out Vector3 normal)
        {
            normal = Vector3.up;
            if (!Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var hit, 2.4f, Skip, QueryTriggerInteraction.Ignore)) return at;
            if (hit.normal.y < 0.6f || hit.collider is CharacterController || hit.collider.attachedRigidbody != null) return at;
            normal = hit.normal;
            return hit.point;
        }

        private void Update()
        {
            float age = Time.time - born;
            if (age >= life) { Destroy(gameObject); return; }
            material.SetVector(Clock, new Vector4(age, life, AccessibilityPreferences.ReduceFlicker ? 0.25f : 1f, 0f));
        }

        private void OnDestroy()
        {
            if (current == this || current == null) { current = null; Shown = 0; }
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
