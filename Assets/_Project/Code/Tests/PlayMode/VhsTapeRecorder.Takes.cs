using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las tomas de las dos cintas: qué se ve, quién sale y desde dónde. Los tiempos se repiten en Tools/make-vhs-tapes.py.</summary>
    public sealed partial class VhsTapeRecorder
    {
        private static readonly Color Coat = new(1.1f, 1.1f, 1.15f), Dark = new(0.75f, 0.62f, 0.52f);

        private readonly Dictionary<Light, float> bulbs = new();
        private readonly List<Renderer> tubes = new();
        private MaterialPropertyBlock tubeBlock;

        private Transform Scientist => Staff("cientifico", PlayerLook.Investigador, Coat, Dark, 0.98f);
        private Transform Doctor => Staff("doctora", PlayerLook.Medico, new Color(1.5f, 1.45f, 1.4f), new Color(0.55f, 0.42f, 0.36f), 1f);
        private Transform Guard => Staff("guardia", PlayerLook.Explorador, new Color(0.42f, 0.46f, 0.58f), new Color(1.1f, 0.95f, 0.9f), 1.04f);
        private Transform Janitor => Staff("mantenimiento", PlayerLook.Logistica, new Color(0.95f, 0.88f, 0.76f), new Color(0.9f, 0.8f, 0.7f), 0.97f);
        private Transform Assistant => Staff("ayudante", PlayerLook.Investigador, Coat, new Color(1.25f, 1.1f, 1.0f), 1.03f);
        // Los que caen en la segunda cinta: caídos se quedan, así que cada uno sale en una sola toma.
        private Transform Victim(int n) => Staff("victima" + n, n % 2 == 0 ? PlayerLook.Investigador : PlayerLook.Logistica, n % 2 == 0 ? Coat : new Color(0.95f, 0.88f, 0.76f), new Color(1f, 0.85f, 0.75f), 0.97f + n * 0.015f);

        private static void Fall(Transform t)
        {
            var vitals = t.GetComponent<PlayerVitals>();
            if (!vitals.IsDowned) vitals.ServerHit(t.position + t.forward);
        }

        /// <summary>Corriente del edificio: tubos y focos a la vez; lo demás (cápsulas, celdas) va por su cuenta.</summary>
        private void House(float lamps, float air, float red)
        {
            if (bulbs.Count == 0)
            {
                foreach (var c in Object.FindObjectsByType<MonoBehaviour>())
                    if (c is PoweredLights or FlickerLight or LampShadows) c.enabled = false;
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                {
                    if (l == aid || l.type == LightType.Directional || l.GetComponentInParent<PlayerVitals>() != null) continue;
                    bulbs[l] = l.intensity;
                    if (l.name == "Foco") foreach (var r in l.transform.parent.GetComponentsInChildren<Renderer>()) if (r.name == "Tubos") tubes.Add(r);
                }
            }
            foreach (var (l, full) in bulbs)
            {
                if (l == null) continue;
                bool foco = l.name == "Foco", alarm = l.name.StartsWith("Emergencia") || l.transform.parent != null && l.transform.parent.name.StartsWith("Emergencia");
                bool cell = l.name.StartsWith("Brillo_Celda");
                l.enabled = true;
                l.intensity = full * (foco ? lamps : alarm ? red : cell ? 0.4f : 1f);
                if (foco) l.shadows = lamps > 0f && (l.transform.position - cam.transform.position).sqrMagnitude < 140f ? LightShadows.Soft : LightShadows.None;
            }
            tubeBlock ??= new MaterialPropertyBlock();
            tubeBlock.SetColor("_BaseColor", lamps > 0f ? new Color(2.4f, 2.6f, 2.5f) : new Color(0.05f, 0.05f, 0.05f));
            foreach (var r in tubes) if (r != null) r.SetPropertyBlock(tubeBlock);
            RenderSettings.ambientSkyColor = new Color(0.95f, 1f, 0.98f) * air;
            RenderSettings.ambientEquatorColor = new Color(0.82f, 0.88f, 0.86f) * air;
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.58f, 0.57f) * air;
        }

        /// <summary>Antes de aquello estaba nuevo: paredes pintadas, suelo fregado y nada por el suelo.</summary>
        private void Renovate()
        {
            Texture2D Load(string f) { var t = new Texture2D(2, 2) { wrapMode = TextureWrapMode.Repeat }; t.LoadImage(File.ReadAllBytes("BuildLogs/Cintas/" + f)); return t; }
            var clean = new Dictionary<string, Texture2D> { ["WallLab"] = Load("wall_lab.png"), ["FloorTile"] = Load("floor_tile.png") };
            var copies = new Dictionary<Material, Material>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (r.name.StartsWith("Cristales") || r.name.StartsWith("Latas") || r.name.StartsWith("Restos") || r.GetComponentInParent<SomethingWaits.Inventory.NetworkPickup>() != null) { r.enabled = false; continue; }
                var mats = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !clean.TryGetValue(mats[i].name, out var tex)) continue;
                    if (!copies.TryGetValue(mats[i], out var copy))
                    {
                        copies[mats[i]] = copy = new Material(mats[i]);
                        copy.SetTexture("_BaseMap", tex);
                        copy.SetTexture("_BumpMap", null);
                    }
                    mats[i] = copy;
                    any = true;
                }
                if (any) r.sharedMaterials = mats;
            }
        }

        /// <summary>Las manchas van en la misma malla que los papeles: se cambia solo su material.</summary>
        private static void HideStains()
        {
            var clear = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m != null && m.name.StartsWith("Image_decal"));
            if (clear == null) return;
            clear = new Material(clear) { color = Color.clear };
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials;
                if (!mats.Any(m => m != null && m.name.StartsWith("Image_decal"))) continue;
                r.sharedMaterials = mats.Select(m => m != null && m.name.StartsWith("Image_decal") ? clear : m).ToArray();
            }
        }

        private static GameObject Prop(PrimitiveType type, Vector3 at, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        private static Material Of(string name) => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).SelectMany(r => r.sharedMaterials).First(m => m != null && m.name == name);

        /// <summary>Uno de los tubos abre los ojos.</summary>
        private static void Wake(int i, bool awake)
        {
            var subject = GameObject.Find("Sujeto_" + i).transform;
            subject.Find("Despierto").gameObject.SetActive(awake);
            subject.Find("Dormido").gameObject.SetActive(!awake);
        }

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        // ---------------- Cinta 1: bienvenida ----------------

        private IEnumerable<Take> FirstTape()
        {
            HideStains();
            Renovate();
            cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            var warm = new Color(1f, 0.96f, 0.88f);
            var contra = new GameObject("Contraluz").AddComponent<Light>();
            contra.range = 3f;
            contra.intensity = 0f;
            yield return new Take
            {
                Name = "recepcion", Seconds = 5.5f, Lead = 1.2f,
                Set = () => { House(1.5f, 0.55f, 0f); Stand(Guard, V(-3.7f, 0f, -18.2f), 150f); Gesture(Guard, IdleGesture.CheckWrist); },
                Play = t =>
                {
                    Along(Doctor, 1.35f * (t + 0.4f), V(0.1f, 0f, -23.4f), V(0f, 0f, -20f), V(1.6f, 0f, -14.6f));
                    Along(Scientist, 1.25f * (t - 0.9f), V(-0.1f, 0f, -23.4f), V(-0.1f, 0f, -20f), V(0.7f, 0f, -14.4f));
                    Eye(V(-1.2f + t * 0.12f, 2.05f, -14.9f), V(-1.4f + t * 0.12f, 1.0f, -21f), 58f, 2.2f, warm);
                },
            };
            yield return new Take
            {
                Name = "pasillo", Seconds = 5f, Lead = 1.2f,
                Set = () => House(1.6f, 0.55f, 0f),
                Play = t =>
                {
                    Along(Doctor, 1.35f * t, V(-0.5f, 0f, -3.5f), V(-0.5f, 0f, -13f));
                    Along(Scientist, 1.35f * t, V(0.45f, 0f, -3.2f), V(0.45f, 0f, -13f));
                    Along(Janitor, 1.2f * t, V(-1.2f, 0f, -9f), V(-1.2f, 0f, 6f));
                    Eye(V(0.75f, 1.65f, -11.6f - t * 0.28f), V(-0.15f, 1.15f, -3f), 52f, 2f, warm);
                },
            };
            yield return new Take
            {
                Name = "tanques", Seconds = 5.5f, Lead = 1f,
                Set = () => { House(1.5f, 0.5f, 0f); Stand(Scientist, V(-17.2f, 0f, 0.7f), -70f); Gesture(Scientist, IdleGesture.FixGlasses); },
                Play = t =>
                {
                    Along(Assistant, 1.1f * t, V(-15.8f, 0f, 5.6f), V(-16.4f, 0f, 1.9f), V(-16.5f, 0f, 1.7f));
                    Eye(V(-13.9f - t * 0.1f, 1.6f, 1.9f - t * 0.08f), V(-18.6f, 1.2f, 0.7f), 52f, 2.4f, warm);
                },
            };
            yield return new Take
            {
                Name = "invernadero", Seconds = 4.5f, Lead = 1f,
                Set = () => House(1.3f, 0.5f, 0f),
                Play = t =>
                {
                    Along(Janitor, 1.0f * t, V(22.2f, 0f, 17.6f), V(21.6f, 0f, 12.6f));
                    Eye(V(21.0f + t * 0.1f, 1.7f, 10.9f), V(23.6f - t * 0.12f, 1.1f, 20f), 56f, 2.2f, warm);
                },
            };
            yield return new Take
            {
                Name = "criogenia", Seconds = 7f, Lead = 1f,
                Set = () => { House(1.2f, 0.45f, 0f); Stand(Doctor, V(-17.0f, 0f, 14.9f), 70f); Gesture(Doctor, IdleGesture.None); },
                Play = t =>
                {
                    Wake(1, t > 6.55f);
                    float k = Ease(t / 6.5f);
                    Eye(Vector3.Lerp(V(-13.8f, 1.6f, 16.4f), V(-16.5f, 1.45f, 16.75f), k), Vector3.Lerp(V(-18.9f, 1.15f, 15.6f), V(-18.95f, 1.42f, 16.7f), k), 50f, 2f);
                },
            };
            yield return new Take
            {
                Name = "contencion", Seconds = 7.5f, Lead = 1.5f,
                Set = () => { Wake(1, false); House(1.3f, 0.5f, 0f); Stand(Guard, V(-8.35f, 0f, 21.5f), 165f); Gesture(Guard, IdleGesture.HandOnHip); Stand(Creature("huesped"), V(-10.1f, 0.08f, 24.3f), 180f); },
                Play = t =>
                {
                    Act(Creature("huesped"), EscapeAct.Watch, t < 4.6f ? V(-14f, 1.2f, 20f) : cam.transform.position);
                    if (t > 4.6f) Creature("huesped").position = Vector3.MoveTowards(Creature("huesped").position, V(-9.9f, 0.08f, 23.55f), 0.9f / Fps);
                    Eye(V(-8.7f - t * 0.05f, 1.6f, 18.9f), V(-9.5f, 1.35f, 23.5f), 50f, 3.4f, warm);
                    aid.transform.position = V(-11.2f, 2.7f, 20.6f); // de lado: de frente se refleja en el cristal
                    contra.transform.position = V(-9.6f, 2.3f, 23.5f);
                    contra.intensity = 1.6f;
                },
            };
            yield return new Take
            {
                Name = "grupo", Seconds = 7.5f, Lead = 1f,
                Set = () =>
                {
                    House(1.5f, 0.42f, 0f);
                    int i = 0;
                    foreach (var p in new[] { Janitor, Scientist, Doctor, Assistant, Guard }) { Stand(p, V(new[] { -1.45f, -0.85f, -0.22f, 0.98f, 1.55f }[i], 0f, -4.2f + (i % 2) * 0.2f), 180f); i++; } // queda un hueco en la fila
                    Gesture(Guard, IdleGesture.HandOnHip);
                },
                Play = t =>
                {
                    // Detrás hay uno más. Tras el fogonazo está más cerca.
                    var extra = Creature("observador");
                    Stand(extra, t < 5.2f ? V(0.62f, 0f, 1.2f) : V(0.40f, 0f, -3.9f), 180f);
                    contra.transform.position = extra.position + V(-0.5f, 1.9f, -1.4f);
                    contra.intensity = t < 5.2f ? 1.6f : 2.2f;
                    Act(extra, EscapeAct.Watch, cam.transform.position);
                    Eye(V(0f, 1.6f, -9.4f), V(0f, 1.2f, -3f), 40f, Mathf.Abs(t - 5.16f) < 0.07f ? 60f : 2f, warm);
                },
            };
        }

        // ---------------- Cinta 2: la noche ----------------

        private IEnumerable<Take> SecondTape()
        {
            HideStains();
            cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            Material glass = Of("Glass"), hazard = Of("Hazard");
            var grey = new Color(0.85f, 1f, 0.92f);
            var tube = V(-18.95f, 1.35f, 19f);
            var intact = Prop(PrimitiveType.Cylinder, tube, V(0.84f, 0.93f, 0.84f), Of("GlassGreen"));
            var inside = new GameObject("Brillo_Tubo").AddComponent<Light>();
            inside.transform.position = tube + V(0.4f, 0.2f, 0f);
            inside.color = new Color(0.35f, 0.75f, 1f);
            inside.range = 4.5f;
            inside.intensity = 2.4f;
            var shards = Enumerable.Range(0, 46).Select(i => Prop(PrimitiveType.Cube, Away, V(0.05f + i % 5 * 0.03f, 0.05f + i % 7 * 0.025f, 0.008f), glass)).ToArray();
            // El tercer tubo tenía dentro a alguien, como los demás.
            var sleeper = Object.Instantiate(GameObject.Find("Sujeto_0").transform.Find("Dormido").gameObject);
            sleeper.transform.SetPositionAndRotation(V(-18.95f, 0f, 19f), Quaternion.Euler(0f, -76f, 0f));
            yield return new Take
            {
                Name = "ronda", Seconds = 5.5f, Lead = 1f,
                Set = () => House(1f, 0.26f, 0f),
                Play = t =>
                {
                    Along(Victim(1), 1.05f * t, V(-13.4f, 0f, 24.0f), V(-16.6f, 0f, 21.4f), V(-17.3f, 0f, 19.0f));
                    Eye(V(-14.7f, 2.45f, 12.7f), V(-17.6f, 0.95f, 19.6f), 66f, 2.6f, grey);
                },
            };
            yield return new Take
            {
                Name = "sensor", Seconds = 5f, Lead = 1f,
                Set = () => House(1f, 0.22f, 0f),
                Play = t =>
                {
                    bool off = t is (> 1.7f and < 1.95f) or (> 3.3f and < 3.7f);
                    House(off ? 0f : 1f, off ? 0.03f : 0.22f, 0f);
                    Stand(Creature("observador"), t is > 1.7f and < 3.5f ? V(-0.2f, 0f, 1.2f) : Away, 0f);
                    Act(Creature("observador"), EscapeAct.Watch, cam.transform.position);
                    Eye(V(0.9f, 2.3f, 12.4f), V(-0.2f, 0.9f, 3f), 56f, off ? 0.2f : 2.4f, grey);
                },
            };
            yield return new Take
            {
                Name = "capsula", Seconds = 7f, Lead = 0.6f,
                Set = () => { House(1f, 0.26f, 0f); Stand(Victim(1), V(-17.35f, 0f, 19.0f), -90f); },
                Play = t =>
                {
                    var c = Creature("trepador");
                    var v = Victim(1);
                    bool knock = t is (> 1.4f and < 1.55f) or (> 2.3f and < 2.45f) or (> 2.7f and < 2.82f);
                    float shake = knock ? 0.03f : 0f;
                    intact.transform.position = tube + V(shake, 0f, -shake);
                    inside.intensity = knock ? 0.3f : t > 3.2f ? 0.8f : 2.4f;
                    bool broken = t >= 3.2f;
                    intact.SetActive(!broken);
                    if (t > 2.4f && !broken) Along(v, 1.1f * (t - 2.4f), V(-17.35f, 0f, 19.0f), V(-16.4f, 0f, 19.0f)); // retrocede
                    if (t > 2.4f) v.rotation = Quaternion.Euler(0f, -90f, 0f);
                    for (int i = 0; i < shards.Length; i++)
                    {
                        float s = t - 3.2f, a = i * 2.399f, up = 0.6f + i % 9 * 0.32f;
                        Vector3 p = V(-18.95f, 0.6f + i % 11 * 0.15f, 19f) + V(1.2f + i % 6 * 0.55f, up, Mathf.Sin(a) * 1.7f) * s + V(0f, -4.9f * s * s, 0f);
                        p.y = Mathf.Max(p.y, 0.02f);
                        if (broken && p.y > 0.021f || broken && shards[i].transform.position.y < -1f) shards[i].transform.SetPositionAndRotation(p, Quaternion.Euler(s * 500f + i * 40f, i * 70f, s * 300f));
                    }
                    sleeper.SetActive(!broken);
                    if (!broken) c.position = Away;
                    else if (t < 4.0f) c.SetPositionAndRotation(Vector3.Lerp(V(-18.7f, 0.35f, 19f), V(-17.2f, 0f, 19.05f), Ease((t - 3.2f) / 0.6f)), Quaternion.Euler(0f, 90f, 0f));
                    else if (t > 5.3f) Along(c, 4.4f * (t - 5.3f), V(-17.0f, 0f, 19.05f), V(-14.0f, 0f, 22.0f)); // a por la cámara
                    if (t > 3.75f) Fall(v);
                    if (broken) Act(c, t is > 4f and < 5.3f ? EscapeAct.Slam : EscapeAct.Run, t > 4.8f ? cam.transform.position : v.position + Vector3.up * 0.4f);
                    House(knock || t is > 3.2f and < 3.3f ? 0.15f : 1f, knock ? 0.10f : 0.26f, 0f);
                    Eye(V(-14.3f, 2.3f, 22.2f) + UnityEngine.Random.insideUnitSphere * (t is > 3.2f and < 3.6f ? 0.03f : 0f), V(-18.0f, 0.95f, 19.0f), 56f, 2.8f, grey);
                },
            };
            var door = Prop(PrimitiveType.Cube, V(-6f, 1.35f, 23.07f), V(1.08f, 2.66f, 0.03f), glass);
            var bar = Prop(PrimitiveType.Cube, V(-6f, 1.1f, 23.05f), V(1.08f, 0.10f, 0.05f), hazard);
            yield return new Take
            {
                Name = "celda", Seconds = 7.5f, Lead = 1f,
                Set = () => { House(1f, 0.26f, 0f); Stand(Victim(3), V(-5.7f, 0f, 21.0f), 0f); Stand(Creature("huesped"), V(-6f, 0.08f, 24.3f), 180f); },
                Play = t =>
                {
                    var c = Creature("huesped");
                    var v = Victim(3);
                    float open = Ease((t - 1.8f) / 1.1f);
                    door.transform.position = V(-6f + open * 1.1f, 1.35f, 23.07f);
                    bar.transform.position = V(-6f + open * 1.1f, 1.1f, 23.05f);
                    bool dark = t is (> 3.7f and < 4.2f) or (> 5.0f and < 5.6f);
                    if (t is > 2.6f and < 3.7f) v.position += V(0.1f, 0f, -0.75f) / Fps;
                    if (t is > 3.7f and < 5.0f) { Stand(c, V(-5.65f, 0f, 21.35f), 180f); }
                    if (t >= 5.0f) { Fall(v); Stand(c, V(-5.2f, 0f, 21.0f), 195f); }
                    Vector3 neck = v.position + Vector3.up * 1.45f;
                    var hold = new Vector4(neck.x, neck.y, neck.z, 1f);
                    c.GetComponent<IEscapeFigure>().Show(t is > 3.7f and < 5f ? EscapeAct.Reach : EscapeAct.Watch, t > 5.6f ? cam.transform.position : neck, t is > 3.7f and < 5f ? hold : default, t is > 3.7f and < 5f ? hold : default);
                    House(dark ? 0f : 1f, dark ? 0.02f : 0.26f, 0f);
                    Eye(V(-2.6f, 2.45f, 18.2f), V(-6.0f, 1.0f, 22.4f), 52f, dark ? 0.1f : 3.4f, grey);
                    aid.transform.position = V(-3.6f, 2.5f, 20.2f);
                },
            };
            yield return new Take
            {
                Name = "laboratorio", Seconds = 7f, Lead = 0.8f,
                Set = () => House(1f, 0.26f, 0f),
                Play = t =>
                {
                    bool off = t > 0.9f;
                    House(off ? 0f : 1f, off ? 0.13f : 0.26f, 1.6f);
                    Vector3[] way = { V(-14.4f, 0f, 1.8f), V(-3.4f, 0f, -3.9f) };
                    Along(Victim(2), 3.9f * (t - 1.2f), way);
                    Along(Janitor, 3.9f * (t - 1.75f), way);
                    var v = Victim(4);
                    var c = Creature("rastreador");
                    float run = 3.7f * (t - 2.6f), chase = 5.6f * (t - 3.5f);
                    bool caught = t > 4.55f;
                    if (!caught) { Along(v, run, way); Along(c, chase, way); }
                    else Fall(v);
                    if (t < 2.4f) c.position = Away;
                    Vector3 back = v.position + Vector3.up * (caught ? 0.35f : 1.2f);
                    var grab = new Vector4(back.x, back.y, back.z, 1f);
                    bool near = (c.position - v.position).magnitude < 1.7f;
                    c.GetComponent<IEscapeFigure>().Show(near ? EscapeAct.Slam : EscapeAct.Run, back, near ? grab : default, near ? grab : default);
                    Eye(V(-3.0f, 2.45f, -4.9f), V(-9.4f, 0.75f, -0.6f), 58f, off ? 3.2f : 2.6f, grey);
                    aid.transform.position = V(-5.6f, 2.6f, -2.8f);
                },
            };
            yield return new Take
            {
                Name = "huida", Seconds = 6f, Lead = 0.8f,
                Set = () => House(0f, 0.14f, 1.4f),
                Play = t =>
                {
                    Along(Guard, 4f * (t + 0.6f), V(0.5f, 0f, 1.5f), V(0.7f, 0f, -14.5f));
                    Along(Doctor, 4f * (t + 0.15f), V(-0.5f, 0f, 1.8f), V(-0.4f, 0f, -14.5f));
                    var v = Victim(6);
                    var c = Creature("cabrio");
                    bool hit = t > 2.75f;
                    if (!hit) { Along(v, 3.6f * t, V(0.1f, 0f, 3.6f), V(0.1f, 0f, -14.5f)); Along(c, 7.2f * (t - 1.2f), V(0.1f, 0f, 5.6f), V(0.1f, 0f, -14.5f)); }
                    else { Fall(v); Along(c, 7.2f * (t - 1.2f), V(0.1f, 0f, 5.6f), V(0.9f, 0f, -12.2f)); }
                    if (t < 0.6f) c.position = Away;
                    Act(c, EscapeAct.Run, V(0f, 1.2f, -14f));
                    bool blink = Mathf.Repeat(t * 1.7f, 1f) < 0.12f;
                    Eye(V(-1.3f, 2.6f, -13.1f), V(0.1f, 0.75f, -5.5f), 56f, blink ? 1f : 3.2f, grey);
                    aid.transform.position = V(0f, 2.5f, -9.5f);
                },
            };
            yield return new Take
            {
                Name = "mano", Seconds = 9.5f, Lead = 0.5f,
                Set = () => House(0f, 0.09f, 1.5f),
                Play = t =>
                {
                    // Alguien corre con la cámara en la mano, mira atrás y se cae. La cámara sigue grabando en el suelo.
                    var c = Creature("rastreador");
                    float s = Mathf.Min(t, 3.1f) * 3.7f, bob = t < 3.1f ? 1f : 0f;
                    Vector3 eye = V(0.15f + Mathf.Sin(t * 5.6f) * 0.10f, 1.5f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.10f, -11f + s);
                    float turn = Ease((t - 1.6f) / 0.22f) - Ease((t - 2.65f) / 0.22f), fall = Ease((t - 3.1f) / 0.45f);
                    float yaw = 180f * turn + Mathf.Sin(t * 7f) * 5f * bob + 172f * fall, roll = Mathf.Sin(t * 8f) * 6f * bob + 78f * fall;
                    eye.y = Mathf.Lerp(eye.y, 0.17f, fall);
                    cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(Mathf.Sin(t * 11f) * 4f * bob + 6f * bob - 3f * fall, yaw, roll));
                    cam.fieldOfView = 60f;
                    aid.transform.position = eye + V(0f, 0.9f * fall, -0.6f * fall);
                    aid.intensity = Mathf.Lerp(3f, 0.9f, fall);
                    aid.color = Color.white;
                    if (t < 3.4f) Along(c, 4.3f * (t - 0.2f), V(0.2f, 0f, -17.5f), V(0.1f, 0f, 3f));
                    else if (t < 7.4f) Along(c, 0.95f * (t - 3.4f), V(0.55f, 0f, -4.6f), V(0.35f, 0f, -0.7f));
                    if (t < 0.9f) c.position = Away;
                    c.GetComponent<IPuppetAnimator>().Puppet(t < 3.4f ? CreatureState.Chase : t < 7.4f ? CreatureState.Stalk : CreatureState.Alert, eye);
                },
            };
            yield return new Take
            {
                Name = "final", Seconds = 8f, Lead = 0.6f,
                Set = () => House(0f, 0.10f, 0.7f),
                Play = t =>
                {
                    var c = Creature("observador");
                    Vector3 at = t < 2.2f ? Away : t < 3.8f ? V(0.1f, 0f, 2.5f) : t < 5.4f ? V(-0.2f, 0f, 7.6f) : V(0.35f, 0f, 10.9f);
                    Stand(c, at, 0f);
                    Act(c, EscapeAct.Watch, cam.transform.position);
                    Eye(V(0.9f, 2.3f, 12.4f), V(-0.2f, 1.1f, 4f), 56f, 2.6f, grey);
                },
            };
        }
    }
}
