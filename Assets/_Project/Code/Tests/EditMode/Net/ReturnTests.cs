using System;
using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Net
{
    /// <summary>Reconexión de 60 s (T-21): a quién se deja volver, hasta cuándo, y cuándo deja de intentarlo el que se cayó.</summary>
    public class ReturnTests
    {
        private ReturnBook book;

        [SetUp] public void SetUp() => book = new ReturnBook();

        private void DropAna(double at)
        {
            book.Enter(1, "ana");
            var record = new PlayerRecord();
            record.SetPlace(new Vector3(3f, 0f, 4f), 90f);
            book.Remember(1, record);
            book.Leave(1, 2, at);
        }

        [Test]
        public void WhoeverDropsCanReturnForSixtySeconds()
        {
            DropAna(100);
            Assert.IsTrue(book.TryFindAbsent("ana", 160, out var record), "A los 60 s justos, todavía");
            Assert.AreEqual((2, true, new Vector3(3f, 0f, 4f)), (record.Slot, record.HasPlace, record.Position));
            Assert.IsFalse(book.TryFindAbsent("ana", 160.1, out _));
            Assert.IsFalse(book.TryFindAbsent("ana", 101, out _), "Pasado el plazo se olvida del todo");
        }

        [Test]
        public void NobodyElseCanUseThatPlace()
        {
            DropAna(0);
            foreach (string other in new[] { "luis", "Ana", "", null }) Assert.IsFalse(book.TryFindAbsent(other, 1, out _), other);
            Assert.IsTrue(book.TryFindAbsent("ana", 1, out _));
        }

        [Test]
        public void ReturningSpendsTheRecordAndDroppingAgainStartsOver()
        {
            DropAna(0);
            book.Enter(5, "ana");
            Assert.IsFalse(book.TryFindAbsent("ana", 1, out _), "Ya está dentro");
            Assert.IsTrue(book.TryFindPresent("ana", out ulong now));
            Assert.AreEqual(5, now);
            book.Leave(5, 2, 50);
            Assert.IsTrue(book.TryFindAbsent("ana", 109, out _));
        }

        [Test]
        public void WithoutAnIdentityNobodyIsRemembered()
        {
            book.Enter(1, null);
            book.Remember(1, new PlayerRecord());
            book.Leave(1, 0, 0);
            Assert.IsFalse(book.TryFindAbsent(null, 1, out _));
            Assert.IsFalse(book.TryFindPresent(null, out _));
        }

        [Test]
        public void AFinishedMatchHasNowhereToReturn()
        {
            DropAna(0);
            book.Enter(2, "luis");
            book.Close();
            book.Leave(2, 1, 1);
            Assert.IsFalse(book.TryFindAbsent("ana", 2, out _));
            Assert.IsFalse(book.TryFindAbsent("luis", 2, out _));
        }

        [Test]
        public void OnlyWhoReturnsEntersAStartedMatch()
        {
            Assert.AreEqual(ConnectionRules.ReasonInMatch, ConnectionRules.Evaluate(1, SessionPhase.InMatch, false).Reason);
            Assert.IsTrue(ConnectionRules.Evaluate(1, SessionPhase.InMatch, false, returning: true).Approved);
            Assert.AreEqual(ConnectionRules.ReasonVersion, ConnectionRules.Evaluate(1, SessionPhase.InMatch, false, sameVersion: false, returning: true).Reason);
            Assert.AreEqual(ConnectionRules.ReasonFull, ConnectionRules.Evaluate(6, SessionPhase.Lobby, false, returning: true).Reason);
        }

        [Test]
        public void ReturnsToTheSameSlotUnlessSomeoneTookIt()
        {
            var slots = new PlayerSlotAllocator();
            for (ulong i = 0; i < 4; i++) slots.Allocate(i);
            slots.Release(1); slots.Release(2);
            Assert.AreEqual(2, slots.Allocate(9, 2));
            Assert.AreEqual(1, slots.Allocate(10, 2), "Cogida: la más baja libre");
        }

        [Test]
        public void ARecordKeepsEachPartSeparately()
        {
            var r = new PlayerRecord();
            r.Put(7); r.Put(2.5f);
            Assert.IsTrue(r.TryGet(out int i)); Assert.IsTrue(r.TryGet(out float f));
            Assert.AreEqual((7, 2.5f), (i, f));
            Assert.IsFalse(r.TryGet(out double _));
        }

        // ---------------- Los intentos ----------------

        [Test]
        public void WithoutInternetItKeepsTryingUntilTheTimeIsUp()
        {
            var plan = new ReturnPlan("K7RM4X", "host", 10);
            int tries = 0;
            for (double now = 10; now < 70; now += 0.5)
            {
                if (!plan.IsDue(now)) continue;
                plan.Tried();
                tries++;
                Assert.IsFalse(plan.IsDue(now + 100), "De uno en uno");
                Assert.AreEqual(RoomError.None, plan.Failed(RoomError.NoService, false, now));
            }
            Assert.Greater(tries, 20);
            Assert.AreEqual(60, plan.SecondsLeft(10));
            Assert.AreEqual(1, plan.SecondsLeft(69.5));
            Assert.IsTrue(plan.IsOver(70));
            Assert.IsFalse(plan.IsDue(70));
        }

        [Test]
        public void AHostWhoLeftStopsItAtOnce()
        {
            Assert.AreEqual(RoomError.HostLeft, new ReturnPlan("K7RM4X", "host", 0).Failed(RoomError.HostLeft, false, 1));
            Assert.AreEqual(RoomError.TooLate, new ReturnPlan("K7RM4X", "host", 0).Failed(RoomError.InMatch, false, 1), "Ya no lo espera");
            Assert.AreEqual(RoomError.Full, new ReturnPlan("K7RM4X", "host", 0).Failed(RoomError.Full, false, 1));
        }

        [Test]
        public void AClosedRoomWhereNobodyAnswersMeansTheHostIsGone()
        {
            var plan = new ReturnPlan("K7RM4X", "host", 0);
            Assert.AreEqual(RoomError.None, plan.Failed(RoomError.NoService, true, 1), "Puede ser un corte suyo: su partida sigue");
            Assert.AreEqual(RoomError.None, plan.Failed(RoomError.NoService, false, 2), "La sala ha vuelto a aparecer: se empieza a contar otra vez");
            for (int i = 1; i < ReturnPlan.GoneAtMost; i++) Assert.AreEqual(RoomError.None, plan.Failed(RoomError.Lost, true, 3));
            Assert.AreEqual(RoomError.HostLeft, plan.Failed(RoomError.NoService, true, 4));
        }

        /// <summary>Sala fingida que contesta cuando la prueba quiere.</summary>
        private sealed class SlowRooms : IRooms
        {
            public readonly Queue<Action<RoomError>> Pending = new();
            public int Left;
            public string Code { get; private set; }
            public void SignIn(Action<RoomError> done) => done(RoomError.None);
            public void Create(Action<RoomError> done) => throw new NotSupportedException();
            public void Join(string code, Action<RoomError> done) => Pending.Enqueue(e => { if (e == RoomError.None) Code = code; done(e); });
            public void Leave() { if (Code != null) Left++; Code = null; }
            public bool Connect(Unity.Netcode.NetworkManager network, bool host) => true;
        }

        [Test]
        public void ALateAnswerDoesNotRuinTheNextAttempt()
        {
            double now = 0;
            int started = 0;
            var rooms = new SlowRooms();
            var flow = new RoomFlow(rooms, host => { Assert.IsFalse(host); started++; return true; }, () => now);
            Assert.IsTrue(flow.Return("K7RM4X", "host", 8));
            now = 9; flow.Tick();
            Assert.AreEqual((RoomState.Failed, RoomError.NoService), (flow.State, flow.Error), "Vuelve a probar antes que una entrada normal");
            Assert.IsTrue(flow.Return("K7RM4X", "host", 8));
            rooms.Pending.Dequeue()(RoomError.None);
            Assert.AreEqual((0, 0), (started, rooms.Left), "La del primero llega tarde, pero es la misma sala");
            rooms.Pending.Dequeue()(RoomError.None);
            Assert.AreEqual((1, RoomState.Entering), (started, flow.State));
            flow.Cancel();
            flow.Return("K7RM4X", "host", 8);
            flow.Cancel();
            rooms.Pending.Dequeue()(RoomError.None);
            Assert.AreEqual(2, rooms.Left, "Cancelado del todo: no se queda dentro");
        }

        // ---------------- Quién hay al otro lado de cada conexión ----------------

        [Test]
        public void SomeoneReturningBeforeTheHostNoticesReplacesTheirOldConnection()
        {
            var peers = new PeerBook<string>();
            var first = peers.Opened("ana", out var none);
            Assert.IsNull(none);
            Assert.IsNull(peers.Greeted("ana", 11, out _), "El primer saludo solo se apunta");
            Assert.IsNull(peers.Greeted("ana", 11, out _));
            // Epic no avisa: solo cambia el saludo.
            var second = peers.Greeted("ana", 22, out var old);
            Assert.AreSame(first, old);
            Assert.AreNotEqual(first.Id, second.Id);
            Assert.IsNull(peers.Opened("ana", out old), "Y si avisa después, no la echa otra vez");
            Assert.IsNull(old);
            // Epic avisa antes que el saludo.
            var third = peers.Opened("ana", out old);
            Assert.AreSame(second, old);
            Assert.IsNull(peers.Greeted("ana", 33, out _));
            Assert.IsTrue(peers.TryGet("ana", out var now));
            Assert.AreSame(third, now);
            Assert.IsFalse(peers.TryGet(first.Id, out _));
            Assert.AreEqual(1, peers.All.Count);
        }

        [Test]
        public void AGreetingThatArrivesBeforeTheConnectionIsNotForgotten()
        {
            var peers = new PeerBook<string>();
            Assert.IsNull(peers.Greeted("ana", 11, out _));
            var first = peers.Opened("ana", out _);
            Assert.IsNotNull(peers.Greeted("ana", 22, out var old));
            Assert.AreSame(first, old);
            peers.Opened("luis", out old);
            Assert.IsNull(old, "Los demás, a lo suyo");
        }

        // ---------------- Vida ----------------

        [Test]
        public void ADownedPlayerReturnsDowned()
        {
            var life = new LifeModel(2, 60f);
            life.Restore(LifeState.Downed, 1, 23f);
            Assert.AreEqual((LifeState.Downed, 1, 23f), (life.State, life.Downs, life.BleedLeft));
            Assert.IsTrue(life.Tick(24f, false), "Y se sigue desangrando");
            life.Restore(LifeState.Standing, 2, 0f);
            life.Hit();
            Assert.AreEqual(LifeState.Dead, life.State, "Las caídas de antes cuentan");
            life.Restore(LifeState.Dead, 3, 0f);
            Assert.IsFalse(life.Recover());
        }
    }
}
