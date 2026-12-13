using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Fotografía un modelo generado sin entrar en el juego: por todos los lados, con la luz de las láminas.</summary>
    internal static class CreaturePreview
    {
        public static void Climber() => Shoot("trepador", r => ClimberFactory.Build(r, out _, out _), new Vector3(0f, 0.60f, 0f), 4.4f, new Vector3(0f, 0.74f, 0.70f), 1.0f, 26f);

        public static void Resident() => Shoot("residente", r => ResidentFactory.Build(r, out _, out _), new Vector3(0f, 1.05f, 0f), 5.4f, new Vector3(0f, 1.70f, 0.40f), 1.15f, 26f);

        public static void Goat() => Shoot("cabrio", r => GoatFactory.Build(r, out _, out _), new Vector3(0f, 1.15f, 0f), 5.8f, new Vector3(0f, 2.0f, 0.45f), 1.6f, 26f);

        private static void Shoot(string name, Func<Transform, GameObject> build, Vector3 middle, float away, Vector3 face, float near, float fov)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LabMaterials.Build();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.19f);
            foreach (var (angle, k, c) in new[] { (new Vector3(38f, 205f, 0f), 1.5f, new Color(1f, 0.96f, 0.90f)), (new Vector3(12f, 120f, 0f), 0.5f, new Color(0.7f, 0.82f, 1f)), (new Vector3(20f, 10f, 0f), 0.7f, Color.white) })
            {
                var l = new GameObject("Luz").AddComponent<Light>();
                l.type = LightType.Directional;
                l.transform.rotation = Quaternion.Euler(angle);
                l.intensity = k;
                l.color = c;
                l.shadows = LightShadows.None;
            }
            build(new GameObject("Criatura").transform);
            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.30f, 0.31f);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            var target = new RenderTexture(1000, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            Directory.CreateDirectory("BuildLogs/Captures");
            void Take(string view, Vector3 at, float yaw, float pitch, float distance)
            {
                cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                cam.transform.position = at - cam.transform.forward * distance;
                cam.Render();
                RenderTexture.active = target;
                var tex = new Texture2D(1000, 1000, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1000, 1000), 0, 0);
                File.WriteAllBytes($"BuildLogs/Captures/modelo_{name}_{view}.png", tex.EncodeToPNG());
            }
            cam.Render(); // el primero sale sin texturas
            Take("1_frente", middle, 180f, 5f, away);
            Take("2_perfil", middle, 90f, 5f, away);
            Take("3_tres", middle, 215f, 14f, away);
            Take("4_espalda", middle, 0f, 18f, away);
            Take("5_cara", face, 180f, 0f, near);
            Take("6_cara_lado", face, 235f, 4f, near);
            Take("7_cara_perfil", face, 90f, 0f, near);
            Take("8_arriba", middle, 180f, 70f, away);
        }
    }
}
