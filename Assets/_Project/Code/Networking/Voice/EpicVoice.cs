using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Epic.OnlineServices;
using Epic.OnlineServices.Lobby;
using Epic.OnlineServices.RTC;
using Epic.OnlineServices.RTCAudio;
using PlayEveryWare.EpicOnlineServices;
using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>
    /// La voz de la sala de Epic. Se entra a mano y después de la sala: si falla, la partida sigue igual.
    /// Epic captura y envía el micrófono, pero no reproduce nada: entrega la voz de cada persona por separado para situarla en el mapa.
    /// </summary>
    public sealed class EpicVoice : IVoiceLine
    {
        private readonly ConcurrentDictionary<ProductUserId, VoiceBuffer> byUser = new ConcurrentDictionary<ProductUserId, VoiceBuffer>(); // lo mira el hilo de sonido de Epic
        private readonly Dictionary<string, VoiceBuffer> byId = new Dictionary<string, VoiceBuffer>();
        private readonly Dictionary<string, RTCAudioStatus> open = new Dictionary<string, RTCAudioStatus>();
        private readonly List<string> names = new List<string>(), ids = new List<string>();
        private ProductUserId me;
        private string lobby, room, microphone = string.Empty;
        private RTCInterface rtc;
        private RTCAudioInterface audio;
        private ulong onRoom, onPeople, onSpeaking, onSound, onSend, onDevices, onInput;
        private int turn; // lo que conteste una sala anterior se descarta
        private double now;
        private readonly VoiceRecovery recovery = new VoiceRecovery();
        /// <summary>Epic ya no nos cuenta en la sala: sin volver a ella no hay voz. Lo resuelve <see cref="EpicRooms"/>.</summary>
        internal Action RoomLost;
        private bool sending, microphoneSet, told;

        public VoiceLineState State { get; private set; }
        public bool HearsMe { get; private set; }
        public bool MicrophoneFailed { get; private set; }
        public IReadOnlyList<string> Microphones => names;

        public bool Sending
        {
            get => sending;
            set
            {
                if (sending == value) return;
                sending = value;
                ApplySending();
            }
        }

        public string Microphone
        {
            get => microphone;
            set
            {
                value ??= string.Empty;
                if (microphone == value) return;
                microphone = value;
                ApplyMicrophone();
            }
        }

        public VoiceBuffer From(string voiceId) => !string.IsNullOrEmpty(voiceId) && byId.TryGetValue(voiceId, out var buffer) ? buffer : null;

        /// <summary>Sin sonido por parte de Epic y con el micrófono cerrado al entrar.</summary>
        internal static LocalRTCOptions Options => new LocalRTCOptions { UseManualAudioOutput = true, LocalAudioDeviceInputStartsMuted = true };

        /// <summary>Ya se está en la sala: entra en su voz.</summary>
        internal void Open(string lobbyId, ProductUserId user)
        {
            Close(true);
            lobby = lobbyId;
            me = user;
            rtc = EOSManager.Instance.GetEOSRTCInterface();
            audio = rtc?.GetAudioInterface();
            var ask = new GetRTCRoomNameOptions { LobbyId = lobby, LocalUserId = me };
            Utf8String name = null;
            var found = audio == null ? Result.NotConfigured : Lobbies.GetRTCRoomName(ref ask, out name);
            if (found != Result.Success)
            {
                Debug.Log($"[Voz] Esta sala no tiene voz: {found}");
                State = VoiceLineState.Unavailable;
                return;
            }
            room = name;
            // Subía solo lo que sonaba flojo: a la gente de al lado también. El volumen lo iguala VoiceGate, y solo a quien habla.
            var level = new SetSettingOptions { SettingName = "DisableAutoGainControl", SettingValue = "True" };
            var leveled = rtc.SetSetting(ref level);
            if (leveled != Result.Success) Debug.LogWarning($"[Voz] Sigue el volumen automático: {leveled}");
            Listen();
            Join();
        }

        /// <param name="alive">Falso si Epic ya se ha cerrado: no queda a quién avisar.</param>
        internal void Close(bool alive)
        {
            turn++;
            if (alive)
            {
                if (onRoom != 0) Lobbies?.RemoveNotifyRTCRoomConnectionChanged(onRoom);
                if (onPeople != 0) rtc?.RemoveNotifyParticipantStatusChanged(onPeople);
                if (onSpeaking != 0) audio?.RemoveNotifyParticipantUpdated(onSpeaking);
                if (onSound != 0) audio?.RemoveNotifyAudioBeforeRender(onSound);
                if (onSend != 0) audio?.RemoveNotifyAudioBeforeSend(onSend);
                if (onDevices != 0) audio?.RemoveNotifyAudioDevicesChanged(onDevices);
                if (onInput != 0) audio?.RemoveNotifyAudioInputState(onInput);
            }
            onRoom = onPeople = onSpeaking = onSound = onSend = onDevices = onInput = 0;
            byUser.Clear();
            byId.Clear();
            open.Clear();
            rtc = null;
            audio = null;
            lobby = room = null;
            recovery.Settle();
            sending = HearsMe = MicrophoneFailed = microphoneSet = told = false;
            State = VoiceLineState.Off;
        }

        public void Tick(double time)
        {
            now = time;
            if (lobby == null || !recovery.IsDue(now)) return;
            var ask = new IsRTCRoomConnectedOptions { LobbyId = lobby, LocalUserId = me };
            var known = Lobbies.IsRTCRoomConnected(ref ask, out bool inside);
            if (known == Result.Success && inside) { Connected(); return; } // volvió sin avisar
            Debug.Log($"[Voz] Se intenta volver a entrar ({known})");
            var name = new GetRTCRoomNameOptions { LobbyId = lobby, LocalUserId = me };
            if (RoomLost != null && Lobbies.GetRTCRoomName(ref name, out _) != Result.Success)
            {
                recovery.Asked(now);
                RoomLost();
                return;
            }
            Join();
        }

        /// <summary>No se ha podido volver a la sala: se insistirá.</summary>
        internal void StillLost() => recovery.Failed(now);

        private static LobbyInterface Lobbies => EOSManager.Instance.GetEOSLobbyInterface();

        private void Join()
        {
            State = VoiceLineState.Connecting;
            now = UnityEngine.Time.unscaledTimeAsDouble; // la primera vez aún no ha pasado por Tick: con 0 se pedía entrar dos veces
            recovery.Asked(now);
            int mine = turn;
            var options = new JoinRTCRoomOptions { LobbyId = lobby, LocalUserId = me, LocalRTCOptions = Options };
            Lobbies.JoinRTCRoom(ref options, null, (ref JoinRTCRoomCallbackInfo info) =>
            {
                if (mine != turn) return;
                if (info.ResultCode == Result.Success) { Connected(); return; }
                Debug.LogWarning($"[Voz] No se ha podido entrar: {info.ResultCode}");
                if (State == VoiceLineState.On) return; // contestó tarde y ya se había entrado
                if (IsFinal(info.ResultCode)) GiveUp();
                else recovery.Failed(now);
            });
        }

        /// <summary>Falta un permiso o la sala no lleva voz: reintentar no lo arregla.</summary>
        internal static bool IsFinal(Result why) => why is Result.LobbyVoiceNotEnabled or Result.AccessDenied or Result.MissingPermissions
            or Result.UserKicked or Result.UserBanned or Result.DuplicateSession or Result.NotConfigured or Result.InvalidParameters;

        private void GiveUp()
        {
            State = VoiceLineState.Unavailable;
            recovery.Settle();
        }

        private void Connected()
        {
            recovery.Settle();
            if (State != VoiceLineState.On) Debug.Log("[Voz] Conectada");
            State = VoiceLineState.On;
            ApplySending();
            microphoneSet = false;
            AskMicrophones();
        }

        /// <summary>Antes de entrar: los que ya están se anuncian nada más llegar.</summary>
        private void Listen()
        {
            int mine = turn;
            var toRoom = new AddNotifyRTCRoomConnectionChangedOptions();
            onRoom = Lobbies.AddNotifyRTCRoomConnectionChanged(ref toRoom, null, (ref RTCRoomConnectionChangedCallbackInfo info) =>
            {
                if (mine != turn || info.LobbyId != (Utf8String)lobby) return;
                if (info.IsConnected) { Connected(); return; }
                HearsMe = false;
                Debug.Log($"[Voz] Desconectada: {info.DisconnectReason}");
                if (IsFinal(info.DisconnectReason)) { GiveUp(); return; }
                State = VoiceLineState.Connecting;
                recovery.Lost(now);
            });
            var toPeople = new AddNotifyParticipantStatusChangedOptions { LocalUserId = me, RoomName = room };
            onPeople = rtc.AddNotifyParticipantStatusChanged(ref toPeople, null, (ref ParticipantStatusChangedCallbackInfo info) =>
            {
                if (mine != turn || info.ParticipantId == null || info.ParticipantId == me) return;
                string id = info.ParticipantId.ToString();
                if (info.ParticipantStatus == RTCParticipantStatus.Left)
                {
                    byUser.TryRemove(info.ParticipantId, out _);
                    byId.Remove(id);
                }
                else if (!byId.ContainsKey(id)) byUser[info.ParticipantId] = byId[id] = new VoiceBuffer(new VoiceGate());
            });
            var toSpeaking = new AddNotifyParticipantUpdatedOptions { LocalUserId = me, RoomName = room };
            onSpeaking = audio.AddNotifyParticipantUpdated(ref toSpeaking, null, (ref ParticipantUpdatedCallbackInfo info) =>
            {
                if (mine != turn || info.ParticipantId == null) return;
                if (info.ParticipantId == me) { HearsMe = info.Speaking; return; }
                string id = info.ParticipantId.ToString();
                if (open.TryGetValue(id, out var was) && was == info.AudioStatus) return;
                open[id] = info.AudioStatus;
                Debug.Log($"[Voz] Micrófono de un compañero: {info.AudioStatus}"); // separa «lo cerró» de «no llega»
            });
            var toSound = new AddNotifyAudioBeforeRenderOptions { LocalUserId = me, RoomName = room, UnmixedAudio = true };
            onSound = audio.AddNotifyAudioBeforeRender(ref toSound, null, OnSound);
            var toSend = new AddNotifyAudioBeforeSendOptions { LocalUserId = me, RoomName = room };
            onSend = audio.AddNotifyAudioBeforeSend(ref toSend, null, OnSend);
            var toDevices = new AddNotifyAudioDevicesChangedOptions();
            onDevices = audio.AddNotifyAudioDevicesChanged(ref toDevices, null, (ref AudioDevicesChangedCallbackInfo info) => { if (mine == turn) AskMicrophones(); });
            var toInput = new AddNotifyAudioInputStateOptions { LocalUserId = me, RoomName = room };
            onInput = audio.AddNotifyAudioInputState(ref toInput, null, (ref AudioInputStateCallbackInfo info) =>
            {
                if (mine == turn) MicrophoneFailed = info.Status is RTCAudioInputStatus.Failed or RTCAudioInputStatus.RecordingDisconnected;
            });
        }

        /// <summary>Lo llama un hilo de Epic: nada de Unity aquí, y ningún error puede salir hacia el código de Epic.</summary>
        private void OnSound(ref AudioBeforeRenderCallbackInfo info)
        {
            try
            {
                if (info.ParticipantId == null || info.Buffer == null || !byUser.TryGetValue(info.ParticipantId, out var buffer)) return;
                var sound = info.Buffer.Value;
                buffer.Write(sound.Frames, (int)sound.Channels, (int)sound.SampleRate);
                if (told) return;
                told = true;
                Debug.Log($"[Voz] Llega sonido: {sound.Frames?.Length} muestras, {sound.SampleRate} Hz, {sound.Channels} canal(es)"); // una vez por sala, para diagnosticar
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        private volatile int sent;

        public float TakeSent()
        {
            float was = sent / 32768f;
            sent = 0;
            return was;
        }

        /// <summary>También en un hilo de Epic. Solo mira cuánto suena; no guarda nada.</summary>
        private void OnSend(ref AudioBeforeSendCallbackInfo info)
        {
            try
            {
                if (info.Buffer == null || info.Buffer.Value.Frames == null) return;
                int top = 0;
                foreach (short v in info.Buffer.Value.Frames) top = Math.Max(top, Math.Abs((int)v));
                if (top > sent) sent = top;
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        private void ApplySending()
        {
            if (State != VoiceLineState.On) return;
            var options = new UpdateSendingOptions { LocalUserId = me, RoomName = room, AudioStatus = sending ? RTCAudioStatus.Enabled : RTCAudioStatus.Disabled };
            audio.UpdateSending(ref options, null, (ref UpdateSendingCallbackInfo info) =>
            {
                if (info.ResultCode != Result.Success) Debug.LogWarning($"[Voz] Micrófono: {info.ResultCode}");
            });
        }

        private void AskMicrophones()
        {
            int mine = turn;
            var query = new QueryInputDevicesInformationOptions();
            audio.QueryInputDevicesInformation(ref query, null, (ref OnQueryInputDevicesInformationCallbackInfo info) =>
            {
                if (mine != turn || info.ResultCode != Result.Success) return;
                names.Clear();
                ids.Clear();
                var many = new GetInputDevicesCountOptions();
                uint count = audio.GetInputDevicesCount(ref many);
                for (uint i = 0; i < count; i++)
                {
                    var copy = new CopyInputDeviceInformationByIndexOptions { DeviceIndex = i };
                    if (audio.CopyInputDeviceInformationByIndex(ref copy, out var device) != Result.Success || device == null) continue;
                    names.Add(device.Value.DeviceName);
                    ids.Add(device.Value.DeviceId);
                }
                ApplyMicrophone();
            });
        }

        private void ApplyMicrophone()
        {
            if (State != VoiceLineState.On || (microphone.Length == 0 && !microphoneSet)) return; // sin elegir nada, Epic ya usa el del sistema
            int at = names.IndexOf(microphone);
            microphoneSet = true;
            var options = new SetInputDeviceSettingsOptions { LocalUserId = me, RealDeviceId = at >= 0 ? ids[at] : null };
            audio.SetInputDeviceSettings(ref options, null, (ref OnSetInputDeviceSettingsCallbackInfo info) =>
            {
                if (info.ResultCode != Result.Success) Debug.LogWarning($"[Voz] No se puede usar ese micrófono: {info.ResultCode}");
            });
        }
    }
}
