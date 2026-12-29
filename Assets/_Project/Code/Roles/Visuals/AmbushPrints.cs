using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>
    /// Huellas húmedas que deja una criatura camino del sitio donde va a esperar. Se ven con cualquier luz y sin aparato, duran poco más
    /// de minuto y medio y se secan. El aparato del Investigador enseña además todas las otras.
    /// </summary>
    public sealed class AmbushPrints : MonoBehaviour
    {
        public const float LifeSeconds = 100f;
        private const float DrySeconds = 20f;
        private const int Most = 28;
        private const int Skip = ~((1 << 1) | (1 << 2));
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Wet = new(0.10f, 0.022f, 0.018f, 0.92f);

        private static AmbushPrints current;
        private readonly Queue<(MeshRenderer print, float born)> prints = new();
        private readonly Dictionary<int, Mesh> shapes = new();
        private MaterialPropertyBlock block;
        private Material material;
        private Texture2D ink;
        private int foot;

        /// <summary>Huellas en el suelo ahora mismo (pruebas).</summary>
        public static int Shown => current != null ? current.prints.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            current = null;
            CreatureMarks.PrintLeft -= Leave;
            CreatureMarks.PrintLeft += Leave;
        }

        private static void Leave(Vector3 at, float yaw, byte kind)
        {
            if (CreatureMarks.Claws == null) return;
            // La propia criatura está encima: se busca el suelo por debajo de ella.
            var hits = Physics.RaycastAll(at + Vector3.up * 0.6f, Vector3.down, 2f, Skip, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.normal.y < 0.6f || hit.collider is CharacterController || hit.collider.attachedRigidbody != null
                    || hit.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null) continue;
                if (current == null) current = new GameObject("Huellas_Emboscada").AddComponent<AmbushPrints>();
                current.Add(hit.point, hit.normal, yaw, kind);
                return;
            }
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            // El dibujo de TrailPrints es blanco sobre negro: aquí lo que cuenta es su transparencia.
            var from = TrailPrints.Atlas;
            var pixels = from.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, (byte)(255f * Mathf.Pow(pixels[i].r / 255f, 0.6f)));
            ink = new Texture2D(from.width, from.height, TextureFormat.RGBA32, true) { name = "Huellas_Tinta", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            ink.SetPixels32(pixels);
            ink.Apply(true, true);
            material = new Material(CreatureMarks.Claws) { name = "M_Huellas", hideFlags = HideFlags.DontSave };
            material.SetTexture("_BaseMap", ink);
            material.SetColor(BaseColor, Wet);
            material.SetFloat("_Smoothness", 0.82f); // mojadas: la linterna les saca brillo aunque el suelo sea oscuro
        }

        private void Add(Vector3 floor, Vector3 up, float yaw, byte kind)
        {
            while (prints.Count >= Most) Remove();
            var gait = TrailPrints.Of(kind);
            float side = foot++ % 2 == 0 ? -1f : 1f;
            Quaternion along = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, yaw + side * 7f, 0f);
            var go = CreatureMarks.Draw("Huella", Shape(kind, side > 0f), material);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(floor + along * new Vector3(side * gait.Side, 0.014f, 0f), along * Quaternion.Euler(90f, 0f, 0f));
            go.transform.localScale = new Vector3(gait.Size, gait.Size, 1f);
            prints.Enqueue((go.GetComponent<MeshRenderer>(), Time.time));
        }

        /// <summary>El cuadrado con el trozo del dibujo que toca, y su reflejo para el otro pie.</summary>
        private Mesh Shape(byte kind, bool flip)
        {
            Rect uv = TrailPrints.Uv(kind);
            int key = Mathf.RoundToInt(uv.x * TrailPrints.Kinds) * 2 + (flip ? 1 : 0);
            if (shapes.TryGetValue(key, out var mesh)) return mesh;
            mesh = Instantiate(CreatureMarks.Quad);
            mesh.hideFlags = HideFlags.DontSave;
            float left = flip ? uv.xMax : uv.xMin, right = flip ? uv.xMin : uv.xMax;
            mesh.SetUVs(0, new List<Vector2> { new(left, 0f), new(left, 1f), new(right, 1f), new(right, 0f) });
            shapes[key] = mesh;
            return mesh;
        }

        private void Remove()
        {
            var (print, _) = prints.Dequeue();
            if (print != null) Destroy(print.gameObject);
        }

        private void Update()
        {
            while (prints.Count > 0 && Time.time - prints.Peek().born >= LifeSeconds) Remove();
            foreach (var (print, born) in prints)
            {
                float left = LifeSeconds - (Time.time - born);
                if (left > DrySeconds) break; // las demás son más nuevas
                Color c = Wet;
                c.a *= Mathf.Clamp01(left / DrySeconds);
                block.SetColor(BaseColor, c);
                print.SetPropertyBlock(block);
            }
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
            foreach (var mesh in shapes.Values) Destroy(mesh);
            if (material != null) Destroy(material);
            if (ink != null) Destroy(ink);
        }
    }
}
