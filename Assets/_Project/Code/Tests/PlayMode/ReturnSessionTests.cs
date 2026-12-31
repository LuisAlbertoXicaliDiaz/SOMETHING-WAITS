using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Reconexión de 60 s (T-21) con un anfitrión y un invitado de verdad en el mismo proceso, y el personaje de verdad.
    /// La sala es fingida: lo que haga Epic en un corte real solo se ve con dos equipos.
    /// </summary>
    public sealed class ReturnSessionTests
    {
        private static ushort Port => (ushort)(8051 + (Animator.StringToHash(Application.dataPath) & 0xFF));
        private SessionService host, guest;
        private FakeRooms hostRooms, guestRooms;
        private GameObject floor;
        private double ahead;
        private string ended;

        private SessionService Machine(string name, out FakeRooms rooms)
        {
            var go = new GameObject(name);
            var nm = go.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig { NetworkTransport = go.AddComponent<UnityTransport>(), EnableSceneManagement = false };
#if UNITY_EDITOR
            nm.NetworkConfig.PlayerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Players/Player.prefab");
            nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset"));
#endif
            FakeRooms made = null;
            SessionService.RoomsFactory = () => made = new FakeRooms { Port = Port };
            var first = NetworkManager.Singleton;
            nm.SetSingleton(); // con otra ya conectada en el mismo proceso, la sesión nueva se quitaría de en medio
            var session = go.AddComponent<SessionService>();
            if (first != null) first.SetSingleton();
            rooms = made;
            return session;
        }

        [UnitySetUp]
        public IEnumerator Open()
        {
            foreach (var old in Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
            foreach (var old in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include)) if (old != null) Object.DestroyImmediate(old.gameObject);
            TeamLobby.IsOpen = false;
            RoleTraits.Enabled = true;
            ahead = 0;
            ended = null;
            SessionService.Clock = () => Time.unscaledTimeAsDouble + ahead;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            host = Machine("Anfitrion", out hostRooms);
            guest = Machine("Invitado", out guestRooms);
            guest.SessionEnded += why => ended = why;
            Assert.IsTrue(host.Rooms.Create());
            hostRooms.Next = "ana";
            Assert.IsTrue(guest.Rooms.Join(FakeRooms.TheCode));
            yield return Until(() => Body != null && guest.Network.IsConnectedClient, "El invitado entra");
            yield return new WaitForSeconds(1.3f); // el reparto de su rol
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            foreach (var s in new[] { guest, host })
            {
                if (s == null) continue;
                s.AwaitsReload = true;
                s.Leave();
            }
            yield return null;
            yield return null;
            foreach (var nm in Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include)) Object.Destroy(nm.gameObject);
            Object.Destroy(floor);
            SessionService.RoomsFactory = () => new EpicRooms();
            SessionService.Clock = () => Time.unscaledTimeAsDouble;
            RoleTraits.Enabled = true;
            yield return null;
            PlayerCameraRig.SetCursorLocked(false);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float seconds = 15f)
        {
            for (float t = 0f; t < seconds && !done(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(done(), what);
        }

        /// <summary>El cuerpo del invitado en el equipo del anfitrión.</summary>
        private NetworkObject Body => host.Network.ConnectedClientsList.FirstOrDefault(c => c.ClientId != NetworkManager.ServerClientId)?.PlayerObject;
        private NetworkObject Own => guest.Network.LocalClient?.PlayerObject;

        /// <summary>El anfitrión lo da por perdido, sin explicación: como un corte de internet visto desde los dos lados.</summary>
        private void Cut() => host.Network.DisconnectClient(Body.OwnerClientId, null); // con motivo vacío: sin despedida y en el acto

        [UnityTest, Timeout(60000)]
        public IEnumerator WhoeverDropsReturnsWithEverythingTheyHad()
        {
            host.SetPhase(SessionPhase.InMatch);
            ulong before = Body.OwnerClientId;
            int number = Body.GetComponent<PlayerIdentity>().PlayerNumber;
            Assert.IsTrue(Body.GetComponent<PlayerVitals>().ServerHit(Vector3.zero));
            Body.GetComponent<PlayerFlashlight>().ServerSetCharge(0.4f);
            Vector3 place = new(4f, 0.05f, 6f);
            Body.GetComponent<ServerMovementGuard>().ServerMove(place);
            yield return new WaitForSeconds(0.6f);
            float bleed = Body.GetComponent<PlayerVitals>().BleedLeft;

            Cut();
            Assert.IsNull(Body, "Su cuerpo no se queda");
            yield return Until(() => guest.IsReturning, "El invitado empieza a volver solo");
            Assert.AreEqual(60, guest.ReturnSecondsLeft);
            yield return Until(() => Body != null && guest.Network.IsConnectedClient && Own != null, "Y vuelve");
            Assert.AreNotEqual(before, Body.OwnerClientId, "Para la red es otra conexión");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(guest.IsReturning);
            foreach (var body in new[] { Body, Own }) // en los dos equipos
            {
                Assert.AreEqual(number, body.GetComponent<PlayerIdentity>().PlayerNumber);
                var vitals = body.GetComponent<PlayerVitals>();
                Assert.AreEqual((LifeState.Downed, 1), (vitals.Life, vitals.Downs), "Irse no lo levanta");
                Assert.That(vitals.BleedLeft, Is.InRange(bleed - 3f, bleed), "Fuera no se desangra; dentro, sí");
                Assert.AreEqual(0.4f, body.GetComponent<PlayerFlashlight>().Charge01, 0.02f);
                Assert.Less(Vector3.Distance(body.transform.position, place), 0.5f, "Donde estaba");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AStrangerCannotTakeTheirPlace()
        {
            host.SetPhase(SessionPhase.InMatch);
            guest.AwaitsReload = true; // que no vuelva por su cuenta
            Cut();
            yield return Until(() => !guest.Network.IsListening, "Fuera");
            hostRooms.Next = "otro";
            guest.Rooms.Join(FakeRooms.TheCode);
            yield return Until(() => guest.Rooms.State == RoomState.Failed, "Rechazado");
            Assert.AreEqual(RoomError.InMatch, guest.Rooms.Error);
            Assert.IsNull(Body);
            yield return Until(() => !guest.Network.IsListening && !guest.Network.ShutdownInProgress, "Parado");

            hostRooms.Next = "ana"; // y a quien sí estaba, también escribiendo el código a mano
            Assert.IsTrue(guest.Rooms.Join(FakeRooms.TheCode));
            yield return Until(() => Body != null && guest.Network.IsConnectedClient, "Ana sí entra");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AfterSixtySecondsNobodyReturns()
        {
            host.SetPhase(SessionPhase.InMatch);
            guestRooms.Answer = RoomError.NoService; // sin internet
            Cut();
            yield return Until(() => guestRooms.Returns >= 2, "Lo intenta más de una vez");
            Assert.IsTrue(guest.IsReturning);
            ahead = 61;
            yield return Until(() => !guest.IsReturning, "Se acabó");
            Assert.AreEqual(RoomFlow.Explain(RoomError.TooLate).What, ended);
            guestRooms.Answer = RoomError.None;
            Assert.IsTrue(guest.Rooms.Join(FakeRooms.TheCode));
            yield return Until(() => guest.Rooms.State == RoomState.Failed, "El anfitrión tampoco lo admite ya");
            Assert.AreEqual(RoomError.InMatch, guest.Rooms.Error);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WithoutInternetForAWhileTheyStillReturn()
        {
            host.SetPhase(SessionPhase.InMatch);
            guestRooms.Answer = RoomError.NoService;
            Cut();
            yield return Until(() => guestRooms.Returns >= 2, "Insiste");
            guestRooms.Answer = RoomError.None;
            yield return Until(() => Body != null && guest.Network.IsConnectedClient, "Vuelve en cuanto hay internet");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AHostWhoClosesIsNotChased()
        {
            host.SetPhase(SessionPhase.InMatch);
            host.Leave();
            yield return Until(() => ended != null, "Se entera");
            Assert.AreEqual(RoomFlow.Explain(RoomError.HostLeft).What, ended);
            Assert.IsFalse(guest.IsReturning);
            Assert.AreEqual(0, guestRooms.Returns);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator NobodyReturnsToAFinishedMatchNorAfterLeavingOnPurpose()
        {
            host.SetPhase(SessionPhase.InMatch);
            guest.Leave();
            yield return Until(() => ended != null || !guest.Network.IsListening, "Sale");
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(guest.IsReturning, "Salir a propósito no es caerse");
            Assert.IsTrue(guest.Rooms.Join(FakeRooms.TheCode));
            yield return Until(() => Body != null && guest.Network.IsConnectedClient, "Aunque puede arrepentirse");
            guest.EndMatch();
            host.EndMatch();
            Cut();
            yield return Until(() => !guest.Network.IsListening, "Fuera");
            yield return null;
            Assert.IsFalse(guest.IsReturning);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ReturningBeforeTheHostNoticesDoesNotLeaveTwoBodies()
        {
            host.SetPhase(SessionPhase.InMatch);
            ulong before = Body.OwnerClientId;
            Body.GetComponent<PlayerFlashlight>().ServerSetCharge(0.3f);
            guest.AwaitsReload = true;
            var again = Machine("Invitado_otra_vez", out var againRooms);
            Assert.IsTrue(again.Rooms.Join(FakeRooms.TheCode));
            yield return Until(() => Body != null && Body.OwnerClientId != before && again.Network.IsConnectedClient, "Entra el nuevo");
            Assert.AreEqual(0, againRooms.Returns, "A la primera: un rechazo aquí sería definitivo en otro equipo");
            Assert.AreEqual(2, host.Network.ConnectedClientsIds.Count, "Y se va el viejo");
            Assert.AreEqual(2, Body.GetComponent<PlayerIdentity>().PlayerNumber);
            Assert.AreEqual(0.3f, Body.GetComponent<PlayerFlashlight>().Charge01, 0.02f, "Con lo que llevaba");
        }
    }
}
