using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Resident;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Residente dentro de la pared (D-22), en el laboratorio real.</summary>
    public class WallResidentTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "residente";

        private CreatureAgent agent;
        private ResidentWallBody wall;

        private IEnumerator Appear()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -6f), 11);
            wall = agent.GetComponent<ResidentWallBody>();
            Assert.IsTrue(wall != null && wall.Active, "Vive en la pared");
            yield return Until(() => wall.HasWall && wall.Bulge > 0.05f, 12f, "Se le nota en alguna pared");
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what);
        }

        private Vector3 InFront(float away) => new(wall.WallPoint.x + wall.WallOut.x * away, wall.WallPoint.y + 0.05f, wall.WallPoint.z + wall.WallOut.z * away);

        private void Noise() => StimulusService.TryEmit(StimulusType.Run, player.transform.position, LocalClientId);

        private static void Shot(string name, Vector3 from, Vector3 at, float light)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var go = new GameObject("Foto");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            var torch = new GameObject("Linterna").AddComponent<Light>();
            torch.transform.SetPositionAndRotation(from + go.transform.right * 0.3f - go.transform.up * 0.25f, go.transform.rotation);
            torch.type = LightType.Spot;
            torch.spotAngle = 62f;
            torch.innerSpotAngle = 20f;
            torch.range = 16f;
            torch.intensity = light;
            torch.shadows = LightShadows.Soft;
            var target = new RenderTexture(960, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.Render();
            cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(960, 600, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/pared_{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.Destroy(go);
            Object.Destroy(torch.gameObject);
        }

        [UnityTest]
        public IEnumerator SilenceNearTheWallIsSafe()
        {
            yield return Appear();
            Assert.IsFalse(agent.ServerDart(ScriptableObject.CreateInstance<DartSettings>()), "Dentro de la pared no le entra el dardo");
            yield return TeleportLocal(InFront(1.2f));
            float end = Time.time + 7f;
            while (Time.time < end)
            {
                Assert.AreNotEqual(CreatureState.Attack, agent.State, agent.Brain.Reason);
                yield return null;
            }
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator NoiseByTheWallWarnsThenComesOut()
        {
            yield return Appear();
            Vector3 aside = Vector3.Cross(Vector3.up, wall.WallOut);
            Shot("1_bulto", wall.WallPoint + wall.WallOut * 2.1f + aside * 0.9f + Vector3.up * 1.6f, wall.WallPoint + Vector3.up * 1.4f, 30f);
            yield return TeleportLocal(InFront(1.25f));
            var vitals = player.GetComponent<PlayerVitals>();
            float end = Time.time + 25f, warned = 0f, nextNoise = 0f;
            bool pushed = false;
            while (Time.time < end && !vitals.IsDowned)
            {
                if (Time.time >= nextNoise) { nextNoise = Time.time + 0.4f; Noise(); }
                if (agent.State != CreatureState.Attack && wall.HasWall && Vector3.Distance(player.transform.position, InFront(1.25f)) > 0.5f) yield return TeleportLocal(InFront(1.25f));
                if (agent.State == CreatureState.Attack)
                {
                    if (warned == 0f) warned = Time.time;
                    Assert.IsTrue(wall.IsInside, "Mientras avisa sigue dentro");
                    if (!pushed && Time.time - warned > 0.8f)
                    {
                        pushed = true;
                        Shot("2_aviso", wall.WallPoint + wall.WallOut * 2.1f + aside * 0.9f + Vector3.up * 1.6f, wall.WallPoint + Vector3.up * 1.4f, 30f);
                    }
                }
                yield return null;
            }
            Assert.IsTrue(vitals.IsDowned, "Quien hace ruido pegado a la pared cae. " + agent.Brain.Reason);
            Assert.Greater(Time.time - warned, 0.85f, "Con aviso");
            Vector3 point = wall.WallPoint, face = wall.WallOut;
            yield return new WaitForSeconds(0.06f);
            Debug.Log("[Pared] 3 " + wall.Describe);
            Shot("3_sale", point + face * 2.4f + aside * 0.5f + Vector3.up * 1.6f, point + face * 0.4f + Vector3.up * 1.3f, 30f);
            yield return new WaitForSeconds(0.3f);
            Debug.Log("[Pared] 4 " + wall.Describe);
            Shot("4_ojo", point + face * 2.0f + Vector3.up * 1.5f, point + face * 0.4f + Vector3.up * 1.35f, 30f);
            Shot("5_lado", point + face * 1.2f + aside * 2.2f + Vector3.up * 1.6f, point + face * 0.5f + Vector3.up * 1.1f, 30f);
            var scare = agent.GetComponent<ResidentJumpscare>();
            var eye = player.GetComponentInChildren<Camera>();
            yield return Until(() => scare.ShowsFace, 2f, "Sale su cara");
            yield return new WaitForSeconds(0.25f);
            Eye("6_susto_tapada", eye);
            yield return new WaitForSeconds(0.6f);
            Eye("7_susto_ojo", eye);
            yield return Until(() => !scare.IsPlaying && wall.IsInside, 8f, "Vuelve a la pared");
        }

        /// <summary>Usuario, 2026-12-21: a su amigo lo agarró y se cayó al vacío. El cuerpo no debe aparecer encima de nadie y empujarlo.</summary>
        [UnityTest]
        public IEnumerator NobodyFallsOutOfTheWorldWhenItComesOut([Values(0.42f, 0.6f, 0.85f)] float away)
        {
            yield return Appear();
            // A un cliente el golpe y el derribo le llegan separados: unos fotogramas con el cuerpo fuera y sin susto que lo pare.
            agent.GetComponent<ResidentJumpscare>().enabled = false;
            var vitals = player.GetComponent<PlayerVitals>();
            float end = Time.time + 40f, nextNoise = 0f;
            while (!vitals.IsDowned && Time.time < end)
            {
                if (Time.time >= nextNoise)
                {
                    nextNoise = Time.time + 0.7f;
                    StimulusService.TryEmit(StimulusType.Run, player.transform.position, LocalClientId);
                }
                if (agent.State != CreatureState.Attack && wall.HasWall && Vector3.Distance(player.transform.position, InFront(away)) > 0.25f) yield return TeleportLocal(InFront(away));
                yield return null;
            }
            Assert.IsTrue(vitals.IsDowned, "Lo agarra. " + agent.Brain.Reason);
            Vector3 at = player.transform.position;
            float lowest = at.y, moved = 0f;
            for (end = Time.time + 3f; Time.time < end;)
            {
                lowest = Mathf.Min(lowest, player.transform.position.y);
                Vector3 to = player.transform.position - at;
                moved = Mathf.Max(moved, new Vector2(to.x, to.z).magnitude);
                yield return null;
            }
            Debug.Log($"[Pared] a {away} m: baja {at.y - lowest:0.00} m, se desplaza {moved:0.00} m");
            Assert.Less(at.y - lowest, 0.3f, "No atraviesa el suelo");
            Assert.Less(moved, 0.3f, "Ni lo empujan");
        }

        /// <summary>D-22: tres ruidos fuertes la sacan entera; anda suelta un rato y vuelve a meterse.</summary>
        [UnityTest]
        public IEnumerator ThreeLoudNoisesBringItOutWholeAndItGoesBack()
        {
            yield return Appear();
            var vitals = player.GetComponent<PlayerVitals>();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 6f));
            var skin = agent.GetComponentInChildren<SkinnedMeshRenderer>(true);
            float end = Time.time + 40f, nextNoise = 0f;
            while (agent.Brain is ResidentBrain { Stage: ResidentBrain.WallStage.Inside } && Time.time < end)
            {
                // Ruidos lejos del jugador: que salga por hartazgo, no por tenerlo a mano.
                if (Time.time >= nextNoise && wall.HasWall)
                {
                    nextNoise = Time.time + 0.5f;
                    StimulusService.TryEmit(StimulusType.StructureHit, agent.transform.position + Vector3.forward * 0.5f, LocalClientId);
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(wall.IsInside && !wall.IsLoose, "Primero revienta la pared. " + agent.Brain.Reason);
            Vector3 point = wall.WallPoint, face = wall.WallOut, aside = Vector3.Cross(Vector3.up, face);
            void Look(string name) => Shot(name, point + face * 3.0f + aside * 1.0f + Vector3.up * 1.6f, point + face * 0.4f + Vector3.up * 1.1f, 30f);
            yield return new WaitForSeconds(1.3f);
            Look("e1_revienta");
            Assert.IsFalse(skin.enabled, "Aún no se le ve");
            yield return Until(() => wall.IsLoose, 2f, "Sale");
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.24f);
                Look("e2_sale_" + i);
            }
            Assert.IsTrue(skin.enabled && !wall.IsInside, "Se le ve entero");
            Assert.Less(Vector3.Distance(agent.transform.position, point), 1.6f, "Sale por donde estaba el bulto");
            float loose = Time.time, far = 0f;
            bool shot = false;
            while (wall.IsLoose && Time.time - loose < 40f)
            {
                far = Mathf.Max(far, Vector3.Distance(agent.transform.position, point));
                // Quien huye no deja que se le acerque: se ve la persecución entera.
                Vector3 one = new(0f, 0.05f, 8f), two = new(0f, 0.05f, -5f);
                if (Vector3.Distance(agent.transform.position, player.transform.position) < 4.5f)
                    yield return TeleportLocal(Vector3.Distance(agent.transform.position, one) > Vector3.Distance(agent.transform.position, two) ? one : two);
                if (!shot && agent.State == CreatureState.Chase && Time.time - loose > 1.5f)
                {
                    shot = true;
                    Transform t = agent.transform;
                    Shot("e3_persigue", t.position + t.forward * 3.2f + t.right * 0.5f + Vector3.up * 1.6f, t.position + Vector3.up * 1.1f, 30f);
                }
                yield return null;
            }
            Assert.IsFalse(wall.IsLoose, "Vuelve a la pared. " + agent.Brain.Reason);
            Debug.Log($"[Pared] suelta {Time.time - loose:0.0} s, se aleja {far:0.0} m, derriba {vitals.IsDowned}");
            Assert.Greater(far, 2f, "Anda por el pasillo");
            Assert.IsFalse(vitals.IsDowned, "Huyendo se libra uno");
            Assert.Less(Time.time - loose, 30f, "No se queda fuera");
            point = wall.WallPoint; face = wall.WallOut; aside = Vector3.Cross(Vector3.up, face);
            yield return new WaitForSeconds(0.45f);
            Look("e4_vuelve_0");
            yield return new WaitForSeconds(0.3f);
            Look("e4_vuelve_1");
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(wall.IsInside && !skin.enabled, "Dentro otra vez");
            Look("e5_dentro");
        }

        /// <summary>Red de seguridad del host: fuera del mapa se vuelve al último suelo pisado.</summary>
        [UnityTest]
        public IEnumerator WhoeverLeavesTheMapComesBack()
        {
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.6f);
            Vector3 before = player.transform.position;
            yield return TeleportLocal(new Vector3(300f, 0f, 300f));
            yield return Until(() => Vector3.Distance(player.transform.position, before) < 0.5f, 4f, "Vuelve al suelo");
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Distance(player.transform.position, before), 0.5f, "Y se queda");
        }

        private static void Eye(string name, Camera eye)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var target = new RenderTexture(960, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            eye.targetTexture = target;
            eye.Render();
            eye.targetTexture = null;
            RenderTexture.active = target;
            var tex = new Texture2D(960, 600, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
            File.WriteAllBytes($"BuildLogs/Captures/pared_{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null;
        }

        [UnityTest]
        public IEnumerator TheMiddleOfAWideRoomIsOutOfReach()
        {
            yield return Appear();
            yield return TeleportLocal(InFront(1.0f));
            Assert.IsFalse(wall.Hits(InFront(2.6f)));
            Assert.IsFalse(wall.CanReach(InFront(2.6f)));
        }
    }
}
