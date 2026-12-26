using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Icono del ejecutable (usuario, 2026-12-26: «una imagen del juego»): el Rastreador de frente, fotografiado en el pasillo del laboratorio.
    /// De 48 px para abajo se usa un recorte más cerrado: a ese tamaño solo se leen los ojos. Batch: -executeMethod ...GameIcon.Install
    /// </summary>
    public static class GameIcon
    {
        private const string Folder = "Assets/_Project/Art/Textures/Icono/";

        [MenuItem("SOMETHING WAITS/Poner el icono del juego", priority = 22)]
        public static void Install()
        {
            Texture2D big = Load("icono_grande", 1024), small = Load("icono_pequeno", 256);
            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, sizes.Select(s => s > 48 ? big : small).ToArray(), IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { big }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GameIcon] Icono puesto en {sizes.Length} tamaños: {string.Join(", ", sizes)}");
        }

        private static Texture2D Load(string name, int size)
        {
            string path = Folder + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.GUI;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
