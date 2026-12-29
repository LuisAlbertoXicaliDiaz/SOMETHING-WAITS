using System;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Televisor con vídeo (usuario, 2026-12-26): quien lleva una cinta la mete y se ve en la pantalla, a la vez para todos. La cinta se queda en
    /// el aparato y, terminada, se puede ver una vez más. Mientras corre, cualquiera puede ponerla a pantalla completa en su equipo.
    /// El host decide qué cinta va y desde cuándo; cada equipo pone la película por su segundo, también quien llega tarde.
    /// </summary>
    public sealed class VhsPlayer : NetworkInteractable, ILockPromptProvider
    {
        [Serializable]
        public struct Tape
        {
            public ItemDefinition Item;
            public string Title;
            public VideoClip Film;
            [Tooltip("Duración en segundos: el host la necesita aunque no pueda reproducir vídeo.")]
            public float Seconds;
        }

        private const int None = -1;
        private const float WatchRange = 17f, LeaveRange = 21f; // más lejos no se descodifica
        /// <summary>Lo que tarda el aparato en tragarse la cinta.</summary>
        public const float LoadSeconds = 1.6f;
        private const float Resync = 0.6f;

        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private Tape[] tapes = Array.Empty<Tape>();
        [SerializeField] private Renderer screen;
        [SerializeField] private Light glow;
        [SerializeField] private AudioSource speaker;
        [Tooltip("La cinta que se ve entrar por la boca.")]
        [SerializeField] private Transform cassette;
        [SerializeField] private Vector3 cassetteOut = new(-0.09f, 0.822f, -0.30f);
        [SerializeField] private Vector3 cassetteIn = new(-0.09f, 0.822f, -0.06f);

        private readonly NetworkVariable<byte> stored = new();
        private readonly NetworkVariable<byte> repeated = new(); // las que ya se han visto la segunda vez
        private readonly NetworkVariable<int> playing = new(None);
        private readonly NetworkVariable<double> startedAt = new();

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Off = new(0.012f, 0.014f, 0.016f), On = new(1.25f, 1.25f, 1.25f);

        private VideoPlayer video;
        private RenderTexture frame;
        private MaterialPropertyBlock block;
        private int showing = None;
        private double showingSince;
        private float glowFull;
        private bool seeking;

        public int TapeCount => tapes.Length;
        /// <summary>Cinta puesta ahora mismo; −1 si ninguna.</summary>
        public int Playing => IsSpawned && playing.Value >= 0 && Elapsed < LoadSeconds + tapes[playing.Value].Seconds ? playing.Value : None;
        public float Elapsed => IsSpawned ? (float)(NetworkManager.ServerTime.Time - startedAt.Value) : 0f;
        public bool Has(int tape) => (stored.Value & (1 << tape)) != 0;
        /// <summary>La película está saliendo por la pantalla de este equipo (pruebas).</summary>
        public bool IsShowing => video != null && video.isPlaying;
        public Texture Frame => frame;
        /// <summary>Esta cinta está dentro y todavía aguanta otra pasada.</summary>
        public bool CanRepeat(int tape) => Has(tape) && (repeated.Value & (1 << tape)) == 0;
        public string TitleOf(int tape) => tapes[tape].Title;
        public float SecondsOf(int tape) => tapes[tape].Seconds;

        /// <summary>El televisor que el jugador local está viendo a pantalla completa, o null.</summary>
        public static VhsPlayer FullScreen { get; private set; }
        public static int OpenedFrame { get; private set; }
        public static void CloseFullScreen() => FullScreen = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => FullScreen = null;

        protected override void Awake()
        {
            base.Awake();
            block = new MaterialPropertyBlock();
            glowFull = glow.intensity;
            Blank();
        }

        public override void OnNetworkDespawn()
        {
            if (FullScreen == this) FullScreen = null;
            StopFilm();
            Blank();
        }

        public override void OnDestroy()
        {
            StopFilm();
            if (frame != null) frame.Release();
            base.OnDestroy();
        }

        // ---------------- Textos ----------------

        public override string GetPrompt()
        {
            var local = NetworkManager != null && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            int carried = local != null && local.TryGetComponent(out PlayerInventory bag) ? CarriedBy(bag) : None;
            if (carried != None) return $"Meter la cinta «{tapes[carried].Title}»";
            if (Playing != None) return "Ver completa";
            int next = Next();
            return next == None ? GetLockedPrompt() : $"Ver completa «{tapes[next].Title}» (última vez)";
        }

        public string GetLockedPrompt() => stored.Value == 0 ? "Falta una cinta de vídeo" : "La cinta está gastada: ya no se ve";

        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        // ---------------- Host ----------------

        /// <summary>La que lleva en la mano; si no es una cinta, la primera que tenga encima.</summary>
        private int CarriedBy(PlayerInventory bag)
        {
            int first = None;
            for (int slot = 0; slot < bag.Capacity; slot++)
            {
                int id = bag.GetItem(slot);
                if (id == InventoryModel.Empty) continue;
                int tape = Array.FindIndex(tapes, t => catalog.IdOf(t.Item) == id);
                if (tape < 0) continue;
                if (id == bag.HeldItemId) return tape;
                if (first == None) first = tape;
            }
            return first;
        }

        /// <summary>La siguiente de las que quedan por repetir: con dos, se van turnando.</summary>
        private int Next()
        {
            for (int i = 1; i <= tapes.Length; i++)
            {
                int tape = (Mathf.Max(playing.Value, None) + i + tapes.Length) % tapes.Length;
                if (CanRepeat(tape)) return tape;
            }
            return None;
        }

        private PlayerInventory BagOf(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerInventory>() : null;

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            var bag = BagOf(clientId);
            if (bag == null) return InteractionResult.NotAllowed;
            return CarriedBy(bag) == None && Playing == None && Next() == None ? InteractionResult.Locked : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            var bag = BagOf(clientId);
            int tape = CarriedBy(bag);
            if (tape != None)
            {
                if (!bag.ServerTryConsume(catalog.IdOf(tapes[tape].Item))) return;
                stored.Value |= (byte)(1 << tape);
            }
            else if (Playing != None)
            {
                FullScreenRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp)); // ya corre: se suma por donde va, sin gastar la repetición
                return;
            }
            else
            {
                tape = Next();
                repeated.Value |= (byte)(1 << tape);
                FullScreenRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
            }
            playing.Value = tape;
            startedAt.Value = NetworkManager.ServerTime.Time;
        }

        /// <summary>Solo pruebas: como si la cinta hubiera llegado al final.</summary>
        public void ServerFinishForTests() { if (IsServer) startedAt.Value = double.NegativeInfinity; }

        // ---------------- A pantalla completa, solo en el equipo de quien lo pide ----------------

        private float waitingSince;

        [Rpc(SendTo.SpecifiedInParams)]
        private void FullScreenRpc(RpcParams rpc)
        {
            if (!LocalStillThere()) return;
            FullScreen = this;
            OpenedFrame = Time.frameCount;
            waitingSince = Time.unscaledTime;
        }

        /// <summary>La partida sigue: si te atacan, te caes o te apartan del televisor, se quita.</summary>
        private bool LocalStillThere()
        {
            var me = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (me == null || ThreatSense.IsScaring || !me.TryGetComponent(out IPrey prey) || prey.IsHidden) return false;
            if (me.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDead || vitals.IsDarted)) return false;
            return DistanceFrom(me.transform.position + Vector3.up * PlayerCenterHeight) <= InteractionRange + ServerSlack + 0.8f;
        }

        // ---------------- Imagen y sonido, en cada equipo ----------------

        private void Update()
        {
            if (!IsSpawned) return;
            int now = Playing;
            float elapsed = Elapsed;
            if (now != showing || now != None && startedAt.Value != showingSince)
            {
                StopFilm();
                if (now == None) Blank();
                else if (elapsed < LoadSeconds) PlaySound(ProceduralSounds.Click, 0.8f);
                showing = now;
                showingSince = startedAt.Value;
            }
            MoveCassette(now, elapsed);
            // La orden puede llegar antes que la cinta replicada: un momento de margen.
            if (FullScreen == this && (now == None && Time.unscaledTime - waitingSince > 1f || !LocalStillThere())) FullScreen = null;
            if (now == None) return;

            float film = elapsed - LoadSeconds;
            bool near = IsNear(video != null ? LeaveRange : WatchRange);
            if (!near && video != null) { StopFilm(); Blank(); }
            if (near && video == null && film > -0.4f) StartFilm(now);
            if (video == null || !video.isPrepared || film < 0f) return;
            if (!video.isPlaying)
            {
                video.time = film;
                video.Play();
            }
            else if (!seeking && Mathf.Abs((float)video.time - film) > Resync && film < tapes[now].Seconds - 1f)
            {
                seeking = true;
                video.time = film;
            }
            Show(film);
        }

        private bool IsNear(float range)
        {
            var view = ActiveCameraCache.Get();
            var at = view != null ? view.transform.position
                : NetworkManager.LocalClient?.PlayerObject != null ? NetworkManager.LocalClient.PlayerObject.transform.position : transform.position;
            return (at - transform.position).sqrMagnitude < range * range;
        }

        private void MoveCassette(int now, float elapsed)
        {
            if (cassette == null) return;
            bool moving = now != None && elapsed < LoadSeconds * 0.6f;
            if (cassette.gameObject.activeSelf != moving) cassette.gameObject.SetActive(moving);
            if (moving) cassette.localPosition = Vector3.Lerp(cassetteOut, cassetteIn, Mathf.SmoothStep(0f, 1f, elapsed / (LoadSeconds * 0.6f)));
        }

        private void StartFilm(int tape)
        {
            if (tapes[tape].Film == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (frame == null) frame = new RenderTexture(640, 480, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Pantalla_VHS" };
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.waitForFirstFrame = true;
            video.skipOnDrop = true;
            video.isLooping = false;
            video.source = VideoSource.VideoClip;
            video.clip = tapes[tape].Film;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = frame;
            video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            video.EnableAudioTrack(0, true);
            video.SetTargetAudioSource(0, speaker);
            video.seekCompleted += OnSeeked;
            seeking = false;
            video.Prepare();
        }

        private void OnSeeked(VideoPlayer _) => seeking = false;

        private void StopFilm()
        {
            if (video == null) return;
            video.seekCompleted -= OnSeeked;
            video.Stop();
            Destroy(video);
            video = null;
            if (speaker != null) speaker.Stop();
        }

        private void Show(float film)
        {
            screen.GetPropertyBlock(block);
            block.SetTexture(BaseMap, frame);
            block.SetColor(BaseColor, On);
            screen.SetPropertyBlock(block);
            glow.enabled = true;
            glow.intensity = glowFull * (0.72f + 0.28f * Mathf.PerlinNoise(film * 5.5f, 0.3f)); // titila, pero sin destellos
        }

        private void Blank()
        {
            screen.GetPropertyBlock(block);
            block.SetTexture(BaseMap, Texture2D.whiteTexture);
            block.SetColor(BaseColor, Off);
            screen.SetPropertyBlock(block);
            glow.enabled = false;
        }
    }
}
