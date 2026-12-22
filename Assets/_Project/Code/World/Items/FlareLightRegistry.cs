using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Fuente de luz real de una bengala encendida (en el suelo o en la mano).
    /// Las criaturas consultan solo su posición física y alcance, nunca quién la encendió ni el inventario.
    /// </summary>
    public interface IFlareLight
    {
        bool IsBurning { get; }
        Vector3 Position { get; }
        float LightRadius { get; }
        float AttractRadius { get; }
        float AttractCooldown { get; }
        Transform IgnoreRoot { get; }
    }

    /// <summary>Registro de bengalas encendidas en el mundo, consultado por CreatureSenses en el host.</summary>
    public static class FlareLightRegistry
    {
        private static readonly List<IFlareLight> Active = new();

        public static IReadOnlyList<IFlareLight> All => Active;

        public static void Add(IFlareLight flare)
        {
            if (flare != null && !Active.Contains(flare)) Active.Add(flare);
        }

        public static void Remove(IFlareLight flare) => Active.Remove(flare);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Active.Clear();
    }

    /// <summary>Jugador derribado que puede recibir reanimación rápida (p. ej. jeringa de adrenalina).</summary>
    public interface IRevivable
    {
        ulong OwnerId { get; }
        Transform Root { get; }
        Vector3 Center { get; }
        bool IsDowned { get; }
        bool IsDead { get; }
        bool IsBeingRevived { get; }
        /// <summary>
        /// Solo host: inicia la reanimación rápida usando el camino habitual de PlayerVitals.
        /// <paramref name="canContinue"/> se comprueba cada fotograma; <paramref name="onCompleted"/> se ejecuta al completarse.
        /// </summary>
        bool ServerBeginFastRevive(ulong reviverClientId, float durationSeconds, Func<bool> canContinue, Action onCompleted);
    }

    /// <summary>Registro de jugadores reanimables, para no acoplar Inventory con Players.</summary>
    public static class RevivableRegistry
    {
        private static readonly List<IRevivable> AllList = new();
        public static IReadOnlyList<IRevivable> All => AllList;
        public static void Add(IRevivable r) { if (r != null && !AllList.Contains(r)) AllList.Add(r); }
        public static void Remove(IRevivable r) => AllList.Remove(r);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => AllList.Clear();
    }

    /// <summary>Inventario capaz de recuperar una cuña al retirarla de una puerta (sin acoplar World a Inventory).</summary>
    public interface IWedgeCarrier
    {
        /// <summary>Solo host: añade la cuña al inventario o la deja en el suelo si está lleno.</summary>
        void ServerRecoverWedge(Vector3 fallbackDropPosition);
    }
}
