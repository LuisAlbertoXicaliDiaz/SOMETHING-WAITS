using System;
using System.Collections;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Decide si conviene la sincronía vertical: en un equipo que no llega al monitor, los fotogramas caen a la mitad.
    /// Lógica pura, testeable en EditMode.
    /// </summary>
    public sealed class AdaptiveVSync
    {
        private const float Smoothing = 0.5f, SlowSeconds = 2f, FirstWait = 3f, LongestWait = 60f, FailedRetry = 10f;

        private float average, slowFor, fastFor, syncedFor, wait = FirstWait;
        private bool retried;

        public bool Sync { get; private set; } = true;

        public void Reset()
        {
            Sync = true;
            retried = false;
            wait = FirstWait;
            average = slowFor = fastFor = syncedFor = 0f;
        }

        /// <param name="frameSeconds">Con sincronía, lo que dura el fotograma; sin ella, lo que cuesta de verdad.</param>
        /// <param name="dt">Tiempo transcurrido.</param>
        public bool Step(float frameSeconds, float refreshHz, float dt)
        {
            if (refreshHz <= 0f || frameSeconds <= 0f || frameSeconds > 0.25f || dt > 0.25f) return Sync; // cargas
            float interval = 1f / refreshHz;
            if (average <= 0f) average = interval;
            // Un tirón suelto pesa como mucho tres intervalos.
            average += (Math.Min(frameSeconds, interval * 3f) - average) * Math.Min(1f, dt / Smoothing);

            if (Sync)
            {
                syncedFor += dt;
                slowFor = average > interval * 1.15f ? slowFor + dt : 0f;
                if (slowFor < SlowSeconds) return true;
                wait = retried && syncedFor < FailedRetry ? Math.Min(wait * 2f, LongestWait) : FirstWait;
                Switch(false, interval);
            }
            else
            {
                fastFor = average < interval * 0.8f ? fastFor + dt : 0f;
                if (fastFor < wait) return false;
                retried = true;
                Switch(true, interval);
            }
            return Sync;
        }

        private void Switch(bool sync, float interval)
        {
            Sync = sync;
            average = interval;
            slowFor = fastFor = syncedFor = 0f;
        }
    }

    /// <summary>Aplica <see cref="AdaptiveVSync"/> en el juego compilado.</summary>
    [DefaultExecutionOrder(-32000)]
    internal sealed class AdaptiveVSyncDriver : MonoBehaviour
    {
        private static AdaptiveVSyncDriver instance;

        private readonly AdaptiveVSync logic = new();
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private readonly WaitForEndOfFrame endOfFrame = new();
        private double started;
        private float busy;

        /// <param name="wanted">Sincronía activada y sin límite propio. Vuelve a empezar desde sincronizado.</param>
        public static void Configure(bool wanted)
        {
            if (Application.isEditor) return;
            if (instance == null)
            {
                if (!wanted) return;
                var go = new GameObject("Sincronía (ajustes)") { hideFlags = HideFlags.DontSave };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AdaptiveVSyncDriver>();
            }
            instance.logic.Reset();
            instance.gameObject.SetActive(wanted);
        }

        private void OnEnable()
        {
            started = Time.realtimeSinceStartupAsDouble;
            busy = 0f;
            StartCoroutine(MeasureWork());
        }

        private IEnumerator MeasureWork()
        {
            while (true)
            {
                yield return endOfFrame;
                busy = (float)(Time.realtimeSinceStartupAsDouble - started);
            }
        }

        private void Update()
        {
            started = Time.realtimeSinceStartupAsDouble;
            float hz = (float)Screen.currentResolution.refreshRateRatio.value, dt = Time.unscaledDeltaTime;
            if (hz <= 0f) return;
            bool was = logic.Sync;
            bool sync = logic.Step(was ? dt : Cost(dt, 1f / hz), hz, dt);
            if (sync == was) return;
            QualitySettings.vSyncCount = sync ? 1 : 0;
            Application.targetFrameRate = sync ? -1 : Mathf.RoundToInt(hz);
        }

        /// <summary>
        /// Sin sincronía el tope esconde lo que cuesta el fotograma. Se usan los tiempos de Unity si los hay;
        /// si no, el trabajo del procesador. Si ni así llega al monitor, cuenta lo que ha durado.
        /// </summary>
        private float Cost(float delta, float interval)
        {
            if (delta > interval * 1.05f) return delta;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                var t = timing[0];
                double ms = Math.Max(t.gpuFrameTime, Math.Max(t.cpuMainThreadFrameTime, t.cpuRenderThreadFrameTime));
                if (ms > 0) return (float)(ms / 1000);
            }
            return busy;
        }
    }
}
