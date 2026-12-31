using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>La escopeta en la mano: retroceso, fogonazo, abrirla para recargar y dónde la sujeta la otra mano. En todos los equipos.</summary>
    public sealed partial class HeldItemVisuals
    {
        private float sinceShot = 9f;
        private ShotgunModel gun;
        private int gunOf = InventoryModel.Empty;
        private Light flash;
        private ParticleSystem gunSmoke, gunSparks;

        /// <summary>El arma que se ve en la mano, o null.</summary>
        public ShotgunModel Gun
        {
            get
            {
                if (gunOf != shown || gun == null)
                {
                    gunOf = shown;
                    gun = ShowsItem && models.TryGetValue(shown, out var go) && go != null ? go.GetComponent<ShotgunModel>() : null;
                }
                return gun;
            }
        }

        /// <summary>De golpe hacia atrás y vuelve despacio.</summary>
        public float Recoil => Gun == null || sinceShot > 0.6f ? 0f : sinceShot < 0.05f ? sinceShot / 0.05f : Mathf.Pow(1f - (sinceShot - 0.05f) / 0.55f, 2.2f);
        public float ReloadClock => Gun != null ? inventory.ReloadClock : -1f;

        private void OnShotgun(int barrel)
        {
            sinceShot = 0f;
            if (Gun == null) return;
            if (flash == null)
            {
                flash = new GameObject("Fogonazo").AddComponent<Light>();
                flash.type = LightType.Point;
                flash.color = new Color(1f, 0.70f, 0.38f);
                flash.shadows = LightShadows.None;
                flash.range = 11f;
                gunSparks = CreateHandParticles(flash.transform, "Chispas", EnsureHandSparkMaterial(), new Color(1f, 0.40f, 0.09f, 1f), 0f, 0.09f, 0.030f, 11f, 0.2f, 60);
                gunSmoke = CreateHandParticles(flash.transform, "Humo", EnsureHandSmokeMaterial(), new Color(0.72f, 0.72f, 0.72f, 0.34f), 0f, 1.3f, 0.26f, 1.5f, -0.05f, 40);
                var smoke = gunSmoke.limitVelocityOverLifetime;
                smoke.enabled = true;
                smoke.dampen = 0.16f;
                smoke.limit = 0.35f;
            }
            flash.transform.SetPositionAndRotation(Gun.Muzzle(barrel), Quaternion.LookRotation(Gun.Way));
            gunSparks.Emit(26);
            // La bola de fuego: dos o tres fotogramas.
            for (int i = 0; i < 3; i++) gunSparks.Emit(new ParticleSystem.EmitParams { position = Gun.Muzzle(barrel) + Gun.Way * (0.04f + 0.07f * i), velocity = Gun.Way * 1.5f, startSize = 0.20f - 0.05f * i, startLifetime = 0.05f }, 1);
            gunSmoke.Emit(9);
        }

        private void UpdateGun()
        {
            sinceShot += Time.deltaTime;
            // Un solo destello, corto: no parpadea.
            if (flash != null)
            {
                float left = Mathf.Clamp01(1f - sinceShot / 0.09f);
                flash.enabled = left > 0f;
                flash.intensity = 9f * left * (AccessibilityPreferences.ReduceFlicker ? 0.4f : 1f);
            }
            if (Gun != null) Gun.Show(inventory.ReloadClock, sinceShot);
        }

        /// <summary>Lo que el arma mueve la mano que la lleva: el culatazo y, al recargar, levantarla para abrirla y meterle los cartuchos.</summary>
        private void PoseGun()
        {
            if (Gun == null) return;
            float back = Recoil, clock = ReloadClock;
            if (back > 0f)
            {
                palm.localPosition += new Vector3(0f, 0.018f, -0.085f) * back;
                palm.localRotation = Quaternion.Euler(-13f * back, 0f, 2f * back) * palm.localRotation;
            }
            if (clock < 0f) return;
            float up = ShotgunReload.Ease(clock, 0f, ShotgunReload.Opens) * (1f - ShotgunReload.Ease(clock, ShotgunReload.Closed, ShotgunReload.Length));
            float snap = Mathf.Exp(-Mathf.Pow((clock - ShotgunReload.Closed) / 0.06f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((clock - ShotgunReload.Open) / 0.07f, 2f));
            palm.localPosition += new Vector3(0.06f, 0.055f, 0.02f) * up + new Vector3(0f, -0.016f, 0f) * snap;
            palm.localRotation = Quaternion.Euler(-9f * up + 5f * snap, 20f * up, -14f * up) * palm.localRotation;
        }

        public bool TryGetSupport(out Vector3 onGun, out float pocket)
        {
            onGun = default;
            pocket = 0f;
            if (Gun == null) return false;
            float t = ReloadClock;
            onGun = Vector3.Lerp(Gun.Fore, Gun.Chamber, t < 0f ? 0f : ShotgunReload.Ease(t, ShotgunReload.Open, ShotgunReload.AtChamber) * (1f - ShotgunReload.Ease(t, ShotgunReload.Seated, ShotgunReload.HandGone)));
            pocket = t < 0f ? 0f : ShotgunReload.Ease(t, 0.10f, 0.60f) * (1f - ShotgunReload.Ease(t, 0.72f, ShotgunReload.AtChamber));
            return true;
        }

        public bool TryGetFore(out Vector3 at, out Quaternion turn)
        {
            at = default;
            turn = Quaternion.identity;
            if (Gun == null) return false;
            at = Gun.Barrels.TransformPoint(ShotgunModel.ForeCentre);
            turn = Gun.Barrels.rotation;
            return true;
        }

        public bool TryGetChamber(out Vector3 at, out Vector3 way)
        {
            at = way = default;
            if (Gun == null) return false;
            at = Gun.Chamber;
            way = Gun.Way;
            return true;
        }

        public Transform PreviewOf(string name)
        {
            for (int i = 1; inventory.Catalog != null && i <= inventory.Catalog.Count; i++)
            {
                if (inventory.Catalog.Get(i) is not { } item || item.DisplayName != name || item.Model == null) continue;
                var go = Instantiate(item.Model);
                go.name = "EnMano_" + name;
                go.transform.SetLocalPositionAndRotation(item.HeldPosition, Quaternion.Euler(item.HeldEuler));
                go.transform.localScale = Vector3.one * item.HeldScale;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go.transform;
            }
            return null;
        }

        internal static ParticleSystem BuildDust()
        {
            var mat = EnsureHandSmokeMaterial();
            if (mat == null) return null;
            var ps = CreateHandParticles(null, "PolvoEscopeta", mat, new Color(0.66f, 0.62f, 0.56f, 0.55f), 0f, 0.8f, 0.1f, 0f, 0.12f, 90);
            ps.Play();
            return ps;
        }
    }
}
