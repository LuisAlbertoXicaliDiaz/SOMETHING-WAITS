using System.IO;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Hace algo al final del fotograma, con las posturas ya puestas. Sin ventana no existe WaitForEndOfFrame.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class AfterPose : MonoBehaviour
    {
        private System.Action action;

        public static void Do(System.Action what) => new GameObject("Tras_la_postura").AddComponent<AfterPose>().action = what;

        private void LateUpdate()
        {
            action?.Invoke();
            action = null;
            Destroy(gameObject);
        }
    }

    /// <summary>Foto de un objeto del mapa con luz propia, para mirarlo después. Funciona sin ventana.</summary>
    public static class PropPhoto
    {
        public static void Take(Vector3 from, Vector3 at, string file, float light = 14f)
        {
            var go = new GameObject("Camara_Prueba");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.03f;
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            var lamp = new GameObject("Luz").AddComponent<Light>();
            lamp.transform.SetParent(go.transform, false);
            lamp.type = LightType.Point;
            lamp.range = 14f;
            lamp.intensity = light;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{file}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(go);
            rt.Release();
        }
    }
}
