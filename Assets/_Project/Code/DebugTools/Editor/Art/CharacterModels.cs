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
    internal static class CharacterModels
    {
        public const string Folder = "Assets/_Project/Art/Characters";

        /// <summary>Color de la mano y de la manga en primera persona, en el orden de <see cref="PlayerLook"/>.</summary>
        private static readonly (Color hand, Color sleeve)[] Arms =
        {
            (Rgb(92, 78, 66), Rgb(196, 146, 42)),    // Técnico: guante de cuero y mono amarillo
            (Rgb(204, 156, 134), Rgb(204, 156, 134)), // Médica: manga corta, brazo descubierto
            (Rgb(186, 142, 120), Rgb(176, 172, 160)), // Investigador: bata
            (Rgb(66, 66, 62), Rgb(122, 123, 121)),    // Explorador
            (Rgb(62, 64, 66), Rgb(172, 170, 160)),    // Comunicadora
            (Rgb(48, 47, 47), Rgb(192, 144, 118)),    // Logística: remangado
        };

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        [MenuItem("SOMETHING WAITS/Prototipo/Poner los seis personajes en el jugador")]
        public static void Install()
        {
            var root = PrefabUtility.LoadPrefabContents(PrototypeAssetBuilder.PlayerPrefabPath);
            try
            {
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

            var looks = new List<Object>();
            var bodies = new List<Object>();
            var accents = new List<Object>();
            var armMaterials = new List<Object>();
            foreach (PlayerLook look in Enum.GetValues(typeof(PlayerLook)))
            {
                var s = BuildLook(look.ToString(), character, logic);
                s.gameObject.SetActive(look == 0);
                looks.Add(s);
                foreach (var r in s.GetComponentsInChildren<SkinnedMeshRenderer>(true)) (r.name == "Accent" ? accents : bodies).Add(r);
                armMaterials.Add(Arm(look + "_Mano", Arms[(int)look].hand, 0.3f));
                armMaterials.Add(Arm(look + "_Manga", Arms[(int)look].sleeve, 0.15f));
            }
            var appearance = root.GetComponent<PlayerAppearance>();
            Set(appearance, "looks", looks);
            Set(appearance, "arms", root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("FirstPersonArm", StringComparison.Ordinal)));
            Set(appearance, "armMaterials", armMaterials);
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
            if (i.materialImportMode != ModelImporterMaterialImportMode.None || !i.bakeAxisConversion || !i.isReadable)
            {
                i.globalScale = 1f;
                i.useFileUnits = true;
                i.bakeAxisConversion = true;
                i.importCameras = i.importLights = i.importBlendShapes = i.addCollider = false;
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
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetFloat("_Smoothness", 0.32f);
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

        private static Material Arm(string name, Color color, float smoothness)
        {
            string folder = Folder + "/PrimeraPersona";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Folder, "PrimeraPersona");
            var m = Asset($"{folder}/M_FP_{name}.mat");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            if (name.EndsWith("_Manga", StringComparison.Ordinal) && !(name.StartsWith("Medico") || name.StartsWith("Logistica"))) // la piel va lisa
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Lab/fabric_normal.png"));
                m.SetTextureScale("_BaseMap", Vector2.one * 5f); // la escala del color manda también en el relieve
                m.SetFloat("_BumpScale", 0.4f);
                m.EnableKeyword("_NORMALMAP");
            }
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

            var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in skins)
            {
                bool accent = r.name == "Accent";
                r.sharedMaterials = accent ? new[] { Band() } : Materials(name, r.sharedMesh.subMeshCount);
                r.shadowCastingMode = accent ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.updateWhenOffscreen = false;
                r.rootBone = s.Real[0];
                r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.3f); // desde la cadera cabe cualquier postura, también tumbado
            }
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

        /// <summary>Mismo orden que al exportar: ropa, cabeza y, si lo lleva, pelo suelto.</summary>
        private static Material[] Materials(string name, int count) =>
            new[] { "Ropa", "Cabeza", "Pelo" }.Take(count).Select(z => Zone(name, z)).ToArray();

        /// <summary>Ejes de los dedos, para la mano relajada y cerrada, y orientación de la palma.</summary>
        private static CharacterSkeleton.Finger[] Fingers(CharacterSkeleton s, Func<string, Transform> bone)
        {
            var fingers = new List<CharacterSkeleton.Finger>();
            for (int h = 0; h < 2; h++)
            {
                string side = h == 0 ? "Left" : "Right";
                var hand = bone(side + "Hand");
                Vector3 knuckle = bone(side + "Fingers1").position;
                Vector3 along = (knuckle - hand.position).normalized;
                Vector3 toThumb = Vector3.ProjectOnPlane(bone(side + "Index1").position - knuckle, along).normalized;
                Vector3 palm = Vector3.Cross(along, toThumb).normalized;
                if (palm.y > 0f) palm = -palm;
                s.PalmNormal[h] = Quaternion.Inverse(hand.rotation) * palm;
                s.FingerDirection[h] = Quaternion.Inverse(hand.rotation) * along;
                foreach (string f in new[] { "Thumb", "Index", "Fingers" })
                    for (int j = 1; j <= 3; j++)
                    {
                        var b = bone(side + f + j);
                        bool thumb = f == "Thumb";
                        Vector3 pointing = thumb ? (bone(side + "Thumb3").position - bone(side + "Thumb1").position).normalized : along;
                        Vector3 axis = Vector3.Cross(pointing, thumb ? (palm - toThumb * 0.9f).normalized : palm).normalized;
                        fingers.Add(new CharacterSkeleton.Finger
                        {
                            Bone = b, Rest = b.localRotation, Axis = Quaternion.Inverse(b.rotation) * axis,
                            Relaxed = thumb ? 6f : 14f, Closed = thumb ? 34f : j == 1 ? 58f : 64f, Right = h == 1,
                        });
                    }
            }
            return fingers.ToArray();
        }
    }
}
