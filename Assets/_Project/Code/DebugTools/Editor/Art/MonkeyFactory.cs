using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Mono de cuerda con platillos, sentado, como los de los años 60 (usuario, 2026-12-24): se modela en Blender (ArtSource/Props/Mono/mono.py)
    /// y aquí solo se carga, en cinco partes con el origen en su articulación. Mira hacia +Z, apoya en y = 0 y mide 23 cm.
    /// </summary>
    internal static class MonkeyFactory
    {
        public enum Part { Body, Head, ArmLeft, ArmRight, Key }

        // Las mismas que JO en mono.py, con los ejes de Unity.
        public static readonly Vector3 Neck = new(0f, 0.122f, 0.002f);
        public static readonly Vector3 ShoulderLeft = new(-0.047f, 0.104f, 0f);
        public static readonly Vector3 ShoulderRight = new(0.047f, 0.104f, 0f);
        public static readonly Vector3 KeyRoot = new(0f, 0.066f, -0.040f);
        /// <summary>Cuánto se cierran los brazos desde el modelo hasta que los platillos se tocan (grados).</summary>
        public const float Shut = 6f;
        /// <summary>Apertura de los brazos cuando no toca (grados).</summary>
        public const float RestOpen = 14f;

        private const string Source = "ArtSource/Props/Mono/salida/Mono.bin";
        private const string Folder = "Assets/_Project/Art/Models/Mono/";

        public static Dictionary<Part, Mesh> Load()
        {
            using var r = new BinaryReader(File.OpenRead(Source));
            var made = new Dictionary<Part, Mesh>();
            for (int k = r.ReadInt32(); k > 0; k--)
            {
                var part = Enum.Parse<Part>(Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())));
                int n = r.ReadInt32(), t = r.ReadInt32();
                Vector3[] V3() { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
                var mesh = new Mesh { name = "Mono_" + part, indexFormat = Format(n), vertices = V3(), normals = V3() };
                var uv = new Vector2[n];
                for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                mesh.uv = uv;
                var tri = new int[t * 3];
                for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
                mesh.triangles = tri;
                made[part] = Finish(mesh);
            }
            return made;
        }

        /// <summary>Todo en una pieza, para el suelo y la mano, con los platillos a medio abrir.</summary>
        public static Mesh Whole(Dictionary<Part, Mesh> parts)
        {
            CombineInstance At(Part p, Vector3 at, float yaw = 0f) => new() { mesh = parts[p], transform = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one) };
            var mesh = new Mesh { name = "Mono_entero", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(new[]
            {
                At(Part.Body, Vector3.zero), At(Part.Head, Neck), At(Part.ArmLeft, ShoulderLeft, -RestOpen), At(Part.ArmRight, ShoulderRight, RestOpen), At(Part.Key, KeyRoot),
            }, true, true);
            return Finish(mesh);
        }

        private static UnityEngine.Rendering.IndexFormat Format(int n) => n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;

        private static Mesh Finish(Mesh mesh)
        {
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            MeshUtility.Optimize(mesh);
            return mesh;
        }

        public static Material Skin()
        {
            AssetDatabase.Refresh();
            const string file = Folder + "Mono.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), file);
            var mask = Map("mask"); // R metal, G sombra, A brillo
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", Map("color"));
            m.SetTexture("_BumpMap", Map("normal"));
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetTexture("_OcclusionMap", mask);
            m.SetFloat("_Smoothness", 0.95f);
            foreach (string k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) m.EnableKeyword(k);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture2D Map(string map)
        {
            string path = $"{Folder}Mono_{map}.png";
            var i = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidOperationException("Falta " + path);
            var type = map == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (i.textureType != type || i.anisoLevel != 4 || i.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                i.textureType = type;
                if (type == TextureImporterType.Default) i.sRGBTexture = map == "color";
                i.maxTextureSize = 2048;
                i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.anisoLevel = 4;
                i.alphaIsTransparency = false;
                i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
