using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Soporte de la linterna delante de la cámara. Se retrae ante las paredes (para que la luz no las atraviese),
    /// se balancea al andar y baja al cambiar la batería. El propietario ve además su guante y antebrazo.
    /// La mano del cuerpo no va ahí, sino a <see cref="Body"/>: visto desde fuera, el brazo se lleva bajo y con el codo doblado, no
    /// estirado a la altura de los ojos. Los demás ven la linterna en ese sitio; quien la lleva solo la ve así en el espejo.
    /// La luz que cuenta para el juego (la que notan las criaturas) no se mueve de donde estaba.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class HandRig : NetworkBehaviour, ICarriedInFilm
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform rig;
        [SerializeField] private Transform grip;
        [SerializeField] private GameObject torch;
        [SerializeField] private GameObject firstPersonArm;
        [SerializeField] private Light bounce;
        [SerializeField] private PlayerFlashlight flashlight;
        [SerializeField] private Vector3 holdPosition = new Vector3(0.22f, -0.23f, 0.46f);
        [Tooltip("Distancia libre que necesita la linterna por delante de los ojos.")]
        [SerializeField] private float clearance = 0.85f;

        /// <summary>Visto desde fuera no se retrae más: con más, la linterna entra en el cuerpo y el brazo se pliega sobre sí mismo.</summary>
        private const float BodyRetract = 0.16f;
        /// <summary>Lo mínimo que se estira el brazo de la linterna: al 76 % el codo queda abierto unos 99°.</summary>
        public const float ArmOpen = 0.76f;

        private Vector3 lastPosition;
        private float speed;
        private float bobTime;
        private float lowered;
        private float retract;
        private float torchUp = 1f; // 0 guardada junto a la cadera, 1 en la mano
        private const float TorchStowSeconds = 0.18f;
        private Vector2 lag;
        private Vector3 kick, kickVelocity; // muelle: frenazos, giros y pisadas fuertes
        private float lastSpeed, eyes, eyesSpeed;
        private Quaternion lastLook;
        private IHeldItem held;
        private CharacterAnimator body;

        public Transform Pivot => pivot;
        public Transform Grip => grip;

        bool ICarriedInFilm.IsCarried(Renderer r) => ShowsTorch && (r.transform.IsChildOf(torch.transform) || glow != null && r.transform.IsChildOf(glow));

        /// <summary>Dónde lleva el soporte el cuerpo visto desde fuera.</summary>
        public Pose Body { get; private set; }
        /// <summary>Muñeca derecha del cuerpo y eje de la linterna a la altura de la mano.</summary>
        public Vector3 BodyGrip => At(grip.localPosition);
        public Vector3 BodyTorch => At(new Vector3(0f, 0f, grip.localPosition.z));
        private Vector3 At(Vector3 local) => Body.position + Body.rotation * local;

        /// <summary>Pasa un punto de lo que se lleva en las manos (el objeto de la izquierda) a donde lo lleva el cuerpo.</summary>
        public Vector3 ToBody(Vector3 world)
        {
            if (outside) return world;
            if (item == null) return At(rig.InverseTransformPoint(world)) + transform.rotation * ItemLift;
            Pose to = ItemOutside();
            return to.position + to.rotation * (Quaternion.Inverse(item.rotation) * (world - item.position));
        }
        public Quaternion ToBody(Quaternion world) =>
            outside ? world : item == null ? Carried(world) : ItemOutside().rotation * Quaternion.Inverse(item.rotation) * world;

        private Quaternion Carried(Quaternion world) => Turned * Body.rotation * Quaternion.Inverse(rig.rotation) * world;

        /// <summary>Dónde lleva el cuerpo lo que cuelga de la mano izquierda: delante de la cintura o, apuntando, a la altura de los ojos.</summary>
        private Pose ItemOutside()
        {
            var at = new Pose(At(rig.InverseTransformPoint(item.position)) + transform.rotation * ItemLift, Carried(item.rotation));
            float k = Raised;
            if (k <= 0f || !held.AimPose(AimedSight(), pivot.rotation, out var aimed)) return at;
            return new Pose(Vector3.Lerp(at.position, aimed.position, k), Quaternion.Slerp(at.rotation, aimed.rotation, k));
        }

        /// <summary>
        /// La mira, a un brazo de los ojos y algo por debajo. Mirando muy arriba o muy abajo el cañón gira del todo, pero los brazos
        /// solo hasta <see cref="AimSlope"/>: así el arma no se mete en el pecho.
        /// </summary>
        private Vector3 AimedSight()
        {
            float slope = Mathf.Clamp(pivot.forward.y, -AimSlope, AimSlope);
            Vector3 way = transform.forward * Mathf.Sqrt(1f - slope * slope) + transform.up * slope;
            return eyeAt + way * (AimReach - Mathf.Min(retract, BodyRetract)) + transform.rotation * AimShift;
        }

        private const float AimReach = 0.42f, AimSlope = 0.62f, RaiseSeconds = 0.24f, LowerSeconds = 0.15f; // bajarla no dura más que guardarla
        private static readonly Vector3 AimShift = new Vector3(-0.045f, -0.05f, 0f);
        private float raise;
        private Vector3 eyeAt;

        /// <summary>0 = el arma a la cintura, 1 = apuntando, visto desde fuera.</summary>
        public float Raised => Mathf.SmoothStep(0f, 1f, raise);

        /// <summary>
        /// El cuerpo lleva el objeto de la izquierda algo más alto y más adelante que la vista propia: así el antebrazo sale
        /// por delante del cuerpo y los demás (y el espejo) ven lo que lleva, en vez de quedar pegado a la cadera.
        /// </summary>
        private static readonly Vector3 ItemLift = new Vector3(0f, 0.09f, 0.09f);
        /// <summary>Y lo gira, en los ejes del cuerpo, para que la mano siga al antebrazo y la muñeca no se quiebre. Lo pone CharacterSkeleton.</summary>
        public Quaternion ItemTurn { get; set; } = Quaternion.identity;
        private Quaternion Turned => transform.rotation * ItemTurn * Quaternion.Inverse(transform.rotation);
        private Quaternion itemSeenTurn, itemOutsideTurn;
        private Transform item;      // de dónde cuelga el objeto
        private Vector3 itemSeen, itemOutside;

        private bool fromOutside; // quien lo mira no es su dueño, o su dueño lo ve desde fuera
        private bool outside;   // el soporte está ahora mismo donde lo lleva el cuerpo
        private Pose seen;      // y dónde estaba antes de llevarlo ahí
        private Transform glow; // cristal, haz dibujado y halo: van con la linterna, no con la luz
        private Vector3 beamRest;
        private Vector3 carry = new Vector3(0.20f, -0.43f, 0.37f);

        /// <summary>Lo propio de cada personaje: dónde lleva la linterna, respecto a los ojos y sin contar la inclinación.</summary>
        public void SetCarry(Vector3 at) => carry = at;

        /// <summary>Para el espejo: coloca lo que se lleva en las manos como lo ven los demás, y lo devuelve.</summary>
        public void ShowOutside(bool on)
        {
            if (on == outside) return;
            var beam = flashlight.Beam.transform;
            if (on) seen = new Pose(rig.position, rig.rotation);
            Pose light = new Pose(seen.position + seen.rotation * beamRest, seen.rotation);
            Pose to = on ? Body : seen, hand = on && item != null ? ItemOutside() : default;
            rig.SetPositionAndRotation(to.position, to.rotation);
            if (item != null)
            {
                if (on)
                {
                    itemSeen = item.localPosition;
                    itemSeenTurn = item.localRotation;
                    item.SetPositionAndRotation(hand.position, hand.rotation);
                    itemOutside = item.localPosition;
                    itemOutsideTurn = item.localRotation;
                }
                else if (item.localPosition == itemOutside && item.localRotation == itemOutsideTurn) item.SetLocalPositionAndRotation(itemSeen, itemSeenTurn); // si no, la mano ya se ha vuelto a colocar
            }
            beam.SetPositionAndRotation(light.position, light.rotation);
            if (glow != null) glow.SetPositionAndRotation(to.position + to.rotation * beamRest, to.rotation);
            if (on) bounce.enabled = false; // en el espejo quedaría pegada a la cara
            else bounce.enabled = flashlight.Beam.enabled && !fromOutside;
            outside = on;
        }
        /// <summary>Lo que lleva está ahora mismo en las manos del cuerpo.</summary>
        public bool IsOutside => outside;
        /// <summary>La linterna se ve en la mano derecha.</summary>
        public bool ShowsTorch { get; private set; }
        /// <summary>Muñeca del objeto de la mano izquierda, o null si va vacía.</summary>
        public Transform ItemGrip => held != null && held.ShowsItem ? held.ItemGrip : null;

        /// <summary>Nombre de lo que lleva en la izquierda, o null.</summary>
        public string ItemName => held?.ShownName;

        private void Awake()
        {
            held = GetComponent<IHeldItem>();
            body = GetComponent<CharacterAnimator>();
            beamRest = flashlight.Beam.transform.localPosition;
            glow = flashlight.Beam.transform.Find("Glow");
            Body = new Pose(rig.position, rig.rotation);
        }

        public override void OnNetworkSpawn()
        {
            lastPosition = transform.position;
            lastLook = pivot.rotation;
            torchUp = flashlight.IsEquipped ? 1f : 0f;
            firstPersonArm.SetActive(false);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!IsSpawned || dt <= 0f) return;
            if (item == null && held?.ItemGrip != null) item = held.ItemGrip.parent;
            ShowOutside(false);
            bool aiming = held != null && held.IsAiming;
            raise = Mathf.MoveTowards(raise, aiming ? 1f : 0f, dt / (aiming ? RaiseSeconds : LowerSeconds));

            // Guardada si se ha elegido otra cosa y no se está usando: encendida o cambiando la batería, sigue en la mano.
            bool equipped = flashlight.IsEquipped && (held == null || held.EquipmentSelected || flashlight.IsOn || flashlight.IsRecharging);
            // Se saca y se guarda bajando la mano; derribado o sin linterna, desaparece al momento.
            bool stowable = flashlight.IsEquipped && !(TryGetComponent(out PlayerVitals fallen) && fallen.IsDowned);
            torchUp = stowable ? Mathf.MoveTowards(torchUp, equipped ? 1f : 0f, dt / TorchStowSeconds) : (equipped ? 1f : 0f);
            ShowsTorch = equipped || torchUp > 0f;
            // En la cinemática de inicio la cámara está fuera de su cabeza: su linterna va en la mano del cuerpo, como la ven los demás, y sin el brazo suelto.
            fromOutside = !IsOwner || IntroSequence.IsPlaying;
            if (torch.activeSelf != ShowsTorch) torch.SetActive(ShowsTorch);
            bool arm = ShowsTorch && !fromOutside && !(TryGetComponent(out PlayerVitals vitals) && vitals.IsDowned);
            if (firstPersonArm.activeSelf != arm) firstPersonArm.SetActive(arm);

            bounce.enabled = flashlight.Beam.enabled && !fromOutside; // es para el brazo que ve su dueño

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            if (delta.magnitude > 2f) delta = Vector3.zero;
            speed = Mathf.Lerp(speed, delta.magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            bobTime += speed * dt * 4.3f;

            // Retracción ante paredes.
            float room = clearance;
            if (Physics.SphereCast(pivot.position, 0.06f, pivot.forward, out var hit, clearance, ~0, QueryTriggerInteraction.Ignore)) room = hit.distance;
            retract = Mathf.Lerp(retract, Mathf.Clamp(clearance - room, 0f, 0.5f), 1f - Mathf.Exp(-18f * dt));

            lowered = Mathf.MoveTowards(lowered, flashlight.IsRecharging ? 1f : 0f, dt * 4f);
            float down = Mathf.SmoothStep(0f, 1f, lowered);

            // Retraso al girar la mirada (solo se nota en primera persona).
            Quaternion turn = Quaternion.Inverse(lastLook) * pivot.rotation;
            lastLook = pivot.rotation;
            Vector3 e = turn.eulerAngles;
            var target = new Vector2(Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.x)) / dt * 0.00010f;
            lag = Vector2.Lerp(lag, Vector2.ClampMagnitude(target, 0.03f), 1f - Mathf.Exp(-9f * dt));

            float change = Mathf.Clamp((speed - lastSpeed) / dt, -20f, 20f);
            lastSpeed = speed;
            float step = Mathf.Min(dt, 1f / 30f);
            var pushed = new Vector3(-lag.x * 0.9f, -Mathf.Abs(change) * 0.0007f, -change * 0.0016f);
            kickVelocity += ((pushed - kick) * 120f - kickVelocity * 14f) * step;
            kick += kickVelocity * step;
            float breath = Mathf.Sin(Time.time * 1.6f) * 0.0035f, running = Mathf.InverseLerp(3.6f, 5f, speed);

            float amount = Mathf.Clamp01(speed / 3.2f) * 0.011f;
            Vector3 offset = new Vector3(Mathf.Sin(bobTime) * amount - lag.x, -Mathf.Abs(Mathf.Cos(bobTime)) * amount + lag.y, -(IsOwner ? retract * 0.55f : Mathf.Min(retract, BodyRetract)));
            // La mano propia, pegada a una pared, baja y sale de la vista: si solo retrocede, lo que lleva acaba metido en la cámara.
            if (IsOwner) offset += new Vector3(0f, -0.17f, 0f) * Mathf.SmoothStep(0f, 1f, retract / 0.5f);
            // Sin sitio delante, la mano ajena baja hacia el costado en vez de quedar pegada al hombro.
            if (!IsOwner) offset += new Vector3(0.07f, -0.20f, 0f) * Mathf.Clamp01(retract / BodyRetract);
            // Mirando hacia abajo, la mano ajena se adelanta: si no, la linterna quedaría dentro del cuerpo.
            if (!IsOwner) offset.y += 0.34f * Mathf.Max(0f, -pivot.forward.y);
            float stowed = 1f - Mathf.SmoothStep(0f, 1f, torchUp);
            rig.localPosition = holdPosition + offset + kick + new Vector3(0.015f * running, breath - 0.03f * running, -0.03f * running) + new Vector3(-0.08f, -0.06f, -0.06f) * down + new Vector3(0.03f, -0.22f, -0.08f) * stowed;
            rig.localRotation = Quaternion.Euler(Mathf.Sin(bobTime * 2f) * amount * 30f + 38f * down + breath * 180f + 3f * running + 35f * stowed, -30f * down + lag.x * 120f, kick.x * 260f - 5f * running * Mathf.Sin(bobTime));
            PlaceBody(down, stowed, running, breath);
            if (fromOutside) ShowOutside(true);
        }

        /// <summary>Mano a la altura del ombligo, codo caído y linterna hacia donde se mira. Sube y baja con la mirada, pero no gira con ella: así nunca entra en el cuerpo.</summary>
        private void PlaceBody(float down, float stowed, float running, float breath)
        {
            float up = pivot.forward.y, crouched = Mathf.InverseLerp(1.6f, 1.05f, eyes > 0f ? eyes : pivot.localPosition.y), near = Mathf.Min(retract, BodyRetract);
            float swing = body != null ? body.ArmSwing : 0f; // acompasado con los pasos del cuerpo
            Vector3 at = carry + new Vector3(0f, 0.12f, 0.07f) * crouched;
            at.y += up > 0f ? 0.14f * up : 0.06f * up;
            at.z += up > 0f ? 0.05f * up : 0.05f * -up;
            at += new Vector3(0.05f * near / BodyRetract, -0.14f * near / BodyRetract, -near); // sin sitio delante, baja hacia el costado
            at += new Vector3(0.008f * swing, (body != null ? body.Bounce * 0.55f : 0f) + breath, swing * Mathf.Lerp(0.018f, 0.055f, running)) + new Vector3(0f, 0.05f, -0.07f) * running;
            at += new Vector3(-0.07f, 0.03f, -0.04f) * down + new Vector3(0.03f, -0.20f, -0.14f) * stowed + kick;
            // Los ojos de los demás cambian de altura de golpe al agacharse; el brazo, no.
            eyes = eyes <= 0f ? pivot.localPosition.y : Mathf.SmoothDamp(eyes, pivot.localPosition.y, ref eyesSpeed, 0.09f);
            eyeAt = pivot.position + transform.up * (eyes - pivot.localPosition.y);
            Body = new Pose(eyeAt + transform.rotation * at, rig.rotation);
            // Mirando arriba gira en el puño y no por el cristal: si no, el mango se mete en el pecho y la mano no llega a cogerlo.
            if (up > 0f) Body = new Pose(Body.position + (transform.forward - Body.forward) * grip.localPosition.z, Body.rotation);
            KeepArmOpen();
        }

        /// <summary>
        /// Visto desde fuera, la muñeca nunca queda tan cerca del hombro que el codo tenga que plegarse hacia atrás:
        /// si no hay sitio delante (un compañero pegado), la linterna baja junto al costado en vez de meterse en el pecho.
        /// </summary>
        private void KeepArmOpen()
        {
            if (body == null) return;
            Vector3 shoulder = body.Bone(CharacterBone.RightUpperArm).position, elbow = body.Bone(CharacterBone.RightLowerArm).position;
            float reach = Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, body.Bone(CharacterBone.RightHand).position);
            if (reach < 0.2f) return;
            // Mirando arriba, la misma muñeca que va a pedir CharacterAnimator.GripTorch: a un palmo del mango, del lado del antebrazo.
            // Con otra cuenta, allí se baja la mano y la linterna se queda flotando.
            Vector3 along = Body.forward, forearm = body.Bone(CharacterBone.RightHand).position - elbow;
            Vector3 wrist = Vector3.Lerp(BodyGrip, BodyTorch - Vector3.ProjectOnPlane(forearm, along).normalized * CharacterAnimator.FistReach,
                Mathf.Clamp01(Vector3.Dot(along, transform.up) * 5f));
            Vector3 s = transform.InverseTransformPoint(shoulder), g = transform.InverseTransformPoint(wrist);
            float need = reach * ArmOpen;
            Vector2 flat = new Vector2(g.x - s.x, g.z - s.z);
            if ((g - s).magnitude >= need || flat.magnitude >= need) return;
            float y = s.y - Mathf.Sqrt(need * need - flat.sqrMagnitude);
            if (y < g.y) Body = new Pose(Body.position + transform.up * (y - g.y), Body.rotation);
        }
    }
}
