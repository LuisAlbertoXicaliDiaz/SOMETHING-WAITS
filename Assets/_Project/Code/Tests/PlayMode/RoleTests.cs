using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>La habilidad de cada rol en un host real, con un segundo jugador puesto a mano.</summary>
    public class RoleTests : HostSceneFixture
    {
        protected override bool RolesEnabled => true;

        private PlayerRole Me => player.GetComponent<PlayerRole>();

        private PlayerRole SpawnOther(Vector3 at)
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, at, Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            return go.GetComponent<PlayerRole>();
        }

        private IEnumerator Become(PlayerLook look)
        {
            yield return WaitGrounded();
            player.GetComponent<PlayerAppearance>().ServerSetLook(look);
            yield return Frames(2);
            Assert.AreEqual(look, Me.Look);
            Assert.AreEqual(0f, Me.CooldownLeft);
        }

        [UnityTest]
        public IEnumerator TheTechnicianShocksCreaturesNearby()
        {
            yield return Become(PlayerLook.Tecnico);
            Assert.IsFalse(Me.ServerUse(out string why), "Sin criatura cerca: no se gasta");
            Assert.IsNotEmpty(why);
            Assert.Less(Me.Traits.GeneratorTime, 1f);
        }

        [UnityTest]
        public IEnumerator TheMedicStopsTheBleedingFromAfar()
        {
            yield return Become(PlayerLook.Medico);
            var other = SpawnOther(player.transform.position + Vector3.right * 8f);
            yield return Frames(2);
            Assert.IsFalse(Me.ServerUse(out _), "Nadie caído");
            Assert.IsTrue(other.Vitals.ServerHit(Vector3.zero));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Me.ServerUse(out _));
            float left = other.Vitals.BleedLeft;
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(other.Vitals.IsStabilised);
            Assert.AreEqual(left, other.Vitals.BleedLeft, 0.15f, "No se desangra mientras tanto");
        }

        [UnityTest]
        public IEnumerator TheRangerPlacesBearTraps()
        {
            yield return Become(PlayerLook.Guardabosques);
            Assert.AreEqual(-1, Me.UsesLeft, "Cepos ilimitados");
            Assert.IsTrue(Me.ServerUse(out string why), why);
            yield return Frames(3);
            Assert.AreEqual(1, Me.TrapCount);
            Assert.Less(Vector3.Distance(Me.TrapAt(0), player.transform.position), 2.5f, "Queda a sus pies");
            Assert.Greater(Me.CooldownLeft, 50f, "Recarga larga");
            Assert.Less(Me.Traits.StepNoise, 1f, "Pisa con cuidado");
            Assert.IsFalse(Me.ServerUse(out _), "Hay que esperar");
        }

        [UnityTest]
        public IEnumerator TheLookoutTellsWhereSomethingMoves()
        {
            yield return Become(PlayerLook.Vigia);
            Assert.AreEqual("algo se mueve a tu izquierda, a unos 35 m", PlayerRole.Bearing(Vector3.zero, Vector3.forward, new Vector3(-34f, 3f, 2f), 5f));
            Assert.AreEqual("algo se mueve a tu espalda, a unos 5 m", PlayerRole.Bearing(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -1f), 5f));
            Assert.AreEqual("algo se mueve delante de ti, a unos 20 m", PlayerRole.Bearing(Vector3.zero, Vector3.right, new Vector3(21f, 0f, 0f), 5f));
            Assert.IsTrue(Me.ServerUse(out string why), why);
            Assert.Greater(Me.CooldownLeft, 10f);
            Assert.Less(Me.Traits.StaminaDrain, 1f);
        }

        [UnityTest]
        public IEnumerator TheMedicHealsWounds()
        {
            yield return Become(PlayerLook.Medico);
            var ready = (Unity.Netcode.NetworkVariable<double>)typeof(PlayerRole).GetField("readyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Me);
            var other = SpawnOther(player.transform.position + Vector3.right * 2f);
            yield return Frames(2);
            foreach (var who in new[] { Me, other })
            {
                Assert.IsTrue(who.Vitals.ServerHit(Vector3.zero));
                who.Vitals.ServerRecover();
                Assert.AreEqual(1, who.Vitals.Downs);
            }
            Assert.IsTrue(Me.ServerUse(out _));
            Assert.AreEqual(0, other.Vitals.Downs, "Cura al compañero en área");
            Assert.AreEqual(0, Me.Vitals.Downs, "Y también a sí misma a la vez");
            Assert.Greater(Me.Traits.Speed, 1.05f, "Adrenalina tras curar");
            Assert.AreEqual(Me.Settings.Of(PlayerLook.Medico).Uses - 1, Me.UsesLeft);
            yield return new WaitForSeconds(other.Vitals.Settings.ProtectedSeconds + 0.2f);
            ready.Value = 0d;
            Assert.IsTrue(other.Vitals.ServerHit(Vector3.zero));
            Assert.IsTrue(Me.ServerUse(out _), "Estabiliza al caído sin gastar vendaje");
            Assert.IsTrue(other.Vitals.IsStabilised);
            Assert.LessOrEqual(Me.CooldownLeft, Me.Settings.StabiliseCooldown + 1f, "Espera corta al estabilizar");
        }

        [UnityTest]
        public IEnumerator TheInvestigatorReadsTracks()
        {
            yield return Become(PlayerLook.Investigador);
            Vector3 at = player.transform.position;
            for (int i = 0; i < 4; i++) IncidentSignals.NotifyServerCreatureSample(4242, at + Vector3.forward * (i * 2.5f - 4f), false, true);
            string told = null;
            void Listen(string text, NoticeTopic topic, int who) => told = text;
            PlayerFeedback.LocalInfo += Listen;
            try
            {
                Assert.IsTrue(Me.ServerUse(out _));
                yield return Frames(3);
            }
            finally { PlayerFeedback.LocalInfo -= Listen; }
            StringAssert.StartsWith("Pasó hace", told);
            Assert.Greater(TrailView.Shown, 0, "Las huellas se ven en el suelo");
        }

        [UnityTest]
        public IEnumerator TheScoutBoostsAndWalksQuietlyForAWhile()
        {
            yield return Become(PlayerLook.Explorador);
            Assert.AreEqual(1f, Me.Traits.StepNoise, 0.001f);
            Assert.AreEqual(1f, Me.Traits.Speed, 0.001f);
            Assert.IsTrue(Me.ServerUse(out _));
            yield return Frames(2);
            Assert.IsTrue(Me.IsActive);
            Assert.Less(Me.Traits.StepNoise, 0.2f);
            Assert.Greater(Me.Traits.Speed, 1.15f);
            Assert.AreEqual(0f, Me.Traits.StaminaDrain, 0.001f);
            yield return new WaitForSeconds(Me.Settings.QuietSeconds + 0.5f);
            Assert.IsFalse(Me.IsActive);
            Assert.AreEqual(1f, Me.Traits.StepNoise, 0.001f);
            Assert.AreEqual(1f, Me.Traits.Speed, 0.001f);
        }

        [UnityTest]
        public IEnumerator TheRadioOperatorLocatesTheTeamAndSpendsBattery()
        {
            yield return Become(PlayerLook.Comunicador);
            var torch = player.GetComponent<PlayerFlashlight>();
            torch.ServerSetEquipped(true);
            torch.ServerSetCharge(0.02f);
            SpawnOther(player.transform.position + Vector3.right * 5f);
            yield return Frames(2);
            Assert.IsFalse(Me.ServerUse(out string why), "Sin batería no hay radio");
            Assert.IsNotEmpty(why);
            torch.ServerSetCharge(0.6f);
            Assert.IsFalse(PlayerRole.TeamCall);
            Assert.IsTrue(Me.ServerUse(out _));
            yield return Frames(2);
            Assert.IsTrue(PlayerRole.TeamCall);
            Assert.Greater(PlayerRole.TeamCallLeft, 10f);
            Assert.AreEqual(0.6f - Me.Settings.CallCharge, torch.Charge01, 0.02f);
        }

        [UnityTest]
        public IEnumerator LogisticsHasExtraSlotAndDropsTacticalSupplies()
        {
            yield return Become(PlayerLook.Logistica);
            var bag = player.GetComponent<PlayerInventory>();
            for (float end = Time.time + 3f; bag.Capacity < 5 && Time.time < end;) yield return null;
            Assert.AreEqual(5, bag.Capacity, "Mochila táctica de 5 huecos");
            int before = Object.FindObjectsByType<NetworkPickup>().Length;
            Assert.AreEqual(3, Me.UsesLeft);
            Assert.IsTrue(Me.ServerUse(out _));
            yield return Frames(3);
            Assert.AreEqual(before + 1, Object.FindObjectsByType<NetworkPickup>().Length);
            Assert.AreEqual(2, Me.UsesLeft);
            Assert.IsFalse(Me.ServerUse(out _), "Con espera entre una y otra");
        }

        [UnityTest]
        public IEnumerator NobodyUsesAnAbilityFromTheFloor()
        {
            yield return Become(PlayerLook.Explorador);
            player.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
            Assert.IsFalse(Me.ServerUse(out _));
            Assert.AreEqual(0f, Me.CooldownLeft);
        }
    }

    /// <summary>Del rastro al nombre con una criatura de verdad.</summary>
    public class InvestigatorIdentifiesTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool RolesEnabled => true;

        [UnityTest]
        public IEnumerator TwoPlacesAreEnoughToNameTheCreature()
        {
            yield return WaitGrounded();
            player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Investigador);
            var agent = Object.FindAnyObjectByType<SomethingWaits.Creatures.Core.CreatureSpawner>().ServerSpawn(new Vector3(20f, 0f, 20f), 3, "rastreador");
            agent.enabled = false; // quieta: aquí solo cuenta su rastro
            var me = player.GetComponent<PlayerRole>();
            foreach (var place in new[] { new Vector3(0f, 0.05f, -20f), new Vector3(0f, 0.05f, 0f) })
            {
                yield return TeleportLocal(place);
                for (int i = 0; i < 4; i++) IncidentSignals.NotifyServerCreatureSample(agent.NetworkObjectId, place + Vector3.forward * (i * 2.5f - 4f), false, true);
                Assert.IsEmpty(PlayerRole.Identified);
                for (float end = Time.time + 55f; me.CooldownLeft > 0f && Time.time < end;) yield return null;
                Assert.IsTrue(me.ServerUse(out _));
                yield return Frames(3);
            }
            Assert.AreEqual(MatchSetup.CreatureName("rastreador"), PlayerRole.Identified);
        }
    }
}
