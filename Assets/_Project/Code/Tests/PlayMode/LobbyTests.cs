using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Sala previa: nadie repite personaje, nadie se mueve hasta que el host da la orden y después no se cambia.</summary>
    public class LobbyTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool LobbyEnabled => true;

        private PlayerAppearance Join(ulong owner)
        {
            var g = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -26f), Quaternion.identity);
            g.GetComponent<NetworkObject>().SpawnWithOwnership(owner, destroyWithScene: true);
            return g.GetComponent<PlayerAppearance>();
        }

        [UnityTest]
        public IEnumerator NobodyCanTakeACharacterThatIsAlreadyTaken()
        {
            yield return null;
            Assert.IsTrue(TeamLobby.IsOpen);
            var host = player.GetComponent<PlayerAppearance>();
            var others = new[] { Join(91), Join(92), Join(93), Join(94), Join(95) };
            yield return null;
            Assert.AreEqual(6, PlayerAppearance.All.Select(p => p.Look).Distinct().Count(), "Al entrar, cada uno recibe uno distinto");

            Assert.IsFalse(others[0].ServerTryTake(host.Look), "El del host está cogido");
            Assert.AreNotEqual(host.Look, others[0].Look);

            var freed = others[4].Look;
            others[4].GetComponent<NetworkObject>().Despawn();
            yield return null;
            Assert.IsTrue(others[0].ServerTryTake(freed), "Si alguien se va, su personaje queda libre");
            Assert.AreEqual(freed, others[0].Look);
            Assert.AreEqual(5, PlayerAppearance.All.Select(p => p.Look).Distinct().Count());
        }

        [UnityTest]
        public IEnumerator NobodyMovesUntilTheHostGivesTheOrderAndThenLooksAreFixed()
        {
            yield return Frames(3);
            var host = player.GetComponent<PlayerAppearance>();
            var other = Join(91);
            yield return null;
            Assert.IsTrue(ControlInput.GameplayMenuOpen, "En la sala no se controla al personaje");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "El ratón está libre para elegir");

            other.ServerSetReady(true);
            Assert.IsTrue(other.Ready);
            var free = Enumerable.Range(0, PlayerAppearance.Count).Select(i => (PlayerLook)i).First(l => PlayerAppearance.All.All(p => p.Look != l));
            Assert.IsFalse(host.Ready, "El host tampoco empieza listo");
            Assert.IsFalse(other.ServerTryTake(free), "Listo, no se cambia de personaje");
            other.ServerSetReady(false);
            Assert.IsTrue(other.ServerTryTake(free), "Al soltarlo, sí");

            var named = other.GetComponent<PlayerIdentity>();
            Assert.IsTrue(named.ServerSetName("  Luis  "));
            Assert.AreEqual("Luis", named.DisplayName);
            Assert.IsTrue(named.ServerSetName(" "));
            StringAssert.StartsWith("Jugador", named.DisplayName, "Sin nombre, vuelve al de siempre");
            named.ServerSetName("Luis");

            LabMission.Instance.ServerCloseLobby();
            yield return Frames(3);
            Assert.IsFalse(TeamLobby.IsOpen);
            if (!Application.isBatchMode) Assert.IsFalse(ControlInput.GameplayMenuOpen, $"Ya se puede andar (ratón {Cursor.lockState}, ventana activa {Application.isFocused}, introducción {IntroSequence.IsPlaying})");
            Assert.AreEqual(MissionStage.Briefing, LabMission.Instance.Stage, "La partida empieza donde siempre: en la consola de seguridad");
            var before = other.Look;
            var stillFree = Enumerable.Range(0, PlayerAppearance.Count).Select(i => (PlayerLook)i).First(l => l != host.Look && l != before);
            Assert.IsFalse(other.ServerTryTake(stillFree), "Dentro ya no se cambia de personaje");

            Assert.IsFalse(named.ServerSetName("Otro"), "Ni de nombre");
            Assert.AreEqual("Luis", named.DisplayName);

            var late = Join(92);
            yield return null;
            Assert.AreEqual(3, PlayerAppearance.All.Select(p => p.Look).Distinct().Count(), "Quien entra después tampoco repite");
            Assert.IsNotNull(late);
        }
    }
}
