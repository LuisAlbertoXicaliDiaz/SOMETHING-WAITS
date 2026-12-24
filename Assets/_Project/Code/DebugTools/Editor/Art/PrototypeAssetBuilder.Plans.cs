using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Planos de evacuación en la pared y fuga de vapor del conducto del taller (propuesta 001).</summary>
    public static partial class PrototypeAssetBuilder
    {
        private static void BuildPlans()
        {
            var m = new PropMesh();
            FloorPlan(m, "Seguridad", "Seguridad", false, V(-5.84f, 1.6f, -19.2f), Vector3.right);
            FloorPlan(m, "Taller", "Taller", false, V(12.16f, 1.6f, -16.9f), Vector3.right);
            FloorPlan(m, "Recepcion", "Recepción", true, U(13.7f, 1.6f, -14.16f), Vector3.back);
            FloorPlan(m, "CruceEste", "Cruce este", true, U(23.7f, 1.6f, 2.84f), Vector3.back);
            FloorPlan(m, "AlaOeste", "Ala oeste", true, U(WestHallX1 - 0.16f, 1.6f, -0.6f), Vector3.left);
            FloorPlan(m, "Muelle", "Muelle de carga", false, V(DockX0 + 0.16f, 1.6f, -5.5f), Vector3.right);
            FloorPlan(m, "Bioterio", "Bioterio", false, V(VivX0 + 0.16f, 1.6f, 36.5f), Vector3.right);
            FloorPlan(m, "Sotano", "Sótano inundado", false, B(-9.5f, 1.6f, -23.84f), Vector3.forward, basement: true);
            m.Build("Planos", labStatic, labMeshes);
            SteamLeak("Vapor_Conducto_Taller", V(25.62f, 1.04f, -16.3f), new Vector3(-1f, -0.35f, 0.1f));
        }

        /// <summary>Misma escala que floor_plan() en Tools/generate-textures.py. El punto rojo marca dónde cuelga el plano; además se puede abrir en grande.</summary>
        private static void FloorPlan(PropMesh m, string id, string label, bool upper, Vector3 position, Vector3 normal, bool basement = false)
        {
            const float width = 0.96f, height = 1.2f;
            // Límites de cada planta en floor_plans(): sótano x -22…32, z -26…14; baja x -27…67, z -33…64; alta x -27…43, z -27…25.
            Vector2 center = basement ? new Vector2(5f, -6f) : upper ? new Vector2(8f, -1f) : new Vector2(20f, 15.5f);
            float metres = (basement ? Mathf.Min(944f / 54f, 960f / 40f) : upper ? 944f / 70f : Mathf.Min(944f / 94f, 960f / 97f)) * width / 1024f;
            string texName = basement ? "plan_sotano" : upper ? "plan_alta" : "plan_baja";
            m.Panel(M.Image(texName), position, normal, new Vector2(width, height));
            Vector3 right = Vector3.Cross(Vector3.up, -normal), stand = position + normal * 0.7f;
            float dx = (stand.x - center.x) * metres, dy = (stand.z - center.y) * metres;
            Vector3 dot = position + right * dx + Vector3.up * dy;
            m.Cylinder(M.MetalRed, dot, dot + normal * 0.006f, 0.013f, 14);
            // Marco.
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.MetalDark, position + right * (s * (width + 0.03f) * 0.5f), Vector3.Max(Abs(normal) * 0.03f, Vector3.Max(Abs(right) * 0.03f, Vector3.up * (height + 0.06f))), 0.004f);
                m.Box(M.MetalDark, position + Vector3.up * (s * (height + 0.03f) * 0.5f), Vector3.Max(Abs(normal) * 0.03f, Vector3.Max(Abs(right) * (width + 0.06f), Vector3.up * 0.03f)), 0.004f);
            }

            // Interactivo reutilizando ReadableNote: al pulsar Interactuar se abre en grande en el equipo local.
            var root = Interactive("Plano_" + id, position, Quaternion.LookRotation(-normal).eulerAngles.y, out var audio);
            audio.maxDistance = 8f;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = V(0f, 0f, -0.04f);
            box.size = V(width, height, 0.08f);
            var note = root.AddComponent<ReadableNote>();
            SetRef(note, "audioSource", audio);
            string floorPrefix = basement ? "Plano · Sótano (planta −1) — " : upper ? "Plano · Planta alta — " : "Plano · Planta baja — ";
            SetString(note, "title", floorPrefix + label);
            SetString(note, "body", basement ? "Sótano inundado (planta −1). El punto rojo indica la ubicación de este plano." : upper ? "Planta alta. El punto rojo indica la ubicación de este plano." : "Planta baja. El punto rojo indica la ubicación de este plano.");
            var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/Lab/{texName}.png");
            SetRef(note, "mapTexture", tex);
            SetVector2(note, "mapMarkerUv", new Vector2(0.5f + dx / width, 0.5f + dy / height));

            static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        private static void SteamLeak(string name, Vector3 position, Vector3 direction, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : labStatic, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            var audio = AddAudio(go);
            audio.maxDistance = 10f;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.40f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.80f, 0.84f, 0.86f, 0.30f);
            main.gravityModifier = -0.03f;
            main.maxParticles = 220;
            var emission = system.emission;
            emission.rateOverTime = 110f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.02f;
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.06f;
            drag.limit = 0.25f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.4f));
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = M.Dust;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var vent = go.AddComponent<SteamVent>();
            SetRef(vent, "steam", system);
            SetRef(vent, "audioSource", audio);
        }
    }
}
