using System.Collections;
using NUnit.Framework;
using System.Linq;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Base de las pruebas con host real (un proceso) sobre la escena generada Proto_NetworkTest.
    /// La conexión de un segundo jugador se verifica manualmente con Multiplayer Play Mode.
    /// </summary>
    public abstract class HostSceneFixture
    {
        protected const string ScenePath = "Assets/_Project/Scenes/Proto_NetworkTest.unity";
        /// <summary>Escena que carga la prueba (por defecto, la de mecánicas).</summary>
        protected virtual string SceneToLoad => ScenePath;
        /// <summary>Uno por carpeta de trabajo: dos copias del proyecto pueden pasar pruebas a la vez.</summary>
        protected static ushort TestPort => (ushort)(7791 + (Animator.StringToHash(Application.dataPath) & 0xFF));
        protected const float Dt = 0.02f;

        protected SessionService session;
        protected PlayerMotor motor;
        protected NetworkObject player;

        protected ulong LocalClientId => session.Network.LocalClientId;

        /// <summary>La criatura no aparece sola en las pruebas de otros sistemas.</summary>
        protected virtual bool CreatureEnabled => false;
        /// <summary>Qué criatura sale si la prueba pide una (null = al azar).</summary>
        protected virtual string CreatureId => "rastreador";
        /// <summary>Los objetos se quedan en un sitio conocido salvo en la prueba del reparto.</summary>
        protected virtual bool ScatterEnabled => false;

        /// <summary>La introducción solo se ve en sus propias pruebas.</summary>
        protected virtual bool IntroEnabled => false;

        /// <summary>La sala previa solo se ve en sus propias pruebas.</summary>
        protected virtual bool LobbyEnabled => false;

        /// <summary>Las misiones sorpresa solo se activan en sus propias pruebas.</summary>
        protected virtual bool SurpriseEnabled => false;
        /// <summary>Cuál toca (None = sorteo).</summary>
        protected virtual SomethingWaits.World.SurpriseKind SurpriseForced => SomethingWaits.World.SurpriseKind.None;

        /// <summary>Las ventajas de los roles, apagadas salvo en sus propias pruebas: cambian los valores comunes.</summary>
        protected virtual bool RolesEnabled => false;

        [UnitySetUp]
        public IEnumerator SetUpHost()
        {
            SomethingWaits.World.RoleTraits.Enabled = RolesEnabled;
            SomethingWaits.Creatures.Core.CreatureSpawner.Enabled = CreatureEnabled;
            SomethingWaits.Creatures.Core.CreatureSpawner.ForcedId = CreatureId;
            SomethingWaits.Creatures.Hound.HoundHome.Enabled = false; // las suyas lo encienden
            SomethingWaits.Creatures.Core.CreatureSpawner.PersistHistory = false;
            SomethingWaits.Inventory.ItemScatter.Enabled = ScatterEnabled;
            SomethingWaits.World.IntroSequence.Enabled = IntroEnabled;
            SomethingWaits.World.TeamLobby.Enabled = LobbyEnabled;
            SomethingWaits.World.SurpriseMission.Enabled = SurpriseEnabled;
            SomethingWaits.World.SurpriseMission.PersistHistory = false;
            SomethingWaits.World.SurpriseMission.ForcedKind = SurpriseForced;
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                SceneToLoad, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            Assert.Ignore("Requiere el Editor.");
#endif
            session = Object.FindAnyObjectByType<SessionService>();
            Assert.IsNotNull(session, "La escena de prueba debe tener un SessionService");
            Assert.IsTrue(session.StartHost(TestPort), "El host debe arrancar");

            float timeout = 5f;
            while (timeout > 0f && session.Network.LocalClient?.PlayerObject == null)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            player = session.Network.LocalClient?.PlayerObject;
            Assert.IsNotNull(player, "El host debe tener jugador local");
            motor = player.GetComponent<PlayerMotor>();
        }

        [UnityTearDown]
        public IEnumerator TearDownHost()
        {
            // Si la prueba salió de la partida, el menú ya recargó la escena: hay que cerrar la sesión nueva, no la vieja.
            if (session == null) session = Object.FindAnyObjectByType<SessionService>();
            if (session != null)
            {
                var nm = session.Network;
                // El menú recarga la escena al acabar una partida: aquí la siguiente prueba ya carga la suya.
                if (session.TryGetComponent(out SomethingWaits.UI.ConnectionMenu menu)) menu.enabled = false;
                session.Leave();
                while (nm != null && nm.ShutdownInProgress) yield return null;
                if (nm != null) Object.Destroy(nm.gameObject);
            }
            yield return null;
            PlayerCameraRig.SetCursorLocked(false);
        }

        protected static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        protected IEnumerator WaitGrounded() => Frames(30);

        /// <summary>Teletransporte legítimo del jugador local (el host lo acepta).</summary>
        protected IEnumerator TeleportLocal(Vector3 position)
        {
            player.GetComponent<ServerMovementGuard>().ServerAcceptTeleport(position);
            motor.TeleportOwner(position);
            player.transform.rotation = Quaternion.identity; // mirando a +Z
            yield return Frames(3);
        }

        /// <summary>Devuelve la luz como en una partida: entrada autorizada, fusible puesto y los generadores elegidos en marcha.</summary>
        protected IEnumerator RestoreMissionPower()
        {
            var mission = LabMission.Instance;
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
            Assert.AreEqual(SomethingWaits.World.InteractionResult.Ok, mission.EntryConsole.ServerTryInteract(LocalClientId));
            for (int f = 0; f < 4 && !mission.Generator.HasFuse; f++) mission.Generator.ServerInstallFuse();
            foreach (var g in mission.GeneratorCandidates.Where(g => g.IsCandidateActive)) g.ServerForcePowered();
            if (mission.Scanner != null) mission.Scanner.ServerForceScanned(); // D-20: la muestra, ya analizada
            for (float left = 3f; !mission.IsPowered && left > 0f; left -= Time.deltaTime) yield return null;
            Assert.IsTrue(mission.IsPowered, "La misión restaura la energía");
            yield return new WaitForSeconds(0.5f);
        }

        protected static T Find<T>(string name) where T : Component
        {
            var go = GameObject.Find(name);
            Assert.IsNotNull(go, $"No existe '{name}' en la escena");
            var c = go.GetComponent<T>();
            Assert.IsNotNull(c, $"'{name}' no tiene {typeof(T).Name}");
            return c;
        }
    }
}
