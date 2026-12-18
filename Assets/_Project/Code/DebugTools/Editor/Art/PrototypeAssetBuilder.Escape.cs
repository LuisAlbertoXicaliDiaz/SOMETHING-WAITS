using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Decorado de la cinemática final (D-20), lejos del laboratorio e inactivo hasta que se escapa: rellano con luz de emergencia,
    /// cabina con seis huecos para las figuras, hueco del ascensor de 30 m con lámparas y vigas, y arriba un muelle exterior de noche,
    /// con farolas de sodio, contenedores, valla, charcos, la ciudad a lo lejos y lluvia. Sin colliders: solo se mira.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Vector3 EscapeSetAt = new(300f, 0f, 0f);
        private const float EscapeShaft = 30f;

        private static void BuildEscapeSet(GameObject missionGo)
        {
            var root = new GameObject("Escenario_Escape");
            root.transform.position = EscapeSetAt;
            var t = root.transform;
            var random = new System.Random(2026);

            // ---- Hueco, rellano y exterior (fijos) ----
            var m = new PropMesh();
            float top = EscapeShaft + 4.4f, bottom = -1.5f, h = top - bottom, cy = (top + bottom) * 0.5f;
            m.Box(M.WallConcrete, new Vector3(0f, cy, 3.1f), new Vector3(4.3f, h, 0.12f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.WallConcrete, new Vector3(s * 2.1f, cy, 1.45f), new Vector3(0.12f, h, 3.4f), 0f);
                m.Box(M.WallConcrete, new Vector3(s * 1.58f, cy, -0.22f), new Vector3(1.16f, h, 0.12f), 0f);
                m.Box(M.MetalGrey, new Vector3(s * 1.96f, cy, 1.4f), new Vector3(0.07f, h, 0.14f), 0.01f); // guías
                m.Box(M.MetalYellow, new Vector3(s * 1.04f, 1.2f, -0.3f), new Vector3(0.1f, 2.4f, 0.08f), 0.01f); // marco abajo
                m.Box(M.MetalYellow, new Vector3(s * 1.04f, EscapeShaft + 1.2f, -0.3f), new Vector3(0.1f, 2.4f, 0.08f), 0.01f); // marco arriba
            }
            m.Box(M.WallConcrete, new Vector3(0f, (2.45f + EscapeShaft) * 0.5f, -0.22f), new Vector3(2.0f, EscapeShaft - 2.45f, 0.12f), 0f);
            m.Box(M.WallConcrete, new Vector3(0f, (EscapeShaft + 2.45f + top) * 0.5f, -0.22f), new Vector3(2.0f, top - EscapeShaft - 2.45f, 0.12f), 0f);
            m.Box(M.MetalYellow, new Vector3(0f, 2.45f, -0.3f), new Vector3(2.18f, 0.1f, 0.08f), 0.01f);
            m.Box(M.MetalYellow, new Vector3(0f, EscapeShaft + 2.45f, -0.3f), new Vector3(2.18f, 0.1f, 0.08f), 0.01f);
            m.Box(M.FloorConcrete, new Vector3(0f, bottom, 1.45f), new Vector3(4.3f, 0.12f, 3.4f), 0f);
            m.Box(M.WallConcrete, new Vector3(0f, top + 0.12f, 1.45f), new Vector3(4.7f, 0.25f, 3.9f), 0.02f);
            // Vigas, cables de servicio y lámparas del hueco.
            for (float y = 3f; y < top - 1f; y += 3f)
            {
                m.Box(M.MetalDark, new Vector3(0f, y, 2.98f), new Vector3(4.0f, 0.14f, 0.12f), 0.01f);
                foreach (float s in new[] { -1f, 1f }) m.Box(M.MetalDark, new Vector3(s * 1.98f, y, 1.45f), new Vector3(0.12f, 0.14f, 3.2f), 0.01f);
            }
            m.Cylinder(M.Rubber, new Vector3(-1.2f, bottom, 3.0f), new Vector3(-1.2f, top, 3.0f), 0.025f, 6);
            m.Cylinder(M.Rubber, new Vector3(-1.05f, bottom, 3.0f), new Vector3(-1.05f, top, 3.0f), 0.018f, 6);
            m.Box(M.MetalGrey, new Vector3(1.1f, cy, 3.0f), new Vector3(0.08f, h, 0.08f), 0.01f);
            var shaftLamps = new List<Vector3>();
            for (float y = 4.5f; y < EscapeShaft; y += 6f)
            {
                var at = new Vector3(2.0f, y, 2.55f);
                m.Box(M.MetalDark, at, new Vector3(0.1f, 0.2f, 0.3f), 0.01f);
                m.Box(M.GlowAmber, at + new Vector3(-0.055f, 0f, 0f), new Vector3(0.01f, 0.12f, 0.22f), 0f);
                shaftLamps.Add(at + new Vector3(-0.25f, 0f, 0f));
            }

            // Rellano de abajo: suelo, paredes, techo, franjas de peligro y luz roja de emergencia.
            m.Box(M.FloorConcrete, new Vector3(0f, -0.06f, -3.2f), new Vector3(6.4f, 0.12f, 6f), 0f);
            m.Box(M.Hazard, new Vector3(0f, 0.004f, -0.62f), new Vector3(2.2f, 0.01f, 0.32f), 0f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.WallLab, new Vector3(s * 3.2f, 1.6f, -3.2f), new Vector3(0.12f, 3.2f, 6f), 0f);
            m.Box(M.WallLab, new Vector3(0f, 1.6f, -6.2f), new Vector3(6.4f, 3.2f, 0.12f), 0f);
            m.Box(M.Ceiling, new Vector3(0f, 3.2f, -3.2f), new Vector3(6.4f, 0.1f, 6f), 0f);
            m.Box(M.MetalDark, new Vector3(-1.6f, 1.25f, -0.3f), new Vector3(0.18f, 0.3f, 0.06f), 0.01f); // botonera
            m.Box(M.GlowRed, new Vector3(-1.6f, 1.25f, -0.34f), new Vector3(0.05f, 0.05f, 0.01f), 0f);
            m.Box(M.GlowRed, new Vector3(0f, 2.75f, -0.32f), new Vector3(0.5f, 0.1f, 0.04f), 0f);

            // Exterior: suelo alrededor del hueco, caseta, farolas, contenedor, palés, bidones, valla, charcos y ciudad.
            float g = EscapeShaft - 0.05f;
            m.Box(M.FloorConcrete, new Vector3(0f, g, -11.8f), new Vector3(48f, 0.1f, 23f), 0f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.FloorConcrete, new Vector3(s * 13.1f, g, 1.45f), new Vector3(21.8f, 0.1f, 3.4f), 0f);
            m.Box(M.FloorConcrete, new Vector3(0f, g, 6.1f), new Vector3(48f, 0.1f, 6f), 0f);
            m.Box(M.Hazard, new Vector3(0f, EscapeShaft + 0.004f, -0.75f), new Vector3(2.4f, 0.01f, 0.5f), 0f);
            for (int i = 0; i < 6; i++) m.Box(M.MetalYellow, new Vector3(-9f + i * 3.6f, EscapeShaft + 0.006f, -9.5f), new Vector3(1.8f, 0.01f, 0.12f), 0f);
            m.Box(M.MetalDark, new Vector3(0f, EscapeShaft + 2.95f, -0.5f), new Vector3(0.7f, 0.26f, 0.34f), 0.02f); // foco
            m.Box(M.GlowAmber, new Vector3(0f, EscapeShaft + 2.83f, -0.55f), new Vector3(0.6f, 0.02f, 0.26f), 0f);
            foreach (var (x, z) in new[] { (-6.5f, -6.5f), (7.5f, -12f) })
            {
                m.Cylinder(M.MetalGrey, new Vector3(x, EscapeShaft, z), new Vector3(x, EscapeShaft + 5.2f, z), 0.09f, 10);
                m.Box(M.MetalDark, new Vector3(x, EscapeShaft + 5.25f, z + 0.35f), new Vector3(0.35f, 0.16f, 0.9f), 0.02f);
                m.Box(M.GlowAmber, new Vector3(x, EscapeShaft + 5.16f, z + 0.45f), new Vector3(0.26f, 0.02f, 0.6f), 0f);
            }
            m.Box(M.MetalTeal, new Vector3(-8.5f, EscapeShaft + 1.3f, -2.5f), new Vector3(2.45f, 2.6f, 6.1f), 0.03f);
            for (int i = 0; i < 12; i++) m.Box(M.MetalDark, new Vector3(-7.26f, EscapeShaft + 1.3f, -5.3f + i * 0.5f), new Vector3(0.04f, 2.4f, 0.08f), 0f);
            m.Box(M.MetalRed, new Vector3(-8.8f, EscapeShaft + 3.9f, -3.0f), new Vector3(2.45f, 2.6f, 6.1f), 0.03f);
            foreach (var (x, z) in new[] { (5.2f, -3.2f), (6.0f, -4.6f), (4.8f, -5.2f) })
            {
                m.Box(M.Cardboard, new Vector3(x, EscapeShaft + 0.08f, z), new Vector3(1.2f, 0.14f, 1.0f), 0.01f);
                m.Box(M.Cardboard, new Vector3(x, EscapeShaft + 0.5f, z), new Vector3(1.0f, 0.7f, 0.85f), 0.02f);
            }
            foreach (var (x, z) in new[] { (3.6f, -1.8f), (4.1f, -1.4f), (3.9f, -2.4f) })
                m.Cylinder(M.MetalRed, new Vector3(x, EscapeShaft, z), new Vector3(x, EscapeShaft + 0.9f, z), 0.29f, 16, 0.02f);
            for (float x = -20f; x <= 20f; x += 3f)
                m.Cylinder(M.MetalGrey, new Vector3(x, EscapeShaft, -18f), new Vector3(x, EscapeShaft + 2.3f, -18f), 0.04f, 8);
            foreach (float y in new[] { 0.3f, 1.2f, 2.25f }) m.Box(M.MetalGrey, new Vector3(0f, EscapeShaft + y, -18f), new Vector3(40f, 0.04f, 0.04f), 0f);
            for (float x = -20f; x <= 20f; x += 0.4f) m.Box(M.MetalBare, new Vector3(x, EscapeShaft + 1.27f, -18f), new Vector3(0.008f, 2.0f, 0.008f), 0f);
            foreach (var (x, z, sx, sz) in new[] { (1.1f, -4.2f, 2.6f, 1.5f), (-2.6f, -7.0f, 1.8f, 1.1f), (3.0f, -8.8f, 3.2f, 1.6f), (-0.6f, -2.2f, 1.2f, 0.7f) })
                m.Box(M.Water, new Vector3(x, EscapeShaft + 0.006f, z), new Vector3(sx, 0.008f, sz), 0f);
            for (int i = 0; i < 22; i++)
            {
                float x = -60f + i * 5.6f + (float)random.NextDouble() * 2f, z = 55f + (float)random.NextDouble() * 25f;
                float bh = 8f + (float)random.NextDouble() * 22f, bw = 4f + (float)random.NextDouble() * 4f;
                m.Box(M.MetalDark, new Vector3(x, EscapeShaft - 2f + bh * 0.5f, z), new Vector3(bw, bh, 4f), 0f);
                for (int k = 0; k < 7; k++)
                    if (random.NextDouble() < 0.45)
                        m.Box(random.NextDouble() < 0.8 ? M.GlowAmber : M.GlowMoon, new Vector3(x - bw * 0.35f + (float)random.NextDouble() * bw * 0.7f, EscapeShaft + (float)random.NextDouble() * (bh - 3f), z - 2.02f), new Vector3(0.6f, 0.8f, 0.02f), 0f);
            }
            m.Build("Hueco_y_Exterior", t, labMeshes, isStatic: false);

            PointLight(t, new Vector3(0f, 2.7f, -1.4f), new Color(1f, 0.12f, 0.08f), 1.6f, 7.5f).name = "Emergencia_Rellano";
            PointLight(t, new Vector3(0f, 1.6f, -4.6f), new Color(0.55f, 0.62f, 0.8f), 0.35f, 5f).name = "Relleno_Rellano";
            foreach (var at in shaftLamps) PointLight(t, at, new Color(1f, 0.6f, 0.3f), 1.1f, 4.5f).name = "Lampara_Hueco";
            var flood = new GameObject("Foco_Caseta").AddComponent<Light>();
            flood.transform.SetParent(t, false);
            flood.transform.localPosition = new Vector3(0f, EscapeShaft + 2.8f, -0.75f);
            flood.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.75f, -1f));
            flood.type = LightType.Spot;
            flood.spotAngle = 95f;
            flood.innerSpotAngle = 50f;
            flood.range = 18f;
            flood.intensity = 11f;
            flood.color = new Color(1f, 0.66f, 0.34f);
            flood.shadows = LightShadows.Soft;
            foreach (var (x, z) in new[] { (-6.5f, -6.1f), (7.5f, -11.6f) })
                PointLight(t, new Vector3(x, EscapeShaft + 4.9f, z), new Color(1f, 0.6f, 0.28f), 5f, 17f).name = "Farola";
            PointLight(t, new Vector3(0f, EscapeShaft + 14f, -12f), new Color(0.42f, 0.5f, 0.7f), 1.4f, 40f).name = "Cielo";
            PointLight(t, new Vector3(0f, EscapeShaft + 9f, 40f), new Color(0.35f, 0.42f, 0.6f), 2.5f, 60f).name = "Resplandor_Ciudad";

            // ---- Cabina (sube) ----
            var cabin = new GameObject("Cabina").transform;
            cabin.SetParent(t, false);
            var c = new PropMesh();
            c.Box(M.MetalDark, new Vector3(0f, -0.06f, 1.4f), new Vector3(3.2f, 0.12f, 2.8f), 0.01f);
            c.Box(M.Grate, new Vector3(0f, 0.004f, 1.4f), new Vector3(3.0f, 0.01f, 2.6f), 0f);
            c.Box(M.MetalGrey, new Vector3(0f, 1.3f, 2.82f), new Vector3(3.2f, 2.6f, 0.06f), 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                c.Box(M.MetalGrey, new Vector3(s * 1.6f, 1.3f, 1.4f), new Vector3(0.06f, 2.6f, 2.84f), 0.01f);
                c.Box(M.MetalBare, new Vector3(s * 1.28f, 1.3f, -0.01f), new Vector3(0.64f, 2.6f, 0.07f), 0.01f);
                c.Pipe(M.Chrome, 0.022f, new Vector3(s * 1.5f, 0.95f, 0.35f), new Vector3(s * 1.5f, 0.95f, 2.7f));
                for (int i = 0; i < 4; i++) c.Box(M.MetalDark, new Vector3(s * 1.565f, 1.3f, 0.35f + i * 0.7f), new Vector3(0.01f, 2.5f, 0.02f), 0f);
            }
            c.Pipe(M.Chrome, 0.022f, new Vector3(-1.4f, 0.95f, 2.72f), new Vector3(1.4f, 0.95f, 2.72f));
            c.Box(M.MetalBare, new Vector3(0f, 2.45f, -0.01f), new Vector3(1.92f, 0.3f, 0.07f), 0.01f);
            c.Box(M.MetalGrey, new Vector3(0f, 2.63f, 1.4f), new Vector3(3.2f, 0.06f, 2.84f), 0.01f);
            c.Box(M.TubeOn, new Vector3(0f, 2.59f, 1.4f), new Vector3(1.8f, 0.02f, 0.7f), 0f);
            c.Box(M.MetalDark, new Vector3(0f, 2.76f, 1.4f), new Vector3(3.2f, 0.2f, 2.84f), 0.02f);
            c.Cylinder(M.MetalDark, new Vector3(-0.4f, 2.86f, 1.4f), new Vector3(0.4f, 2.86f, 1.4f), 0.22f, 18, 0.01f); // polea
            c.Box(M.MetalBare, new Vector3(1.55f, 1.25f, 0.4f), new Vector3(0.04f, 0.6f, 0.28f), 0.01f); // botonera
            for (int i = 0; i < 4; i++) c.Sphere(i == 3 ? M.GlowGreen : M.GlowAmber, new Vector3(1.52f, 1.05f + i * 0.13f, 0.4f), 0.022f, 10);
            c.Box(M.Paper, new Vector3(-1.565f, 1.6f, 1.2f), new Vector3(0.01f, 0.42f, 0.3f), 0f); // cartel de carga máxima
            // Luz de trabajo en el techo y piloto rojo debajo: se ve subir por el hueco a oscuras.
            c.Box(M.MetalDark, new Vector3(0.9f, 2.92f, 2.2f), new Vector3(0.3f, 0.14f, 0.3f), 0.02f);
            c.Box(M.GlowAmber, new Vector3(0.9f, 3.0f, 2.2f), new Vector3(0.22f, 0.02f, 0.22f), 0f);
            c.Box(M.GlowRed, new Vector3(0f, -0.13f, 1.4f), new Vector3(0.3f, 0.02f, 0.3f), 0f);
            c.Build("Cabina_Malla", cabin, labMeshes, isStatic: false);
            var cabinLight = PointLight(cabin, new Vector3(0f, 2.3f, 1.4f), new Color(0.95f, 0.97f, 1f), 2.4f, 6f);
            cabinLight.name = "Luz_Cabina";
            PointLight(cabin, new Vector3(0.9f, 3.3f, 2.0f), new Color(1f, 0.62f, 0.3f), 2.6f, 7f).name = "Luz_Techo_Cabina";
            PointLight(cabin, new Vector3(0f, -0.5f, 1.4f), new Color(1f, 0.18f, 0.12f), 1.6f, 5f).name = "Piloto_Bajo_Cabina";
            cabinLight.shadows = LightShadows.Soft;

            Transform Leaf(string name, float side)
            {
                var leaf = new GameObject(name).transform;
                leaf.SetParent(cabin, false);
                var d = new PropMesh();
                d.Box(M.MetalBare, new Vector3(0f, 1.17f, -0.07f), new Vector3(0.95f, 2.32f, 0.05f), 0.01f);
                d.Box(M.Chrome, new Vector3(side * -0.47f, 1.17f, -0.1f), new Vector3(0.02f, 2.3f, 0.02f), 0f);
                d.Box(M.MetalDark, new Vector3(0f, 0.15f, -0.1f), new Vector3(0.9f, 0.25f, 0.01f), 0f);
                for (int i = 0; i < 3; i++) d.Box(M.MetalGrey, new Vector3(0f, 0.6f + i * 0.7f, -0.098f), new Vector3(0.88f, 0.015f, 0.005f), 0f);
                d.Box(M.MetalBare, new Vector3(0f, 1.17f, -0.044f), new Vector3(0.95f, 2.32f, 0.004f), 0f); // cara interior
                d.Build(name + "_Malla", leaf, labMeshes, isStatic: false);
                leaf.localPosition = new Vector3(side * 1.42f, 0f, 0f);
                return leaf;
            }
            var left = Leaf("Puerta_Izquierda", -1f);
            var right = Leaf("Puerta_Derecha", 1f);

            var slots = new Object[6];
            for (int i = 0; i < 6; i++)
            {
                var slot = new GameObject($"Hueco_{i + 1}").transform;
                slot.SetParent(cabin, false);
                slot.localPosition = new Vector3(-0.82f + i % 3 * 0.82f + (i < 3 ? 0f : 0.2f), 0f, i < 3 ? 1.0f : 1.95f);
                slot.localRotation = Quaternion.Euler(0f, 180f + (i % 3 - 1) * 8f, 0f);
                slots[i] = slot;
            }

            // ---- La criatura: la que se lanza contra las puertas y la que mira desde el fondo del hueco ----
            var lunger = CreatureModel("Criatura_Lanzandose", t, new Vector3(-1.9f, 0f, -3.4f), Quaternion.Euler(18f, 28f, 0f));
            var watcher = CreatureModel("Criatura_Fondo", t, new Vector3(-0.25f, bottom + 0.06f, 1.1f), Quaternion.Euler(-30f, 35f, 0f));
            PointLight(watcher, new Vector3(0.9f, 1.4f, 0.3f), new Color(1f, 0.15f, 0.1f), 1.8f, 4f).name = "Luz_Fondo";

            // ---- Lluvia: dos capas de trazos que bajan sin parar ----
            var rain = new GameObject("Lluvia").transform;
            rain.SetParent(t, false);
            rain.localPosition = new Vector3(0f, EscapeShaft, -7f);
            var r = new PropMesh();
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < 1300; i++)
                {
                    var p = new Vector3((float)random.NextDouble() * 26f - 13f, layer * 14f + (float)random.NextDouble() * 14f, (float)random.NextDouble() * 20f - 12f);
                    if (Mathf.Abs(p.x) < 2.3f && p.z > 5.6f) continue; // no dentro de la caseta
                    r.Box(M.Rain, p, new Vector3(0.01f, 0.42f + (float)random.NextDouble() * 0.2f, 0.01f), 0f, Quaternion.Euler(0f, 0f, 4f));
                }
            r.Build("Lluvia_Malla", rain, labMeshes, isStatic: false);
            foreach (var renderer in rain.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var audio = AddAudio(missionGo);
            audio.spatialBlend = 0f;
            var camera = missionGo.AddComponent<EscapeCamera>();
            SetRef(camera, "set", root);
            SetRef(camera, "cabin", cabin);
            SetRef(camera, "leftDoor", left);
            SetRef(camera, "rightDoor", right);
            SetArray(camera, "slots", slots);
            SetRef(camera, "cabinLight", cabinLight);
            SetRef(camera, "lunger", lunger);
            SetRef(camera, "watcher", watcher);
            SetRef(camera, "rain", rain);
            SetRef(camera, "audioSource", audio);
            SetFloat(camera, "shaftHeight", EscapeShaft);
            lunger.gameObject.SetActive(false);
            watcher.gameObject.SetActive(false);
            root.SetActive(false);
        }

        /// <summary>
        /// Copia quieta del modelo real de la criatura del laboratorio (su prefab), sin ningún comportamiento.
        /// Si aún no existe el prefab, una silueta hecha aquí.
        /// </summary>
        private static Transform CreatureModel(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(TrackerPrefabPath);
            var model = prefab != null ? prefab.transform.Find("Model") : null;
            if (model == null) return CreatureSilhouette(name, parent, position, rotation);
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = position;
            go.localRotation = rotation;
            var copy = Object.Instantiate(model.gameObject, go, false);
            copy.name = "Model";
            copy.transform.localPosition = model.localPosition;
            copy.transform.localRotation = model.localRotation;
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
            foreach (var a in copy.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var s in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.updateWhenOffscreen = true;
            return go;
        }

        /// <summary>Silueta alta y flaca, encorvada, de brazos largos y dedos como garfios, con dos ojos que brillan. Se ve en la oscuridad, poco y mal.</summary>
        private static Transform CreatureSilhouette(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = position;
            go.localRotation = rotation;
            var m = new PropMesh();
            var skin = M.CreatureSkin;
            m.Lathe(skin, new Vector3(0f, 1.05f, 0f), new Vector3(0f, 1f, 0.25f), new[]
            {
                new Vector2(0f, 0f), new Vector2(0.13f, 0.02f), new Vector2(0.16f, 0.25f), new Vector2(0.21f, 0.6f), new Vector2(0.17f, 0.82f), new Vector2(0.07f, 0.95f), new Vector2(0f, 0.97f),
            }, 14, smooth: true);
            m.Cylinder(skin, new Vector3(0f, 1.95f, 0.24f), new Vector3(0f, 2.08f, 0.32f), 0.05f, 8);
            m.Sphere(skin, new Vector3(0f, 2.15f, 0.38f), 0.13f, 14);
            m.Box(skin, new Vector3(0f, 2.08f, 0.47f), new Vector3(0.14f, 0.1f, 0.1f), 0.03f); // mandíbula
            foreach (float s in new[] { -1f, 1f })
            {
                m.Sphere(M.CreatureEye, new Vector3(s * 0.05f, 2.18f, 0.495f), 0.022f, 8);
                m.Pipe(skin, 0.05f, new Vector3(s * 0.2f, 1.8f, 0.18f), new Vector3(s * 0.34f, 1.35f, 0.3f), new Vector3(s * 0.36f, 0.85f, 0.5f), new Vector3(s * 0.33f, 0.5f, 0.62f));
                for (int f = 0; f < 3; f++) m.Pipe(M.CreatureClaw, 0.012f, new Vector3(s * 0.33f, 0.5f, 0.62f), new Vector3(s * (0.3f + f * 0.03f), 0.36f, 0.7f), new Vector3(s * (0.29f + f * 0.035f), 0.3f, 0.64f));
                m.Pipe(skin, 0.065f, new Vector3(s * 0.1f, 1.06f, 0f), new Vector3(s * 0.16f, 0.55f, 0.18f), new Vector3(s * 0.14f, 0.06f, -0.05f));
                m.Box(skin, new Vector3(s * 0.14f, 0.03f, 0.05f), new Vector3(0.09f, 0.05f, 0.24f), 0.02f);
            }
            m.Build(name + "_Malla", go, labMeshes, isStatic: false);
            return go;
        }
    }
}
