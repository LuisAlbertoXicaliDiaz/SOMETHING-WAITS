using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// El golpe llega pronto, pero se avisa y se puede esquivar. El jugador está de espaldas en el pasillo y responde al aviso.
    /// Resultados en BuildLogs/captura.txt.
    /// </summary>
    public class CaptureTimingTests : HostSceneFixture
    {
        private const float Reaction = 0.25f;
        private static readonly FieldInfo Velocity = typeof(PlayerMotor).GetField("horizontalVelocity", BindingFlags.Instance | BindingFlags.NonPublic);
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        public enum Reply { Quieto, QuietoYCorre, Andando, AndandoYCorre }

        [UnityTest]
        public IEnumerator TheBlowIsQuickButFair([Values("rastreador", "huesped", "observador")] string id, [Values] Reply reply)
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -9f));
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            CreatureSpawner.ForcedId = id;
            var agent = spawner.ServerSpawn(new Vector3(0f, 0f, -12.2f), 5);
            agent.transform.rotation = Quaternion.identity;
            float warned = -1f, struck = -1f, from = 0f, gap = 0f;
            agent.Acted += a =>
            {
                float d = Vector3.Distance(agent.transform.position, player.transform.position);
                if (a == CreatureAction.WindUp && warned < 0f) { warned = Time.time; from = d; }
                if (a == CreatureAction.Strike && warned > 0f && struck < 0f) { struck = Time.time; gap = d; }
            };
            var input = player.GetComponent<PlayerInputReader>();
            var vitals = player.GetComponent<PlayerVitals>();
            float limit = Time.time + 12f;
            bool walking = false;
            while (struck < 0f && Time.time < limit)
            {
                float since = warned < 0f ? -1f : Time.time - warned;
                bool run = (reply is Reply.QuietoYCorre or Reply.AndandoYCorre) && since >= Reaction;
                if (since >= 0f && !walking && (reply is Reply.Andando or Reply.AndandoYCorre))
                {
                    // En el instante del aviso ya va a paso normal, alejándose.
                    walking = true;
                    Velocity.SetValue(motor, player.transform.forward * 3.2f);
                }
                bool walk = walking;
                input.Simulated = new PlayerInputFrame { Move = run || walk ? Vector2.up : Vector2.zero, SprintHeld = run };
                yield return null;
            }
            input.Simulated = null;
            yield return Frames(2);
            Assert.Greater(warned, 0f, "Llegó a avisar");
            Assert.Greater(struck, 0f, "Llegó a golpear");
            string line = $"{id,-11} {reply,-14} aviso {(struck - warned) * 1000f,4:0} ms  distancia {from:0.00} -> {gap:0.00} m  {(vitals.IsDowned ? "CAPTURADO" : "se libra")}";
            Debug.Log("[CAPTURA] " + line);
            File.AppendAllText("BuildLogs/captura.txt", line + "\n");
            Assert.That(struck - warned, Is.InRange(0.35f, 0.60f), "Rápido, pero se percibe");
            // De quieto a correr en un cuarto de segundo no siempre da tiempo: se anota, no se exige.
            if (reply != Reply.QuietoYCorre) Assert.AreEqual(reply != Reply.AndandoYCorre, vitals.IsDowned);
        }
    }
}
