using System.Linq;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Decorados y objetos de las cinemáticas (ArtSource/Props/Cine): prefabs en Resources/Cine que <see cref="FilmProps"/> carga al empezar
    /// la película. Van aparte de las escenas para no tener que regenerar los mapas.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string CineFolder = "Assets/_Project/Resources/Cine", CineArt = "Assets/_Project/Art/Models/Cine/";

        [MenuItem("SOMETHING WAITS/Prototipo/Crear los decorados de las cinemáticas")]
        public static void BuildCine()
        {
            M.Build();
            M.BuildForest();
            EnsureFolder(CineFolder);
            labMeshes = MeshContainer(CineArt + "Cine_Mallas.asset");
            smokeColumn = null;
            var parts = BakedProps.Load("ArtSource/Props/Cine/salida/Cine.bin", labMeshes);
            var skin = BakedProps.Skin("Cine");

            Save("Mesa", root => LaidTable(root, parts, skin));
            Save("Sala", root => BrickRoom(root, parts, skin));
            Save("Radio", root => BakedProps.Put("Radio", root, parts["Radio"], skin, Vector3.zero, Quaternion.identity, isStatic: false));
            Save("Maletin", root =>
            {
                BakedProps.Put("Maletin", root, parts["Maletin"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
                var jar = new GameObject("Muestra").transform;
                jar.SetParent(root, false);
                jar.localPosition = V(0f, 0.045f, -0.02f);
                Jar(jar, parts, skin);
            });
            Save("Contador", Counter);
            Save("Huella", root =>
            {
                var m = new PropMesh();
                m.Panel(FootprintMaterial(), Vector3.zero, Vector3.up, new Vector2(0.27f, 0.27f));
                var go = m.Build("Huella", root, labMeshes, isStatic: false);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            });
            Save("Cartel", root =>
            {
                var m = new PropMesh();
                foreach (float s in new[] { -1f, 1f }) m.Cylinder(M.Logs, V(s * 0.95f, -0.3f, 0.06f), V(s * 0.95f, 2.35f, 0.06f), 0.07f, 12);
                WoodSign(m, "estacion", V(0f, 1.90f, 0f), Vector3.back, 2.3f);
                m.Build("Cartel", root, labMeshes, isStatic: false);
            });
            Save("Humo", root =>
            {
                var column = new GameObject("Columna_de_humo");
                column.transform.SetParent(root, false);
                column.AddComponent<MeshFilter>().sharedMesh = SmokeColumnMesh();
                var r = column.AddComponent<MeshRenderer>();
                r.sharedMaterial = M.SignalSmoke;
                (r.shadowCastingMode, r.receiveShadows, r.allowOcclusionWhenDynamic) = (ShadowCastingMode.Off, false, false);
            });
            CharacterModels.SaveNinaActress(CineFolder + "/VanesaNina.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[Cine] Decorados listos en " + CineFolder);
        }

        private static void Save(string name, System.Action<Transform> fill)
        {
            var root = new GameObject(name);
            fill(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, $"{CineFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static void Jar(Transform at, System.Collections.Generic.Dictionary<string, Mesh> parts, Material skin)
        {
            BakedProps.Put("Frasco", at, parts["Frasco"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            BakedProps.Put("Contenido", at, parts["Muestra"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            BakedProps.Put("Vidrio", at, parts["Vidrio"], BakedProps.Skin("Cine", file: "Cine_Vidrio", clear: 0.2f), Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
        }

        /// <summary>La mesa puesta: la silla de la cabecera («Silla_0») y seis sitios más, cada uno con su plato y su cuchara.</summary>
        private static void LaidTable(Transform root, System.Collections.Generic.Dictionary<string, Mesh> parts, Material skin)
        {
            BakedProps.Put("Mesa", root, parts["Mesa"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            for (int i = 0; i <= 6; i++)
            {
                // Cabecera y, a los lados, de dos en dos desde ella.
                float side = i % 2 == 1 ? 1f : -1f, along = -0.36f + 0.48f * ((i - 1) / 2);
                Vector3 chair = i == 0 ? V(-1.10f, 0f, 0f) : V(along, 0f, side * 0.66f), toTable = i == 0 ? Vector3.right : V(0f, 0f, -side);
                var seat = new GameObject("Sitio_" + i).transform;
                seat.SetParent(root, false);
                seat.localPosition = chair;
                seat.localRotation = Quaternion.LookRotation(toTable);
                // El asiento mira a −Z en el modelo. Ninguna silla queda recta del todo.
                BakedProps.Put("Silla", seat, parts["Silla"], skin, V(0f, 0.01f, 0f), Quaternion.Euler(0f, 180f + (i * 37 % 13 - 6) * 0.9f, 0f), isStatic: false);
                float reach = i == 0 ? 0.50f : 0.43f;
                BakedProps.Put("Plato", seat, parts["Plato"], skin, V(0f, 0.75f, reach), Quaternion.Euler(0f, i * 71f, 0f), isStatic: false);
                BakedProps.Put("Cuchara", seat, parts["Cuchara"], skin, V(0.17f, 0.752f, reach), Quaternion.Euler(0f, 180f + (i * 29 % 11 - 5) * 1.5f, 0f), isStatic: false);
            }
        }

        /// <summary>La habitación de la Instalación 04: ladrillo por los cuatro lados y ninguna puerta (Docs/design/LORE.md).</summary>
        private static void BrickRoom(Transform root, System.Collections.Generic.Dictionary<string, Mesh> parts, Material skin)
        {
            const float w = 5.4f, d = 4.2f, h = 2.9f;
            var brick = M.Asset("Ladrillo_Cine", "Universal Render Pipeline/Lit");
            brick.SetTexture("_BaseMap", BakedProps.Map(CineArt + "Ladrillo_color.png", true));
            brick.SetTextureScale("_BaseMap", Vector2.one / 1.6f);
            brick.SetColor("_BaseColor", new Color(0.86f, 0.80f, 0.76f));
            brick.SetTexture("_BumpMap", BakedProps.Map(CineArt + "Ladrillo_normal.png", false, normal: true));
            var mask = BakedProps.Map(CineArt + "Ladrillo_mask.png", false);
            brick.SetTexture("_MetallicGlossMap", mask);
            brick.SetTexture("_OcclusionMap", mask);
            brick.SetFloat("_Smoothness", 1f);
            foreach (string k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) brick.EnableKeyword(k);
            EditorUtility.SetDirty(brick);

            var m = new PropMesh();
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(brick, V(s * (w * 0.5f + 0.1f), h * 0.5f, 0f), V(0.2f, h, d + 0.4f), 0f);
                m.Box(brick, V(0f, h * 0.5f, s * (d * 0.5f + 0.1f)), V(w, h, 0.2f), 0f);
            }
            m.Box(M.FloorConcrete, V(0f, -0.06f, 0f), V(w, 0.12f, d), 0f);
            m.Box(M.WallConcrete, V(0f, h + 0.06f, 0f), V(w, 0.12f, d), 0f);
            m.Build("Paredes", root, labMeshes, isStatic: false);

            var table = new GameObject("Mesa").transform;
            table.SetParent(root, false);
            LaidTable(table, parts, skin);

            // La lámpara cuelga del techo y se mece desde arriba.
            var lamp = new GameObject("Lampara").transform;
            lamp.SetParent(root, false);
            lamp.localPosition = V(-0.35f, h, 0f);
            var drop = new GameObject("Pantalla").transform;
            drop.SetParent(lamp, false);
            drop.localPosition = V(0f, -1.20f, 0f);
            BakedProps.Put("Lampara", drop, parts["Lampara"], skin, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            BakedProps.Put("Bombilla", drop, parts["Bombilla"], M.GlowAmber, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            var cone = PointLight(drop, V(0f, -0.06f, 0f), new Color(1f, 0.70f, 0.38f), 26f, 7f);
            cone.name = "Luz";
            (cone.type, cone.spotAngle, cone.innerSpotAngle, cone.shadows) = (LightType.Spot, 128f, 70f, LightShadows.Soft);
            cone.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            PointLight(drop, V(0f, -0.16f, 0f), new Color(1f, 0.66f, 0.36f), 0.9f, 5f).name = "Luz_Rebote";
        }

        /// <summary>Cuántos van en la cabina: una cifra de siete trazos que se enciende desde <see cref="FilmCounter"/>. Mira a +Z.</summary>
        private static void Counter(Transform root)
        {
            var label = M.Asset("Rotulo_Personas", "Universal Render Pipeline/Lit");
            label.SetTexture("_BaseMap", BakedProps.Map(CineArt + "Rotulo_personas.png", true));
            label.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(label);
            var m = new PropMesh();
            m.Box(M.MetalDark, V(0f, 0f, -0.03f), V(0.40f, 0.36f, 0.06f), 0.012f);
            var off = M.Asset("Contador_Apagado", "Universal Render Pipeline/Unlit"); // sin luz propia ni reflejos: la cifra tiene que leerse
            off.SetColor("_BaseColor", new Color(0.012f, 0.004f, 0.004f));
            EditorUtility.SetDirty(off);
            var lit = M.Asset("Contador_Cifra", "Universal Render Pipeline/Unlit");
            lit.SetColor("_BaseColor", new Color(5.2f, 0.62f, 0.30f));
            EditorUtility.SetDirty(lit);
            m.Box(off, V(0f, 0.035f, 0.002f), V(0.34f, 0.235f, 0.006f), 0f);
            m.Panel(label, V(0f, -0.125f, 0.0015f), Vector3.forward, new Vector2(0.34f, 0.064f));
            foreach (float x in new[] { -0.18f, 0.18f }) foreach (float y in new[] { -0.16f, 0.16f }) m.Cylinder(M.MetalBare, V(x, y, 0f), V(x, y, 0.006f), 0.008f, 10);
            m.Build("Caja", root, labMeshes, isStatic: false);
            const float w = 0.088f, t = 0.019f, cy = 0.035f, hh = 0.046f;
            var bars = new (Vector3 at, Vector3 size)[]
            {
                (V(0f, hh * 2f, 0f), V(w, t, 0.004f)), (V(-w * 0.5f - 0.004f, hh, 0f), V(t, hh * 2f - t, 0.004f)), (V(-w * 0.5f - 0.004f, -hh, 0f), V(t, hh * 2f - t, 0.004f)),
                (V(0f, -hh * 2f, 0f), V(w, t, 0.004f)), (V(w * 0.5f + 0.004f, -hh, 0f), V(t, hh * 2f - t, 0.004f)), (V(w * 0.5f + 0.004f, hh, 0f), V(t, hh * 2f - t, 0.004f)), (V(0f, 0f, 0f), V(w, t, 0.004f)),
            };
            for (int i = 0; i < bars.Length; i++) // visto de frente, +X queda a la izquierda
            {
                var bar = new PropMesh();
                bar.Box(lit, Vector3.zero, bars[i].size, 0f);
                var go = bar.Build("Trazo_" + i, root, labMeshes, bars[i].at + V(0f, cy, 0.008f), isStatic: false);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            PointLight(root, V(0f, -0.12f, 0.34f), new Color(1f, 0.16f, 0.08f), 0.16f, 1.6f).name = "Luz";
        }

        /// <summary>Pisada descalza de polvo de ladrillo: clara sobre el suelo mojado, sin brillo.</summary>
        private static Material FootprintMaterial()
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(CineArt + "Huella_descalza.png");
            if (!i.alphaIsTransparency) { i.alphaIsTransparency = true; i.SaveAndReimport(); }
            var mat = M.Asset("Huella_Cine", "Universal Render Pipeline/Lit");
            mat.CopyPropertiesFromMaterial(M.DecalSmear);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CineArt + "Huella_descalza.png"));
            mat.SetTexture("_BumpMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.SetColor("_BaseColor", new Color(0.78f, 0.34f, 0.23f, 1f));
            mat.SetFloat("_Smoothness", 0.05f);
            mat.SetFloat("_Cull", (float)CullMode.Off); // el pie derecho es el izquierdo del revés
            mat.renderQueue = (int)RenderQueue.Transparent - 40;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
