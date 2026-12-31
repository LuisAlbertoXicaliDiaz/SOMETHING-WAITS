using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// La escopeta en marcha (usuario, 2026-12-31: «tiemblan muchos los brazos cuando corres»): lo que se mueven el arma y los codos, en la vista propia
    /// y por fuera. Con gráficos, además, fotos en BuildLogs/Captures/apuntar.
    /// </summary>
    public class ShotgunAimTests : HostSceneFixture
    {
        private const string Folder = "BuildLogs/Captures/apuntar/";
        private const int Frame0 = 60, FramesMeasured = 90;

        private static int Id(PlayerInventory b, ItemKind kind) => Enumerable.Range(1, b.Catalog.Count).First(i => b.Catalog.Get(i).Kind == kind);

        /// <summary>Lo que se aparta de su propia media de un cuarto de segundo (temblor, no vaivén lento), y cuántas veces por segundo cambia de sentido.</summary>
        private static (float rms, float turns) Shake(List<Vector3> path)
        {
            const int half = 7;
            var off = new List<Vector3>();
            for (int i = half; i < path.Count - half; i++)
            {
                Vector3 mean = Vector3.zero;
                for (int k = -half; k <= half; k++) mean += path[i + k];
                off.Add(path[i] - mean / (2 * half + 1));
            }
            float rms = Mathf.Sqrt(off.Average(o => o.sqrMagnitude));
            int turns = 0;
            for (int i = 2; i < path.Count; i++) if ((path[i].y - path[i - 1].y) * (path[i - 1].y - path[i - 2].y) < 0f) turns++;
            return (rms, turns * 30f / path.Count);
        }

        private static void Save(Camera cam, RenderTexture target, string name, Transform of = null, Vector3 from = default, Vector3 at = default)
        {
            AfterPose.Do(() =>
            {
                var was = cam.targetTexture;
                cam.targetTexture = target;
                if (of != null)
                {
                    cam.transform.position = of.position + from;
                    cam.transform.LookAt(of.position + at);
                }
                cam.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = was;
                File.WriteAllBytes(Folder + name + ".png", shot.EncodeToPNG());
                Object.Destroy(shot);
            });
        }

        private static readonly (string name, bool aims, bool lit, float speed)[] Ways =
        {
            ("quieto_apunta", true, false, 0f), ("anda_apunta", true, false, 3.2f), ("corre_apunta", true, false, 5.2f), ("corre", false, false, 5.2f), ("corre_luz", false, true, 5.2f), ("corre_apunta_luz", true, true, 5.2f),
        };

        private static PlayerLook[] LooksToTry => System.Environment.GetEnvironmentVariable("SW_UNO") == "1" ? new[] { PlayerLook.Tecnico } : new[] { PlayerLook.Medico, PlayerLook.Tecnico, PlayerLook.Vigia };

        [UnityTest, Timeout(240000)]
        public IEnumerator TheLongGunIsSteadyOnTheRun()
        {
            bool images = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (images) Directory.CreateDirectory(Folder);
            yield return WaitGrounded();
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
            var target = images ? new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            var tall = images ? new RenderTexture(700, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 28f; cam.enabled = false;
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;

            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(60f, 40f, 60f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            motor.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.SetPositionAndRotation(new Vector3(80f, 40f, 60f), Quaternion.identity);

            var bodies = new[] { player.gameObject, go };
            foreach (var one in bodies)
            {
                var bag = one.GetComponent<PlayerInventory>();
                for (int i = 1; i < bag.SlotCount(); i++) if (bag.GetItem(i) != InventoryModel.Empty) bag.ServerTryConsume(bag.GetItem(i));
                int slot = bag.ServerTryAdd(Id(bag, ItemKind.Shotgun));
                if (one == player.gameObject) bag.Select(slot); else bag.ServerSelect(slot);
            }
            var report = new System.Text.StringBuilder();
            var bad = new List<string>();
            var starts = new[] { new Vector3(80f, 40f, 60f), new Vector3(60f, 40f, 60f) };
            Vector3 ran = Vector3.zero;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (PlayerLook look in LooksToTry)
                {
                    foreach (var one in bodies) one.GetComponent<PlayerAppearance>().ServerSetLook(look);
                    foreach (var (name, aims, lit, speed) in Ways)
                    {
                        foreach (var one in bodies)
                        {
                            var light = one.GetComponent<PlayerFlashlight>();
                            light.ServerSetEquipped(lit);
                            if (lit != light.IsOn) light.ServerUse();
                            one.GetComponent<HeldItemVisuals>().AimForTests = aims;
                        }
                        var skin = go.GetComponentsInChildren<CharacterSkeleton>().First(l => l.gameObject.activeInHierarchy);
                        ShotgunModel mine = player.GetComponent<HeldItemVisuals>().Gun, theirs = go.GetComponent<HeldItemVisuals>().Gun;
                        var paths = new[] { "propia_boca", "propia_culata", "boca", "culata", "codo_i", "codo_d", "mano_d", "cabeza" }.ToDictionary(n => n, _ => new List<Vector3>());
                        for (int f = 0; f < Frame0 + FramesMeasured; f++)
                        {
                            ran += Vector3.forward * (speed / 60f);
                            for (int i = 0; i < 2; i++) bodies[i].transform.position = starts[i] + ran; // en el aire: sin paredes que aparten el arma
                            yield return null;
                            if (f < Frame0) continue;
                            bool shoot = images && f is 66 or 74 or 82;
                            AfterPose.Do(() =>
                            {
                                mine ??= player.GetComponent<HeldItemVisuals>().Gun; theirs ??= go.GetComponent<HeldItemVisuals>().Gun;
                                var root = go.transform;
                                Vector3 chest = skin.Real[(int)CharacterBone.Chest].position; // lo que se mueven los brazos por su cuenta, no el rebote de todo el cuerpo
                                Vector3 In(Transform t, Vector3 at) => t.InverseTransformPoint(t == root ? at - chest + root.position : at);
                                if (mine != null) { paths["propia_boca"].Add(In(own.transform, mine.Muzzle(0))); paths["propia_culata"].Add(In(own.transform, mine.Muzzle(0) - mine.Way * 0.85f)); }
                                if (theirs != null) { paths["boca"].Add(In(root, theirs.Muzzle(0))); paths["culata"].Add(In(root, theirs.Muzzle(0) - theirs.Way * 0.85f)); }
                                paths["codo_i"].Add(In(root, skin.Real[(int)CharacterBone.LeftLowerArm].position));
                                paths["codo_d"].Add(In(root, skin.Real[(int)CharacterBone.RightLowerArm].position));
                                paths["mano_d"].Add(In(root, skin.Real[(int)CharacterBone.RightHand].position));
                                paths["cabeza"].Add(In(root, skin.Real[(int)CharacterBone.Head].position));
                            });
                            // Las fotos, en el mismo fotograma: parar a sacarlas frenaría al que corre.
                            if (!shoot) continue;
                            Save(own, target, $"{look}_{name}_dentro_{f}");
                            foreach (var (side, from) in new[] { ("f", new Vector3(-0.9f, 1.5f, 2.3f)), ("d", new Vector3(2.4f, 1.4f, 0.5f)), ("i", new Vector3(-2.4f, 1.4f, 0.4f)) })
                                if (f == 66 || side == "d") Save(cam, tall, $"{look}_{name}_{side}_{f}", go.transform, from, new Vector3(0f, 1.15f, 0.2f));
                            if (f == 74 && theirs != null)
                                foreach (var (side, from) in new[] { ("mano1", new Vector3(0.75f, 0.10f, 0.20f)), ("mano2", new Vector3(0.30f, -0.55f, 0.45f)), ("mano3", new Vector3(-0.70f, 0.05f, 0.25f)) })
                                    Save(cam, tall, $"{look}_{name}_{side}", theirs.Barrels, from, Vector3.zero);
                        }
                        report.Append($"{look,-10}{name,-18}");
                        foreach (var (part, path) in paths)
                        {
                            if (path.Count < 40) { report.Append($" {part} —"); continue; }
                            var (rms, turns) = Shake(path);
                            report.Append($" {part} {rms * 1000f:0.0}mm/{turns:0.0}Hz");
                            // La derecha con la linterna no cuenta: esa va con el brazo que corre.
                            float most = part is "codo_d" or "mano_d" && lit ? 1f : aims ? 0.005f : 0.015f;
                            if (rms > most) bad.Add($"{look} {name}: {part} tiembla {rms * 1000f:0.0} mm");
                        }
                        report.AppendLine();
                    }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            if (images)
            {
                // Mirando arriba y abajo, y agachado.
                const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var its = go.GetComponent<PlayerMotor>();
                void Inside(string field, object value) { object v = typeof(PlayerMotor).GetField(field, hidden).GetValue(its); v.GetType().GetField("m_InternalValue", hidden | System.Reflection.BindingFlags.FlattenHierarchy).SetValue(v, value); }
                foreach (var (name, pitch, low) in new[] { ("arriba", -45f, false), ("abajo", 45f, false), ("agachado", 0f, true) })
                {
                    typeof(PlayerMotor).GetMethod("OnCrouchChanged", hidden).Invoke(its, new object[] { !low, low });
                    for (int f = 0; f < 70; f++) { Inside("aimPitch", (short)(pitch * 100f)); Inside("crouching", low); go.GetComponent<HeldItemVisuals>().AimForTests = true; go.GetComponent<PlayerFlashlight>().ServerSetEquipped(false); yield return null; }
                    foreach (var (side, from) in new[] { ("f", new Vector3(-0.9f, 1.5f, 2.3f)), ("d", new Vector3(2.6f, 1.4f, 0.5f)), ("i", new Vector3(-2.6f, 1.4f, 0.4f)) })
                        Save(cam, tall, $"mira_{name}_{side}", go.transform, from, new Vector3(0f, low ? 0.8f : 1.2f, 0.2f));
                    yield return null;
                }
            }
            Debug.Log("[Temblor]\n" + report);
            if (target != null) { target.Release(); tall.Release(); }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
