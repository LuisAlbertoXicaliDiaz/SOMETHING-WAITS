using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using ThreadPriority = System.Threading.ThreadPriority;

namespace SomethingWaits.World
{
    /// <summary>
    /// Prepara al cargar un mapa lo que, si no, se preparaba la primera vez que sonaba o se veía (parones en equipos modestos):
    /// los sonidos grabados, las mallas de los prefabs de red y los sonidos generados. Los generados se calculan en un hilo aparte
    /// y aquí solo se crean los clips, por pasos y con un presupuesto por fotograma. Una vez por sesión y mapa. Si algo se pide antes
    /// de llegarle, se carga como siempre. Solo presentación, en cada equipo.
    /// </summary>
    public sealed class LoadWarmup : MonoBehaviour
    {
        private const float CoveredBudget = 0.006f, PlayingBudget = 0.001f;
        private const int LoadsAtOnce = 4;
        /// <summary>Lo que devuelve un paso cuando en este fotograma no queda nada más que esperar.</summary>
        private static readonly object Wait = new();

        private static readonly Dictionary<string, (Func<IEnumerable<object>> Steps, MatchMap? Only)> sources = new();
        private static readonly HashSet<MatchMap> done = new();
        private static LoadWarmup current;
        private static Synthesis lastSynthesis;

        /// <summary>Lo dice la pantalla de carga: mientras tapa, el presupuesto es mayor y se dibujan las mallas.</summary>
        public static Func<bool> Covered { get; set; }
        public static bool Busy => current != null;
        /// <summary>De 0 a 1, para la barra de carga.</summary>
        public static float Progress => current != null ? current.progress : 1f;
        /// <summary>Lo preparado la última vez (pruebas).</summary>
        public static int LastSounds { get; private set; }
        public static int LastMeshes { get; private set; }
        public static int LastErrors { get; private set; }
        public static bool LastFinished { get; private set; }

        private float progress;
        private WarmupGraphics graphics;
        private Synthesis synthesis;
        private Meter recordedTime, meshTime, clipTime;
        private int meshesLeft;
        private float longestLoadingFrame;

        private static bool IsCovered => Covered != null && Covered();

        /// <summary>Tiempo sumado de una clase de paso y el más largo, con su nombre.</summary>
        private struct Meter
        {
            public double Total, Longest;
            public string Name;

            public void Add(long since, string name)
            {
                double seconds = (Stopwatch.GetTimestamp() - since) / (double)Stopwatch.Frequency;
                Total += seconds;
                if (seconds <= Longest) return;
                Longest = seconds;
                Name = name;
            }

            public override string ToString() => Name == null ? "0 ms" : $"{Total * 1000.0:0} ms (paso más largo {Longest * 1000.0:0.0} ms, {Name})";
        }

        /// <summary>El hilo de síntesis: recorre los pasos en modo «solo calcular». Se cancela entre sonido y sonido.</summary>
        private sealed class Synthesis
        {
            private volatile bool cancelled, finished;
            private volatile int sourcesDone, errors;
            private Thread thread;
            public Meter Time;

            public bool Finished => finished;
            public int SourcesDone => sourcesDone;
            public int Errors => errors;
            public void Cancel() => cancelled = true;

            public void Start(List<Func<IEnumerable<object>>> steps, Synthesis previous)
            {
                thread = new Thread(() =>
                {
                    previous?.thread.Join(); // nunca dos a la vez
                    ProceduralSounds.ComputingOnly = true;
                    foreach (var source in steps)
                    {
                        if (cancelled) break;
                        try
                        {
                            using var step = source().GetEnumerator();
                            while (!cancelled)
                            {
                                ProceduralSounds.LastComputed = null;
                                long since = Stopwatch.GetTimestamp();
                                if (!step.MoveNext()) break;
                                if (ProceduralSounds.LastComputed != null) Time.Add(since, ProceduralSounds.LastComputed);
                            }
                        }
                        catch (Exception e) { errors++; Debug.LogException(e); }
                        sourcesDone++;
                    }
                    finished = true;
                })
                { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "SintesisDeSonidos" };
                thread.Start();
            }
        }

        /// <summary>Sonidos generados por código: <paramref name="steps"/> genera uno por paso.</summary>
        public static void AddSounds(string key, Func<IEnumerable<object>> steps, MatchMap? only = null) => sources[key] = (steps, only);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastSynthesis?.Cancel();
            lastSynthesis = null;
            current = null;
            done.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            AddSounds("Mundo", ProceduralSounds.PrewarmSteps);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= CancelSynthesis;
            Application.quitting += CancelSynthesis;
        }

