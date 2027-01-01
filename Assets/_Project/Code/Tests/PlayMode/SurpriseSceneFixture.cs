using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Lo común a las pruebas de las misiones sorpresa: llegar a algo, mirarlo, usarlo y hacerle fotos.</summary>
    public abstract class SurpriseSceneFixture : HostSceneFixture
    {
        protected override bool ScatterEnabled => true;
        protected override bool SurpriseEnabled => true;

        protected static LabMission Mission => LabMission.Instance;
        protected PlayerInteractor Interactor => player.GetComponent<PlayerInteractor>();

        protected static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            for (float t = 0f; t < seconds && !condition(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(condition(), what);
        }

        /// <summary>Se pone delante (el frente de lo colgado en una pared es −Z), en un sitio al que se llega andando, y lo mira.</summary>
        protected IEnumerator StandAt(Component target, float distance = 1.0f)
        {
            Vector3 at = target.transform.position, front = -target.transform.forward, best = default;
            bool found = false;
            for (int i = 0; i < 18 && !found; i++)
            {
                Vector3 probe = at + Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * 10f * i, 0f) * front * distance;
                if (!Physics.Raycast(probe + Vector3.up * 0.4f, Vector3.down, out var ground, 2.6f, ~0, QueryTriggerInteraction.Ignore)) ground.point = probe;
                if (!NavMesh.SamplePosition(ground.point, out var hit, 0.6f, NavMesh.AllAreas) || Vector3.Distance(hit.position, at) > 2.4f) continue;
                best = hit.position;
                found = true;
            }
            Assert.IsTrue(found, $"Se llega a {target.name}");
            yield return TeleportLocal(best + Vector3.up * 0.05f);
            LookAt(target.GetComponentInChildren<Collider>().bounds.center);
            yield return new WaitForSeconds(0.55f); // el enfriamiento entre acciones
        }

        protected void LookAt(Vector3 point)
        {
            var eyes = (Transform)typeof(PlayerInteractor).GetField("viewPoint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(Interactor);
            player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(point - eyes.position, Vector3.up));
            eyes.LookAt(point);
        }

        protected IEnumerator Use(NetworkInteractable target, InteractionResult expected = InteractionResult.Ok)
        {
            yield return StandAt(target);
            Assert.AreEqual(expected, target.ServerTryInteract(LocalClientId), target.name);
            yield return null;
        }

        /// <summary>De pie delante, la mira lo encuentra.</summary>
        protected IEnumerator CanBeAimedAt(NetworkInteractable target)
        {
            yield return StandAt(target);
            LookAt(target.GetComponentInChildren<Collider>().bounds.center);
            Assert.AreEqual(target, Interactor.FindTarget(), $"Se apunta a {target.name} desde {player.transform.position}");
            Assert.IsNotEmpty(target.GetPrompt(), target.name);
        }

        protected IEnumerator Take(PieceSpot[] spots, MissionPieceId piece)
        {
            var spot = spots.FirstOrDefault(s => s.Piece == piece);
            Assert.IsNotNull(spot, $"Hay un sitio con {piece}");
            Assert.IsTrue(spot.LookOf(piece).activeInHierarchy, "Y se ve");
            yield return CanBeAimedAt(spot);
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId), spot.name);
            yield return null;
            Assert.IsTrue(SurpriseMission.Active.Has(piece));
            Assert.AreEqual(MissionPieceId.None, spot.Piece);
        }

        /// <summary>A todos se llega sin llaves, ninguno está dentro de un mueble y siempre hay bastantes lejos de donde se usan.</summary>
        protected static void SpotsAreGood(PieceSpot[] spots, MissionPieceId[] pieces, Vector3 start, Vector3[] away)
        {
            Assert.IsTrue(NavMesh.SamplePosition(start, out var from, 2f, NavMesh.AllAreas));
            var path = new NavMeshPath();
            foreach (var spot in spots)
            {
                Vector3 at = spot.transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(at, out var to, 0.6f, NavMesh.AllAreas), $"{spot.name}: se llega");
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"{spot.name}: se llega sin llaves");
                foreach (var piece in pieces) Assert.IsNotNull(spot.LookOf(piece), $"{spot.name}: tiene el modelo de {piece}");
                float under = Physics.RaycastAll(at + Vector3.up * 0.6f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(spot.transform)).Select(h => h.point.y).DefaultIfEmpty(-99f).Max();
                Assert.AreEqual(at.y, under, 0.03f, $"{spot.name}: apoyada en el suelo, ni debajo ni en el aire");
                foreach (var c in Physics.OverlapBox(at + Vector3.up * 0.40f, new Vector3(0.18f, 0.28f, 0.18f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(spot.transform) && !c.name.StartsWith("Terreno") && c.GetComponentInParent<IVitals>() == null) Assert.Fail($"{spot.name}: {c.name} encima");
            }
            int far = spots.Where(s => away.All(a => Vector3.Distance(a, s.transform.position) >= 20f)).Select(s => s.Zone).Distinct().Count();
            Assert.GreaterOrEqual(far, pieces.Length + 3, "Zonas bastantes para que no salga siempre en el mismo sitio");
        }

        protected static bool NoGraphics => SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;

        protected static void Photo(string name, Transform target, Vector3 eye, Vector3 look, bool flashlight = true, float fov = 55f, float light = 0.35f)
        {
            Directory.CreateDirectory("BuildLogs/Sorpresa");
            Vector3 from = target.TransformPoint(eye), to = target.TransformPoint(look);
            SurpriseTests.Shoot($"BuildLogs/Sorpresa/{name}.png", from, Quaternion.LookRotation(to - from), flashlight, fov, light);
        }

        /// <summary>Lo que ve el jugador local.</summary>
        protected void OwnPhoto(string name)
        {
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            own.targetTexture = target;
            own.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            own.targetTexture = null;
            Directory.CreateDirectory("BuildLogs/Sorpresa");
            File.WriteAllBytes($"BuildLogs/Sorpresa/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            target.Release();
        }
    }
}
