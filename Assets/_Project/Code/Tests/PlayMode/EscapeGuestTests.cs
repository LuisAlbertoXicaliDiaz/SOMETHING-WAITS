using System.Collections;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Anfitrión e invitado de verdad, en el mismo proceso: la cinemática final del invitado tiene que encontrar los cuerpos de todos.</summary>
    public sealed class EscapeGuestTests
    {
        private const ushort Port = 7941;
        private NetworkManager host, guest;
        private GameObject body;

        private NetworkManager Machine(string name)
        {
            var go = new GameObject(name);
            var nm = go.AddComponent<NetworkManager>();
            var wire = go.AddComponent<UnityTransport>();
            wire.SetConnectionData("127.0.0.1", Port, "127.0.0.1");
            nm.NetworkConfig = new NetworkConfig { NetworkTransport = wire, EnableSceneManagement = false, PlayerPrefab = body };
            return nm;
        }

        [UnityTest]
        public IEnumerator TheGuestFindsEveryoneWhoEscaped()
        {
            foreach (var old in Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
            // Y los objetos de red de la escena que dejó la prueba anterior: el anfitrión los repartiría y el invitado no los conoce.
            foreach (var old in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include)) if (old != null) Object.DestroyImmediate(old.gameObject);
            body = new GameObject("Cuerpo_Prueba");
            var net = body.AddComponent<NetworkObject>();
            typeof(NetworkObject).GetField("GlobalObjectIdHash", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(net, 424242u);
            host = Machine("Anfitrion");
            guest = Machine("Invitado");
            Assert.IsTrue(host.StartHost());
            Assert.IsTrue(guest.StartClient());
            for (float t = 0f; t < 10f && !(guest.IsConnectedClient && host.ConnectedClientsIds.Count == 2 && EscapeCamera.PlayerOf(guest, 0) != null); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(guest.IsConnectedClient, "El invitado ha entrado");
            foreach (ulong id in new[] { NetworkManager.ServerClientId, guest.LocalClientId })
                foreach (var machine in new[] { host, guest })
                {
                    var found = EscapeCamera.PlayerOf(machine, id);
                    Assert.IsNotNull(found, $"{machine.name} encuentra al jugador {id}");
                    Assert.AreEqual(id, found.OwnerClientId);
                }
            Assert.AreNotSame(EscapeCamera.PlayerOf(guest, 0), EscapeCamera.PlayerOf(host, 0), "Cada equipo, su copia");
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (guest != null) guest.Shutdown();
            if (host != null) host.Shutdown();
            yield return null;
            yield return null;
            foreach (var nm in new[] { guest, host }) if (nm != null) Object.Destroy(nm.gameObject);
            if (body != null) Object.Destroy(body);
        }
    }
}
