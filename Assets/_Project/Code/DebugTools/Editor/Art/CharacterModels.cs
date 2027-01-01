using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Los seis personajes hechos en Blender (Docs/CHARACTER_3D_PIPELINE.md): importa sus FBX y texturas, crea los materiales
    /// y los pone en Player.prefab sobre los 17 huesos de siempre. No toca movimiento, animador, manos ni red.
    /// </summary>
    internal static partial class CharacterModels
    {
        public const string Folder = "Assets/_Project/Art/Characters";

        [MenuItem("SOMETHING WAITS/Prototipo/Poner los personajes en el jugador")]
        public static void Install()
        {
            var root = PrefabUtility.LoadPrefabContents(PrototypeAssetBuilder.PlayerPrefabPath);
            try
            {
                PrototypeAssetBuilder.BuildCards();
                PrototypeAssetBuilder.BuildBattery();
                PrototypeAssetBuilder.HoldLikeInRealLife();
                PrototypeAssetBuilder.HoldCellKey(AssetDatabase.LoadAssetAtPath<SomethingWaits.Inventory.ItemDefinition>("Assets/_Project/Data/Items/Item_LlaveCelda.asset"));
                // La tarjeta que iba pegada al pecho: ahora la lleva en la mano (HeldItemVisuals).
                foreach (var old in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Model_Llave", StringComparison.Ordinal) && t.parent.name == nameof(CharacterBone.Chest)).ToArray()) Object.DestroyImmediate(old.gameObject);
                Dress(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrototypeAssetBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Personajes] Los seis están en Player.prefab");
        }

        /// <summary>Quita los cuerpos anteriores del jugador (sus mallas siguen en Character.asset) y pone los seis nuevos.</summary>
        public static void Dress(GameObject root)
        {
            var character = root.transform.Find("Character");
            var logic = Enum.GetNames(typeof(CharacterBone)).Select(n => character.GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray();
            foreach (Transform old in character.Cast<Transform>().ToArray())
                if (old.name is "Tecnico" or "Tecnica" || old.name.StartsWith("Look_", StringComparison.Ordinal)) Object.DestroyImmediate(old.gameObject);

            PrototypeAssetBuilder.DressTorch(root);
            var looks = new List<Object>();
            var bodies = new List<Object>();
            var accents = new List<Object>();
            var hands = new List<(Mesh mesh, Material[] materials)>();
            var own = new List<PlayerAppearance.ItemHand>();
            var capsules = new List<(Mesh mesh, Material[] materials)>();
            foreach (PlayerLook look in Enum.GetValues(typeof(PlayerLook)))
            {
                var s = BuildLook(look.ToString(), character, logic);
                own.AddRange(Grips(look.ToString(), look, s, hands));
                s.Capsule = CapsuleOf(look.ToString(), s);
                capsules.Add(CapsuleArms(look.ToString(), s));
                s.gameObject.SetActive(look == 0);
                looks.Add(s);
                foreach (var r in s.GetComponentsInChildren<SkinnedMeshRenderer>(true)) (r.name == "Accent" ? accents : bodies).Add(r);
            }
            var appearance = root.GetComponent<PlayerAppearance>();
            Set(appearance, "looks", looks);
            SetHands(appearance, root, hands);
            SetCapsuleArms(root, capsules);
            TorchShadow(root.GetComponent<PlayerFlashlight>().Beam);
            appearance.SetItemHands(own.ToArray());
            EditorUtility.SetDirty(appearance);
            Set(root.GetComponent<PlayerIdentity>(), "tintedRenderers", accents);
            Set(root.GetComponent<PlayerCameraRig>(), "hideForOwner", bodies.Concat(accents));
        }

        private static void Set(Object target, string field, IEnumerable<Object> values)
        {
            var so = new SerializedObject(target);
            var list = so.FindProperty(field) ?? throw new InvalidOperationException($"Falta el campo {field} en {target.GetType().Name}");
            var all = values.ToArray();
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- importación ----------

        private static GameObject Model(string name)
        {
            string path = $"{Folder}/{name}/CH_{name}.fbx";
            var i = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new InvalidOperationException("Falta " + path);
            if (i.materialImportMode != ModelImporterMaterialImportMode.None || !i.bakeAxisConversion || !i.isReadable || !i.importBlendShapes)
            {
                i.globalScale = 1f;
                i.useFileUnits = true;
                i.bakeAxisConversion = true;
                i.importCameras = i.importLights = i.addCollider = false;
                i.importBlendShapes = true; // ojos y párpados, solo en el modelo detallado
                i.importBlendShapeNormals = ModelImporterNormals.None;
                i.importNormals = ModelImporterNormals.Import;
                i.importTangents = ModelImporterTangents.CalculateMikk;
                i.isReadable = true; // las pruebas revisan la malla
                i.animationType = ModelImporterAnimationType.Generic;
                i.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                i.optimizeGameObjects = false;
                i.optimizeBones = false;
                i.importAnimation = false;
                i.materialImportMode = ModelImporterMaterialImportMode.None;
                i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static Texture2D Texture(string name, string zone, string map)
        {
            string path = $"{Folder}/{name}/T_{name}_{zone}_{map}.png";
            var i = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidOperationException("Falta " + path);
            var type = map == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool cut = zone == "Pelo", color = map == "BaseColor";
            if (i.textureType != type || i.sRGBTexture != color && type == TextureImporterType.Default || i.textureCompression != TextureImporterCompression.CompressedHQ || i.mipMapsPreserveCoverage != cut)
            {
                i.textureType = type;
                if (type == TextureImporterType.Default) i.sRGBTexture = color;
                i.maxTextureSize = 2048;
                i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.anisoLevel = 4;
                i.streamingMipmaps = true;
                i.alphaIsTransparency = false;
                i.mipMapsPreserveCoverage = cut;
                if (cut) i.alphaTestReferenceValue = 0.4f;
                i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Asset(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Zone(string name, string zone)
        {
            var m = Asset($"{Folder}/{name}/M_{name}_{zone}.mat");
            m.SetTexture("_BaseMap", Texture(name, zone, "BaseColor"));
            m.SetColor("_BaseColor", Color.white);
            if (zone == "Pelo")
            {
                m.shader = Shader.Find("SOMETHING WAITS/Character Hair");
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Shine", 0.5f);
                m.SetFloat("_Cutoff", 0.4f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
                m.doubleSidedGI = true;
                return m;
            }
            m.SetFloat("_Cull", (float)CullMode.Off); // cuellos, mangas, faldones y botas se ven también por dentro
            m.doubleSidedGI = true;
            var mask = Texture(name, zone, "Mask"); // R metal, G sombra de contacto, A brillo
            m.SetTexture("_BumpMap", Texture(name, zone, "Normal"));
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetTexture("_OcclusionMap", mask);
            m.SetFloat("_Smoothness", 0.85f);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
            return m;
        }

        /// <summary>Tela de la banda con el color del jugador: apagada y sin brillo, para que no lo delate a oscuras.</summary>
        private static Material Band()
        {
            var m = Asset(Folder + "/M_ColorJugador.mat");
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Lab/fabric_normal.png"));
            m.SetTextureScale("_BaseMap", Vector2.one * 4f);
            m.SetFloat("_BumpScale", 0.35f);
            m.EnableKeyword("_NORMALMAP");
            return m;
        }

        // ---------- montaje ----------

        private static CharacterSkeleton BuildLook(string name, Transform character, Transform[] logic)
        {
            var root = new GameObject("Look_" + name);
            root.transform.SetParent(character, false);
            var model = Object.Instantiate(Model(name), root.transform, false);
            model.name = "Modelo";
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var g in model.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(g); // Unity crea uno solo por los nombres «_LOD0»

            var all = root.GetComponentsInChildren<Transform>(true);
            Transform Bone(string n) => all.First(t => t.name == "SW_" + n);
            var s = root.AddComponent<CharacterSkeleton>();
            s.Logic = logic;
            s.Real = Enum.GetNames(typeof(CharacterBone)).Select(Bone).ToArray();
            s.Fingers = Fingers(s, Bone);

            // Los brazos, en la dirección de reposo del esqueleto del juego.
            var rest = CharacterFactory.RestPose(false);
            foreach (int u in new[] { (int)CharacterBone.LeftUpperArm, (int)CharacterBone.RightUpperArm })
                for (int i = u; i < u + 2; i++)
                    s.Real[i].rotation = Quaternion.FromToRotation(s.Real[i + 1].position - s.Real[i].position, root.transform.TransformDirection(rest[i + 1] - rest[i])) * s.Real[i].rotation;
            s.RestPose = s.Real.Select(t => root.transform.InverseTransformPoint(t.position)).ToArray();
            s.Offset = s.Real.Select(t => Quaternion.Inverse(root.transform.rotation) * t.rotation).ToArray();

            string motions = $"{Folder}/{name}/Movimientos_{name}.bytes";
            AssetDatabase.ImportAsset(motions, ImportAssetOptions.ForceSynchronousImport);
            s.Motion = AssetDatabase.LoadAssetAtPath<TextAsset>(motions);
            if (s.Motion == null) throw new InvalidOperationException("Faltan los movimientos: " + motions);
            s.Toes = new[] { Bone("LeftToes"), Bone("RightToes") };
            s.ToeRest = new[] { Quaternion.Inverse(Bone("LeftFoot").rotation) * Bone("LeftToes").rotation, Quaternion.Inverse(Bone("RightFoot").rotation) * Bone("RightToes").rotation };

            s.Gears = Gears(name, s, root.transform);
            root.AddComponent<CharacterFace>();
            var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in skins)
            {
                bool accent = r.name == "Accent";
                r.sharedMaterials = accent ? new[] { Band() } : Materials(name, r.sharedMesh, near: r.name != "Body_LOD2");
                r.shadowCastingMode = accent ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.updateWhenOffscreen = false;
                r.rootBone = s.Real[0];
                r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.3f); // desde la cadera cabe cualquier postura, también tumbado
            }
            if (name == nameof(PlayerLook.Vigia)) CharacterHairRig.Build(name, root.transform, s, skins.OrderBy(r => r.name).ToArray(), $"{Folder}/{name}/CH_{name}_Melena.asset");
            var band = skins.First(r => r.name == "Accent");
            var group = root.AddComponent<LODGroup>();
            float[] at = { 0.32f, 0.143f, 0.004f };
            group.SetLODs(skins.Where(r => r != band).OrderBy(r => r.name).Select((r, i) => new LOD(at[i], new Renderer[] { r, band })).ToArray());
            group.localReferencePoint = new Vector3(0f, 0.9f, 0f);
            group.size = 1.8f;
            Debug.Log($"[Personajes] {name}: huesos {all.Count(t => t.name.StartsWith("SW_"))}, escala {s.Real[0].lossyScale.x:0.000}, giro {Quaternion.Angle(model.transform.localRotation, Quaternion.identity):0.0}, " +
                      $"mano izquierda x {s.RestPose[7].x:0.000}, puntas z {root.transform.InverseTransformPoint(Bone("LeftToes").position).z - s.RestPose[13].z:0.000}, tobillo {s.RestPose[13].y:0.000}, cabeza {s.RestPose[4].y:0.000}, " +
                      string.Join(", ", skins.Select(r => $"{r.name} {r.sharedMesh.triangles.Length / 3} ({r.sharedMesh.subMeshCount})")));
            return s;
        }

        /// <summary>
        /// El equipo rígido de los costados: trozos sueltos de la malla que siguen enteros a la cadera o a un muslo.
        /// Se mide con la pose de reposo, en los ejes del cuerpo.
        /// </summary>
        private static CharacterSkeleton.Gear[] Gears(string name, CharacterSkeleton s, Transform root)
        {
            var skin = s.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body_LOD0");
            var mesh = skin.sharedMesh;
            var p = mesh.vertices;
            var w = mesh.boneWeights;
            var bind = mesh.bindposes;
            var parent = Enumerable.Range(0, p.Length).ToArray();
            int Top(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            var first = new Dictionary<Vector3Int, int>(); // las costuras repiten vértices en el mismo sitio
            for (int i = 0; i < p.Length; i++)
            {
                var key = Vector3Int.RoundToInt(bind[w[i].boneIndex0].MultiplyPoint3x4(p[i]) * skin.bones[w[i].boneIndex0].lossyScale.x * 20000f);
                if (first.TryGetValue(key, out int other)) parent[Top(i)] = Top(other); else first[key] = i;
            }
            var tris = mesh.triangles;
            for (int i = 0; i < tris.Length; i += 3) { parent[Top(tris[i])] = Top(tris[i + 1]); parent[Top(tris[i + 1])] = Top(tris[i + 2]); }
            var bones = new[] { CharacterBone.Hips, CharacterBone.LeftUpperLeg, CharacterBone.RightUpperLeg }.Select(b => s.Real[(int)b]).ToArray();
            var gears = new List<CharacterSkeleton.Gear>();
            foreach (var part in Enumerable.Range(0, p.Length).GroupBy(Top))
            {
                var bone = skin.bones[w[part.First()].boneIndex0];
                if (!bones.Contains(bone) || part.Any(v => w[v].weight0 < 0.98f || skin.bones[w[v].boneIndex0] != bone)) continue;
                var local = part.Select(v => bind[w[v].boneIndex0].MultiplyPoint3x4(p[v])).ToArray();
                var box = new Bounds(root.InverseTransformPoint(bone.TransformPoint(local[0])), Vector3.zero);
                foreach (var q in local) box.Encapsulate(root.InverseTransformPoint(bone.TransformPoint(q)));
                if (box.size.x > 0.20f || box.size.magnitude < 0.07f || Mathf.Abs(box.center.x) < 0.11f) continue; // cinturones, hebillas y costuras
                gears.Add(new CharacterSkeleton.Gear { Bone = bone, Center = bone.InverseTransformPoint(root.TransformPoint(box.center)), Half = box.extents, Turn = Quaternion.Inverse(bone.rotation) * root.rotation });
                Debug.Log($"[Equipo] {name} {bone.name}: centro {box.center.ToString("0.000")}, tamaño {box.size.ToString("0.000")}");
            }
            return gears.ToArray();
        }

        /// <summary>
        /// Mismo orden que al exportar: ropa, cabeza y, si lo lleva, pelo suelto. De cerca, además, los ojos, las cejas y las gafas:
        /// se ven igual que la cabeza pero no dan sombra (con la linterna oscurecían toda la cuenca del ojo).
        /// </summary>
        private static Material[] Materials(string name, Mesh mesh, bool near)
        {
            int count = mesh.subMeshCount;
            bool hair = count > (near ? 4 : 2); // de cerca hay dos trozos más: ojos y manos
            var zones = new List<string> { "Ropa", "Cabeza" };
            if (hair) zones.Add("Pelo");
            if (near) zones.Add("Manos");
            var all = zones.Select(z => Zone(name, z)).ToList();
            if (!near) return all.ToArray();
            string path = $"{Folder}/{name}/M_{name}_Ojos.mat";
            var eyes = Asset(path);
            eyes.shader = Shader.Find("SOMETHING WAITS/Character Eyes");
            eyes.CopyPropertiesFromMaterial(all[1]);
            // Unity ordena los trozos por su primera cara, no por el orden de Blender: los ojos son siempre el más pequeño.
            all.Insert(Enumerable.Range(0, count).OrderBy(i => mesh.GetIndexCount(i)).First(), eyes);
            return all.ToArray();
        }

        /// <summary>Ejes de los dedos, para la mano relajada y cerrada, y orientación de la palma.</summary>
        private static CharacterSkeleton.Finger[] Fingers(CharacterSkeleton s, Func<string, Transform> bone)
        {
            var fingers = new List<CharacterSkeleton.Finger>();
            for (int h = 0; h < 2; h++)
            {
                string side = h == 0 ? "Left" : "Right";
                var hand = bone(side + "Hand");
                Vector3 knuckle = (bone(side + "Fingers1").position + bone(side + "Ring1").position) * 0.5f;
                Vector3 along = (knuckle - hand.position).normalized;
                Vector3 toThumb = Vector3.ProjectOnPlane(bone(side + "Index1").position - knuckle, along).normalized;
                Vector3 palm = Vector3.Cross(along, toThumb).normalized;
                if (palm.y > 0f) palm = -palm;
                s.PalmNormal[h] = Quaternion.Inverse(hand.rotation) * palm;
                s.FingerDirection[h] = Quaternion.Inverse(hand.rotation) * along;
                foreach (string f in new[] { "Thumb", "Index", "Fingers", "Ring", "Pinky" })
                    for (int j = 1; j <= 3; j++)
                    {
                        var b = bone(side + f + j);
                        bool thumb = f == "Thumb";
                        Vector3 pointing = (bone(side + f + 3).position - bone(side + f + 1).position).normalized; // cada dedo dobla en su propia dirección
                        Vector3 axis = Vector3.Cross(pointing, thumb ? (palm - toThumb * 0.9f).normalized : palm).normalized;
                        fingers.Add(new CharacterSkeleton.Finger
                        {
                            Bone = b, Rest = b.localRotation, Axis = Quaternion.Inverse(b.rotation) * axis,
                            Relaxed = thumb ? 6f : f == "Index" ? 11f : f == "Fingers" ? 15f : f == "Ring" ? 18f : 21f, // en reposo, del índice al meñique cada vez más doblados
                            Closed = thumb ? 34f : j == 1 ? 58f : 64f, Right = h == 1,
                        });
                    }
            }
            return fingers.ToArray();
        }
    }
}
