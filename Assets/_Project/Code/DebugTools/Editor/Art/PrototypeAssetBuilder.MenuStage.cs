using System.Collections.Generic;
using SomethingWaits.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using Part = SomethingWaits.DebugTools.Editor.MonkeyFactory.Part;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>La escena de la pantalla de inicio (<see cref="MenuStage"/>): un prefab de Resources con el mono, el farol y un trozo de bosque.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string MenuStagePath = "Assets/_Project/Resources/UI/MenuStage.prefab", MenuStageMeshes = "Assets/_Project/Art/Models/MenuStage.asset";

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar la pantalla de inicio")]
        public static void BuildMenuStageOnly()
        {
            LabMaterials.Build();
            M.BuildForest();
            labMeshes = MeshContainer(MenuStageMeshes);
            var root = new GameObject("MenuStage");
            try
            {
                FillMenuStage(root);
                AssetDatabase.SaveAssetIfDirty(labMeshes);
                PrefabUtility.SaveAsPrefabAsset(root, MenuStagePath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Pantalla de inicio regenerada.");
        }

        private static void FillMenuStage(GameObject root)
        {
            var stage = root.transform;
            var species = LoadSpecies();
            var rng = new System.Random(77);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float Ground(float x, float z) => 0.16f * (Mathf.PerlinNoise(x * 0.35f + 20f, z * 0.35f + 7f) - 0.5f) * Mathf.Clamp01((z - 1.2f) * 0.5f);

            // Suelo: hojarasca, un sendero que se pierde en la niebla y musgo a los lados.
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            const int nx = 60, nz = 56;
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= nz; k++)
                {
                    float x = -14f + i * 28f / nx, z = -2f + k * 28f / nz, trail = Mathf.Abs(x - (1.25f + 0.5f * Mathf.Sin(z * 0.35f)));
                    v.Add(new Vector3(x, Ground(x, z), z));
                    c.Add(new Color(1f - Smooth(0.35f, 1.0f, trail), Smooth(0.45f, 0.62f, Mathf.PerlinNoise(x * 0.3f + 5f, z * 0.3f + 40f)), 0f, 1f));
                    if (i == nx || k == nz) continue;
                    int q = i * (nz + 1) + k, r = q + nz + 1;
                    t.AddRange(new[] { q, q + 1, r, r, q + 1, r + 1 });
                }
            var floor = new Mesh { name = "Menu_Suelo" };
            floor.SetVertices(v);
            floor.SetColors(c);
            floor.SetUVs(0, v.ConvertAll(p => new Vector2(p.x, p.z)));
            floor.SetTriangles(t, 0);
            floor.RecalculateNormals();
            AssetDatabase.AddObjectToAsset(floor, labMeshes);
            var land = new GameObject("Suelo");
            land.transform.SetParent(stage, false);
            land.AddComponent<MeshFilter>().sharedMesh = floor;
            land.AddComponent<MeshRenderer>().sharedMaterial = M.ForestGround;

            // Árboles: los más cercanos enmarcan; por el sendero queda hueco para lo que cruza.
            void Tree(string kind, int which, float x, float z, float yaw, float scale) => Grow(stage, species[kind][which % species[kind].Length], new Vector3(x, Ground(x, z) - 0.05f, z), yaw, scale, solid: false);
            foreach (var (x, z, s) in new[] { (-1.7f, 4.4f, 1f), (2.55f, 3.9f, 0.9f), (-3.3f, 6.6f, 1.1f), (3.7f, 6.9f, 1.1f), (-0.35f, 7.6f, 0.95f), (2.35f, 8.9f, 1f), (0.35f, 11.6f, 1.1f), (4.9f, 10.4f, 1f), (-2.2f, 10.2f, 1f), (3.3f, 12.6f, 1.1f), (-4.9f, 9.6f, 1f), (1.7f, 14.8f, 1f), (-1.2f, 14.6f, 1.1f), (6.6f, 8.2f, 1f), (5.6f, 14f, 1f) })
                Tree("Pino", rng.Next(7), x, z, R(0f, 360f), s);
            foreach (var (x, z, s) in new[] { (3.35f, 5.3f, 0.75f), (-0.95f, 5.7f, 0.8f), (-2.6f, 5.2f, 0.9f), (4.4f, 8.4f, 0.9f), (0.1f, 9.4f, 0.8f) }) Tree("Abeto", rng.Next(6), x, z, R(0f, 360f), s);
            Tree("Seco", 1, 1.95f, 2.75f, 200f, 0.62f);
            Tree("Roca", 2, -0.55f, 2.5f, 40f, 0.34f);
            Tree("Roca", 0, 2.1f, 2.0f, 130f, 0.22f);
            var stumpAt = new Vector3(0.50f, 0f, 1.42f);
            var stump = species["Tocon"][0];
            float stumpScale = 0.50f / stump.Height;
            Grow(stage, stump, stumpAt, 65f, stumpScale, solid: false);

            // Hierba y helechos alrededor.
            var plant = new Plant(9);
            for (int i = 0; i < 420; i++)
            {
                float x = R(-5f, 6f), z = R(1.0f, 9f), trail = Mathf.Abs(x - (1.25f + 0.5f * Mathf.Sin(z * 0.35f)));
                if (trail < 0.5f || new Vector2(x - stumpAt.x, z - stumpAt.z).magnitude < 0.42f) continue;
                if (Mathf.PerlinNoise(x * 0.5f + 9f, z * 0.5f) < 0.42f) continue;
                var at = new Vector3(x, Ground(x, z) - 0.02f, z);
                if (rng.Next(4) == 0)
                    for (int k = 0; k < 8; k++) plant.Card(M.ForestFern, at, Quaternion.Euler(R(-62f, -24f), k * 45f + R(-14f, 14f), R(-14f, 14f)), R(0.35f, 0.6f), 0.12f, 0.55f, 0.6f, rng.Next(4), 4);
                else
                    for (int k = 0; k < 2; k++) { float h = R(0.16f, 0.36f); plant.Blade(M.Grass, at, R(0f, 180f), h * 1.4f, h, R(-0.05f, 0.05f), rng.Next(4), 4); }
            }
            var greens = plant.Bake("Menu_Hierba", out var greenMats);
            var grass = new GameObject("Hierba");
            grass.transform.SetParent(stage, false);
            grass.AddComponent<MeshFilter>().sharedMesh = greens;
            grass.AddComponent<MeshRenderer>().sharedMaterials = greenMats;

            // El mono, sentado en el tocón y algo mayor que en la partida: es el protagonista.
            var toy = new GameObject("Mono").transform;
            toy.SetParent(stage, false);
            toy.localPosition = stumpAt + Vector3.up * 0.475f;
            toy.localRotation = Quaternion.Euler(0f, 197f, 0f);
            toy.localScale = Vector3.one * 1.55f;
            var parts = MonkeyFactory.Load();
            var skin = MonkeyFactory.Skin();
            Transform Piece(Part part, Vector3 at, float shut)
            {
                AssetDatabase.AddObjectToAsset(parts[part], labMeshes);
                var pivot = new GameObject(part.ToString()).transform;
                pivot.SetParent(toy, false);
                pivot.localPosition = at;
                pivot.localRotation = Quaternion.Euler(0f, shut, 0f);
                pivot.gameObject.AddComponent<MeshFilter>().sharedMesh = parts[part];
                pivot.gameObject.AddComponent<MeshRenderer>().sharedMaterial = skin;
                return pivot;
            }
            Piece(Part.Body, Vector3.zero, 0f);
            var head = Piece(Part.Head, MonkeyFactory.Neck, 0f);
            var armL = Piece(Part.ArmLeft, MonkeyFactory.ShoulderLeft, MonkeyFactory.Shut);
            var armR = Piece(Part.ArmRight, MonkeyFactory.ShoulderRight, -MonkeyFactory.Shut);
            var key = Piece(Part.Key, MonkeyFactory.KeyRoot, 0f);

            // El farol cuelga de una soga; la rama queda fuera de cuadro.
            var hook = new GameObject("Farol").transform;
            hook.SetParent(stage, false);
            hook.localPosition = new Vector3(0.93f, 1.83f, 1.58f);
            var lamp = new PropMesh();
            lamp.Cylinder(M.Canvas, Vector3.zero, Vector3.down * 0.56f, 0.006f, 8);
            LanternBody(lamp, Vector3.down * 0.89f, lit: false);
            lamp.Build("Farol_Malla", hook, labMeshes, isStatic: false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // La llama, aparte: se apaga con el farol.
            var wick = new PropMesh();
            wick.Lathe(M.WindowGlow, Vector3.down * 0.78f, Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.013f, 0.012f), new Vector2(0.011f, 0.028f), new Vector2(0f, 0.058f) }, 12, smooth: true);
            var wickGo = wick.Build("Farol_Llama", hook, labMeshes, isStatic: false).GetComponent<MeshRenderer>();
            wickGo.shadowCastingMode = ShadowCastingMode.Off;
            var flame = PointLight(hook, Vector3.down * 0.73f, LanternLight, 5.2f, 11f);
            flame.name = "Llama";
            flame.shadows = LightShadows.Soft;
            flame.shadowStrength = 0.92f;
            flame.shadowNearPlane = 0.12f;
            var fillGo = new GameObject("Relleno");
            fillGo.transform.SetParent(stage, false);
            fillGo.transform.localPosition = new Vector3(0.95f, 1.30f, 0.45f);
            fillGo.transform.localRotation = Quaternion.LookRotation(stumpAt + Vector3.up * 0.62f - fillGo.transform.localPosition);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Spot;
            fill.spotAngle = 58f;
            fill.innerSpotAngle = 20f;
            fill.range = 4f;
            fill.color = LanternLight;
            fill.intensity = 2.6f;
            var halo = VisualPart(PrimitiveType.Quad, "Resplandor", hook, Vector3.down * 0.75f, Vector3.one);
            var glow = halo.GetComponent<Renderer>();
            glow.sharedMaterial = GlowMaterial("Farol_Resplandor", "SomethingWaits/LightGlow", "_Color", new Color(0.62f, 0.34f, 0.12f), 0f);
            glow.shadowCastingMode = ShadowCastingMode.Off;
            halo.transform.localScale = Vector3.one * 0.85f;

            // Dos cuerpos amortajados, colgados por los pies de los pinos de atrás (usuario, 2026-12-24: los de ramas «se sienten bien feos»).
            var shrouds = BakedProps.Load("ArtSource/Props/Siluetas/salida/Colgado.bin", labMeshes);
            var dolls = new List<Transform>();
            foreach (var (x, y, z, kind) in new[] { (0.74f, 3.40f, 5.0f, "ColgadoA"), (-0.60f, 3.45f, 5.8f, "ColgadoB"), (2.75f, 3.75f, 6.8f, "ColgadoB") })
            {
                var pivot = new GameObject(kind).transform;
                pivot.SetParent(stage, false);
                pivot.localPosition = new Vector3(x, y, z);
                pivot.gameObject.AddComponent<MeshFilter>().sharedMesh = shrouds[kind];
                pivot.gameObject.AddComponent<MeshRenderer>().sharedMaterial = BakedProps.Skin("Colgado");
                dolls.Add(pivot);
            }

            var keep = labDynamic;
            labDynamic = stage;
            var figure = WatcherFigure();
            var eyes = WatcherEyes();
            labDynamic = keep;

            var moonGo = new GameObject("Luna");
            moonGo.transform.SetParent(stage, false);
            moonGo.transform.rotation = Quaternion.Euler(38f, 205f, 0f);
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.60f, 0.74f, 1f);
            moon.intensity = 1.6f;
            moon.shadows = LightShadows.Soft;

            // La niebla cruza el claro de lado a lado.
            var fogGo = new GameObject("Niebla");
            fogGo.transform.SetParent(stage, false);
            fogGo.transform.localPosition = new Vector3(0.5f, 0.75f, 6.2f);
            var system = fogGo.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.loop = main.prewarm = main.playOnAwake = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(2.6f, 5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            main.startColor = new Color(1f, 1f, 1f, 0.50f);
            main.maxParticles = 30;
            var emission = system.emission;
            emission.rateOverTime = 2.4f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 1.1f, 8f);
            var wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.x = new ParticleSystem.MinMaxCurve(-0.42f, -0.16f);
            wind.y = new ParticleSystem.MinMaxCurve(0f, 0.03f);
            wind.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.02f);
            Fade(system, 0.3f, 1f, 0.7f);
            var fr = fogGo.GetComponent<ParticleSystemRenderer>();
            fr.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            fr.sharedMaterial = M.FogBank;
            fr.maxParticleSize = 6f;
            fr.shadowCastingMode = ShadowCastingMode.Off;

            var camGo = new GameObject("Camara_Menu");
            camGo.transform.SetParent(stage, false);
            camGo.transform.localPosition = new Vector3(0.02f, 0.80f, 0f);
            camGo.transform.localRotation = Quaternion.Euler(1.5f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.depth = 5f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var menu = root.AddComponent<MenuStage>();
            foreach (var (field, value) in new (string, Object)[] { ("view", cam), ("lantern", hook), ("head", head), ("armLeft", armL), ("armRight", armR), ("key", key), ("figure", figure), ("eyes", eyes), ("flame", flame), ("fill", fill), ("moon", moon) }) SetRef(menu, field, value);
            SetArray(menu, "glowing", new Renderer[] { glow, wickGo });
            SetArray(menu, "hanging", dolls.ToArray());
            var so = new SerializedObject(menu);
            so.FindProperty("fog").colorValue = new Color(0.215f, 0.250f, 0.280f);
            so.FindProperty("sky").colorValue = new Color(0.190f, 0.235f, 0.285f);
            so.FindProperty("equator").colorValue = new Color(0.135f, 0.165f, 0.195f);
            so.FindProperty("ground").colorValue = new Color(0.045f, 0.050f, 0.055f);
            so.FindProperty("density").floatValue = 0.105f;
            so.FindProperty("walkFrom").vector3Value = new Vector3(2.1f, Ground(2.1f, 6.3f), 6.3f);
            so.FindProperty("walkTo").vector3Value = new Vector3(-1.5f, Ground(-1.5f, 6.9f), 6.9f);
            so.FindProperty("standAt").vector3Value = new Vector3(1.30f, Ground(1.30f, 4.5f), 4.5f);
            var spots = so.FindProperty("eyesAt");
            var where = new[] { new Vector3(1.45f, 1.72f, 6.6f), new Vector3(2.95f, 1.30f, 6.2f), new Vector3(0.85f, 0.75f, 7.0f) };
            spots.arraySize = where.Length;
            for (int i = 0; i < where.Length; i++) spots.GetArrayElementAtIndex(i).vector3Value = where[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
