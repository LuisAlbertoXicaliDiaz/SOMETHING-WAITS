using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Decorado del final del bosque (<see cref="ForestEscapeFilm"/>), lejos del mapa e inactivo hasta que se escapa: seis tramos iguales de
    /// carretera con pinos, la verja y la barrera del principio, la camioneta con ruedas que giran y una copia de cada criatura. Sin colisiones.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float StretchLength = 40f;
        private const int Stretches = 6;

        private static void BuildForestEscapeSet(GameObject missionGo)
        {
            var root = new GameObject("Escenario_Escape");
            root.transform.position = EscapeSetAt;
            var set = root.transform;
            var film = root.AddComponent<ForestEscapeFilm>();

            SetArray(film, "stretches", BuildStretches(set));
            SetFloat(film, "stretchLength", StretchLength);

            // Cielo propio: el del mapa queda detrás y la cámara lo descartaría (el sombreador lo pega a la cámara igualmente).
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Cielo_Huida";
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.SetParent(set, false);
            dome.transform.localPosition = V(0f, 0f, 90f);
            dome.transform.localScale = Vector3.one * 300f;
            var sky = dome.GetComponent<MeshRenderer>();
            sky.sharedMaterial = M.NightSky;
            sky.shadowCastingMode = ShadowCastingMode.Off;
            sky.receiveShadows = false;
            SetRef(film, "start", BuildEscapeStart(set));
            BuildEscapeTruck(set, film);

            int kinds = MatchSetup.CountIn(MatchMap.Bosque);
            var creatures = new Object[kinds];
            for (int i = 0; i < kinds; i++)
            {
                var c = CreatureModelFromPrefab(EscapeCreaturePrefabs[i], "Criatura_" + MatchSetup.Creatures[i].Id, set, V(0f, 0f, -20f), Quaternion.identity);
                MakePuppet(EscapeCreaturePrefabs[i], c);
                c.gameObject.SetActive(false);
                creatures[i] = c;
            }
            SetArray(film, "creatures", creatures);

            // Los ojos, junto a los troncos del borde: cerca y bajos los primeros, cada vez más lejos.
            var rng = new System.Random(9);
            var eyes = new List<Object>();
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, away = 6f + i * 1.55f;
                var m = new PropMesh();
                float apart = 0.075f + 0.02f * (float)rng.NextDouble();
                foreach (float s in new[] { -1f, 1f }) m.Sphere(M.EyeShine, V(s * apart, 0f, 0f), 0.034f, 12);
                var go = m.Build("Ojos_" + i, set, labMeshes, isStatic: false);
                go.transform.localPosition = V(side * (3.5f + 1.7f * (float)rng.NextDouble()), 0.8f + 1.5f * (float)rng.NextDouble(), ForestEscapeFilm.EyesOrigin + away);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                go.SetActive(false);
                eyes.Add(go.transform);
            }
            SetArray(film, "eyes", eyes.ToArray());

            var engine = AddAudio(root);
            engine.spatialBlend = 0f;
            SetRef(film, "engine", engine);
            var audio = AddAudio(missionGo);
            audio.spatialBlend = 0f;
            var camera = missionGo.AddComponent<EscapeCamera>();
            SetRef(camera, "set", root);
            SetRef(camera, "film", film);
            SetRef(camera, "audioSource", audio);
            SetArray(camera, "slots", film.Seats);
            SetProperty(camera, "slotOrder", p =>
            {
                p.arraySize = film.Seats.Length;
                for (int i = 0; i < film.Seats.Length; i++) p.GetArrayElementAtIndex(i).intValue = i;
            });
            root.SetActive(false);
        }

        // ---------------- Carretera ----------------

        /// <summary>Alto del suelo a los lados de la carretera: se repite cada tramo para que no haya escalón entre uno y otro.</summary>
        private static float VergeHeight(float x, float z)
        {
            float k = z * Mathf.PI * 2f / StretchLength, a = Mathf.Abs(x);
            float rise = 0.55f + 0.30f * Mathf.Sin(k + x * 0.16f) + 0.22f * Mathf.Sin(k * 2f - x * 0.31f + 1.3f) + 0.10f * Mathf.Sin(k * 5f + x * 0.8f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.0f, 9.5f, a)) * rise * (1f + a * 0.045f) - 0.10f * Mathf.Exp(-(a - 3.0f) * (a - 3.0f) * 2.2f); // la cuneta
        }

        private static Object[] BuildStretches(Transform set)
        {
            const int nx = 64, nz = 40;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= nz; k++)
                {
                    float x = -32f + i, z = k * StretchLength / nz, w = z * Mathf.PI * 2f / StretchLength;
                    v.Add(V(x, VergeHeight(x, z), z));
                    n.Add(V(-(VergeHeight(x + 0.5f, z) - VergeHeight(x - 0.5f, z)), 1f, -(VergeHeight(x, z + 0.5f) - VergeHeight(x, z - 0.5f))).normalized);
                    float path = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.9f, 3.6f, Mathf.Abs(x))), moss = Mathf.SmoothStep(0f, 1f, 0.5f + 0.9f * Mathf.Sin(w * 2f + x * 0.35f) * Mathf.Sin(w + x * 0.21f + 0.8f));
                    c.Add(new Color(path, moss, 0f, 1f));
                    if (i == nx || k == nz) continue;
                    int q = i * (nz + 1) + k, r = q + nz + 1;
                    t.AddRange(new[] { q, q + 1, r, r, q + 1, r + 1 });
                }
            var ground = new Mesh { name = "Huida_Suelo" };
            ground.SetVertices(v);
            ground.SetNormals(n);
            ground.SetColors(c);
            ground.SetUVs(0, v.ConvertAll(p => new Vector2(p.x, p.z)));
            ground.SetTriangles(t, 0);
            AssetDatabase.AddObjectToAsset(ground, labMeshes);

            // Hierba y helechos: una malla para todos los tramos.
            var rng = new System.Random(515);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var plant = new Plant(515);
            for (int i = 0; i < 620; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, x = side * (2.25f + 13f * Mathf.Pow(R(0f, 1f), 1.6f)), z = R(0f, StretchLength);
                var at = V(x, VergeHeight(x, z) - 0.03f, z);
                if (Mathf.Abs(x) > 3.6f && R(0f, 1f) < 0.34f)
                {
                    int fronds = rng.Next(7, 10);
                    float size = R(0.5f, 0.95f), spin = R(0f, 360f);
                    for (int k = 0; k < fronds; k++) plant.Card(M.ForestFern, at, Quaternion.Euler(R(-62f, -24f), spin + k * 360f / fronds, R(-14f, 14f)), size * R(0.75f, 1.1f), size * 0.23f, 0.55f, 0.6f, rng.Next(4), 4);
                    continue;
                }
                float h = R(0.18f, 0.55f), yaw = R(0f, 180f);
                for (int k = 0; k < 2; k++) plant.Blade(M.Grass, at, yaw + k * 80f, h * R(1.1f, 1.6f), h, R(-0.12f, 0.12f) * h, rng.Next(4), 4);
            }
            var grass = plant.Bake("Huida_Hierba", out var grassMaterials);

            var slabs = new PropMesh();
            for (float z = 1.6f; z < StretchLength; z += 3.08f)
                foreach (float s in new[] { -1f, 1f })
                    if (R(0f, 1f) > 0.08f)
                        slabs.Box(M.FloorConcrete, V(s * 0.93f, R(-0.080f, -0.066f), z), V(1.78f, 0.18f, 2.94f), 0.03f, Quaternion.Euler(R(-0.35f, 0.35f), R(-1.4f, 1.4f), R(-0.4f, 0.4f)));

            var made = new Object[Stretches];
            for (int s = 0; s < Stretches; s++)
            {
                var part = new GameObject("Tramo_" + s).transform;
                part.SetParent(set, false);
                part.localPosition = V(0f, 0f, s * StretchLength);
                void Piece(string name, Mesh mesh, Material[] materials, bool shadows)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(part, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = materials;
                    r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                Piece("Suelo", ground, new[] { M.ForestGround }, false);
                Piece("Hierba", grass, grassMaterials, false);
                if (s == 0) slabs.Build("Losas", part, labMeshes, isStatic: false);
                else
                {
                    var copy = Object.Instantiate(((Transform)made[0]).Find("Losas").gameObject, part, false);
                    copy.name = "Losas";
                }

                var taken = new List<Vector2>();
                for (int i = 0; i < 260 && taken.Count < 50; i++)
                {
                    bool near = taken.Count < 16;
                    float side = R(0f, 1f) < 0.5f ? -1f : 1f, x = side * (near ? R(4.7f, 8.5f) : R(8f, 29f)), z = R(0.8f, StretchLength - 0.8f);
                    var p = new Vector2(x, z);
                    if (taken.Any(o => (o - p).sqrMagnitude < 6.2f)) continue;
                    taken.Add(p);
                    bool young = R(0f, 1f) < 0.22f;
                    var species = young ? escapeYoung : escapePines;
                    var tree = Grow(part, species[rng.Next(species.Length)], Vector3.zero, 0f, young ? R(0.8f, 1.2f) : R(0.85f, 1.4f), solid: false);
                    tree.transform.localPosition = V(x, VergeHeight(x, z) - 0.12f, z);
                    tree.transform.localRotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                    foreach (var child in tree.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0); // se mueve con su tramo
                }
                for (int i = 0; i < 5; i++)
                {
                    float x = (R(0f, 1f) < 0.5f ? -1f : 1f) * R(3.6f, 12f), z = R(1f, StretchLength - 1f);
                    var rock = Grow(part, escapeRocks[rng.Next(escapeRocks.Length)], Vector3.zero, 0f, R(0.45f, 0.95f), solid: false);
                    rock.transform.localPosition = V(x, VergeHeight(x, z) - 0.15f, z);
                    rock.transform.localRotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                    foreach (var child in rock.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
                }
                made[s] = part;
            }
            return made;
        }

        /// <summary>La verja abierta con su farola, detrás de la camioneta, y la barrera ya levantada, delante.</summary>
        private static GameObject BuildEscapeStart(Transform set)
        {
            var start = new GameObject("Salida");
            start.transform.SetParent(set, false);
            const float gate = -13.5f;
            var m = new PropMesh();
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.MetalRust, V(s * 2.05f, 1.35f, gate), V(0.14f, 2.7f, 0.14f), 0.01f);
                for (int i = 0; i < 4; i++)
                {
                    float x0 = s * (2.05f + i * 2.8f), x1 = s * (2.05f + (i + 1) * 2.8f), y0 = VergeHeight(x0, gate + StretchLength), y1 = VergeHeight(x1, gate + StretchLength);
                    Vector3 a = V(x0, y0, gate), b = V(x1, y1, gate);
                    m.Quad(M.ChainLink, a, a + Vector3.up * 2.4f, b + Vector3.up * 2.4f, b, i * 2.8f, (i + 1) * 2.8f, 2.4f);
                    m.Cylinder(M.MetalRust, b - Vector3.up * 0.3f, b + Vector3.up * 2.55f, 0.035f, 8, 0f);
                    foreach (float h in new[] { 0.1f, 2.4f, 2.62f }) m.Cylinder(M.MetalDark, a + Vector3.up * h, b + Vector3.up * h, 0.012f, 6, 0f);
                }
                // Hoja corrida a un lado.
                m.Box(M.MetalGrey, V(s * 2.95f, 1.22f, gate + 0.16f), V(1.75f, 2.4f, 0.08f), 0.012f);
                m.Box(M.Hazard, V(s * 2.95f, 1.0f, gate + 0.21f), V(1.7f, 0.16f, 0.02f), 0.003f);
            }
            m.Box(M.MetalRust, V(0f, 2.75f, gate), V(4.3f, 0.12f, 0.12f), 0.01f);
            // Farola de la verja, encendida, y el piloto rojo del dintel.
            m.Cylinder(M.Bark, V(-3.1f, -0.4f, gate + 1.8f), V(-3.1f, 4.5f, gate + 1.8f), 0.09f, 10);
            m.Cylinder(M.MetalDark, V(-3.1f, 4.25f, gate + 1.8f), V(-2.1f, 4.46f, gate + 1.8f), 0.025f, 8);
            m.Lathe(M.MetalGreen, V(-2.1f, 4.50f, gate + 1.8f), Vector3.down, new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0.02f), new Vector2(0.24f, 0.16f), new Vector2(0.23f, 0.17f), new Vector2(0f, 0.08f) }, 18);
            m.Sphere(M.WindowGlow, V(-2.1f, 4.31f, gate + 1.8f), 0.075f, 12);
            m.Sphere(M.GlowRed, V(0f, 2.88f, gate), 0.06f, 12);
            m.Build("Verja", start.transform, labMeshes, isStatic: false);
            var lamp = PointLight(start.transform, V(-2.1f, 4.15f, gate + 1.8f), new Color(1f, 0.72f, 0.40f), 46f, 17f);
            lamp.type = LightType.Spot;
            lamp.spotAngle = 132f;
            lamp.innerSpotAngle = 60f;
            lamp.transform.localRotation = Quaternion.LookRotation(Vector3.down);
            lamp.shadows = LightShadows.Soft;
            PointLight(start.transform, V(0f, 2.6f, gate + 0.6f), new Color(1f, 0.16f, 0.10f), 5f, 9f).name = "Piloto_Verja";

            var parts = BakedProps.Load("ArtSource/Props/Barrera/salida/Barrera.bin", labMeshes);
            var skin = BakedProps.Skin("Barrera");
            var barrier = new GameObject("Barrera").transform;
            barrier.SetParent(start.transform, false);
            barrier.localPosition = V(2.95f, 0f, 7.6f);
            BakedProps.Put("Cuerpo", barrier, parts["Cuerpo"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            BakedProps.Put("Pluma", barrier, parts["Pluma"], skin, V(0f, 1.030f, 0.265f), Quaternion.Euler(0f, 0f, -80f), isStatic: false);
            BakedProps.Put("Testigo", barrier, parts["Testigo"], M.GlowAmber, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            PointLight(barrier, V(0f, 1.6f, -0.1f), new Color(1f, 0.55f, 0.12f), 7f, 8f).name = "Baliza";
            return start;
        }

        // ---------------- Camioneta ----------------

        private static void BuildEscapeTruck(Transform set, ForestEscapeFilm film)
        {
            var parts = BakedProps.Load("ArtSource/Props/Camioneta/salida/Camioneta.bin", labMeshes);
            var skin = BakedProps.Skin("Camioneta", "verde");
            var truck = new GameObject("Camioneta").transform;
            truck.SetParent(set, false);
            var (body, tyres, steering) = SplitWheels(parts["Cuerpo"]);
            BakedProps.Put("Cuerpo", truck, body, skin, Vector3.zero, Quaternion.identity, isStatic: false);
            SetRef(film, "steering", BakedProps.Put("Volante", truck, steering, skin, ForestEscapeFilm.WheelAt, Quaternion.identity, isStatic: false).transform);
            BakedProps.Put("Capo", truck, parts["Capo"], skin, V(0f, 1.075f, 1.03f), Quaternion.identity, isStatic: false);
            BakedProps.Put("Vidrio", truck, parts["Vidrio"], BakedProps.Skin("Camioneta", "verde", "Camioneta_Vidrio_Huida", clear: 0.22f), Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            SetArray(film, "wheels", tyres.Select((w, i) => (Object)BakedProps.Put("Rueda_" + i, truck, w.mesh, skin, w.hub, Quaternion.identity, isStatic: false).transform).ToArray());

            var beams = new List<Object>();
            var lenses = new PropMesh();
            foreach (float s in new[] { -1f, 1f })
            {
                lenses.Cylinder(M.WindowGlow, V(s * 0.715f, 0.845f, 2.30f), V(s * 0.715f, 0.845f, 2.352f), 0.088f, 20, 0.01f);
                var beam = PointLight(truck, V(s * 0.70f, 0.90f, 2.42f), new Color(1f, 0.90f, 0.68f), 170f, 46f);
                beam.name = "Faro";
                beam.type = LightType.Spot;
                beam.spotAngle = 58f;
                beam.innerSpotAngle = 22f;
                beam.transform.localRotation = Quaternion.Euler(3.5f, s * 3f, 0f);
                beam.shadows = s < 0f ? LightShadows.Soft : LightShadows.None;
                beams.Add(beam);
            }
            var lens = lenses.Build("Faros", truck, labMeshes, isStatic: false).GetComponent<Renderer>();
            lens.shadowCastingMode = ShadowCastingMode.Off;
            var tails = new PropMesh();
            foreach (float s in new[] { -1f, 1f }) tails.Box(M.GlowRed, V(s * 0.858f, 0.90f, -2.478f), V(0.06f, 0.13f, 0.012f), 0.004f);
            tails.Build("Pilotos", truck, labMeshes, isStatic: false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            SetArray(film, "headlights", beams.ToArray());
            SetRef(film, "headlightLenses", lens);
            var tail = PointLight(truck, V(0f, 0.62f, -3.5f), new Color(1f, 0.13f, 0.08f), 3.4f, 9f);
            tail.name = "Luz_Trasera";
            SetRef(film, "tailLight", tail);
            var cab = PointLight(truck, V(-0.05f, 1.22f, 0.62f), new Color(0.95f, 0.82f, 0.56f), 1.5f, 2.2f); // el salpicadero
            cab.name = "Luz_Cabina";
            SetRef(film, "cabLight", cab);
            SetRef(film, "truck", truck);

            // Se llenan por orden: al volante, en la batea, de copiloto, en la batea…
            var places = new (Vector3 at, float yaw, bool bed)[]
            {
                (V(-0.38f, 0f, 0f), 0f, false), (V(-0.34f, 0.69f, -1.86f), 174f, true), (V(0.40f, 0f, 0f), 0f, false), (V(0.50f, 0.69f, -1.42f), 190f, true), (V(0.02f, 0f, 0f), 0f, false), (V(-0.10f, 0.69f, -1.18f), 180f, true),
            };
            int mask = 0;
            var seats = new Object[places.Length];
            for (int i = 0; i < places.Length; i++)
            {
                var seat = new GameObject("Asiento_" + (i + 1)).transform;
                seat.SetParent(truck, false);
                seat.localPosition = places[i].at;
                seat.localRotation = Quaternion.Euler(0f, places[i].yaw, 0f);
                seats[i] = seat;
                if (places[i].bed) mask |= 1 << i;
            }
            SetArray(film, "seats", seats);
            SetInt(film, "bedMask", mask);
        }

        /// <summary>Saca las cuatro ruedas y el volante de la carrocería (el modelo viene de una pieza) con el origen en su eje, para que giren.</summary>
        private static (Mesh body, (Mesh mesh, Vector3 hub)[] wheels, Mesh steering) SplitWheels(Mesh whole)
        {
            Vector3[] pos = whole.vertices, nor = whole.normals;
            var uv = whole.uv;
            var tris = whole.triangles;
            var hubs = new[] { V(-0.83f, 0.372f, 1.501f), V(0.83f, 0.372f, 1.501f), V(-0.83f, 0.372f, -1.5f), V(0.83f, 0.372f, -1.5f) };
            int WheelOf(Vector3 p)
            {
                for (int i = 0; i < 4; i++)
                    if (Mathf.Sign(p.x) == Mathf.Sign(hubs[i].x) && Mathf.Abs(p.x) > 0.632f && new Vector2(p.y - hubs[i].y, p.z - hubs[i].z).magnitude < 0.387f) return i;
                Vector3 d = p - ForestEscapeFilm.WheelAt;
                float along = Vector3.Dot(d, ForestEscapeFilm.WheelAxis);
                return Mathf.Abs(along) < 0.032f && (d - ForestEscapeFilm.WheelAxis * along).magnitude < 0.215f ? 5 : 4;
            }
            var groups = Enumerable.Range(0, 6).Select(_ => new List<int>()).ToArray();
            for (int i = 0; i < tris.Length; i += 3)
            {
                int g = WheelOf(pos[tris[i]]);
                if (WheelOf(pos[tris[i + 1]]) != g || WheelOf(pos[tris[i + 2]]) != g) g = 4;
                groups[g].AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
            }
            Mesh Cut(string name, List<int> from, Vector3 origin)
            {
                var map = new Dictionary<int, int>();
                var keep = new List<int>();
                var made = from.Select(i =>
                {
                    if (!map.TryGetValue(i, out int k)) { map[i] = k = keep.Count; keep.Add(i); }
                    return k;
                }).ToArray();
                var mesh = new Mesh { name = name, vertices = keep.Select(i => pos[i] - origin).ToArray(), normals = keep.Select(i => nor[i]).ToArray(), uv = keep.Select(i => uv[i]).ToArray(), triangles = made };
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(mesh, labMeshes);
                return mesh;
            }
            return (Cut("Huida_Carroceria", groups[4], Vector3.zero), hubs.Select((h, i) => (Cut("Huida_Rueda_" + i, groups[i], h), h)).ToArray(), Cut("Huida_Volante", groups[5], ForestEscapeFilm.WheelAt));
        }
    }
}
