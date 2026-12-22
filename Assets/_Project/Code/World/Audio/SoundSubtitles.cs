using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    public readonly struct SoundSubtitleEntry
    {
        public readonly string Text;
        public readonly string Direction;
        public readonly double CreatedAt;
        public readonly double ExpiresAt;

        public SoundSubtitleEntry(string text, string direction, double createdAt, double expiresAt)
        {
            Text = text;
            Direction = direction;
            CreatedAt = createdAt;
            ExpiresAt = expiresAt;
        }

        public string Formatted => string.IsNullOrEmpty(Direction) ? Text : $"{Text} ({Direction})";
    }

    /// <summary>
    /// Lógica pura de subtítulos de sonidos: filtra por alcance audible real, calcula dirección relativa
    /// (delante, detrás, izquierda, derecha), agrupa repeticiones cercanas y caduca entradas antiguas.
    /// Nunca nombra ni describe criaturas (D-07).
    /// </summary>
    public sealed class SoundSubtitleLog
    {
        private readonly List<SoundSubtitleEntry> entries = new();
        private readonly int maxEntries;
        private readonly float defaultDuration;
        private readonly float dedupeWindow;

        public IReadOnlyList<SoundSubtitleEntry> Entries => entries;

        public SoundSubtitleLog(int maxEntries = 4, float defaultDuration = 2.6f, float dedupeWindow = 0.85f)
        {
            this.maxEntries = Math.Max(1, maxEntries);
            this.defaultDuration = Math.Max(0.4f, defaultDuration);
            this.dedupeWindow = Math.Max(0f, dedupeWindow);
        }

        public void Clear() => entries.Clear();

        public void Prune(double now)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
                if (entries[i].ExpiresAt <= now) entries.RemoveAt(i);
        }

        /// <summary>Calcula la dirección relativa en el plano horizontal respecto a la mirada del oyente.</summary>
        public static string RelativeDirection(Vector3 listenerPos, Vector3 listenerForward, Vector3 soundPos)
        {
            Vector3 to = soundPos - listenerPos;
            to.y = 0f;
            if (to.sqrMagnitude < 0.25f) return string.Empty;
            Vector3 fwd = new Vector3(listenerForward.x, 0f, listenerForward.z);
            if (fwd.sqrMagnitude < 1e-4f) return string.Empty;
            float angle = Vector3.SignedAngle(fwd.normalized, to.normalized, Vector3.up);
            if (Mathf.Abs(angle) <= 42f) return "delante";
            if (Mathf.Abs(angle) >= 138f) return "detrás";
            return angle < 0f ? "izquierda" : "derecha";
        }

        /// <summary>Registra un sonido espacial solo si está dentro de su alcance audible.</summary>
        public bool TryAddSpatial(
            string neutralLabel,
            Vector3 soundPos,
            float audibleRange,
            Vector3 listenerPos,
            Vector3 listenerForward,
            double now,
            float? duration = null)
        {
            if (string.IsNullOrEmpty(neutralLabel) || audibleRange <= 0f) return false;
            if (Vector3.Distance(listenerPos, soundPos) > audibleRange) return false;
            string dir = RelativeDirection(listenerPos, listenerForward, soundPos);
            return AddInternal(neutralLabel, dir, now, duration ?? defaultDuration);
        }

        /// <summary>Registra un sonido local no direccional (p. ej. latido acelerado).</summary>
        public bool TryAddLocal(string neutralLabel, double now, float? duration = null)
        {
            if (string.IsNullOrEmpty(neutralLabel)) return false;
            return AddInternal(neutralLabel, string.Empty, now, duration ?? defaultDuration);
        }

        private bool AddInternal(string text, string direction, double now, float duration)
        {
            Prune(now);
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].Text, text, StringComparison.Ordinal) &&
                    string.Equals(entries[i].Direction, direction, StringComparison.Ordinal))
                {
                    if (now - entries[i].CreatedAt < dedupeWindow)
                    {
                        entries[i] = new SoundSubtitleEntry(text, direction, entries[i].CreatedAt, now + duration);
                        return false;
                    }
                    // Se renueva en su sitio: un sonido que se repite (latido, vapor) no va saltando de línea.
                    entries[i] = new SoundSubtitleEntry(text, direction, now, now + duration);
                    return true;
                }
            }

            entries.Add(new SoundSubtitleEntry(text, direction, now, now + duration));
            while (entries.Count > maxEntries) entries.RemoveAt(0);
            return true;
        }
    }

    /// <summary>
    /// Canal local de subtítulos de sonidos. Solo registra lo que el jugador local puede oír de verdad.
    /// </summary>
    public static class SoundSubtitles
    {
        private static readonly SoundSubtitleLog Log = new();
        private static Camera[] camBuffer = new Camera[8];

        public static IReadOnlyList<SoundSubtitleEntry> Active
        {
            get
            {
                Log.Prune(Time.unscaledTimeAsDouble);
                return Log.Entries;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Log.Clear();
            camBuffer = new Camera[8];
        }

        public static void Clear() => Log.Clear();

        public static void ReportSpatial(string neutralLabel, Vector3 worldPosition, float audibleRange)
        {
            if (!AccessibilityPreferences.SoundSubtitles) return;
            var cam = FindListenerCamera();
            if (cam == null) return;
            Log.TryAddSpatial(neutralLabel, worldPosition, audibleRange, cam.transform.position, cam.transform.forward, Time.unscaledTimeAsDouble);
        }

        public static void ReportLocal(string neutralLabel, float duration = 2.0f)
        {
            if (!AccessibilityPreferences.SoundSubtitles) return;
            Log.TryAddLocal(neutralLabel, Time.unscaledTimeAsDouble, duration);
        }

        private static Camera FindListenerCamera()
        {
            int count = Camera.allCamerasCount;
            if (count <= 0) return null;
            if (count > camBuffer.Length) camBuffer = new Camera[count];
            int n = Camera.GetAllCameras(camBuffer);
            Camera active = null;
            for (int i = 0; i < n; i++)
            {
                var c = camBuffer[i];
                if (active == null && c != null && c.isActiveAndEnabled && c.targetTexture == null) active = c;
                camBuffer[i] = null;
            }
            return active;
        }
    }
}