        private static void CancelSynthesis() => lastSynthesis?.Cancel();

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Begin();
        }

        /// <summary>Olvida lo ya preparado y empieza otra vez (pruebas).</summary>
        public static void Restart()
        {
            done.Clear();
            Begin();
        }

        private static void Begin()
        {
            if (current != null)
            {
                current.StopAllCoroutines();
                current.Release();
                Destroy(current.gameObject);
                current = null;
            }
            var go = new GameObject("CalentamientoDeCarga");
            DontDestroyOnLoad(go);
            current = go.AddComponent<LoadWarmup>();
            current.StartCoroutine(current.Run());
        }

        private IEnumerator Run()
        {
            yield return null; // que la escena termine de despertar

            var network = NetworkManager.Singleton;
            var map = MatchMaps.Current;
            if (network == null || done.Contains(map)) { End(); yield break; } // escena sin partida, o ya hecho

            LastSounds = LastMeshes = LastErrors = 0;
            LastFinished = false;
            var work = Work(network, map);
            var clock = new Stopwatch();
            bool more = true;
            while (more)
            {
                float budget = IsCovered ? CoveredBudget : PlayingBudget;
                clock.Restart();
                do
                {
                    try { more = work.MoveNext(); }
                    catch (Exception e) { LastErrors++; Debug.LogException(e); End(); yield break; }
                }
                while (more && work.Current != Wait && clock.Elapsed.TotalSeconds < budget);
                if (more) yield return null;
            }
            done.Add(map);
            LastErrors += synthesis.Errors;
            LastFinished = true;
            ProceduralSounds.DropComputed(); // lo que sobre (ya pedido por otro lado) no se guarda
            if (Debug.isDebugBuild) // editor y Development Build
                Debug.Log($"[Calentamiento] {MatchMaps.NameOf(map)}: {LastSounds} sonidos y {LastMeshes} mallas" +
                          (meshesLeft > 0 ? $" ({meshesLeft} sin dibujar)" : "") + ".\n" +
                          $"Grabados (hilo principal): {recordedTime}; fotograma más largo mientras cargaban {longestLoadingFrame * 1000f:0} ms.\n" +
                          $"Mallas: {meshTime}.\n" +
                          $"Síntesis (hilo de fondo): {synthesis.Time}.\n" +
                          $"Creación de clips (hilo principal): {clipTime}.");
            End();
        }

        private IEnumerator<object> Work(NetworkManager network, MatchMap map)
        {
            var names = WarmupSounds.For(map);
            var steps = new List<Func<IEnumerable<object>>>();
            foreach (var source in sources.Values)
                if (source.Only == null || source.Only == map) steps.Add(source.Steps);

            synthesis = new Synthesis();
            synthesis.Start(steps, lastSynthesis);
            lastSynthesis = synthesis;

            // En -batchmode o sin gráfica no hay nada que subir.
            if (!Application.isBatchMode && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                long since = Stopwatch.GetTimestamp();
                graphics = new WarmupGraphics(network, transform);
                meshTime.Add(since, "recoger los prefabs");
            }
            int units = names.Count + steps.Count * 2 + (graphics?.Count ?? 0), finished = 0;
            void Advance() => progress = (finished + synthesis.SourcesDone) / (float)Mathf.Max(1, units);

            // Grabados y mallas a la vez: las mallas solo mientras la pantalla tapa, y es poco rato.
            var recorded = new HashSet<object>();
            var loading = new List<(string Name, ResourceRequest Request)>(LoadsAtOnce);
            int next = 0;
            while (next < names.Count || loading.Count > 0 || graphics != null)
            {
                if (loading.Count > 0) longestLoadingFrame = Mathf.Max(longestLoadingFrame, Time.unscaledDeltaTime);
                for (int i = loading.Count - 1; i >= 0; i--)
                {
                    var (name, request) = loading[i];
                    if (!request.isDone) continue;
                    loading.RemoveAt(i);
                    long since = Stopwatch.GetTimestamp();
                    if (request.asset is AudioClip loaded) { SoundFiles.Keep(name, loaded); recorded.Add(loaded); LastSounds++; }
                    recordedTime.Add(since, name);
                    finished++;
                }
                while (loading.Count < LoadsAtOnce && next < names.Count)
                {
                    string name = names[next++];
                    long since = Stopwatch.GetTimestamp();
                    if (SoundFiles.Has(name)) { recorded.Add(SoundFiles.Get(name)); LastSounds++; finished++; }
                    else loading.Add((name, Resources.LoadAsync<AudioClip>("Audio/" + name)));
                    recordedTime.Add(since, name);
                }
                if (graphics != null)
                {
                    // Cada dibujo es un paso que no se puede partir: jugando no se hace ninguno.
                    if (graphics.Remaining == 0 || !IsCovered)
                    {
                        meshesLeft = graphics.Remaining;
                        finished += meshesLeft;
                        Release();
                    }
                    else
                    {
                        long since = Stopwatch.GetTimestamp();
                        int drawn = graphics.DrawNext(out string drawnNames);
                        meshTime.Add(since, drawnNames);
                        LastMeshes += drawn;
                        finished += drawn;
                        Advance();
                        yield return null;
                        continue;
                    }
                }
                Advance();
                yield return Wait;
            }

            while (!synthesis.Finished)
            {
                Advance();
                yield return Wait;
            }

            // Ya calculado, aquí cada paso solo crea su clip. Las criaturas repiten algún grabado: no se cuenta dos veces.
            foreach (var source in steps)
            {
                using var step = source().GetEnumerator();
                while (true)
                {
                    long since = Stopwatch.GetTimestamp();
                    if (!step.MoveNext()) break;
                    var clip = step.Current as AudioClip;
                    clipTime.Add(since, clip != null ? clip.name : "sin clip");
                    if (clip != null && recorded.Add(clip)) LastSounds++;
                    yield return null;
                }
                finished++;
                Advance();
            }
        }

        private void End()
        {
            Release();
            if (current == this) current = null;
            Destroy(gameObject);
        }

        private void Release()
        {
            graphics?.Dispose();
            graphics = null;
        }

        private void OnDestroy()
        {
            synthesis?.Cancel(); // al salir de Play o cambiar de escena a medias
            Release();
            if (current == this) current = null;
        }
    }
}
