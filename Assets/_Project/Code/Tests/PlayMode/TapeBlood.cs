#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Sangre de las cintas: gotas que caen de verdad y manchan lo que tocan, charcos y rastros. Las manchas las dibuja Tools/make-blood.py.</summary>
    internal sealed class TapeBlood : MonoBehaviour
    {
        private const string Folder = "BuildLogs/Cintas/sangre/";
        private const int Solid = ~(1 << 2);
        private sealed class Drop { public Transform Body; public Vector3 Speed; public float Size; }

        private readonly List<Drop> drops = new();
        private readonly List<GameObject> marks = new();
        private readonly List<(Transform t, float size, float born, float seconds)> pools = new();
        private readonly List<(Func<Vector3> at, Func<Vector3> dir, float until, float power)> wounds = new();
        private readonly List<(Func<Vector3> at, float width)> trails = new();
        private readonly List<Vector3?> trailLast = new();
        private readonly Dictionary<string, Material> materials = new();
        private Material wet;
        private Mesh quad, ball;
        private int count;
        public Transform Eye; // las gotas que rozarían el objetivo se quitan: taparían el cuadro

        private void Awake()
        {
            var a = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad = a.GetComponent<MeshFilter>().sharedMesh;
            Destroy(a);
            a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball = a.GetComponent<MeshFilter>().sharedMesh;
            Destroy(a);
            wet = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.30f, 0.008f, 0.006f) };
            wet.SetFloat("_Smoothness", 0.85f);
        }

        private Material Of(string name)
        {
            if (materials.TryGetValue(name, out var m)) return m;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.LoadImage(File.ReadAllBytes(Folder + name + ".png"));
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f); // la del cristal se ve por detrás
            m.SetFloat("_Smoothness", name == "charco" ? 0.9f : 0.72f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 2950;
            return materials[name] = m;
        }

        private Transform Mark(string name, Vector3 at, Vector3 normal, Vector3 up, Vector2 size)
        {
            var go = new GameObject("Sangre_" + name);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Of(name);
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.SetPositionAndRotation(at + normal * (0.004f + count++ % 40 * 0.0002f), Quaternion.LookRotation(-normal, up));
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            marks.Add(go);
            return go.transform;
        }

        public void Splat(Vector3 from, Vector3 dir, string name, float size)
        {
            if (!Physics.Raycast(from, dir, out var hit, 4f, Solid, QueryTriggerInteraction.Ignore)) return;
            bool wall = Mathf.Abs(hit.normal.y) < 0.5f;
            Mark(name, hit.point, hit.normal, wall ? Vector3.up : Random.insideUnitSphere, Vector2.one * size);
        }

        public void Wall(Vector3 at, Vector3 normal, float size, string name = "pared") => Mark(name, at, normal, Vector3.up, Vector2.one * size);

        /// <summary>Un tramo de rastro ya hecho.</summary>
        public void Smear(Vector3 at, Vector3 way, float width, float length)
        {
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var hit, 2f, Solid, QueryTriggerInteraction.Ignore)) Mark("arrastre", hit.point, hit.normal, way, new Vector2(width, length));
        }

        /// <summary>Salpica el objetivo de la cámara. at: derecha y arriba, a 7 cm del objetivo.</summary>
        public void Lens(Transform cam, int kind, Vector3 at, float size)
        {
            var t = Mark("salpica_" + kind, Vector3.zero, Vector3.up, Vector3.forward, Vector2.one * size);
            t.SetParent(cam, false);
            t.localPosition = new Vector3(at.x, at.y, 0.085f);
            t.localRotation = Quaternion.Euler(0f, 0f, kind * 77f);
        }

        /// <summary>Un golpe: gotas en abanico.</summary>
        public void Burst(Vector3 at, Vector3 dir, int n, float speed, float spread = 0.6f)
        {
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Gota");
                go.AddComponent<MeshFilter>().sharedMesh = ball;
                go.AddComponent<MeshRenderer>().sharedMaterial = wet;
                go.transform.position = at + Random.insideUnitSphere * 0.05f;
                float size = Mathf.Lerp(0.007f, 0.026f, Mathf.Pow(Random.value, 3f));
                go.transform.localScale = Vector3.one * size;
                drops.Add(new Drop { Body = go.transform, Size = size, Speed = (dir.normalized + Random.insideUnitSphere * spread) * speed * Random.Range(0.35f, 1.15f) });
            }
        }

        public void Pool(Vector3 at, float size, float seconds)
        {
            if (!Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, Solid, QueryTriggerInteraction.Ignore)) return;
            var t = Mark("charco", hit.point, hit.normal, Random.insideUnitSphere, Vector2.one * 0.05f);
            pools.Add((t, size, Time.time, seconds));
        }

        /// <summary>Herida abierta: sale a golpes, como late.</summary>
        public void Gush(Func<Vector3> at, Func<Vector3> dir, float seconds, float power = 1.6f) => wounds.Add((at, dir, Time.time + seconds, power));

        public void Trail(Func<Vector3> at, float width) { trails.Add((at, width)); trailLast.Add(null); }

        public void Clear()
        {
            foreach (var m in marks) Destroy(m);
            foreach (var d in drops) Destroy(d.Body.gameObject);
            marks.Clear();
            drops.Clear();
            pools.Clear();
            wounds.Clear();
            trails.Clear();
            trailLast.Clear();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (var (at, dir, until, power) in wounds)
                if (Time.time < until && Mathf.Repeat(Time.time, 0.42f) < 0.17f) Burst(at(), dir(), 7, power, 0.28f);
            for (int i = 0; i < trails.Count; i++)
            {
                if (!Physics.Raycast(trails[i].at() + Vector3.up * 0.2f, Vector3.down, out var hit, 0.75f, Solid, QueryTriggerInteraction.Ignore)) { trailLast[i] = null; continue; }
                if (trailLast[i] is not { } last) { trailLast[i] = hit.point; continue; }
                Vector3 way = hit.point - last;
                if (way.magnitude < 0.16f) continue;
                Mark("arrastre", (hit.point + last) * 0.5f, hit.normal, way, new Vector2(trails[i].width * Random.Range(0.85f, 1.15f), way.magnitude * 1.12f));
                trailLast[i] = hit.point;
            }
            foreach (var (t, size, born, seconds) in pools)
                if (t != null) t.localScale = new Vector3(1f, 1f, 1f) * (size * Mathf.Sqrt(Mathf.Clamp01((Time.time - born) / seconds)) + 0.05f);
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Speed += Vector3.down * 9.8f * dt;
                Vector3 step = d.Speed * dt, from = d.Body.position;
                if (Physics.Raycast(from, step, out var hit, step.magnitude, Solid, QueryTriggerInteraction.Ignore))
                {
                    bool wall = Mathf.Abs(hit.normal.y) < 0.5f;
                    Mark("salpica_" + Random.Range(0, 4), hit.point, hit.normal, wall ? Vector3.up : Random.insideUnitSphere, Vector2.one * d.Size * Random.Range(5f, 13f));
                    Destroy(d.Body.gameObject);
                    drops.RemoveAt(i);
                    continue;
                }
                d.Body.position = from + step;
                d.Body.rotation = Quaternion.LookRotation(d.Speed);
                d.Body.localScale = new Vector3(d.Size, d.Size, d.Size * Mathf.Clamp(d.Speed.magnitude * 0.9f, 1f, 4f));
                if (d.Body.position.y < -70f || Eye != null && (d.Body.position - Eye.position).sqrMagnitude < 0.3f) { Destroy(d.Body.gameObject); drops.RemoveAt(i); }
            }
        }
    }
}
#endif
