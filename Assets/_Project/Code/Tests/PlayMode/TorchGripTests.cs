using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cómo ve un compañero la linterna según hacia dónde se mira (usuario, 2026-12-26: al mirar muy arriba se quedaba flotando
    /// y la mano, vacía). Con -Graphics deja fotos en BuildLogs/Captures.
    /// </summary>
    public class TorchGripTests : HostSceneFixture
    {
        private static readonly FieldInfo Pitch = typeof(PlayerMotor).GetField("aimPitch", BindingFlags.NonPublic | BindingFlags.Instance);
        // El host no puede escribir la mirada de otro: se ponen el valor y su copia, o Netcode lo deshace.
        private static readonly FieldInfo[] Values = new[] { "m_InternalValue", "m_LastInternalValue" }
            .Select(f => typeof(NetworkVariable<short>).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance)).ToArray();

        [UnityTest, Timeout(120000)]
        public IEnumerator TheHandStaysOnTheTorchWhereverTheyLook([Values(3f, 0.95f)] float apart)
        {
            yield return WaitGrounded();
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, apart), Quaternion.Euler(0f, 180f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var torch = go.GetComponent<PlayerFlashlight>();
            Assert.IsFalse(torch.IsOwner);
            torch.ServerSetEquipped(true);
            var hands = go.GetComponent<HandRig>();
            var anim = go.GetComponent<CharacterAnimator>();
            var motor = go.GetComponent<PlayerMotor>();
            bool photos = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            RenderTexture target = null;
            Camera cam = null;
            if (photos)
            {
                target = new RenderTexture(560, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam = new GameObject("Externa").AddComponent<Camera>();
                cam.fieldOfView = 40f;
                cam.targetTexture = target;
                cam.transform.position = go.transform.position + new Vector3(-0.9f, 1.55f, -1.7f);
                cam.transform.LookAt(go.transform.position + Vector3.up * 1.25f);
                var lamp = new GameObject("Luz").AddComponent<Light>();
                lamp.type = LightType.Point; lamp.range = 8f; lamp.intensity = 6f;
                lamp.transform.position = cam.transform.position + Vector3.up;
            }
            yield return new WaitForSeconds(0.6f); // la saca del cinto
            var bad = new List<string>();
            for (int n = 0; n < PlayerAppearance.Count; n++)
            {
                go.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)n);
                foreach (int up in new[] { 0, 30, 55, 70, 85, -40, -85 })
                {
                    foreach (var f in Values) f.SetValue(Pitch.GetValue(motor), (short)(-up * 100));
                    yield return new WaitForSeconds(0.3f);
                    Assert.AreEqual(-up, motor.AimPitch, 0.1f, "La prueba no ha puesto la mirada");
                    var body = go.GetComponentsInChildren<CharacterSkeleton>(true).Single(l => l.gameObject.activeSelf);
                    Vector3 wrist = body.Real[(int)CharacterBone.RightHand].position, axis = hands.Body.forward;
                    float off = Vector3.ProjectOnPlane(wrist - hands.BodyTorch, axis).magnitude, along = Mathf.Abs(Vector3.Dot(wrist - hands.BodyTorch, axis));
                    if (off > 0.12f || along > 0.12f || !anim.HoldsTorch) bad.Add($"{(PlayerLook)n} a {up}°: {off:0.00} m del eje y {along:0.00} m a lo largo");
                    Vector3 before = hands.BodyTorch;
                    float shake = 0f;
                    for (int i = 0; i < 12; i++)
                    {
                        yield return null;
                        shake = Mathf.Max(shake, Vector3.Distance(before, hands.BodyTorch) / Mathf.Max(Time.deltaTime, 1f / 120f));
                        before = hands.BodyTorch;
                    }
                    if (up > 0 && shake > 0.25f) bad.Add($"{(PlayerLook)n} a {up}°: la linterna tiembla ({shake:0.00} m/s)");
                    if (photos) Save(cam, target, $"linterna_{(apart < 2f ? "cerca" : "lejos")}_{(PlayerLook)n}_{up}");
                }
            }
            if (photos) { cam.targetTexture = null; target.Release(); }
            Assert.IsEmpty(bad, "La linterna no va en la mano:\n" + string.Join("\n", bad));
        }

        private static void Save(Camera cam, RenderTexture target, string name)
        {
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
