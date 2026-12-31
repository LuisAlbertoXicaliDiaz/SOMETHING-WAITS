using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.Creatures.Hound;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>La celda de Dogdi (The Hound) en los corrales del Bioterio. Diseño: Docs/design/DOGDI.md.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string HoundCellZone = "CeldaDogdi";
        private const string CellSource = "ArtSource/Props/Celda/salida/";
        /// <summary>Esquina noreste de los corrales (x, z).</summary>
        private static readonly Rect HoundCell = Rect.MinMaxRect(19.8f, 57.8f, 24f, 62f);
        /// <summary>Esquina suroeste de la reja: es el origen de los modelos de celda.py y llega justo a las dos paredes.</summary>
        private static readonly Vector3 HoundCellAt = new(19.84f, 0f, 57.84f);
        /// <summary>Dónde queda la credencial: detrás del cuerpo, que la tapa desde la reja.</summary>
        private static readonly Vector3 HoundCredentialAt = HoundCellAt + new Vector3(3.79f, 0.12f, 3.73f);

        private static readonly (string name, Rect area)[] CellKeyRooms =
        {
            ("Recepcion", Rect.MinMaxRect(-13.8f, 32.2f, -2.2f, 45.8f)),
            ("Cuidador", Rect.MinMaxRect(-13.8f, 46.2f, -6.2f, 61.8f)),
            ("Lavado", Rect.MinMaxRect(22.2f, 32.2f, 35.8f, 45.8f)),
            ("Quirofano", Rect.MinMaxRect(24.2f, 46.2f, 35.8f, 61.8f)),
        };

        /// <summary>Tras cambiar la celda o su llave: rehace la llave, la pone en las manos y regenera el laboratorio con las paredes del Residente.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar la celda de Dogdi")]
        public static void BuildCellOnly()
        {
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            BuildCellKeyModel();
            AssetDatabase.SaveAssets();
            CharacterModels.Install();
            BuildLabOnly();
            WallResidentBuilder.Build();
        }

        /// <summary>La llave de anilla, con su propio contenedor de mallas: no obliga a rehacer los demás objetos.</summary>
        private static void BuildCellKeyModel()
        {
            var meshes = MeshContainer("Assets/_Project/Art/Models/Candado/Llave.asset");
            var root = new GameObject("Model_LlaveCelda");
            var key = BakedProps.Put("Llave", root.transform, BakedProps.Load(CellSource + "Candado.bin", meshes)["Llave"], BakedProps.Skin("Candado"),
                V(0f, 0.010f, 0f), Quaternion.Euler(0f, -90f, 0f), isStatic: false);
            key.transform.localScale = Vector3.one * 1.3f; // algo mayor, como las tarjetas: si no, no se ve encima de un mueble
            var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/Model_LlaveCelda.prefab");
            Object.DestroyImmediate(root);
            SetModel(cellKeyItem, saved, null);
            HoldCellKey(cellKeyItem);
            AssetDatabase.SaveAssetIfDirty(meshes);
        }

        /// <summary>Tumbada sobre el índice, con el paletón hacia delante: la coge por la anilla, como para abrir.</summary>
        internal static void HoldCellKey(ItemDefinition key)
        {
            SetHeld(key, V(0f, -0.036f, -0.008f), new Vector3(90f, 0f, 0f), 0.80f);
            SetHand(key, V(0.055f, 0.085f, 0.05f), new Vector3(-102f, 10f, 0f), new Vector3(0f, 45f, 0f)); // y la gira
        }

        /// <summary>
        /// Rincón noreste de los corrales: rejas en dos lados, puerta que abre hacia fuera con su candado, paja, el cuidador de noche y su diario.
        /// Los modelos son de ArtSource/Props/Celda. La credencial la pone el reparto (<see cref="AddCellSpots"/>).
        /// </summary>
        private static void BuildHoundCell(Transform root)
        {
            var steel = BakedProps.Skin("Celda");
            var cell = BakedProps.Load(CellSource + "Celda.bin", labMeshes);
            var set = new GameObject("Celda_Dogdi").transform;
            set.SetParent(root, false);
            set.position = HoundCellAt;
            var bars = BakedProps.Put("Rejas", set, cell["Reja"], steel, Vector3.zero, Quaternion.identity, isStatic: true);
            BakedProps.Put("Paja", set, cell["Paja"], steel, Vector3.zero, Quaternion.identity, isStatic: true);
            // Para el cuerpo, pero se ve a través.
            var stop = new PropMesh();
            const float h = 2.44f, x0 = 1.95f, x1 = 3.15f, top = 2.05f;
            stop.GlassCollider(V(x0 * 0.5f, h * 0.5f, 0f), V(x0, h, 0.06f));
            stop.GlassCollider(V((x1 + 4f) * 0.5f, h * 0.5f, 0f), V(4f - x1, h, 0.06f));
            stop.GlassCollider(V((x0 + x1) * 0.5f, (top + h) * 0.5f, 0f), V(x1 - x0, h - top, 0.06f));
            stop.GlassCollider(V(0f, h * 0.5f, 2f), V(0.06f, h, 4f));
            stop.Fill(bars, labMeshes);

            // El cuidador: sentado en el rincón, de cara a la puerta.
            var man = BakedProps.Load(CellSource + "Cuidador.bin", labMeshes);
            var cloth = BakedProps.Skin("Cuidador");
            var turn = Quaternion.Euler(0f, 45f, 0f);
            Vector3 sits = V(3.55f, 0f, 3.55f);
            var body = BakedProps.Put("Cuidador_de_noche", set, man["Cuidador"], cloth, sits, turn, isStatic: true);
            foreach (var (center, size) in new[] { (V(0f, 0.22f, -0.20f), V(0.62f, 0.44f, 0.34f)), (V(0f, 0.12f, -0.72f), V(0.60f, 0.24f, 0.72f)) })
            {
                var box = body.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
            }

            var diary = Interactive("Nota_DiarioNoche", HoundCellAt + sits + turn * V(0.1488f, 0.2289f, -0.5857f), 45f, out var page);
            page.maxDistance = 8f;
            BakedProps.Put("Diario", diary.transform, man["Diario"], cloth, Vector3.zero, Quaternion.identity, isStatic: false);
            var near = diary.AddComponent<BoxCollider>();
            near.isTrigger = true;
            near.center = V(0f, 0.04f, 0f);
            near.size = V(0.26f, 0.20f, 0.30f);
            WriteNote(diary, page, "Diario del cuidador de noche",
                "Hoy le he puesto nombre: Dogdi. Está prohibido. Cuando lo digo bajito, mueve la cola contra los barrotes.\n\n"
                + "Le han vuelto a pinchar. Ya no quiere la luz. Le he dejado mi chaqueta y ha dormido encima.\n\n"
                + "Hoy no me ha reconocido hasta que he hablado. Tenía la boca llena de sangre y me ha traído la pelota.\n\n"
                + "Si un día me hace daño, no habrá sido él. Que nadie le grite. Se llama Dogdi.");
            Note("AvisoCelda", V(23.84f, 1.5f, 56.7f), Vector3.left, "Aviso de seguridad",
                "El candado lo he puesto yo. No es para que no salga: ya está fuera.\n\n"
                + "Es para que no vuelva a entrar con él. Cuando me acerqué a tapar el cuerpo me ladró desde lo oscuro, y no me ladraba a mí. Me pedía que me fuera.");

            // La puerta: mirando al norte, su hoja va hacia +x y abre hacia el pasillo (-z).
            var gate = Interactive("Puerta_CeldaDogdi", HoundCellAt + V(x0, 0f, 0f), 0f, out var creak);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(gate.transform, false);
            var leaf = BakedProps.Put("Leaf", hinge, cell["Puerta"], steel, Vector3.zero, Quaternion.identity, isStatic: false);
            var shut = leaf.AddComponent<BoxCollider>();
            shut.center = V(0.60f, 1.03f, 0f);
            shut.size = V(1.17f, 2.02f, 0.06f);
            var door = gate.AddComponent<NetworkDoor>();
            SetRef(door, "hinge", hinge);
            SetRef(door, "audioSource", creak);
            SetBool(door, "startLocked", true);
            SetFloat(door, "openAngle", 98f);
            SetVector2(door, "doorSize", new Vector2(1.2f, top));
            SetString(door, "noun", "reja");
            SetString(gate.AddComponent<LockedText>(), "text", CellPadlock.GateText);

            var padlock = Interactive("Candado_CeldaDogdi", HoundCellAt + V(3.138f, 0.975f, -0.052f), 0f, out var rattle);
            var parts = BakedProps.Load(CellSource + "Candado.bin", labMeshes);
            var look = new GameObject("Modelo");
            look.transform.SetParent(padlock.transform, false);
            BakedProps.Put("Cuerpo", look.transform, parts["Candado"], BakedProps.Skin("Candado"), Vector3.zero, Quaternion.identity, isStatic: false);
            BakedProps.Put("Arco", look.transform, parts["Arco"], BakedProps.Skin("Candado"), V(-0.021f, 0.052f, 0f), Quaternion.identity, isStatic: false);
            var grab = padlock.AddComponent<BoxCollider>();
            grab.isTrigger = true;
            grab.center = V(0f, 0.01f, -0.03f);
            grab.size = V(0.24f, 0.30f, 0.14f);
            var block = padlock.AddComponent<CellPadlock>();
            SetRef(block, "door", door);
            SetRef(block, "catalog", catalog);
            SetRef(block, "key", cellKeyItem);
            SetRef(block, "visual", look);
            SetRef(block, "audioSource", rattle);
        }

        /// <summary>La credencial, siempre en la celda; su llave, sobre un mueble de una de las otras cuatro salas.</summary>
        private static void AddCellSpots(List<ItemScatter.Spot> spots, ScatterZone[] zones)
        {
            var vivarium = zones.First(z => z.Name == "Bioterio");
            foreach (var (room, area) in CellKeyRooms)
            {
                var raised = new List<Vector3>();
                for (float x = area.xMin + 0.2f; x < area.xMax; x += 0.22f)
                    for (float z = area.yMin + 0.2f; z < area.yMax; z += 0.22f)
                        if (Rests(x, z, 0f, out var at) && at.y > 0.3f && spots.All(s => Vector3.Distance(s.Position, at) > 0.5f)) raised.Add(at);
                var chosen = Spread(raised, 2, 1.5f);
                if (chosen.Count == 0) Debug.LogError($"[PrototypeAssetBuilder] La llave de la celda no tiene dónde salir en {room}.");
                for (int i = 0; i < chosen.Count; i++)
                    spots.Add(new ItemScatter.Spot
                    {
                        Position = chosen[i], Zone = vivarium.Name, Id = $"LlaveCelda_{room}_{i}", Floor = 0, Surface = "Mueble/Estante",
                        RequiredAccess = MissionAccessFlags.None, AllowedRoles = MissionItemRole.CellKey,
                    });
            }
            spots.Add(new ItemScatter.Spot
            {
                Position = HoundCredentialAt, Zone = HoundCellZone, Locked = true, Id = HoundCellZone, Floor = 0, Surface = "Suelo/Celda",
                RequiredAccess = MissionAccessFlags.CellKey, AllowedRoles = MissionItemRole.Credential,
            });
        }

        // ---------------- Dogdi ----------------

        public const string HoundPrefabPath = "Assets/_Project/Prefabs/Creatures/Hound.prefab";
        /// <summary>A 6 m de la puerta de la celda, viéndola entera y fuera del camino de salida.</summary>
        private static readonly Vector3 HoundGuardPost = new(22.9f, 0f, 51.9f);

        /// <summary>Dónde puede tener rincones y cuántos. Los de «CorralesE» dan a la lámpara fundida: siguen a oscuras con la corriente puesta.</summary>
        private static readonly (string name, Rect area, int count)[] HoundRooms =
        {
            ("Recepcion", Rect.MinMaxRect(-14f, 32f, -2f, 46f), 1), ("Galeria", Rect.MinMaxRect(-2f, 32f, 22f, 46f), 2), ("Lavado", Rect.MinMaxRect(22f, 32f, 36f, 46f), 1),
            ("Cuidador", Rect.MinMaxRect(-14f, 46f, -6f, 62f), 1), ("Frigorifica", Rect.MinMaxRect(-6f, 46f, 4f, 62f), 1), ("CorralesO", Rect.MinMaxRect(4f, 46f, 14f, 62f), 1),
            ("CorralesE", Rect.MinMaxRect(14.5f, 46f, 24f, 62f), 2), ("Quirofano", Rect.MinMaxRect(24f, 46f, 36f, 62f), 1),
        };

        /// <summary>Solo su cuerpo (malla, material y prefab), después de hound_juego.py u hound_mover.py. La escena no cambia.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar el cuerpo de Dogdi")]
        public static void BuildHoundOnly()
        {
            CreatureModels.Skin("Hound");
            BuildHoundPrefab();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Un halo aditivo delante de cada ojo: ver HoundEyeShine.</summary>
        private static void HoundEyes(GameObject root, HoundAnimator animator)
        {
            var glow = GlowMaterial("Hound_brillo", "Hound_halo");
            var shine = root.AddComponent<HoundEyeShine>();
            SetRef(shine, "animator", animator);
            SetArray(shine, "halos", new Object[] { GlowQuad(root, glow), GlowQuad(root, glow) });
            SetArray(shine, "eyes", new Object[] { animator.Bone("LeftEye"), animator.Bone("RightEye") });
            SetRef(shine, "grin", GlowQuad(root, GlowMaterial("Hound_sonrisa", "Hound_sonrisa")));
            SetRef(shine, "jaw", animator.Bone("Jaw"));
        }

        private static Material GlowMaterial(string name, string map)
        {
            string at = $"Assets/_Project/Art/Creatures/Hound/{name}.mat";
            var glow = AssetDatabase.LoadAssetAtPath<Material>(at);
            // Unlit y no Particles/Unlit: ese multiplica por el color de cada vértice, y el cuadrado no trae.
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (glow == null) AssetDatabase.CreateAsset(glow = new Material(shader), at);
            glow.shader = shader;
            glow.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Creatures/Hound/{map}.png"));
            glow.SetFloat("_Surface", 1f);
            glow.SetFloat("_Blend", 2f);
            glow.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            glow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            glow.SetFloat("_ZWrite", 0f);
            glow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glow.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(glow);
            return glow;
        }

        private static Renderer GlowQuad(GameObject root, Material glow)
        {
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.name = "Brillo";
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = V(0f, 0.8f, 0.5f);
            var shown = halo.GetComponent<MeshRenderer>();
            shown.sharedMaterial = glow;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shown.receiveShadows = false;
            shown.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            return shown;
        }

        private static GameObject BuildHoundPrefab()
        {
            var root = new GameObject("Hound");
            try
            {
                // Los huesos, la malla y lo que cuelga los pone CreatureModels.Dress; los movimientos vienen de Blender.
                var model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                var body = new GameObject("Body");
                body.transform.SetParent(model, false);
                var skin = body.AddComponent<SkinnedMeshRenderer>();
                var agent = WalkingCreature(root, GetOrCreate<HoundDefinition>("Assets/_Project/Data/Creatures/Hound.asset"), 0.95f, 0.78f);
                root.transform.Find("Senses").localPosition = V(0f, 0.78f, 0.45f);
                var animator = root.AddComponent<HoundAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "root", root.transform);
                SetRef(animator, "skin", skin);
                SetRef(animator, "motions", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Art/Creatures/Hound/Movimientos_Hound.bytes"));
                CreatureModels.Dress("Hound", root.transform, true);
                var presence = root.AddComponent<HoundPresence>();
                var head = animator.Bone("Head").gameObject;
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "feet", CreatureAudio(root, 28f));
                SetRef(presence, "throat", CreatureAudio(head, 60f));
                SetRef(presence, "breath", CreatureAudio(head, 20f));
                SetRef(presence, "far", CreatureAudio(head, 130f));
                HoundEyes(root, animator);
                var smile = root.AddComponent<HoundSmile>();
                SetRef(smile, "agent", agent);
                SetRef(smile, "animator", animator);
                var scare = root.AddComponent<HoundJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                return PrefabUtility.SaveAsPrefabAsset(root, HoundPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Los rincones se buscan sobre la navegación ya hecha y con el reparto puesto: lejos de puertas y de los sitios de la llave.</summary>
        private static void BuildHoundHome(NetworkConsole entry)
        {
            var prefab = BuildHoundPrefab();
            Physics.SyncTransforms();
            var keep = Object.FindObjectsByType<NetworkDoor>().Select(d => (at: d.DoorwayCenter, away: 3.3f))
                .Concat(Object.FindAnyObjectByType<ItemScatter>().Spots.Where(s => (s.AllowedRoles & MissionItemRole.CellKey) != 0).Select(s => (at: s.Position, away: 3.2f)))
                .Concat(Object.FindObjectsByType<HidingSpot>().Select(h => (at: h.ExitPosition, away: 2f)))
                .Where(k => k.at.y is > -1f and < 3f).ToArray();
            var lights = Object.FindObjectsByType<PoweredLights>().Where(l => l.name.StartsWith("Luz_Viv_")).ToArray();
            var dens = new List<Vector3>();
            var turns = new List<float>();
            var lamps = new List<Object>();
            foreach (var (name, area, count) in HoundRooms)
                for (int n = 0; n < count; n++)
                {
                    float best = float.NegativeInfinity;
                    Vector3 at = default;
                    float turn = 0f;
                    PoweredLights lamp = null;
                    for (float x = area.xMin + 0.5f; x < area.xMax - 0.4f; x += 0.4f)
                        for (float z = area.yMin + 0.5f; z < area.yMax - 0.4f; z += 0.4f)
                        {
                            if (!NavMesh.SamplePosition(V(x, 0f, z), out var hit, 0.2f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y) > 0.3f) continue;
                            Vector3 p = hit.position;
                            if (!area.Contains(new Vector2(p.x, p.z)) || HoundCell.Contains(new Vector2(p.x, p.z)) || Flat(p - HoundGuardPost) < 2f) continue;
                            if (keep.Any(k => Flat(k.at - p) < k.away) || dens.Any(d => Flat(d - p) < 5f)) continue;
                            int walls = 0;
                            float open = 0f, look = 0f;
                            for (int a = 0; a < 360; a += 30)
                            {
                                Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                                float free = Physics.Raycast(p + Vector3.up * 0.75f, way, out var wall, 12f, ~0, QueryTriggerInteraction.Ignore) ? wall.distance : 12f;
                                if (NavMesh.Raycast(p, p + way * 12f, out var edge, NavMesh.AllAreas)) free = Mathf.Min(free, edge.distance);
                                if (free < 1.1f) walls++;
                                if (free > open) { open = free; look = a; }
                            }
                            if (open < 5.5f || walls < 2) continue; // tiene que poder verse y saltar
                            var over = lights.OrderBy(l => Flat(l.transform.position - p)).First();
                            float score = Mathf.Min(walls, 6) * 1.5f + Flat(over.transform.position - p) * 0.5f;
                            if (score <= best) continue;
                            (best, at, turn, lamp) = (score, p, look, over);
                        }
                    if (float.IsNegativeInfinity(best)) { Debug.LogWarning($"[PrototypeAssetBuilder] Dogdi: sin rincón en {name}"); continue; }
                    dens.Add(at);
                    turns.Add(turn);
                    lamps.Add(lamp);
                    Debug.Log($"[PrototypeAssetBuilder] Dogdi: rincón en {name} {at} mira {turn}, lámpara {lamp.name}");
                }

            var go = new GameObject("Dogdi"); // no cuelga de Ala_Bioterio: esa se oculta de lejos y él no
            var points = Points(go.transform, "Rincon", dens.ToArray());
            for (int i = 0; i < points.Length; i++) ((Transform)points[i]).rotation = Quaternion.Euler(0f, turns[i], 0f);
            var home = go.AddComponent<HoundHome>();
            SetRef(home, "prefab", prefab);
            SetRef(home, "trigger", entry);
            SetArray(home, "dens", points);
            SetArray(home, "lamps", lamps.ToArray());
            SetRef(home, "cellDoor", Points(go.transform, "Reja", HoundCellAt + V(2.55f, 0f, 0f))[0]);
            SetRef(home, "guardPost", Points(go.transform, "Guardia", HoundGuardPost)[0]);
            SetRef(home, "padlock", GameObject.Find("Candado_CeldaDogdi").GetComponent<CellPadlock>());
            var so = new SerializedObject(home);
            so.FindProperty("territory").boundsValue = Between(VivX0 + 0.2f, VivX1 - 0.2f, VivZ0 + 0.2f, VivZ1 - 0.2f);
            so.FindProperty("cell").boundsValue = Between(HoundCellAt.x - 0.05f, 24f, HoundCellAt.z - 0.05f, VivZ1);
            so.ApplyModifiedPropertiesWithoutUndo();

            static Bounds Between(float x0, float x1, float z0, float z1) => new(V((x0 + x1) * 0.5f, 1.5f, (z0 + z1) * 0.5f), V(x1 - x0, 5f, z1 - z0));
        }
    }
}
