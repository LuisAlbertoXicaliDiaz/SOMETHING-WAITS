using SomethingWaits.Inventory;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Tarjetas de acceso y credencial: modeladas en Blender (ArtSource/Props/Tarjetas), a tamaño de carné (usuario, 2026-12-31).</summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>En el suelo van mayores, como el resto de objetos pequeños: si no, no se ven encima de un mueble.</summary>
        private const float CardOnFloor = 1.7f;
        /// <summary>En la mano. El mismo valor que HELD en agarre_tarjeta.py: los dedos están posados sobre una tarjeta de este tamaño.</summary>
        internal const float CardInHand = 1.12f;
        /// <summary>De cara a quien la lleva y algo echada hacia atrás.</summary>
        private static readonly Quaternion CardFaces = Quaternion.Euler(0f, -20f, 3f) * Quaternion.Euler(-70f, 0f, 0f);

        private static readonly (string item, string part, float yaw)[] Cards =
        {
            ("Llave", "TarjetaRoja", -20f), ("TarjetaNegra", "TarjetaNegra", 20f), ("Credencial", "Credencial", -15f),
            ("TarjetaAzul", "TarjetaAzul", 25f), ("TarjetaVerde", "TarjetaVerde", -30f), ("TarjetaAmarilla", "TarjetaAmarilla", 10f),
        };

        private static ItemDefinition ItemNamed(string name) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemFolder}/Item_{name}.asset");

        /// <summary>Rehace los seis modelos en su sitio (los mismos prefabs: no hay que regenerar las escenas) y cómo van en la mano.</summary>
        internal static void BuildCards()
        {
            var meshes = MeshContainer("Assets/_Project/Art/Models/Tarjetas.asset");
            var parts = BakedProps.Load("ArtSource/Props/Tarjetas/salida/Tarjetas.bin", meshes);
            foreach (var (name, part, yaw) in Cards)
            {
                var root = new GameObject("Model_" + name);
                float lift = -parts[part].bounds.min.y * CardOnFloor + 0.001f;
                BakedProps.Put(part, root.transform, parts[part], BakedProps.Skin(part), new Vector3(0f, lift, 0f), Quaternion.Euler(0f, yaw, 0f), isStatic: false).transform.localScale = Vector3.one * CardOnFloor;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/Model_{name}.prefab");
                Object.DestroyImmediate(root);
                SetRef(ItemNamed(name), "model", saved);
                if (AssetImporter.GetAtPath($"Assets/_Project/Resources/UI/Tarjetas/{part}.png") is TextureImporter icon && icon.maxTextureSize != 128)
                {
                    icon.alphaIsTransparency = true;
                    // Como los iconos dibujados por código: 128 px, sin comprimir y legibles. La prueba de iconos los exporta.
                    icon.isReadable = true;
                    icon.maxTextureSize = 128;
                    icon.textureCompression = TextureImporterCompression.Uncompressed;
                    icon.wrapMode = TextureWrapMode.Clamp;
                    icon.SaveAndReimport();
                }
            }
            AssetDatabase.SaveAssetIfDirty(meshes);
            HoldCards();
        }

        /// <summary>Las tarjetas y la nota, de cara a quien las lleva. Los dedos los trae Blender (CharacterModels.Grips).</summary>
        private static void HoldCards()
        {
            foreach (var (name, _, _) in Cards) Hold(ItemNamed(name), CardInHand / CardOnFloor);
            Hold(ItemNamed("NotaCodigo"), 0.8f);

            static void Hold(ItemDefinition item, float scale)
            {
                var card = item.Model.GetComponentInChildren<MeshFilter>().transform;
                var turn = CardFaces * Quaternion.Inverse(card.localRotation);
                SetHeld(item, new Vector3(0f, 0.03f, 0.055f) - turn * card.localPosition * scale, turn.eulerAngles, scale);
                // La acerca al lector. Si cambia el sitio, compensarlo en CharacterModels.CardLift: el cuerpo la lleva donde ya está.
                SetHand(item, new Vector3(0.02f, 0.065f, -0.155f), Vector3.zero, new Vector3(24f, 0f, 0f));
                var so = new SerializedObject(item);
                so.FindProperty("readInHand").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
