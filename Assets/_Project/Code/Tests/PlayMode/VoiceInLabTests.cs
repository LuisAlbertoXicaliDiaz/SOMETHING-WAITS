using System.Collections;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.Voice;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>La voz en el laboratorio de verdad, pasando por la sala y la cinemática como en una partida.</summary>
    public abstract class VoiceInMatch : HostSceneFixture
    {
        private const string Theirs = "voz-99";
        private FakeRooms rooms;

        protected override bool LobbyEnabled => true;
        protected override bool IntroEnabled => true;

        [OneTimeSetUp] public void Fake() => SessionService.RoomsFactory = () => rooms = new FakeRooms { Port = TestPort };
        [OneTimeTearDown] public void Real() => SessionService.RoomsFactory = () => new EpicRooms();

        /// <summary>Visto por el usuario el 2026-12-30: se le oía igual al otro lado del mapa.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator AfterTheLobbyAndTheIntroVoiceDependsOnDistance()
        {
            var old = session;
            old.Leave();
            float limit = Time.unscaledTime + 30f;
            while (Time.unscaledTime < limit && (old != null || LoadingScreen.IsTravelling || Object.FindAnyObjectByType<SessionService>() == null)) yield return null;
            yield return new WaitForSeconds(0.5f);
            session = Object.FindAnyObjectByType<SessionService>();
            Assert.IsTrue(session.Rooms.Create());
            yield return new WaitForSeconds(1f);
            player = session.Network.LocalClient.PlayerObject;
            rooms.Line.People[Theirs] = new VoiceBuffer();
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + Vector3.forward, Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var who = go.GetComponent<PlayerIdentity>();
            who.ServerSetVoice(Theirs);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            yield return Say();
            Assert.AreEqual(0f, VoiceChat.SpeakerOf(who).Source.spatialBlend, "En la sala, sin distancia");
            LabMission.Instance.ServerCloseLobby();
            yield return Frames(3);
            typeof(LabMission).GetMethod("OnStarted", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(LabMission.Instance, null);
            yield return Frames(3);
            Assert.IsTrue(IntroSequence.IsPlaying);
            for (float until = Time.unscaledTime + 60f; Time.unscaledTime < until && IntroSequence.IsPlaying;) yield return null;
            yield return new WaitForSeconds(1f);
            float before = float.MaxValue;
            foreach (float metres in new[] { 2f, 18f, 30f, 60f })
            {
                go.transform.position = player.transform.position + Vector3.forward * metres;
                yield return Say();
                var speaker = VoiceChat.SpeakerOf(who);
                Assert.AreEqual(metres < VoiceSettings.Current.MaxDistance, speaker.IsPlaying, $"{metres} m");
                if (!speaker.IsPlaying) continue;
                Assert.AreEqual(1f, speaker.Source.spatialBlend);
                Assert.Less(speaker.Gain, before * 0.5f, $"{metres} m");
                before = speaker.Gain;
            }
        }

        private IEnumerator Say()
        {
            var loud = new short[960];
            System.Array.Fill(loud, (short)12000);
            for (float until = Time.unscaledTime + 0.5f; Time.unscaledTime < until;)
            {
                rooms.Line.People[Theirs].Write(loud, 1, 48000);
                yield return null;
            }
        }
    }

    public sealed class VoiceInLabTests : VoiceInMatch { protected override string SceneToLoad => LabCaptureTests.LabScene; }
    public sealed class VoiceInForestTests : VoiceInMatch { protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity"; }
}
