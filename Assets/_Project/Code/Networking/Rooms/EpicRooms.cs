using System;
using System.IO;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Lobby;
using PlayEveryWare.EpicOnlineServices;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>Salas de Epic: entra sin cuenta con la identidad de este equipo y crea, busca y deja salas por su código.</summary>
    public sealed class EpicRooms : IRooms
    {
        private const string Prefix = "SW-", Bucket = "SomethingWaits";

        public string Code { get; private set; }
        private bool owner, renewed;
        private ProductUserId host;
        private readonly EpicVoice voice = new EpicVoice();
        public IVoiceLine Voice => voice;

        private static EOSManager.EOSSingleton Eos => EOSManager.Instance;
        private static ProductUserId Me => Eos.GetProductUserId();
        private static LobbyInterface Lobbies => Eos.GetEOSLobbyInterface();

        /// <summary>Sin internet sí arranca; si no, es que Windows no pudo cargar la biblioteca (le falta Visual C++). El paquete lanza un error en vez de devolver null.</summary>
        private static bool Started
        {
            get
            {
                try { return Eos.GetEOSPlatformInterface() != null; }
                catch (Exception e) { Debug.LogWarning("[Epic] " + e.Message); return false; }
            }
        }

        /// <summary>Sin este archivo (no va en GitHub) no hay salas, pero el juego funciona.</summary>
        private static bool HasKeys => File.Exists(Path.Combine(Application.streamingAssetsPath, "EOS", "eos_product_config.json"));

        /// <summary>Dos copias en el mismo PC comparten identidad y Epic no las deja verse: los jugadores virtuales y «-otro» estrenan una.</summary>
        private static bool NeedsOwnIdentity
        {
            get
            {
                foreach (string a in Environment.GetCommandLineArgs()) if (a == "-otro" || a == "--virtual-project-clone") return true;
                return false;
            }
        }

        public void SignIn(Action<RoomError> done)
        {
            if (!HasKeys) { done(RoomError.NoKeys); return; }
            if (UnityEngine.Object.FindAnyObjectByType<EOSManager>() == null) new GameObject("Epic").AddComponent<EOSManager>(); // vive entre escenas
            if (!Started) { done(RoomError.NoLibrary); return; }
            if (Me != null && Me.IsValid()) { done(RoomError.None); return; }
            var connect = Eos.GetEOSConnectInterface();
            void Login(bool first) => Eos.StartConnectLoginWithDeviceToken("Jugador", login =>
            {
                if (login.ResultCode == Result.Success) { done(RoomError.None); return; }
                if (login.ResultCode != Result.InvalidUser || !first) { done(Say(login.ResultCode)); return; }
                // Equipo nuevo: tras darlo de alta hay que entrar otra vez. Solo al entrar se programa la renovación del permiso, que caduca a la hora.
                Eos.CreateConnectUserWithContinuanceToken(login.ContinuanceToken, user =>
                {
                    if (user.ResultCode == Result.Success) Login(false);
                    else done(Say(user.ResultCode));
                });
            });
            void Create()
            {
                var options = new CreateDeviceIdOptions { DeviceModel = "PC" };
                connect.CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo info) =>
                {
                    if (info.ResultCode != Result.Success && info.ResultCode != Result.DuplicateNotAllowed) { done(Say(info.ResultCode)); return; }
                    Login(true);
                });
            }
            if (!NeedsOwnIdentity || renewed) { Create(); return; }
            renewed = true;
            var delete = new DeleteDeviceIdOptions();
            connect.DeleteDeviceId(ref delete, null, (ref DeleteDeviceIdCallbackInfo info) => Create());
        }

        public EpicRooms() => voice.RoomLost = ReturnForVoice;

        public void Create(Action<RoomError> done) => Create(done, 3, true);

        private void Create(Action<RoomError> done, int tries, bool withVoice)
        {
            string code = RoomCode.New();
            var options = new CreateLobbyOptions
            {
                LocalUserId = Me, MaxLobbyMembers = ConnectionRules.MaxPlayers, PermissionLevel = LobbyPermissionLevel.Publicadvertised, BucketId = Bucket,
                LobbyId = Prefix + code, EnableJoinById = true, DisableHostMigration = true, AllowInvites = false, PresenceEnabled = false,
                EnableRTCRoom = withVoice, LocalRTCOptions = withVoice ? EpicVoice.Options : (LocalRTCOptions?)null, RTCRoomJoinActionType = LobbyRTCRoomJoinActionType.ManualJoin
            };
            Lobbies.CreateLobby(ref options, null, (ref CreateLobbyCallbackInfo info) =>
            {
                if (info.ResultCode == Result.LobbyLobbyAlreadyExists && tries > 1) { Create(done, tries - 1, withVoice); return; }
                if (withVoice && info.ResultCode != Result.Success && info.ResultCode != Result.LobbyLobbyAlreadyExists && info.ResultCode != Result.NoConnection && info.ResultCode != Result.TimedOut)
                {
                    Debug.LogWarning($"[Voz] Epic no deja crear la sala con voz ({info.ResultCode}): se intenta sin ella. ¿Está activo el permiso «createLobbyConference» en el portal?");
                    Create(done, tries, false);
                    return;
                }
                if (info.ResultCode != Result.Success) { done(Say(info.ResultCode)); return; }
                Code = code;
                owner = true;
                OpenVoice();
                done(RoomError.None);
            });
        }

        public void Join(string code, Action<RoomError> done)
        {
            var create = new CreateLobbySearchOptions { MaxResults = 1 };
            var made = Lobbies.CreateLobbySearch(ref create, out LobbySearch search);
            if (made != Result.Success) { done(Say(made)); return; }
            var id = new LobbySearchSetLobbyIdOptions { LobbyId = Prefix + code };
            search.SetLobbyId(ref id);
            var find = new LobbySearchFindOptions { LocalUserId = Me };
            search.Find(ref find, null, (ref LobbySearchFindCallbackInfo found) =>
            {
                var first = new LobbySearchCopySearchResultByIndexOptions { LobbyIndex = 0 };
                LobbyDetails room = null;
                var result = found.ResultCode == Result.Success ? search.CopySearchResultByIndex(ref first, out room) : found.ResultCode;
                search.Release();
                if (result != Result.Success || room == null) { done(Say(result == Result.Success ? Result.NotFound : result)); return; }

                var ask = new LobbyDetailsGetLobbyOwnerOptions();
                var roomOwner = room.GetLobbyOwner(ref ask);
                var join = new JoinLobbyOptions { LobbyDetailsHandle = room, LocalUserId = Me, PresenceEnabled = false, LocalRTCOptions = EpicVoice.Options, RTCRoomJoinActionType = LobbyRTCRoomJoinActionType.ManualJoin };
                Lobbies.JoinLobby(ref join, null, (ref JoinLobbyCallbackInfo joined) =>
                {
                    room.Release();
                    if (joined.ResultCode != Result.Success) { done(Say(joined.ResultCode)); return; }
                    Code = code;
                    owner = false;
                    host = roomOwner;
                    OpenVoice();
                    done(RoomError.None);
                });
            });
        }

        public bool RoomGone { get; private set; }
        public string HostId => owner ? null : host?.ToString();

        public void Return(string code, string hostId, Action<RoomError> done)
        {
            RoomGone = false;
            Join(code, joined =>
            {
                if (joined == RoomError.None || joined == RoomError.NoService) { done(joined); return; }
                // La partida no pasa por la sala: basta con saber quién es el anfitrión. La sala puede haberse cerrado por un corte suyo, o creer que seguimos dentro.
                var back = ProductUserId.FromString(hostId);
                if (back == null || !back.IsValid()) { done(joined); return; }
                RoomGone = joined == RoomError.NotFound;
                host = back;
                if (Code == null)
                {
                    Code = code;
                    owner = false;
                    OpenVoice();
                    if (!RoomGone) voice.StillLost(); // la voz sí necesita la sala: insistirá ella
                }
                done(RoomError.None);
            });
        }

        /// <summary>La voz nunca estropea la sala: si falla, se juega sin ella.</summary>
        private void OpenVoice()
        {
            try { voice.Open(Prefix + Code, Me); }
            catch (Exception e) { Debug.LogException(e); voice.Close(true); }
        }

        /// <summary>
        /// Un corte de internet puede sacar a un invitado de la sala de Epic sin cortarle la partida, que va por otra conexión: vuelve a la sala solo por la voz.
        /// El anfitrión no puede: al salir él, Epic cierra la sala.
        /// </summary>
        private void ReturnForVoice()
        {
            string code = Code;
            if (code == null) return;
            if (owner) { voice.StillLost(); return; }
            var options = new JoinLobbyByIdOptions { LobbyId = Prefix + code, LocalUserId = Me, PresenceEnabled = false, LocalRTCOptions = EpicVoice.Options, RTCRoomJoinActionType = LobbyRTCRoomJoinActionType.ManualJoin };
            Lobbies.JoinLobbyById(ref options, null, (ref JoinLobbyByIdCallbackInfo info) =>
            {
                if (code != Code)
                {
                    // Se salió mientras Epic contestaba: que no quede dentro de una sala que ya no usa.
                    if (info.ResultCode != Result.Success) return;
                    var leave = new LeaveLobbyOptions { LocalUserId = Me, LobbyId = Prefix + code };
                    Lobbies.LeaveLobby(ref leave, null, (ref LeaveLobbyCallbackInfo left) => { });
                    return;
                }
                Debug.Log($"[Voz] De vuelta en la sala: {info.ResultCode}");
                if (info.ResultCode == Result.Success) OpenVoice();
                else voice.StillLost();
            });
        }

        public string VoiceIdOf(NetworkManager network, ulong clientId)
        {
            if (Code == null || !(network.NetworkConfig.NetworkTransport is EpicTransport wire)) return null;
            if (clientId == NetworkManager.ServerClientId) return Me?.ToString();
            return network.ConnectedClients.ContainsKey(clientId) ? wire.UserOf(network.GetTransportIdFromClientId(clientId))?.ToString() : null;
        }

        /// <summary>Lo comprueba Epic al abrir la conexión: el jugador no lo escribe ni puede cambiarlo.</summary>
        public string UserOf(NetworkManager network, ulong clientId) =>
            network.NetworkConfig.NetworkTransport is EpicTransport wire ? wire.UserOf(network.GetTransportIdFromClientId(clientId))?.ToString() : null;

        public void Leave()
        {
            if (Code == null) return;
            string id = Prefix + Code;
            Code = null;
            bool alive = Started;
            voice.Close(alive);
            if (!alive) return; // al cerrar el juego, Epic ya se ha ido
            if (owner)
            {
                var options = new DestroyLobbyOptions { LocalUserId = Me, LobbyId = id };
                Lobbies.DestroyLobby(ref options, null, (ref DestroyLobbyCallbackInfo info) => { });
            }
            else
            {
                var options = new LeaveLobbyOptions { LocalUserId = Me, LobbyId = id };
                Lobbies.LeaveLobby(ref options, null, (ref LeaveLobbyCallbackInfo info) => { });
            }
        }

        public bool Connect(NetworkManager network, bool asHost)
        {
            if (!network.TryGetComponent(out EpicTransport wire)) wire = network.gameObject.AddComponent<EpicTransport>();
            wire.Host = asHost ? null : host;
            network.NetworkConfig.NetworkTransport = wire;
            return asHost || host != null && host.IsValid();
        }

        private static RoomError Say(Result result)
        {
            switch (result)
            {
                case Result.NotFound: return RoomError.NotFound;
                case Result.LobbyTooManyPlayers: return RoomError.Full;
                case Result.NoConnection:
                case Result.TimedOut:
                case Result.ServiceFailure: return RoomError.NoService;
                default: Debug.LogWarning("[Epic] " + result); return RoomError.Unknown;
            }
        }
    }
}
