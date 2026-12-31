using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Net;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Net
{
    /// <summary>Salas con código: los signos, las casillas, los pasos para crear y entrar, y que cada fallo diga qué hacer.</summary>
    public class RoomTests
    {
        /// <summary>Sala fingida: guarda las respuestas pendientes para darlas cuando la prueba quiera.</summary>
        private sealed class FakeRooms : IRooms
        {
            public readonly Queue<(string what, Action<RoomError> done)> Pending = new();
            public int Left;
            public string Code { get; private set; }
            public void SignIn(Action<RoomError> done) => Pending.Enqueue(("signin", done));
            public void Create(Action<RoomError> done) => Pending.Enqueue(("create", e => { if (e == RoomError.None) Code = "K7RM4X"; done(e); }));
            public void Join(string code, Action<RoomError> done) => Pending.Enqueue(("join " + code, e => { if (e == RoomError.None) Code = code; done(e); }));
            public void Leave() { if (Code != null) Left++; Code = null; }
            public bool Connect(Unity.Netcode.NetworkManager network, bool host) => true;
            public string Answer(RoomError e = RoomError.None) { var (what, done) = Pending.Dequeue(); done(e); return what; }
        }

        private FakeRooms rooms;
        private List<bool> started;
        private bool starts;
        private double now;
        private RoomFlow flow;

        [SetUp]
        public void SetUp()
        {
            rooms = new FakeRooms();
            started = new List<bool>();
            starts = true;
            now = 0;
            flow = new RoomFlow(rooms, host => { started.Add(host); return starts; }, () => now);
        }

        [Test]
        public void CodesAreReadableAndTypedFreely()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < 2000; i++) { string c = RoomCode.New(); Assert.AreEqual(c, RoomCode.Clean(c)); seen.Add(c); }
            Assert.Greater(seen.Count, 1995);
            foreach (char c in "0O1IL") Assert.IsFalse(RoomCode.Alphabet.Contains(c), "Se confunden al leerlos en voz alta");
            Assert.AreEqual("K7QX2M", RoomCode.Clean(" k7q-x2m \n"));
            foreach (string bad in new[] { null, "", "K7QX2", "K7QX2MM", "K7QX20", "K7QX2!" }) Assert.IsNull(RoomCode.Clean(bad), bad);
        }

        [Test]
        public void PastingFindsTheCodeInsideASentence()
        {
            Assert.AreEqual("K7RM4X", RoomCode.Find("Código: K7RM4X"));
            Assert.AreEqual("K7RM4X", RoomCode.Find("entra ya,\nk7rm4x.\n"));
            Assert.IsNull(RoomCode.Find("vamos dentro ahora"), "Una palabra corriente no es un código");
            Assert.IsNull(RoomCode.Find("K7RM4X o K7RM4Y"), "Con dos no se sabe cuál");
            Assert.IsNull(RoomCode.Find(new string('A', 100000)));
        }

        [Test]
        public void TheSixBoxesAdvanceEraseAndPaste()
        {
            var e = new CodeEntry();
            Assert.AreEqual(6, e.Missing);
            foreach (char c in "k7r") Assert.IsTrue(e.Type(c));
            Assert.AreEqual(3, e.At);
            Assert.AreEqual('K', e[0]);
            foreach (char bad in "0oO1iIlL!ñ ") Assert.IsFalse(e.Type(bad), bad.ToString());
            Assert.AreEqual(3, e.At, "Un signo que no existe no avanza");
            Assert.IsNull(e.Code);
            e.Erase();
            Assert.AreEqual(2, e.At, "En una casilla vacía se borra la anterior");
            Assert.AreEqual(4, e.Missing);
            Assert.IsFalse(e.Paste("nada que pegar"));
            Assert.AreEqual(4, e.Missing, "Pegar otra cosa no estropea lo escrito");
            Assert.IsTrue(e.Paste("k7rm4x"));
            Assert.AreEqual("K7RM4X", e.Code);
            e.Erase();
            Assert.AreEqual('\0', e[5]);
            Assert.AreEqual(5, e.At);
            for (int i = 0; i < 9; i++) e.Erase();
            Assert.AreEqual((6, 0), (e.Missing, e.At));
        }

        [Test]
        public void AGamepadCanWriteAnyCode()
        {
            var e = new CodeEntry();
            foreach (char c in "9A2ZKM")
            {
                for (int i = 0; e[e.At] != c; i++) { Assert.Less(i, RoomCode.Alphabet.Length + 1); e.Turn(1); }
                e.Move(1);
            }
            Assert.AreEqual("9A2ZKM", e.Code);
            e.MoveTo(1);
            e.Turn(-1);
            Assert.AreEqual('9', e[1], "Da la vuelta");
        }

        [Test]
        public void PressingCreateTwiceOpensOneRoom()
        {
            Assert.IsTrue(flow.Create());
            Assert.IsFalse(flow.Create());
            Assert.IsNull(flow.Code);
            Assert.AreEqual("signin", rooms.Answer());
            Assert.IsFalse(flow.Create());
            Assert.AreEqual("create", rooms.Answer());
            Assert.AreEqual((RoomState.Open, "K7RM4X"), (flow.State, flow.Code));
            CollectionAssert.AreEqual(new[] { true }, started);
            Assert.IsEmpty(rooms.Pending);
        }

        [Test]
        public void CancellingWhileEpicAnswersLeavesNothingBehind()
        {
            flow.Join("k7rm4x");
            rooms.Answer();
            flow.Cancel();
            Assert.AreEqual("join K7RM4X", rooms.Answer(), "Llega tarde");
            Assert.AreEqual(RoomState.Idle, flow.State);
            Assert.IsEmpty(started, "No se entra después de cancelar");
            Assert.AreEqual(1, rooms.Left, "Y se deja la sala en la que se había entrado");
        }

        [Test]
        public void AfterLeavingAnotherRoomCanBeOpened()
        {
            for (int i = 1; i <= 3; i++)
            {
                Assert.IsTrue(flow.Create());
                rooms.Answer(); rooms.Answer();
                Assert.AreEqual(RoomState.Open, flow.State);
                flow.Stopped(RoomError.None);
                Assert.AreEqual((RoomState.Idle, i), (flow.State, rooms.Left));
            }
        }

        [Test]
        public void EveryFailureStopsAndCanBeRetried([Values(RoomError.NotFound, RoomError.Full, RoomError.NoService, RoomError.NoKeys, RoomError.NoLibrary, RoomError.Unknown)] RoomError why)
        {
            flow.Join("K7RM4X");
            rooms.Answer(); rooms.Answer(why);
            Assert.AreEqual((RoomState.Failed, why), (flow.State, flow.Error));
            Assert.IsTrue(flow.Join("K7RM4X"));
            Assert.AreEqual(RoomError.None, flow.Error);
        }

        [Test]
        public void TheHostSayingNoIsTold([Values(RoomError.InMatch, RoomError.OtherVersion, RoomError.Full, RoomError.HostLeft)] RoomError why)
        {
            flow.Join("K7RM4X");
            rooms.Answer(); rooms.Answer();
            Assert.AreEqual(RoomState.Entering, flow.State);
            flow.Stopped(why);
            Assert.AreEqual((RoomState.Failed, why, 1), (flow.State, flow.Error, rooms.Left));
        }

        [Test]
        public void NobodyAnsweringIsNotForever()
        {
            flow.Join("K7RM4X");
            now = RoomFlow.Patience - 1; flow.Tick();
            Assert.AreEqual(RoomState.Searching, flow.State);
            rooms.Answer(); rooms.Answer();
            now += RoomFlow.Patience - 1; flow.Tick();
            Assert.AreEqual(RoomState.Entering, flow.State, "Al entrar se vuelve a contar");
            now += 2; flow.Tick();
            Assert.AreEqual((RoomState.Failed, RoomError.NoService), (flow.State, flow.Error));
            now += 100; flow.Create(); rooms.Answer(); rooms.Answer(); now += 1000; flow.Tick();
            Assert.AreEqual(RoomState.Open, flow.State, "Una sala abierta no caduca");
        }

        [Test]
        public void EveryErrorSaysWhatToDoAndHasItsStamp()
        {
            foreach (RoomError e in Enum.GetValues(typeof(RoomError)))
            {
                if (e == RoomError.None) continue;
                var (what, fix) = RoomFlow.Explain(e);
                Assert.IsNotEmpty(what); Assert.IsNotEmpty(fix);
                StringAssert.DoesNotContain("IP", what + fix);
                StringAssert.DoesNotContain("puerto", (what + fix).ToLowerInvariant());
            }
        }

        [Test]
        public void TheHostRejectsOtherVersionsAndNetcodesOwnWordsNeverShow()
        {
            Assert.AreEqual(ConnectionRules.ReasonVersion, ConnectionRules.Evaluate(1, SessionPhase.Lobby, false, sameVersion: false).Reason);
            Assert.AreEqual(ConnectionRules.ReasonFull, ConnectionRules.Evaluate(6, SessionPhase.Lobby, false).Reason);
            Assert.AreEqual(RoomError.OtherVersion, ConnectionRules.ErrorOf(ConnectionRules.ReasonVersion));
            Assert.AreEqual(RoomError.InMatch, ConnectionRules.ErrorOf(ConnectionRules.ReasonInMatch));
            Assert.AreEqual(RoomError.Full, ConnectionRules.ErrorOf(ConnectionRules.ReasonFull));
            Assert.AreEqual(RoomError.HostLeft, ConnectionRules.ErrorOf("Disconnected due to host shutting down."));
            Assert.AreEqual(RoomError.Lost, ConnectionRules.ErrorOf(null), "Sin despedida es un corte, no que el anfitrión se haya ido");
            Assert.AreEqual(RoomError.Lost, ConnectionRules.ErrorOf("[Disconnect Event][Client-1][TransportClientId-0][ProtocolTimeout] "));
        }

        [Test]
        public void BigMessagesFromTwoPlayersDoNotMix()
        {
            var random = new System.Random(4);
            foreach (int size in new[] { 0, 1, 1168, 1169, 1170, 2338, 200000 })
            {
                byte[] a = new byte[size], b = new byte[size];
                random.NextBytes(a); random.NextBytes(b);
                var pa = Fragments.Split(new ArraySegment<byte>(a), 1170).ToList();
                var pb = Fragments.Split(new ArraySegment<byte>(b), 1170).ToList();
                Fragments.Joiner ja = new(), jb = new();
                for (int i = 0; i < pa.Count; i++)
                {
                    Assert.LessOrEqual(pa[i].Count, 1170);
                    bool last = i == pa.Count - 1;
                    Assert.AreEqual(last, ja.Add(pa[i].Array, pa[i].Count, out var ra));
                    Assert.AreEqual(last, jb.Add(pb[i].Array, pb[i].Count, out var rb));
                    if (last) { CollectionAssert.AreEqual(a, ra.ToArray()); CollectionAssert.AreEqual(b, rb.ToArray()); }
                }
            }
        }

        /// <summary>«Quitar IP y puerto de las interfaces» (usuario, 2026-12-26): ningún texto de pantalla los nombra.</summary>
        [Test]
        public void NoScreenMentionsAddressesOrPorts()
        {
            var bad = new List<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/Code/UI"), "*.cs", SearchOption.AllDirectories))
                foreach (string line in File.ReadAllLines(file))
                {
                    string code = line.Split(new[] { "//" }, StringSplitOptions.None)[0];
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(code, "\"([^\"]*)\""))
                        if (System.Text.RegularExpressions.Regex.IsMatch(m.Value, @"\bIP\b|[Pp]uerto|PUERTO|127\.0")) bad.Add(Path.GetFileName(file) + ": " + m.Value);
                }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
