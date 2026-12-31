using System;
using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// La escopeta (usuario, 2026-12-30). El host decide a quién da, cuántos cartuchos quedan y cuándo se recarga; los demás equipos solo lo ven y lo oyen.
    /// Los cartuchos cargados van con cada arma, no con el jugador: al soltarla se quedan dentro.
    /// </summary>
    public sealed partial class PlayerInventory
    {
        [SerializeField] private ShotgunSettings shotgun;

        // Dos bits por hueco: cartuchos sin disparar del arma que hay en él.
        private readonly NetworkVariable<ushort> rounds = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> gunBusyUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private double nextShotAt;

        public ShotgunSettings ShotgunConfig => ShotgunSettings.Or(shotgun);
        /// <summary>En todos los equipos: ha disparado (cañón 0 = el de abajo, 1 = el de arriba).</summary>
        public event Action<int> ShotgunShown;

        /// <summary>Cartuchos sin disparar del arma de ese hueco.</summary>
        public int RoundsIn(int slot) => slot >= 0 && slot < 8 ? (rounds.Value >> (slot * 2)) & 3 : 0;
        /// <summary>Segundos que lleva recargando, o negativo si no.</summary>
        public float ReloadClock
        {
            get
            {
                if (!IsSpawned) return -1f;
                float left = (float)(gunBusyUntil.Value - NetworkManager.ServerTime.Time), length = ShotgunConfig.ReloadSeconds;
                return left > 0f ? (length - Mathf.Min(left, length)) / length * ShotgunReload.Length : -1f;
            }
        }

        private void SetRounds(int slot, int count)
        {
            if (slot is < 0 or >= 8) return;
            rounds.Value = (ushort)(rounds.Value & ~(3 << (slot * 2)) | (Mathf.Clamp(count, 0, 2) << (slot * 2)));
        }

        /// <summary>Solo host: lo que le quedaba al arma que se acaba de recoger.</summary>
        public void ServerSetRounds(int slot, int count) { if (IsServer) SetRounds(slot, count); }

        private static string FindItemOfKindText() => $"Sin cartuchos · recarga con {ControlInput.Prompt("Battery")}";

        /// <summary>La misma tecla recarga lo que se lleve en la mano: la escopeta o, si no, la linterna.</summary>
        public void RequestReloadOrBattery()
        {
            var item = catalog != null ? catalog.Get(GetItem(selectedSlot)) : null;
            if (item != null && item.Kind is ItemKind.Shotgun or ItemKind.Shells) RequestReload();
            else RequestUseBattery();
        }

        public void RequestReload() { if (IsSpawned) ReloadShotgunRpc(); }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReloadShotgunRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == OwnerClientId) Reply(ServerReloadShotgun());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FireShotgunRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == OwnerClientId) Reply(ServerFireShotgun(slot, direction));
        }

        /// <summary>Solo host: gasta los dos cartuchos que lleva y carga el arma. Dispara cuando acaba de cerrarla.</summary>
        public ItemUseResult ServerReloadShotgun()
        {
            if (!IsServer || catalog == null || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || ReloadClock >= 0f) return ItemUseResult.Nothing;
            int slot = -1;
            bool Gun(int i) => model.IsValidSlot(i) && catalog.Get(model[i]) is { Kind: ItemKind.Shotgun };
            if (Gun(heldSlot.Value)) slot = heldSlot.Value;
            else for (int i = 0; i < model.Capacity && slot < 0; i++) if (Gun(i)) slot = i;
            if (slot < 0) return ItemUseResult.ShellsNeedGun;
            if (RoundsIn(slot) > 0) return ItemUseResult.ShotgunStillLoaded;
            int shells = FindItemOfKind(ItemKind.Shells);
            if (shells == InventoryModel.Empty || !ServerTryConsume(shells)) return ItemUseResult.ShotgunNoShells;
            SetRounds(slot, 2);
            gunBusyUntil.Value = NetworkManager.ServerTime.Time + ShotgunConfig.ReloadSeconds;
            ReloadSoundsRpc();
            return ItemUseResult.ShotgunReloaded;
        }

        /// <summary>
        /// Solo host: dispara hacia donde mira. Cada perdigón va por su lado y se para en lo primero que encuentra: ni atraviesa paredes ni da dos veces al mismo.
        /// A la criatura la aturde; al compañero lo tira. El ruido lo oye todo el edificio.
        /// </summary>
        public ItemUseResult ServerFireShotgun(int slot, Vector3 direction)
        {
            if (!IsServer || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || slot != heldSlot.Value || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            var item = catalog != null ? catalog.Get(model[slot]) : null;
            if (item == null || item.Kind != ItemKind.Shotgun || !IsFinite(direction) || direction.sqrMagnitude < 0.01f) return ItemUseResult.Nothing;
            double now = NetworkManager.ServerTime.Time;
            if (ReloadClock >= 0f || now < nextShotAt) return ItemUseResult.Nothing;
            var s = ShotgunConfig;
            int loaded = RoundsIn(slot);
            if (loaded <= 0)
            {
                nextShotAt = now + 0.25d;
                DryShotRpc();
                return ItemUseResult.ShotgunEmpty;
            }
            nextShotAt = now + s.SecondsBetweenShots;
            SetRounds(slot, loaded - 1);

            Vector3 origin = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.5f;
            direction.Normalize();
            struck.Clear();
            for (int i = 0; i < ShotgunSettings.Pellets; i++)
            {
                Vector3 way = ShotgunSettings.Pellet(i, direction, s.Spread);
                bool wall = FirstHit(origin, way, s.Range, out var hit);
                var target = DartBodies.Along(origin, way, wall ? hit.distance : s.Range, transform, out _) ?? (wall ? hit.collider.GetComponentInParent<IDartTarget>() : null);
                if (target != null && !struck.Contains(target)) struck.Add(target);
            }
            foreach (var target in struck)
            {
                if (target is IKnockable body) body.ServerKnock(transform.position, s);
                else target.ServerStun(s.CreatureSeconds);
            }
            StimulusService.TryEmit(StimulusType.Gunshot, transform.position, OwnerClientId, s.NoiseScale);
            ShotRpc(origin, direction, (byte)(loaded - 1));
            return ItemUseResult.ShotgunFired;
        }

        private readonly List<IDartTarget> struck = new();
        private static readonly RaycastHit[] Crossed = new RaycastHit[24];

        /// <summary>Lo primero que hay en ese camino, sin contar su propio cuerpo.</summary>
        private bool FirstHit(Vector3 origin, Vector3 way, float range, out RaycastHit hit)
        {
            hit = default;
            float near = float.MaxValue;
            int n = Physics.RaycastNonAlloc(origin, way, Crossed, range, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Crossed[i].distance >= near || Crossed[i].collider.transform.IsChildOf(transform)) continue;
                near = Crossed[i].distance;
                hit = Crossed[i];
            }
            return near < float.MaxValue;
        }

        /// <summary>Al caer por un escopetazo se le va de las manos lo que llevaba. La linterna, no: iría a oscuras.</summary>
        public void ServerDropHeld()
        {
            if (!IsServer || catalog == null || !model.IsValidSlot(heldSlot.Value)) return;
            var item = catalog.Get(model[heldSlot.Value]);
            if (item != null && item.Kind != ItemKind.Flashlight) ServerDrop(heldSlot.Value);
        }

        [Rpc(SendTo.Everyone)]
        private void DryShotRpc() => PlayAt("escopeta_vacia", GunAt, 1f, 1.5f, 0f);

        [Rpc(SendTo.Everyone)]
        private void ReloadSoundsRpc()
        {
            float pace = ShotgunConfig.ReloadSeconds / ShotgunReload.Length;
            PlayAt("escopeta_abre", GunAt, 0.5f, 2f, (ShotgunReload.Opens - 0.06f) * pace);
            PlayAt("escopeta_carga", GunAt, 0.9f, 2f, (ShotgunReload.AtChamber - 0.06f) * pace);
            PlayAt("escopeta_cierra", GunAt, 0.4f, 2.5f, (ShotgunReload.Closed - 0.10f) * pace);
        }

        private Vector3 GunAt => dropOrigin != null ? dropOrigin.position + dropOrigin.forward * 0.3f - Vector3.up * 0.2f : transform.position + Vector3.up * 1.3f;

        [Rpc(SendTo.Everyone)]
        private void ShotRpc(Vector3 origin, Vector3 direction, byte barrel)
        {
            var clip = SoundFiles.Get("escopeta_disparo");
            if (clip != null)
            {
                var source = new GameObject("Escopetazo").AddComponent<AudioSource>();
                source.transform.position = origin + direction * 0.5f;
                source.clip = clip;
                source.spatialBlend = IsOwner ? 0.35f : 1f;
                source.dopplerLevel = 0f;
                source.minDistance = 12f; // de lejos también suena a escopetazo
                source.maxDistance = 200f;
                source.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
                source.Play();
                Destroy(source.gameObject, clip.length / 0.95f);
            }
            SoundSubtitles.ReportSpatial("Escopetazo", origin, 160f);
            ShotgunDust.Burst(origin, direction, ShotgunConfig, FirstHit);
            ShotgunShown?.Invoke(barrel);
        }
    }
}
