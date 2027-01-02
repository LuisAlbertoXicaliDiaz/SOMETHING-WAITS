using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Arma larga: la otra mano. En la vista propia trae los cartuchos; el cuerpo, además, la sujeta por el guardamanos.</summary>
    public sealed partial class HandRig
    {
        /// <summary>Dónde apoya la culata: desde el hombro izquierdo, en los ejes del cuerpo. Los mismos números, en mover.py (POCKET).</summary>
        private static readonly Vector3 Pocket = new Vector3(-0.022f, -0.018f, 0.118f);
        /// <summary>De la cantonera al punto de mira del modelo (Item_Escopeta), a su tamaño en la mano.</summary>
        private static readonly Vector3 ButtToSight = new Vector3(0f, 0.120f, 0.487f);
        /// <summary>Hacia dónde salen los codos con el arma al hombro (mover.py, shotgun).</summary>
        public static readonly Vector3 TriggerElbow = new Vector3(-0.75f, -0.75f, -0.10f), ForeElbow = new Vector3(0.18f, -1f, -0.10f);
        private Vector3 seat;          // la culata, en el espacio del cuerpo
        private Vector3 lowAt;         // el arma sin apuntar, desde el pecho
        private Quaternion lowTurn;
        private bool low;
        private float heavy;

        /// <summary>Lleva un arma larga, de las que se sujetan con las dos manos.</summary>
        public bool LongGun => held != null && held.ShowsItem && held.TryGetSupport(out _, out _);
        /// <summary>Con la culata en el hombro, de 0 a 1.</summary>
        public float Mounted => LongGun ? Raised : 0f;
        /// <summary>Corriendo, de 0 a 1.</summary>
        public float Running { get; private set; }
        /// <summary>Hacia dónde mira el arma que lleva el cuerpo.</summary>
        public Quaternion GunTurn => held.TryGetChamber(out _, out Vector3 way) ? ToBody(Quaternion.LookRotation(way, Vector3.up)) : transform.rotation;

        /// <summary>
        /// El arma larga va con el pecho: apuntando, la culata en el hombro; sin apuntar, delante del cuerpo. Antes seguía a la cámara y al balanceo de la
        /// linterna mientras el pecho iba por su lado, y los brazos temblaban al correr (usuario, 2026-12-31). Lo llama el animador con el tronco ya puesto.
        /// </summary>
        public void SeatGun(Vector3 shoulder, Vector3 chest)
        {
            if (item == null || !LongGun) { low = false; return; }
            bool shown = outside;
            if (shown) ShowOutside(false);
            seat = transform.InverseTransformPoint(shoulder) + Quaternion.Euler(0.5f * Pitch, 0f, 0f) * Pocket;
            // Lo que se balancea respecto al pecho se queda en su media; lo que de verdad cambia (mirar, abrirla), lo sigue.
            Quaternion body = Quaternion.Inverse(transform.rotation);
            Pose now = CarriedLow();
            Vector3 at = body * (now.position - chest);
            Quaternion turn = body * now.rotation;
            float dt = Time.deltaTime;
            lowAt = low ? Vector3.Lerp(lowAt, at, 1f - Mathf.Exp(-3.5f * dt)) : at;
            lowTurn = low ? Quaternion.Slerp(lowTurn, turn, 1f - Mathf.Exp(-7f * dt)) : turn;
            lowSeat = body * (chest - transform.position);
            low = true;
            if (shown) ShowOutside(true);
        }

        private Vector3 lowSeat;
        private float Pitch => -Mathf.Asin(Mathf.Clamp(pivot.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

        private Pose CarriedLow() => new Pose(At(rig.InverseTransformPoint(item.position)) + transform.rotation * (ItemLift + ItemRaise), Carried(item.rotation));

        /// <summary>El arma larga en manos del cuerpo, sin apuntar.</summary>
        private Pose SteadyLow()
        {
            float back = held.Recoil;
            Quaternion turn = transform.rotation * lowTurn;
            return new Pose(transform.position + transform.rotation * (lowSeat + lowAt + new Vector3(0f, 0.01f, -0.05f) * back), turn);
        }

        /// <summary>El punto de mira con la culata en el hombro. El disparo la hunde en él.</summary>
        private Vector3 MountedSight(Quaternion look) => transform.TransformPoint(seat) + look * (ButtToSight + new Vector3(0f, 0f, -0.028f * held.Recoil));

        private float crossed;
        /// <summary>Corriendo sin apuntar, cruzada delante del pecho: el cañón baja y mira hacia el otro lado.</summary>
        private void CrossGun(float dt)
        {
            bool gun = LongGun;
            crossed = Mathf.MoveTowards(crossed, gun && held.ReloadClock < 0f && raise <= 0f ? Running : 0f, dt * 4f);
            float k = Mathf.SmoothStep(0f, 1f, crossed);
            if (k <= 0f || !gun || item == null) return;
            item.localPosition += new Vector3(0.010f, 0.012f, 0f) * k;
            item.localRotation = Quaternion.Euler(4f * k, 2f * k, -5f * k) * item.localRotation;
        }

        private Transform support;
        private MeshFilter supportGlove;
        private float supporting;
        private Vector3 supportAt;
        private Quaternion supportTurn;

        /// <summary>La mano derecha bajo el guardamanos, en la vista propia: cuando no lleva la linterna y no está trayendo cartuchos.</summary>
        private void HoldFore()
        {
            bool gun = IsOwner && !fromOutside && LongGun, free = gun && !ShowsTorch && held.ReloadClock < 0f;
            supporting = gun ? Mathf.MoveTowards(supporting, free ? 1f : 0f, Time.deltaTime / 0.22f) : 0f;
            bool show = supporting > 0f && held.TryGetFore(out supportAt, out supportTurn) && BuildSupport();
            if (support != null && support.gameObject.activeSelf != show) support.gameObject.SetActive(show);
            if (!show) return;
            float away = 1f - Mathf.SmoothStep(0f, 1f, supporting);
            support.SetPositionAndRotation(supportAt + pivot.TransformDirection(new Vector3(0.14f, -0.34f, -0.10f)) * away, supportTurn);
        }

        private bool BuildSupport()
        {
            if (!TryGetComponent(out PlayerAppearance looks)) return false;
            var hand = looks.HandOn(ForeName, out var skin);
            if (hand == null || looks.LeftArm == null || item == null) return false;
            if (support == null)
            {
                support = new GameObject("ManoGuardamanos").transform;
                support.SetParent(item, false); // con el arma: al poner la mira en el centro de la vista, la mano va con ella
                supportGlove = Glove(support, looks.LeftArm);
            }
            if (supportGlove.sharedMesh != hand)
            {
                supportGlove.sharedMesh = hand;
                supportGlove.GetComponent<MeshRenderer>().sharedMaterials = skin;
            }
            return true;
        }

        /// <summary>Una mano como la izquierda, vista en un espejo.</summary>
        private MeshFilter Glove(Transform parent, Transform arm)
        {
            var mirror = new GameObject("Espejo").transform;
            mirror.SetParent(parent, false);
            mirror.localScale = new Vector3(-1f, 1f, 1f);
            var glove = new GameObject("Mano").AddComponent<MeshFilter>();
            glove.transform.SetParent(mirror, false);
            glove.transform.SetLocalPositionAndRotation(item.InverseTransformPoint(arm.position), Quaternion.Inverse(item.rotation) * arm.rotation);
            glove.transform.localScale = arm.localScale;
            glove.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return glove;
        }

        private Transform loader, loaderShells;
        private Vector3 loaderElbow;
        private bool loaderMissing;

        /// <summary>Dónde va la mano derecha del cuerpo y con cuánta fuerza (0 si no lleva arma larga o la mano está con la linterna).</summary>
        public float SupportAt(out Vector3 at)
        {
            at = default;
            if (held == null || !held.TryGetSupport(out Vector3 onGun, out float pocket)) return 0f;
            at = Vector3.Lerp(ToBody(onGun), transform.TransformPoint(new Vector3(0.24f, eyes > 0f ? eyes * 0.56f : 0.92f, 0.10f)), pocket);
            return 1f;
        }

        /// <summary>Cayendo, la linterna va en el puño del cuerpo. <paramref name="centre"/>: por donde pasa el mango.</summary>
        public void CarryInFall(Vector3 centre, Quaternion turn, float weight)
        {
            var to = new Pose(centre - turn * Vector3.forward * grip.localPosition.z, turn);
            bool shown = outside;
            if (shown) ShowOutside(false);
            Body = new Pose(Vector3.Lerp(Body.position, to.position, weight), Quaternion.Slerp(Body.rotation, to.rotation, weight));
            if (shown) ShowOutside(true);
        }

        /// <summary>
        /// La mano que trae los dos cartuchos es la misma que los lleva en la izquierda, reflejada: sube desde abajo a la derecha, los deja en la boca de los cañones y se va.
        /// </summary>
        private void MoveLoadingHand()
        {
            float t = held != null ? held.ReloadClock : -1f, reach = ShotgunReload.Reach(t);
            bool show = IsOwner && !fromOutside && reach > 0.001f && held.TryGetChamber(out _, out _) && BuildLoader();
            if (loader != null && loader.gameObject.activeSelf != show) loader.gameObject.SetActive(show);
            if (!show) return;
            held.TryGetChamber(out Vector3 chamber, out Vector3 way);
            // El antebrazo llega desde el hombro derecho, gire como gire el arma.
            Vector3 from = Vector3.ProjectOnPlane(pivot.TransformDirection(new Vector3(0.45f, -0.75f, -0.50f)), way).normalized;
            Vector3 mine = Vector3.ProjectOnPlane(loaderElbow, Vector3.forward).normalized;
            loader.rotation = Quaternion.LookRotation(way, Vector3.up) * Quaternion.AngleAxis(Vector3.SignedAngle(mine, Quaternion.Inverse(Quaternion.LookRotation(way, Vector3.up)) * from, Vector3.forward), Vector3.forward);
            float seat = ShotgunReload.Ease(t, ShotgunReload.AtChamber, ShotgunReload.Seated);
            Vector3 at = chamber - way * Mathf.Lerp(0.052f, 0.030f, seat);
            loader.position = Vector3.Lerp(at + pivot.TransformDirection(new Vector3(0.16f, -0.42f, -0.12f)), at, reach);
            bool carries = t < ShotgunReload.AtChamber;
            if (loaderShells != null && loaderShells.gameObject.activeSelf != carries) loaderShells.gameObject.SetActive(carries);
        }

        private bool BuildLoader()
        {
            if (loader != null) return true;
            if (loaderMissing || item == null || !TryGetComponent(out PlayerAppearance looks)) return false;
            var hand = looks.HandOn(LoadingName, out var skin);
            var thing = held.PreviewOf(ShellsName);
            var arm = looks.LeftArm;
            if (hand == null || thing == null || arm == null) { loaderMissing = true; return false; }
            loader = new GameObject("ManoCartuchos").transform;
            loader.SetParent(rig, false);
            var glove = Glove(loader, arm);
            glove.sharedMesh = hand;
            glove.GetComponent<MeshRenderer>().sharedMaterials = skin;
            loaderShells = thing;
            loaderShells.SetParent(glove.transform.parent, false);
            loaderElbow = loader.InverseTransformPoint(glove.transform.TransformPoint(hand.bounds.center)); // casi toda la malla es antebrazo
            return true;
        }

        public const string ShellsName = "Cartuchos", LoadingName = "Cartuchos (carga)", ForeName = "Escopeta (guardamanos)";
    }
}
