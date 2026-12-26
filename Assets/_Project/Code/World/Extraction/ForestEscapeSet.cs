using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Decorado exclusivo de la cinemática final del bosque (sin ascensor ni edificio de hormigón):
    /// reutiliza los pinos reales de Blender, la camioneta real del mapa y los materiales PBR de la escena
    /// para montar un andén de madera, una góndola panorámica sobre un cable diagonal entre pinos,
    /// la cresta con carretera mojada y camioneta de rescate, y el remate con la criatura real saliendo de la espesura.
    /// </summary>
    internal sealed class ForestEscapeSet
    {
        /// <summary>Destino diagonal del cable desde el andén inferior (0, 0, 0) hasta la estación de cresta.</summary>
        public static readonly Vector3 CableEnd = new(32f, 15f, 22f);
        /// <summary>Posición de la criatura abajo mirando subir la góndola (plano 5).</summary>
        public static readonly Vector3 ValleyWatcherPos = new(6.8f, 0f, 3.6f);
        /// <summary>Posición de la criatura en la cresta saliendo de los pinos en el remate final (plano 7).</summary>
        public static readonly Vector3 RidgeWatcherStart = new(35.8f, 15f, 19.6f);
        public static readonly Vector3 RidgeWatcherEnd = new(33.4f, 15f, 18.8f);

        private readonly List<GameObject> hidden = new();
        private readonly List<GameObject> spawned = new();
        private readonly List<Light> finaleBeacons = new();
        private readonly List<Renderer> valleyEyes = new();
        private Light truckBeacon;
        private Light ridgeBeacon;

        private Material woodMat, woodDarkMat, logsMat, shingleMat, rustMat, metalDarkMat, cableMat, gondolaPaintMat, hazardMat, roadMat, groundMat, rockMat, glowAmberMat, glowRedMat, glowHeadlightMat, eyeGlowMat;

        private void LoadSceneMaterials()
        {
            var byName = new Dictionary<string, Material>();
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (m != null && !string.IsNullOrEmpty(m.name) && !byName.ContainsKey(m.name))
                    byName[m.name] = m;

            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

            Material FindOrFallback(string[] names, Color fallback, bool emissive = false, float smooth = 0.25f, float metal = 0f)
            {
                foreach (var n in names)
                    if (byName.TryGetValue(n, out var found) && found != null)
                        return found;
                var m = new Material(emissive ? unlit : lit) { color = fallback, hideFlags = HideFlags.HideAndDontSave };
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", fallback);
                if (!emissive)
                {
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                }
                return m;
            }

            woodMat = FindOrFallback(new[] { "Boards", "WoodWorn" }, new Color(0.24f, 0.17f, 0.12f));
            woodDarkMat = FindOrFallback(new[] { "BoardsDark", "Bark", "WoodWorn" }, new Color(0.13f, 0.09f, 0.07f));
            logsMat = FindOrFallback(new[] { "Logs", "Bark", "WoodWorn" }, new Color(0.18f, 0.12f, 0.08f));
            shingleMat = FindOrFallback(new[] { "Shingle", "MossRoof", "BoardsDark" }, new Color(0.14f, 0.12f, 0.11f));
            rustMat = FindOrFallback(new[] { "MetalRust", "MetalDark" }, new Color(0.22f, 0.16f, 0.13f), false, 0.35f, 0.7f);
            metalDarkMat = FindOrFallback(new[] { "MetalDark", "MetalGrey", "MetalRust" }, new Color(0.12f, 0.13f, 0.14f), false, 0.4f, 0.75f);
            cableMat = FindOrFallback(new[] { "Rubber", "MetalDark" }, new Color(0.08f, 0.09f, 0.10f), false, 0.5f, 0.85f);
            gondolaPaintMat = FindOrFallback(new[] { "MetalYellow", "MetalRust" }, new Color(0.56f, 0.40f, 0.12f), false, 0.45f, 0.25f);
            hazardMat = FindOrFallback(new[] { "Hazard", "MetalYellow" }, new Color(0.75f, 0.55f, 0.12f));
            roadMat = FindOrFallback(new[] { "FloorConcrete", "Rock" }, new Color(0.11f, 0.12f, 0.13f), false, 0.6f, 0.05f);
            groundMat = FindOrFallback(new[] { "ForestGround", "Soil" }, new Color(0.07f, 0.09f, 0.07f));
            rockMat = FindOrFallback(new[] { "Rock", "FloorConcrete" }, new Color(0.16f, 0.16f, 0.17f));
            glowAmberMat = FindOrFallback(new[] { "GlowAmber" }, new Color(1f, 0.68f, 0.22f), emissive: true);
            glowRedMat = FindOrFallback(new[] { "GlowRed" }, new Color(1f, 0.14f, 0.10f), emissive: true);
            glowHeadlightMat = FindOrFallback(new[] { "TubeOn", "GlowMoon" }, new Color(1f, 0.96f, 0.84f), emissive: true);
            eyeGlowMat = FindOrFallback(new[] { "GlowRed", "OjosNoche" }, new Color(0.95f, 0.26f, 0.14f), emissive: true);
        }

        public void Build(Transform setRoot, Transform cabin, Transform leftDoor, Transform rightDoor)
        {
            LoadSceneMaterials();
            var pineTemplates = CollectPineTemplates(setRoot);
            var rockTemplates = CollectRockTemplates();
            HideLabGeometry(setRoot, cabin, leftDoor, rightDoor);

            var root = new GameObject("Escenario_Teleferico_Bosque");
            root.transform.SetParent(setRoot, false);
            spawned.Add(root);
            var t = root.transform;

            BuildLowerStation(t);
            BuildCableAndPylons(t);
            BuildSummitRoadAndTruck(t, rockTemplates);
            BuildValleyPinesAndEyes(t, pineTemplates);
            BuildGondolaBody(cabin, leftDoor, rightDoor);
        }

        private static List<GameObject> CollectPineTemplates(Transform setRoot)
        {
            var list = new List<GameObject>();
            var seen = new HashSet<string>();
            void Harvest(Transform parent)
            {
                if (parent == null) return;
                for (int i = 0; i < parent.childCount && list.Count < 6; i++)
                {
                    var c = parent.GetChild(i).gameObject;
                    if (!c.name.StartsWith("Pino") || !seen.Add(c.name)) continue;
                    if (c.GetComponent<MeshFilter>() != null) list.Add(c);
                }
            }
            Harvest(setRoot.Find("Pinos"));
            if (list.Count == 0)
            {
                var nature = GameObject.Find("Bosque");
                if (nature != null) Harvest(nature.transform.Find("Arboles"));
            }
            return list;
        }

        private static List<GameObject> CollectRockTemplates()
        {
            var list = new List<GameObject>();
            var seen = new HashSet<string>();
            var nature = GameObject.Find("Bosque");
            var small = nature != null ? nature.transform.Find("Sotobosque") : null;
            if (small == null) return list;
            for (int i = 0; i < small.childCount && list.Count < 4; i++)
            {
                var c = small.GetChild(i).gameObject;
                if (!c.name.StartsWith("Roca") || !seen.Add(c.name)) continue;
                if (c.GetComponent<MeshFilter>() != null) list.Add(c);
            }
            return list;
        }

        public void Animate(float t, float finaleFrom)
        {
            bool reduce = AccessibilityPreferences.ReduceFlicker;
            if (truckBeacon != null)
            {
                float pulse = reduce ? 0.85f : 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 4.5f));
                truckBeacon.intensity = 10f * pulse;
            }

            bool finale = t >= finaleFrom;
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(finaleFrom, finaleFrom + 0.8f, t));
            if (ridgeBeacon != null)
            {
                ridgeBeacon.enabled = finale;
                float sweep = reduce ? 1f : 0.65f + 0.35f * Mathf.Sin(t * 5.2f);
                ridgeBeacon.intensity = 15f * fade * sweep;
            }
            for (int i = 0; i < finaleBeacons.Count; i++)
            {
                if (finaleBeacons[i] == null) continue;
                finaleBeacons[i].enabled = finale;
                finaleBeacons[i].intensity = 5.5f * fade;
            }
            for (int i = 0; i < valleyEyes.Count; i++)
                if (valleyEyes[i] != null) valleyEyes[i].enabled = finale;
        }

        public void Clear()
        {
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
            foreach (var go in hidden) if (go != null) go.SetActive(true);
            hidden.Clear();
            finaleBeacons.Clear();
            valleyEyes.Clear();
            truckBeacon = null;
            ridgeBeacon = null;
        }

        private void HideLabGeometry(Transform setRoot, Transform cabin, Transform leftDoor, Transform rightDoor)
        {
            for (int i = 0; i < setRoot.childCount; i++)
            {
                var child = setRoot.GetChild(i).gameObject;
                string n = child.name;
                if (child.transform == cabin || n == "Lluvia" || n.StartsWith("Criatura_")) continue;
                if (child.activeSelf) { child.SetActive(false); hidden.Add(child); }
            }
            void HideMeshChild(Transform parent, string childName)
            {
                if (parent == null) return;
                var c = parent.Find(childName);
                if (c != null && c.gameObject.activeSelf) { c.gameObject.SetActive(false); hidden.Add(c.gameObject); }
            }
            HideMeshChild(cabin, "Cabina_Malla");
            HideMeshChild(leftDoor, "Puerta_Izquierda_Malla");
            HideMeshChild(rightDoor, "Puerta_Derecha_Malla");
        }

        // ---------------- 1. Andén inferior de madera ----------------

        private void BuildLowerStation(Transform t)
        {
            Box(t, "Suelo_Valle", new Vector3(14f, -0.35f, 10f), new Vector3(110f, 0.5f, 110f), groundMat);

            // Plataforma de tablas sobre pilotes.
            Box(t, "Anden_Base", new Vector3(0f, -0.10f, -3.4f), new Vector3(6.8f, 0.20f, 6.8f), woodMat);
            Box(t, "Anden_Borde", new Vector3(0f, 0.01f, -0.18f), new Vector3(2.4f, 0.02f, 0.30f), hazardMat);
            foreach (float x in new[] { -3.1f, -1.6f, 1.6f, 3.1f })
            {
                Cyl(t, "Poste_Anden", new Vector3(x, -0.4f, -6.4f), new Vector3(x, 3.6f, -6.4f), 0.11f, logsMat);
                Cyl(t, "Poste_Frente", new Vector3(x, -0.4f, -0.4f), new Vector3(x, 3.6f, -0.4f), 0.11f, logsMat);
            }
            Box(t, "Techo_Anden", new Vector3(0f, 3.75f, -3.4f), new Vector3(7.2f, 0.16f, 6.8f), shingleMat, Quaternion.Euler(5f, 0f, 0f));
            foreach (float sx in new[] { -1f, 1f })
            {
                Box(t, "Baranda_S", new Vector3(sx * 3.25f, 1.05f, -3.4f), new Vector3(0.10f, 0.09f, 6.2f), woodMat);
                Box(t, "Baranda_M", new Vector3(sx * 3.25f, 0.55f, -3.4f), new Vector3(0.08f, 0.08f, 6.2f), woodDarkMat);
            }
            Box(t, "Farol_Anden", new Vector3(-2.4f, 3.35f, -2.2f), new Vector3(0.22f, 0.32f, 0.22f), glowAmberMat);
            AddPointLight(t, "Luz_Anden_Calida", new Vector3(-2.1f, 3.0f, -2.5f), new Color(1f, 0.68f, 0.32f), 9f, 16f);
            AddPointLight(t, "Luz_Anden_Roja", new Vector3(2.2f, 2.9f, -0.8f), new Color(1f, 0.18f, 0.12f), 5.5f, 14f);
            AddPointLight(t, "Luz_Luna_Valle", new Vector3(-8f, 20f, -10f), new Color(0.48f, 0.65f, 0.92f), 18f, 75f);
        }

        // ---------------- 2. Cable aéreo diagonal y pilona del valle ----------------

        private void BuildCableAndPylons(Transform t)
        {
            Vector3 topOff = new(0f, 4.15f, 1.4f);
            Vector3 a = topOff - CableEnd.normalized * 6f;
            Vector3 b = CableEnd + topOff + CableEnd.normalized * 4f;
            foreach (float s in new[] { -0.32f, 0.32f })
            {
                Vector3 side = Vector3.Cross(Vector3.up, CableEnd.normalized).normalized * s;
                Cyl(t, "Cable_Aereo", a + side, b + side, 0.045f, cableMat);
            }

            Vector3 mid = CableEnd * 0.5f;
            float pyTop = mid.y + 4.3f;
            foreach (float sx in new[] { -1.2f, 1.2f })
                foreach (float sz in new[] { -0.8f, 0.8f })
                    Cyl(t, "Pilona_Pata", new Vector3(mid.x + sx * 1.4f, -0.5f, mid.z + sz * 1.4f), new Vector3(mid.x + sx * 0.45f, pyTop, mid.z + sz * 0.45f), 0.10f, rustMat);
            Box(t, "Pilona_Cruceta", new Vector3(mid.x, pyTop, mid.z + 1.4f), new Vector3(3.4f, 0.24f, 0.55f), rustMat);
            Sphere(t, "Pilona_Baliza", new Vector3(mid.x, pyTop + 0.55f, mid.z + 1.4f), 0.16f, glowRedMat);
            AddPointLight(t, "Luz_Pilona", new Vector3(mid.x, pyTop + 0.6f, mid.z + 1.4f), new Color(1f, 0.15f, 0.10f), 8f, 24f);
        }

        // ---------------- 3. Cresta superior, carretera forestal y camioneta REAL ----------------

        private void BuildSummitRoadAndTruck(Transform t, List<GameObject> rockTemplates)
        {
            Vector3 s = CableEnd;
            Box(t, "Loma_Cresta", new Vector3(s.x + 2f, s.y - 7.8f, s.z - 6f), new Vector3(38f, 15.5f, 28f), groundMat);

            // Rocas reales del bosque bordeando el talud de la cresta.
            if (rockTemplates.Count > 0)
            {
                var rng = new System.Random(313);
                for (int i = 0; i < 10; i++)
                {
                    var tpl = rockTemplates[i % rockTemplates.Count];
                    var rock = CloneProp(tpl, t, new Vector3(s.x - 10f + i * 2.4f, s.y - 0.15f, s.z - 12.6f - (i % 2) * 1.4f), i * 53f, 0.9f + (float)rng.NextDouble() * 0.7f);
                    rock.name = "Roca_Cresta_" + i;
                }
            }

            // Andén superior de madera y pórtico abierto.
            Box(t, "Anden_Superior", new Vector3(s.x, s.y - 0.10f, s.z - 3.6f), new Vector3(9.5f, 0.20f, 7.2f), woodMat);
            Box(t, "Anden_Sup_Borde", new Vector3(s.x, s.y + 0.01f, s.z - 0.15f), new Vector3(2.4f, 0.02f, 0.28f), hazardMat);
            foreach (float sx in new[] { -2.4f, 2.4f })
                Cyl(t, "Portico_Poste", new Vector3(s.x + sx, s.y, s.z + 2.8f), new Vector3(s.x + sx, s.y + 5.2f, s.z + 2.8f), 0.15f, logsMat);
            Box(t, "Portico_Viga", new Vector3(s.x, s.y + 5.15f, s.z + 2.8f), new Vector3(5.6f, 0.35f, 0.55f), woodDarkMat);
            Box(t, "Portico_Techo", new Vector3(s.x, s.y + 5.45f, s.z + 1.4f), new Vector3(6.2f, 0.18f, 4.2f), shingleMat, Quaternion.Euler(-8f, 0f, 0f));

            // Carretera forestal mojada cruzando delante del andén.
            Box(t, "Carretera_Cresta", new Vector3(s.x + 2f, s.y - 0.08f, s.z - 9.8f), new Vector3(48f, 0.14f, 6.4f), roadMat);
            for (int i = -4; i <= 4; i++)
                Box(t, "Linea_Carretera", new Vector3(s.x + i * 4.2f, s.y + 0.005f, s.z - 9.8f), new Vector3(2.0f, 0.01f, 0.12f), gondolaPaintMat);

            // Clona la camioneta REAL modelada en Blender de la escena (Camioneta_blanca / verde / amarilla).
            var truck = new GameObject("Camioneta_Rescate").transform;
            truck.SetParent(t, false);
            truck.localPosition = new Vector3(s.x - 4.4f, s.y, s.z - 9.2f);
            truck.localRotation = Quaternion.Euler(0f, 34f, 0f);
            var realTruck = GameObject.Find("Camioneta_blanca") ?? GameObject.Find("Camioneta_verde") ?? GameObject.Find("Camioneta_amarilla");
            if (realTruck != null)
            {
                var copy = CloneProp(realTruck, truck, Vector3.zero, 0f, 1f);
                copy.name = "Camioneta_Modelo";
            }
            else
            {
                Box(truck, "Chasis", new Vector3(0f, 0.72f, 0f), new Vector3(2.05f, 0.78f, 4.9f), metalDarkMat);
                Box(truck, "Cabina_Truck", new Vector3(0f, 1.48f, 0.45f), new Vector3(1.92f, 0.84f, 2.0f), metalDarkMat);
            }

            // Faros delanteros encendidos y baliza ámbar sobre el techo de la camioneta real.
            foreach (float x in new[] { -0.68f, 0.68f })
            {
                Box(truck, "Faro", new Vector3(x, 0.88f, 2.38f), new Vector3(0.28f, 0.16f, 0.06f), glowHeadlightMat);
                var spot = new GameObject("Luz_Faro").AddComponent<Light>();
                spot.transform.SetParent(truck, false);
                spot.transform.localPosition = new Vector3(x, 0.90f, 2.50f);
                spot.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                spot.type = LightType.Spot;
                spot.spotAngle = 64f;
                spot.innerSpotAngle = 28f;
                spot.range = 26f;
                spot.intensity = 30f;
                spot.color = new Color(1f, 0.94f, 0.78f);
                spot.shadows = LightShadows.None;
            }
            Sphere(truck, "Baliza_Techo", new Vector3(0f, 2.04f, 0.18f), 0.12f, glowAmberMat);
            truckBeacon = AddPointLight(truck, "Luz_Baliza_Camioneta", new Vector3(0f, 2.25f, 0.18f), new Color(1f, 0.62f, 0.16f), 10f, 18f);

            AddPointLight(t, "Clave_Cresta", new Vector3(s.x - 1.5f, s.y + 4.8f, s.z - 6.8f), new Color(0.84f, 0.90f, 1f), 22f, 26f);
            AddPointLight(t, "Foco_Portico", new Vector3(s.x, s.y + 4.5f, s.z - 0.5f), new Color(1f, 0.72f, 0.36f), 12f, 20f);

            Sphere(t, "Baliza_Roja_Cresta", new Vector3(s.x + 2.4f, s.y + 5.35f, s.z + 2.8f), 0.18f, glowRedMat);
            ridgeBeacon = AddPointLight(t, "Luz_Remate_Cresta", new Vector3(s.x + 2.2f, s.y + 3.6f, s.z - 2.6f), new Color(1f, 0.16f, 0.10f), 15f, 24f);
            ridgeBeacon.enabled = false;
        }

        // ---------------- 4. Pinos REALES de Blender en valle y cresta + ojos en la espesura ----------------

        private void BuildValleyPinesAndEyes(Transform t, List<GameObject> pineTemplates)
        {
            var rng = new System.Random(707);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Pine(Vector3 at, float scale)
            {
                if (pineTemplates.Count > 0)
                {
                    var tpl = pineTemplates[rng.Next(pineTemplates.Count)];
                    var copy = CloneProp(tpl, t, at, R(0f, 360f), scale);
                    foreach (var lod in copy.GetComponentsInChildren<LODGroup>(true)) lod.ForceLOD(0);
                    return;
                }
                Cyl(t, "Tronco", at, at + Vector3.up * (scale * 5f), 0.25f, logsMat);
            }

            // Pinos reales rodeando el andén inferior y cubriendo el valle bajo el cable diagonal.
            for (int i = 0; i < 42; i++)
            {
                float x = R(-18f, 36f), z = R(-14f, 30f);
                if (Mathf.Abs(x) < 5.6f && z < 2.2f && z > -9.2f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(ValleyWatcherPos.x, ValleyWatcherPos.z)) < 3.4f) continue;
                if (x > 18f && z > 6f) continue;
                Pine(new Vector3(x, -0.35f, z), R(0.85f, 1.35f));
            }
            // Pinos reales enmarcando la cresta y la carretera superior.
            Vector3 s = CableEnd;
            for (int i = 0; i < 28; i++)
            {
                float x = s.x + R(-16f, 18f), z = s.z + (i % 2 == 0 ? R(4.5f, 13f) : R(-19f, -13.5f));
                Pine(new Vector3(x, s.y - 0.25f, z), R(0.85f, 1.25f));
            }
            // Espesura a la derecha del andén superior de donde sale la criatura en el remate final.
            Pine(new Vector3(s.x + 6.4f, s.y - 0.25f, s.z - 2.0f), 1.15f);
            Pine(new Vector3(s.x + 5.6f, s.y - 0.25f, s.z - 5.6f), 1.05f);
            Pine(new Vector3(s.x + 8.6f, s.y - 0.25f, s.z - 3.6f), 1.25f);

            // Tres pares de ojos rojos entre los pinos oscuros al final.
            Vector3[] eyeSpots =
            {
                new(s.x + 6.4f, s.y + 1.85f, s.z - 4.2f),
                new(s.x + 8.8f, s.y + 2.25f, s.z + 1.5f),
                new(s.x - 10.5f, s.y + 1.65f, s.z - 3.0f),
            };
            foreach (var p in eyeSpots)
            {
                foreach (float o in new[] { -0.10f, 0.10f })
                {
                    var e = Sphere(t, "Ojo_Bosque", p + new Vector3(o, 0f, 0f), 0.055f, eyeGlowMat);
                    e.enabled = false;
                    valleyEyes.Add(e);
                }
                var l = AddPointLight(t, "Luz_Ojos", p + new Vector3(0f, 0f, -0.4f), new Color(1f, 0.20f, 0.12f), 5.5f, 6f);
                l.enabled = false;
                finaleBeacons.Add(l);
            }
        }

        // ---------------- 5. Góndola panorámica del teleférico ----------------

        private void BuildGondolaBody(Transform cabin, Transform leftDoor, Transform rightDoor)
        {
            var g = new GameObject("Gondola_Malla").transform;
            g.SetParent(cabin, false);
            spawned.Add(g.gameObject);

            Box(g, "Suelo_Gondola", new Vector3(0f, -0.06f, 1.4f), new Vector3(3.15f, 0.12f, 2.78f), woodMat);
            Box(g, "Faldon_Trasero", new Vector3(0f, 0.52f, 2.78f), new Vector3(3.15f, 1.04f, 0.08f), gondolaPaintMat);
            Box(g, "Zocalo_Trasero", new Vector3(0f, 0.08f, 2.79f), new Vector3(3.18f, 0.16f, 0.10f), rustMat);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(g, "Faldon_Lat", new Vector3(s * 1.56f, 0.52f, 1.4f), new Vector3(0.08f, 1.04f, 2.80f), gondolaPaintMat);
                Box(g, "Zocalo_Lat", new Vector3(s * 1.57f, 0.08f, 1.4f), new Vector3(0.10f, 0.16f, 2.82f), rustMat);
                Box(g, "Faldon_Frente", new Vector3(s * 1.24f, 0.52f, 0.02f), new Vector3(0.68f, 1.04f, 0.08f), gondolaPaintMat);
                Box(g, "Pilar_F", new Vector3(s * 1.54f, 1.72f, 0.04f), new Vector3(0.10f, 1.42f, 0.10f), rustMat);
                Box(g, "Pilar_T", new Vector3(s * 1.54f, 1.72f, 2.76f), new Vector3(0.10f, 1.42f, 0.10f), rustMat);
                Box(g, "Pilar_M", new Vector3(s * 1.54f, 1.72f, 1.40f), new Vector3(0.07f, 1.42f, 0.07f), rustMat);
                Box(g, "Marco_Sup", new Vector3(s * 1.54f, 2.40f, 1.40f), new Vector3(0.12f, 0.12f, 2.82f), gondolaPaintMat);
                Cyl(g, "Barra_Seg", new Vector3(s * 1.48f, 1.25f, 0.12f), new Vector3(s * 1.48f, 1.25f, 2.68f), 0.024f, metalDarkMat);
            }
            Box(g, "Marco_Sup_T", new Vector3(0f, 2.40f, 2.76f), new Vector3(3.16f, 0.14f, 0.12f), gondolaPaintMat);
            Box(g, "Marco_Sup_F", new Vector3(0f, 2.40f, 0.04f), new Vector3(3.16f, 0.18f, 0.12f), gondolaPaintMat);
            Cyl(g, "Barra_Seg_T", new Vector3(-1.46f, 1.25f, 2.70f), new Vector3(1.46f, 1.25f, 2.70f), 0.024f, metalDarkMat);

            Box(g, "Techo_Base", new Vector3(0f, 2.52f, 1.4f), new Vector3(3.26f, 0.12f, 2.92f), gondolaPaintMat);
            Box(g, "Techo_Corona", new Vector3(0f, 2.66f, 1.4f), new Vector3(2.40f, 0.16f, 2.20f), rustMat);
            Box(g, "Lampara_Techo", new Vector3(0f, 2.44f, 1.4f), new Vector3(0.95f, 0.04f, 0.45f), glowAmberMat);

            Cyl(g, "Brazo_I", new Vector3(-1.05f, 2.70f, 1.4f), new Vector3(-0.32f, 4.12f, 1.4f), 0.07f, rustMat);
            Cyl(g, "Brazo_D", new Vector3(1.05f, 2.70f, 1.4f), new Vector3(0.32f, 4.12f, 1.4f), 0.07f, rustMat);
            Box(g, "Carro_Poleas", new Vector3(0f, 4.18f, 1.4f), new Vector3(0.95f, 0.28f, 1.35f), metalDarkMat);
            Box(g, "Faro_Gondola", new Vector3(0f, 2.66f, 2.55f), new Vector3(0.42f, 0.22f, 0.14f), glowHeadlightMat);
            var headSpot = new GameObject("Luz_Faro_Gondola").AddComponent<Light>();
            headSpot.transform.SetParent(g, false);
            headSpot.transform.localPosition = new Vector3(0f, 2.65f, 2.7f);
            headSpot.transform.localRotation = Quaternion.LookRotation(CableEnd.normalized + Vector3.down * 0.18f);
            headSpot.type = LightType.Spot;
            headSpot.spotAngle = 70f;
            headSpot.range = 28f;
            headSpot.intensity = 22f;
            headSpot.color = new Color(1f, 0.88f, 0.62f);
            headSpot.shadows = LightShadows.None;

            void MakeDoor(Transform leaf, string tag)
            {
                if (leaf == null) return;
                var d = new GameObject(tag).transform;
                d.SetParent(leaf, false);
                spawned.Add(d.gameObject);
                Box(d, "Panel_Inf", new Vector3(0f, 0.54f, -0.06f), new Vector3(0.94f, 1.06f, 0.05f), gondolaPaintMat);
                Box(d, "Marco_L", new Vector3(-0.44f, 1.72f, -0.06f), new Vector3(0.07f, 1.32f, 0.05f), rustMat);
                Box(d, "Marco_R", new Vector3(0.44f, 1.72f, -0.06f), new Vector3(0.07f, 1.32f, 0.05f), rustMat);
                Box(d, "Marco_T", new Vector3(0f, 2.34f, -0.06f), new Vector3(0.94f, 0.08f, 0.05f), rustMat);
                Box(d, "Barra_Puerta", new Vector3(0f, 1.42f, -0.06f), new Vector3(0.86f, 0.05f, 0.04f), metalDarkMat);
            }
            MakeDoor(leftDoor, "Puerta_Gondola_I");
            MakeDoor(rightDoor, "Puerta_Gondola_D");
        }

        // ---------------- Utilidades ----------------

        private static GameObject CloneProp(GameObject template, Transform parent, Vector3 localPos, float yaw, float scale)
        {
            var copy = Object.Instantiate(template, parent);
            copy.SetActive(true);
            copy.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, yaw, 0f));
            copy.transform.localScale = Vector3.one * scale;
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var tr in copy.GetComponentsInChildren<Transform>(true)) tr.gameObject.isStatic = false;
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                r.forceRenderingOff = false;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return copy;
        }

        private static Renderer Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(pos, rot ?? Quaternion.identity);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        private static Renderer Cyl(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            Vector3 d = b - a;
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = d.sqrMagnitude > 0.0001f ? Quaternion.FromToRotation(Vector3.up, d.normalized) : Quaternion.identity;
            go.transform.localScale = new Vector3(radius * 2f, d.magnitude * 0.5f, radius * 2f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        private static Renderer Sphere(Transform parent, string name, Vector3 pos, float radius, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * (radius * 2f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        private static Light AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
