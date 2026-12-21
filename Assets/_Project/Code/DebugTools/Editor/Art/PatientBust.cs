using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Prueba visual de La Paciente (nivel 2): monta lo que esculpe Tools/paciente/esculpir.py en una puerta y lo fotografía
    /// con linterna. No toca escenas, prefabs ni assets del juego.
    /// </summary>
    public static class PatientBust
    {
        private const string Out = "BuildLogs/Captures/paciente/";

        public static void Shoot()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.006f, 0.008f, 0.010f);
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.006f, 0.008f, 0.009f);
            RenderSettings.fogDensity = 0.22f;
            Load("BuildLogs/paciente.bin");

            var wall = Flesh(0.2f, 0.2f, 1.2f, 60f, 1f, 0f);
            Box("Muro", new Vector3(-0.80f, -0.40f, 0.05f), new Vector3(1.20f, 3.0f, 0.10f), wall, new Color(0.17f, 0.18f, 0.16f));
            Box("Marco", new Vector3(-0.18f, -0.40f, 0.043f), new Vector3(0.12f, 3.0f, 0.115f), Flesh(0.45f, 0.5f, 0.8f, 110f, 1f, 0f), new Color(0.12f, 0.13f, 0.115f));
            Box("Fondo", new Vector3(0.3f, -0.40f, 2.2f), new Vector3(5f, 3.6f, 0.1f), wall, new Color(0.07f, 0.07f, 0.065f));

            var torch = Spot(new Vector3(0.22f, -0.50f, -0.92f), new Vector3(0.00f, -0.05f, -0.05f), 46f, new Color(1f, 0.93f, 0.80f));
            var rim = Spot(new Vector3(0.55f, 0.50f, 0.80f), new Vector3(0.02f, -0.04f, 0f), 70f, new Color(0.45f, 0.62f, 0.78f));
            var volume = new GameObject("Volumen").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            volume.profile.Add<Vignette>(true).intensity.Override(0.38f);

            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.003f, 0.004f, 0.005f);
            cam.nearClipPlane = 0.03f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var rt = new RenderTexture(1000, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Directory.CreateDirectory(Out);
            cam.Render(); // calienta sombreadores
            Take("1_asoma", cam, rt, torch, rim, new Vector3(0.04f, -0.14f, -0.95f), new Vector3(-0.02f, -0.08f, 0f), 36f, 2.5f, 2.6f);
            Take("2_cara", cam, rt, torch, rim, new Vector3(0.08f, -0.07f, -0.62f), new Vector3(0.03f, -0.03f, 0f), 31f, 2.0f, 2.4f);
            Take("3_penumbra", cam, rt, torch, rim, new Vector3(0.10f, -0.18f, -1.75f), new Vector3(0.02f, -0.12f, 0f), 32f, 0.6f, 2.8f);
            Debug.Log("[PatientBust] Fotos guardadas en " + Out);
        }

        private static void Load(string path)
        {
            using var r = new BinaryReader(File.OpenRead(path));
            int count = r.ReadInt32();
            for (int k = 0; k < count; k++)
            {
                string name = Text(r), kind = Text(r);
                int nv = r.ReadInt32(), ni = r.ReadInt32();
                var v = new Vector3[nv];
                var c = new Color[nv];
                var t = new int[ni];
                for (int i = 0; i < nv; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < nv; i++) c[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < ni; i++) t[i] = r.ReadInt32();
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = v, colors = c, triangles = t };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Show(name, mesh, kind switch
                {
                    "Diente" => Flesh(0.72f, 0.2f, 0.25f, 300f, 0.5f, 0.3f),
                    "Encia" => Flesh(0.80f, 0.2f, 0.6f, 220f, 0.5f, 0.4f),
                    "Ojo" => Flesh(0.93f, 0f, 0f, 200f, 0f, 0.2f),
                    "Una" => Flesh(0.50f, 0.3f, 0.6f, 240f, 0.6f, 0.2f, CullMode.Off),
                    "Pelo" => Flesh(0.55f, 0f, 0f, 200f, 0f, 0f),
                    "Bata" => Flesh(0.12f, 0.1f, 1f, 700f, 0.7f, 0f, CullMode.Off),
                    _ => Flesh(0.46f, 0.45f, 0.9f, 330f, 0.7f, 0.3f),
                });
            }
        }

        private static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));

        private static Material Flesh(float smooth, float wet, float bump, float scale, float mottle, float scatter, CullMode cull = CullMode.Back)
        {
            var m = new Material(Shader.Find("SOMETHING WAITS/Creature Flesh"));
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Wet", wet);
            m.SetFloat("_Bump", bump);
            m.SetFloat("_Scale", scale);
            m.SetFloat("_Mottle", mottle);
            m.SetFloat("_Scatter", scatter);
            m.SetFloat("_Cull", (float)cull);
            return m;
        }

        private static void Show(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = name == "Pelo" ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided; // el pelo fino se manchaba de negro
        }

        private static void Box(string name, Vector3 center, Vector3 size, Material material, Color color)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(temp);
            var v = mesh.vertices;
            var c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++) { v[i] = Vector3.Scale(v[i], size) + center; c[i] = new Color(color.r, color.g, color.b, 0f); }
            mesh.vertices = v;
            mesh.colors = c;
            mesh.RecalculateBounds();
            Show(name, mesh, material);
        }

        private static Light Spot(Vector3 from, Vector3 to, float angle, Color color)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.type = LightType.Spot;
            l.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.35f;
            l.range = 8f;
            l.color = color;
            l.shadows = LightShadows.Soft;
            l.shadowBias = 0.01f;
            l.shadowNormalBias = 0.1f;
            l.shadowNearPlane = 0.1f;
            return l;
        }

        private static void Take(string name, Camera cam, RenderTexture rt, Light torch, Light rim, Vector3 from, Vector3 to, float fov, float torchPower, float rimPower)
        {
            torch.intensity = torchPower;
            rim.intensity = rimPower;
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Out + name + ".png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }
    }
}
