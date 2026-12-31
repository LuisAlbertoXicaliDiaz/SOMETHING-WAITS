using System.Collections.Generic;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Voice
{
    /// <summary>
    /// Chat de voz por proximidad (ADR-0006). Vive fuera de las escenas y solo presenta: abre el micrófono de este equipo y pone la voz de
    /// cada compañero en su cabeza. No emite estímulos ni lo conoce ninguna criatura (C-06).
    /// </summary>
    [DefaultExecutionOrder(200)] // después de que los personajes y la cámara se coloquen
    public sealed class VoiceChat : MonoBehaviour
    {
        /// <summary>Por debajo no es alguien hablando; segundos que se le sigue dando por hablando entre palabras.</summary>
        private const float Threshold = 0.012f, Hold = 0.35f, Faintest = 0.03f, KeepOpen = 1f;

        private sealed class Mate
        {
            public PlayerAppearance Body;
            public PlayerIdentity Identity;
            public PlayerVitals Vitals;
            public VoiceSpeaker Speaker;
            public float HeardUntil, OpenUntil, NextLook, NextNote, Clarity = 1f;
            public bool Behind, Arrived;
            public VoiceRoute Route;
        }

        private static VoiceChat instance;
        private static readonly HashSet<string> muted = new();
        private static readonly RaycastHit[] hits = new RaycastHit[16];

        private readonly List<Mate> mates = new();
        private readonly List<PlayerIdentity> others = new(), speaking = new();
        private NetworkManager network;
        private SessionService session;
        private IVoiceLine line;
        private AudioListener ear;
        private VoiceLineState state;
        private bool sending, talkHeld;
        private float sentUntil, sentTop, nextSentNote;

        /// <summary>Se está escribiendo un nombre: la tecla de hablar es una letra más. Lo pone la sala en cada fotograma.</summary>
        public static bool Typing { get => typedAt >= Time.frameCount - 1; set => typedAt = value ? Time.frameCount : -10; }
        private static int typedAt = -10;

        /// <summary>Pruebas: la tecla de hablar, sin teclado.</summary>
        internal static bool? SimulatedTalk;

        public static VoiceLineState State => instance != null ? instance.state : VoiceLineState.Off;
        public static bool IsSending => instance != null && instance.sending;
        /// <summary>Quiere hablar pero la voz no está conectada.</summary>
        public static bool IsTryingInVain => instance != null && instance.talkHeld && !Typing && instance.state is (VoiceLineState.Connecting or VoiceLineState.Unavailable);
        public static bool MicrophoneFailed => instance != null && instance.line != null && instance.line.MicrophoneFailed;
        /// <summary>Este equipo está mandando voz de verdad, no solo con el micrófono abierto.</summary>
        public static bool IsMeSpeaking => IsSending && (!VoicePreferences.OpenMicrophone || instance.line.HearsMe);
        /// <summary>Compañeros a los que se puede silenciar.</summary>
        public static IReadOnlyList<PlayerIdentity> Others => instance != null ? instance.others : System.Array.Empty<PlayerIdentity>();
        /// <summary>A quién se oye hablar ahora desde aquí. A quien no se oye, no se le delata.</summary>
        public static IReadOnlyList<PlayerIdentity> Speaking => instance != null ? instance.speaking : System.Array.Empty<PlayerIdentity>();

        public static string StateText => State switch
        {
            VoiceLineState.On => MicrophoneFailed ? "Sin micrófono" : "Conectada",
            VoiceLineState.Connecting => "Conectando…",
            VoiceLineState.Unavailable => "No disponible en esta sala",
            _ => "Solo en salas con código",
        };

        /// <summary>Qué está pasando con el micrófono de este equipo, para comprobarlo sin preguntar a nadie.</summary>
        public static string MicrophoneText => State != VoiceLineState.On ? "Sin conexión" : MicrophoneFailed ? "No funciona" : !IsSending ? "Cerrado: no te oyen"
            : Time.unscaledTime < instance.sentUntil ? "Abierto: te oyen" : "Abierto, pero no capta nada";

        /// <summary>A qué distancia está y cuánto se le oye ahora.</summary>
        public static string HearingText(PlayerIdentity who)
        {
            if (instance != null && instance.ear != null)
                foreach (var m in instance.mates)
                    if (m.Identity == who)
                        return $"{Vector3.Distance(m.Vitals.Eyes, instance.ear.transform.position):F0} m · {(!m.Arrived && Time.unscaledTime > m.HeardUntil ? "no habla" : m.Speaker.IsPlaying ? Mathf.RoundToInt(100f * m.Speaker.Gain / Mathf.Max(0.01f, AudioMix.VoiceGain)) + " %" : "no se oye")}";
            return "—";
        }

        public static bool IsMuted(PlayerIdentity who) => who != null && muted.Contains(who.VoiceId);

        /// <summary>Dura hasta cerrar el juego y vale aunque esa persona salga y vuelva a entrar.</summary>
        public static void SetMuted(PlayerIdentity who, bool on)
        {
            if (who == null || who.VoiceId.Length == 0) return;
            if (on) muted.Add(who.VoiceId);
            else muted.Remove(who.VoiceId);
            Debug.Log($"[Voz] {(on ? "Silenciado" : "Se vuelve a oír a")} un compañero; la voz está {State}"); // para saber qué pasó si luego falla
        }

        /// <summary>Los micrófonos del equipo: los de Epic si ya está en marcha; si no, los de Windows. Solo pregunta sus nombres.</summary>
        public static void ListMicrophones(List<string> names)
        {
            names.Clear();
            var known = instance != null && instance.line != null ? instance.line.Microphones : null;
            if (known != null && known.Count > 0) names.AddRange(known);
            else names.AddRange(UnityEngine.Microphone.devices);
            if (VoicePreferences.Microphone.Length > 0 && !names.Contains(VoicePreferences.Microphone)) names.Add(VoicePreferences.Microphone); // elegido y ahora desenchufado
        }

        /// <summary>Pruebas: el altavoz de un compañero, o null.</summary>
        internal static VoiceSpeaker SpeakerOf(PlayerIdentity who)
        {
            if (instance != null) foreach (var m in instance.mates) if (m.Identity == who) return m.Speaker;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            muted.Clear();
            typedAt = -10;
            SimulatedTalk = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            var go = new GameObject("Voz del equipo");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VoiceChat>();
        }

        private void LateUpdate()
        {
            var running = NetworkManager.Singleton;
            if (running != network || (session == null && running != null))
            {
                network = running;
                session = running != null ? running.GetComponent<SessionService>() : null;
            }
            var now = session != null && network.IsListening ? session.Rooms?.Voice : null;
            if (now != line)
            {
                if (line != null) line.Sending = false;
                line = now;
            }
            speaking.Clear();
            talkHeld = sending = false;
            state = line != null ? line.State : VoiceLineState.Off;
            var me = network != null && network.IsListening ? network.LocalClient?.PlayerObject : null;
            bool playing = me != null && network.IsConnectedClient;
            if (state == VoiceLineState.Off)
            {
                // Sin voz se sigue sabiendo quién está: si no, a quien se silenció ya no se le podría volver a oír.
                if (playing) { Gather(me); Hush(); }
                else Forget();
                return;
            }

            line.Tick(Time.unscaledTimeAsDouble);
            line.Microphone = VoicePreferences.Microphone;
            VoiceGate.Depth = VoicePreferences.FilterDepth;
            // La caja fuerte y las cintas también usan la cruceta, aunque el puntero siga oculto. Las cinemáticas, no.
            bool menu = Cursor.lockState != CursorLockMode.Locked || (ControlInput.GameplayMenuOpen && !IntroSequence.IsPlaying && !EscapeSequence.IsPlaying);
            talkHeld = playing && (SimulatedTalk ?? ControlInput.TalkHeld(menu));
            sending = VoiceRules.ShouldSend(playing && state == VoiceLineState.On, VoicePreferences.OpenMicrophone, talkHeld, Typing);
            line.Sending = sending;
            NoteSent();
            if (!playing) { Forget(); return; }

            Gather(me);
            Hear(me.TryGetComponent(out PlayerVitals vitals) && vitals.IsDead);
        }

        // Sin OnDestroy: solo se destruye al cerrar el juego, y Epic puede haberse apagado ya. El micrófono lo cierra la sala al dejarla.

        private void Forget()
        {
            if (mates.Count == 0) return;
            foreach (var m in mates) if (m.Speaker != null) Destroy(m.Speaker.gameObject);
            mates.Clear();
            others.Clear();
        }

        /// <summary>Un altavoz por compañero. Quien se va se lleva el suyo; quien vuelve estrena otro.</summary>
        private void Gather(NetworkObject me)
        {
            for (int i = mates.Count - 1; i >= 0; i--)
            {
                if (mates[i].Body != null && mates[i].Body.IsSpawned) continue;
                if (mates[i].Speaker != null) Destroy(mates[i].Speaker.gameObject);
                mates.RemoveAt(i);
            }
            var bodies = PlayerAppearance.All;
            for (int i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                if (body == null || body.NetworkObject == me || Knows(body)) continue;
                if (!body.TryGetComponent(out PlayerIdentity identity) || !body.TryGetComponent(out PlayerVitals vitals)) continue;
                mates.Add(new Mate { Body = body, Identity = identity, Vitals = vitals, Speaker = VoiceSpeaker.Create(transform) });
            }
            others.Clear();
            foreach (var m in mates) if (m.Identity.VoiceId.Length > 0) others.Add(m.Identity);
        }

        /// <summary>En el registro, cada 3 s con el micrófono abierto: cuánto sale de él. Separa «no capta» de «no llega».</summary>
        private void NoteSent()
        {
            float now = Time.unscaledTime, level = line.TakeSent();
            if (level > Threshold) sentUntil = now + 1f;
            sentTop = Mathf.Max(sentTop, level);
            if (!sending) { sentTop = 0f; nextSentNote = now + 1.5f; return; }
            if (now < nextSentNote) return;
            nextSentNote = now + 3f;
            Debug.Log($"[Voz] Micrófono abierto ({(VoicePreferences.OpenMicrophone ? "siempre" : "tecla")}) · nivel {sentTop:F3} · Epic me oye {line.HearsMe} · falla {line.MicrophoneFailed}");
            sentTop = 0f;
        }

        private void Hush()
        {
            foreach (var m in mates)
            {
                m.HeardUntil = m.OpenUntil = 0f;
                m.Speaker.Stop();
            }
        }

        private bool Knows(PlayerAppearance body)
        {
            for (int i = 0; i < mates.Count; i++) if (mates[i].Body == body) return true;
            return false;
        }

        private void Hear(bool iAmDead)
        {
            ear = Ears.Current(ear);
            var settings = VoiceSettings.Current;
            float now = Time.unscaledTime;
            bool together = TeamLobby.IsOpen || IntroSequence.IsPlaying || EscapeSequence.IsPlaying || (LabMission.Instance != null && MissionModel.IsOver(LabMission.Instance.Stage));
            foreach (var m in mates)
            {
                var buffer = line.From(m.Identity.VoiceId);
                bool arriving = buffer != null && buffer.TakePeak() > Threshold;
                var route = VoiceRules.Route(IsMuted(m.Identity), m.Vitals.IsDead, iAmDead, together);
                Note(m, m.Route, m.Arrived, now); // lo del fotograma anterior: ya con el altavoz puesto
                (m.Route, m.Arrived) = (route, arriving);
                if (buffer == null || route == VoiceRoute.Silent || ear == null)
                {
                    buffer?.Clear();
                    m.HeardUntil = m.OpenUntil = 0f;
                    m.Speaker.Stop();
                    continue;
                }
                if (arriving) (m.HeardUntil, m.OpenUntil) = (now + Hold, now + KeepOpen);
                if (now >= m.OpenUntil)
                {
                    m.Speaker.Stop();
                    continue;
                }

                float gain = 1f, cutoff = 0f;
                if (route == VoiceRoute.World)
                {
                    Vector3 mouth = m.Vitals.Eyes, to = ear.transform.position;
                    m.Speaker.transform.position = mouth;
                    float metres = Vector3.Distance(mouth, to);
                    gain = VoiceRules.Gain(metres, settings);
                    cutoff = VoiceRules.Cutoff(metres, settings);
                    if (gain > 0f && now >= m.NextLook)
                    {
                        m.NextLook = now + 0.2f;
                        m.Behind = IsBlocked(mouth, to);
                    }
                    m.Clarity = m.Speaker.IsPlaying ? Mathf.MoveTowards(m.Clarity, m.Behind ? 0f : 1f, Time.unscaledDeltaTime * 4f) : m.Behind ? 0f : 1f;
                    gain *= Mathf.Lerp(settings.ThroughWalls, 1f, m.Clarity);
                    if (m.Clarity < 1f) cutoff = Mathf.Min(cutoff, settings.WallCutoff * Mathf.Pow(20000f / settings.WallCutoff, m.Clarity));
                }
                if (gain <= 0f)
                {
                    buffer.Clear();
                    m.Speaker.Stop();
                    continue;
                }
                m.Speaker.Play(buffer, gain * AudioMix.VoiceGain, cutoff, route == VoiceRoute.Flat, AudioMix.Voice);
                if (gain > Faintest && now < m.HeardUntil) speaking.Add(m.Identity);
            }
        }

        /// <summary>
        /// Deja en el registro, como mucho cada 3 s y solo mientras llega voz, a qué distancia y volumen se oye. El usuario la oyó igual
        /// de lejos que de cerca (2026-12-30) y con una voz fingida no se reproduce: hay que verlo en una partida real.
        /// </summary>
        private void Note(Mate m, VoiceRoute route, bool arriving, float now)
        {
            if (!arriving || now < m.NextNote || ear == null) return;
            m.NextNote = now + 3f;
            Debug.Log($"[Voz] {route} a {Vector3.Distance(m.Vitals.Eyes, ear.transform.position):F1} m · volumen {(m.Speaker.IsPlaying ? m.Speaker.Gain : 0f):F2} · sala {TeamLobby.IsOpen}, cine {IntroSequence.IsPlaying || EscapeSequence.IsPlaying}, etapa {(LabMission.Instance != null ? LabMission.Instance.Stage.ToString() : "-")}, oyente {ear.transform.root.name}");
        }

        /// <summary>Una pared, una puerta cerrada o un mueble grande entre las dos cabezas. Las personas no tapan la voz.</summary>
        private static bool IsBlocked(Vector3 mouth, Vector3 to)
        {
            Vector3 way = to - mouth;
            float length = way.magnitude;
            if (length < 0.6f) return false;
            int count = Physics.RaycastNonAlloc(mouth, way / length, hits, length - 0.1f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider is not CharacterController && hits[i].collider.GetComponentInParent<PlayerVitals>() == null) return true;
            return false;
        }
    }
}
