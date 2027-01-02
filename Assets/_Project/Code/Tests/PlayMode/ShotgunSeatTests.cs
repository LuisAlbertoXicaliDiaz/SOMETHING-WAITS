using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// La escopeta al hombro, vista por los demás (usuario, 2027-01-01: «a veces el arma atraviesa el cuerpo»): la culata apoya en el hombro y ni el cuerpo ni
    /// el pelo quedan dentro de ella. Con gráficos, fotos en BuildLogs/Captures/culata.
    /// </summary>
    public class ShotgunSeatTests : HostSceneFixture
    {
        [UnityTest, Timeout(240000)]
        public IEnumerator TheStockRestsOnTheShoulderAndCrossesNothing()
        {
            bool images = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            Directory.CreateDirectory("BuildLogs/Captures/culata");
            yield return WaitGrounded();
            var sun = new GameObject("Sol").AddComponent<Light>();
            (sun.type, sun.intensity) = (LightType.Directional, 1.2f);
            sun.transform.rotation = Quaternion.Euler(30f, 120f, 0f);
            var cam = new GameObject("Externa").AddComponent<Camera>();
            (cam.fieldOfView, cam.enabled) = (24f, false);
            var rt = images ? new RenderTexture(600, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;

            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(60f, 40f, 60f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            var bag = go.GetComponent<PlayerInventory>();
            for (int i = 1; i < bag.SlotCount(); i++) if (bag.GetItem(i) != InventoryModel.Empty) bag.ServerTryConsume(bag.GetItem(i));
            bag.ServerSelect(bag.ServerTryAdd(Enumerable.Range(1, bag.Catalog.Count).First(i => bag.Catalog.Get(i).Kind == ItemKind.Shotgun)));
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
            var seatField = typeof(HandRig).GetField("seat", hidden);
            var report = new System.Text.StringBuilder();
            var bad = new List<string>();
            foreach (PlayerLook look in System.Enum.GetValues(typeof(PlayerLook)))
                foreach (bool lit in new[] { false, true })
                {
                    go.GetComponent<PlayerAppearance>().ServerSetLook(look);
                    var torch = go.GetComponent<PlayerFlashlight>();
                    torch.ServerSetEquipped(lit);
                    if (lit != torch.IsOn) torch.ServerUse();
                    go.GetComponent<HeldItemVisuals>().AimForTests = true;
                    for (float t = 0f; t < 1.6f; t += Time.deltaTime) { go.transform.position = new Vector3(60f, 40f, 60f); yield return null; }
                    string line = null;
                    AfterPose.Do(() =>
                    {
                        var rig = go.GetComponent<HandRig>();
                        var gun = go.GetComponent<HeldItemVisuals>().Gun;
                        if (gun == null) return;
                        Vector3 seat = go.transform.TransformPoint((Vector3)seatField.GetValue(rig));
                        var toGun = Matrix4x4.TRS(seat, Quaternion.LookRotation(gun.Way, Vector3.up), Vector3.one).inverse;
                        float nearest = float.NegativeInfinity;
                        int body = 0, hair = 0;
                        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && !r.name.Contains("LOD1") && !r.name.Contains("LOD2")))
                        {
                            var mesh = new Mesh();
                            r.BakeMesh(mesh, true);
                            var v = mesh.vertices;
                            for (int s = 0; s < mesh.subMeshCount; s++)
                            {
                                string mat = s < r.sharedMaterials.Length && r.sharedMaterials[s] != null ? r.sharedMaterials[s].name : "";
                                bool isHair = mat.Contains("Pelo") || mat.Contains("Hair"), hand = false;
                                foreach (int i in mesh.GetIndices(s).Distinct())
                                {
                                    Vector3 p = toGun.MultiplyPoint3x4(r.transform.TransformPoint(v[i]));
                                    if (!isHair && Mathf.Abs(p.x) < 0.022f && p.y > -0.09f && p.y < 0.045f && p.z < 0.12f) nearest = Mathf.Max(nearest, p.z);
                                    bool inside = Mathf.Abs(p.x) < 0.017f && p.z > 0.015f && p.z < 0.24f && p.y > -0.075f + p.z * 0.16f && p.y < 0.030f + p.z * 0.05f;
                                    if (inside && !hand) { if (isHair) hair++; else body++; }
                                }
                            }
                            Object.Destroy(mesh);
                        }
                        line = $"{look,-13} linterna {(lit ? 1 : 0)}  hueco {-nearest * 100f,6:0.0} cm  cuerpo dentro {body,4}  pelo dentro {hair,4}";
                        if (-nearest > 0.035f || nearest > 0.045f || body > 30 || hair > 90) bad.Add(line); // ni flotando delante del hombro ni metida en él
                        if (!images) return;
                        cam.targetTexture = rt;
                        foreach (var (side, from) in new[] { ("i", new Vector3(-2.0f, 1.55f, 0.75f)), ("f", new Vector3(-0.8f, 1.60f, 2.1f)) })
                        {
                            cam.transform.position = go.transform.position + from;
                            cam.transform.LookAt(seat + Vector3.down * 0.02f + go.transform.forward * 0.08f);
                            cam.Render();
                            RenderTexture.active = rt;
                            var shot = new Texture2D(600, 600, TextureFormat.RGB24, false);
                            shot.ReadPixels(new Rect(0, 0, 600, 600), 0, 0);
                            RenderTexture.active = null;
                            File.WriteAllBytes($"BuildLogs/Captures/culata/{look}_{(lit ? 1 : 0)}_{side}.png", shot.EncodeToPNG());
                            Object.Destroy(shot);
                        }
                        cam.targetTexture = null;
                    });
                    yield return null;
                    yield return null;
                    report.AppendLine(line);
                }
            Debug.Log("[Culata]\n" + report);
            File.WriteAllText("BuildLogs/Captures/culata/medidas.txt", report.ToString());
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
