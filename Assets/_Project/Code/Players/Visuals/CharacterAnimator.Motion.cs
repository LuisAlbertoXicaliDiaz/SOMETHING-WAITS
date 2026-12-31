using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Postura de cada fotograma: mezcla los movimientos animados en Blender según lo que hace el jugador y encima añade lo que
    /// depende de la partida (hacia dónde mira, la inercia, la linterna, el objeto de la mano y el sitio de los pies).
    /// </summary>
    public sealed partial class CharacterAnimator
    {
        private MotionSet motion;
        private readonly MotionPose pose = new MotionPose(), ahead = new MotionPose(), back = new MotionPose(), still = new MotionPose(), spare = new MotionPose(), over = new MotionPose();
        private MotionClip slowGait, fastGait;
        private float gaitMix, forwardStride, strideNow = 1f, slowness = 1f, planted = 0.5f;
        private Vector2 goSpeed;
        private float hipDrop, hipDropSpeed;
        private float goX, goZ = 1f, heading, headingSpeed, backwards, backwardsSpeed, hipYaw, hipYawSpeed, hipLevel, moveSpeed, crawl;
        private Vector3 dangle, dangleVelocity;   // brazos sueltos: llegan tarde y se pasan un poco
        private readonly Vector3[] ideal = new Vector3[2], stand = new Vector3[2];
        private readonly Quaternion[] idealTurn = new Quaternion[2], standTurn = new Quaternion[2];
        private readonly bool[] contact = new bool[2];
        private bool retreating;
        // De lado se camina con la cadera a medio girar hacia donde se va y los pies algo más; el pecho y la linterna siguen al frente.
        private const float HipTurn = 0.52f, FootTurn = 1.45f;

        // Movimiento superpuesto (gesto, usar algo o cambiar la batería) y fundido al cambiar de uno a otro.
        private MotionClip overlay;
        private float overlayTime, ghost;
        private readonly Quaternion[] trunkNow = new Quaternion[5], trunkGhost = new Quaternion[5];
        private readonly Quaternion[] armNow = new Quaternion[3], armGhost = new Quaternion[3];
        private Vector3 hipsNow, hipsGhost;
        private readonly Quaternion[] torchArm = { Quaternion.identity, Quaternion.identity, Quaternion.identity };

        /// <summary>Los movimientos del personaje; van con su pose de reposo.</summary>
        public void SetMotion(TextAsset asset)
        {
            motion = MotionSet.Of(asset, rest);
            ResetDip();
            ResetLeap();
            overlay = null; ghost = 0f; feetPlaced = false; doing = IdleGesture.None;
            for (int i = 0; i < 5; i++) trunkNow[i] = trunkGhost[i] = Quaternion.identity;
            for (int i = 0; i < 3; i++) armNow[i] = armGhost[i] = Quaternion.identity;
        }

        /// <summary>Qué pasos tocan a esta velocidad y cuánto avanza cada ciclo: el pie que pisa va exactamente a la velocidad del suelo.</summary>
        private void ChooseGait(float speed, float dt)
        {
            // El rumbo gira en una décima: al invertirlo, el cuerpo pasa por el centro en vez de cambiar de lado de golpe.
            if (speed > 0.12f)
            {
                var to = new Vector2(velocity.x, velocity.z) / speed;
                var go = going || move > 0.05f ? Vector2.SmoothDamp(new Vector2(goX, goZ), to, ref goSpeed, 0.07f, 30f, dt) : to;
                goX = go.x; goZ = go.y;
            }
            bool jog = speed < 3.2f;
            slowGait = motion[jog ? "Andar" : "Deprisa"];
            fastGait = motion[jog ? "Deprisa" : "Correr"];
            gaitMix = Mathf.SmoothStep(0f, 1f, jog ? Mathf.InverseLerp(1.6f, 3.0f, speed) : Mathf.InverseLerp(3.3f, 5.1f, speed));
            var low = motion["Agachado"];
            forwardStride = Mathf.Lerp(Mathf.Lerp(slowGait.Metres, fastGait.Metres, gaitMix), low.Metres, crouch);
            planted = Mathf.Lerp(Mathf.Lerp(slowGait.Planted, fastGait.Planted, gaitMix), low.Planted, crouch);
            // Cuánto se aparta el rumbo de la recta: 0 hacia delante o hacia atrás, ±90 de lado.
            float aside = Mathf.Atan2(goX, Mathf.Abs(goZ)) * Mathf.Rad2Deg;
            heading = Mathf.SmoothDamp(heading, aside, ref headingSpeed, 0.09f, 900f, dt);
            if (goZ < -0.35f) retreating = true; else if (goZ > -0.12f) retreating = false; // con margen: de lado no duda entre los dos
            slowness = Mathf.Clamp(speed / Mathf.Lerp(1.5f, 1.8f, crouch), 0.45f, 1f);
            strideNow = forwardStride * slowness * (1f - 0.20f * Sideways) * (1f - 0.12f * backwards);
            backwards = Mathf.SmoothDamp(backwards, retreating ? 1f : 0f, ref backwardsSpeed, 0.08f, 20f, dt);
            hipYaw = Mathf.SmoothDamp(hipYaw, aside * HipTurn * (retreating ? -1f : 1f) * (walking ? 1f : 0f), ref hipYawSpeed, 0.13f, 400f, dt);
        }

        /// <summary>0 hacia delante o hacia atrás, 1 completamente de lado.</summary>
        private float Sideways { get { float s = Mathf.Sin(heading * Mathf.Deg2Rad); return s * s; } }

        /// <summary>La muñeca derecha respecto a la izquierda al sujetar el arma con las dos manos.</summary>
        private static readonly Vector3 SupportHand = new Vector3(0.085f, -0.055f, -0.015f);
        /// <summary>Y respecto al guardamanos de un arma larga.</summary>
        private static readonly Vector3 LongGunHand = new Vector3(0.060f, -0.040f, -0.050f);

        /// <summary>Al echar a andar, primero sale el pie que está más atrás; el otro ya está a medio apoyo.</summary>
        private void StartPhase()
        {
            Vector3 way = transform.TransformDirection(new Vector3(goX, 0f, goZ));
            bool leftFirst = Vector3.Dot(feet[0].At - feet[1].At, way) < 0f;
            if (Mathf.Abs(goX) > 0.7f) leftFirst = goX < 0f; // de lado sale el pie de ese lado y luego el otro cruza
            phase = Mathf.Repeat(planted * 0.55f + (leftFirst ? 0.5f : 0f), 1f);
        }

        private void SampleWalk(float speed)
        {
            slowGait.Sample(phase, ahead); fastGait.Sample(phase, spare);
            MotionPose.Mix(ahead, spare, gaitMix, ahead);
            var low = motion["Agachado"];
            if (crouch > 0f) { low.Sample(phase, spare); MotionPose.Mix(ahead, spare, crouch, ahead); }
            // Andar hacia atrás es, casi exactamente, andar hacia delante con el tiempo al revés.
            if (backwards > 0.001f)
            {
                float p = planted - phase;
                slowGait.Sample(p, back); fastGait.Sample(p, spare);
                MotionPose.Mix(back, spare, gaitMix, back);
                if (crouch > 0f) { low.Sample(p, spare); MotionPose.Mix(back, spare, crouch, back); }
            }
            // De lado y en diagonal los pasos son los mismos, pero a lo largo del rumbo: un pie cruza por delante del otro como al andar.
            Quaternion across = Yawed(heading * (1f - 2f * backwards));
            var way = new Vector3(goX, 0f, goZ);
            for (int i = 0; i < 2; i++)
            {
                int foot = i == 0 ? (int)CharacterBone.LeftFoot : (int)CharacterBone.RightFoot;
                Vector3 home = rest[foot], a = ahead.Ankle[i], b = backwards > 0.001f ? back.Ankle[i] : a;
                float reach = ((a.z - home.z) * (1f - backwards) - (b.z - home.z) * backwards) * strideNow / forwardStride;
                float lane = Mathf.Lerp(a.x, b.x, backwards) + (i == 0 ? -0.03f : 0.03f) * Sideways;
                float height = home.y + (Mathf.Lerp(a.y, b.y, backwards) - home.y) * Mathf.Sqrt(slowness);
                ideal[i] = across * new Vector3(lane, 0f, 0f) + way * reach + new Vector3(0f, height, home.z);
                Quaternion turn = backwards > 0.001f ? Quaternion.Slerp(ahead.Turn[foot], back.Turn[foot], backwards) : ahead.Turn[foot];
                idealTurn[i] = Yawed(hipYaw * FootTurn) * turn;
                contact[i] = Mathf.Repeat(phase + (i == 0 ? 0f : 0.5f), 1f) < planted + 0.02f;
            }
            if (backwards > 0.001f) MotionPose.Mix(ahead, back, backwards, ahead);
            Steady();
        }

        /// <summary>
        /// Con la linterna en la mano el tronco acompaña menos: las caderas andan y el pecho la mantiene apuntada.
        /// Y de lado los brazos no dan brazadas hacia delante, que no es hacia donde se va.
        /// </summary>
        private void Steady()
        {
            // Corriendo, la linterna ya no manda en el tronco; un arma en alto, sí: se corre erguido, con los hombros hacia donde apunta.
            float aim = Mathf.Max(Mathf.SmoothStep(0f, 1f, armed) * (1f - Mathf.InverseLerp(3.6f, 5f, Speed)), handRig.Raised);
            for (int b = (int)CharacterBone.Spine; b <= (int)CharacterBone.Head; b++) ahead.Turn[b] = Quaternion.Slerp(ahead.Turn[b], still.Turn[b], 0.65f * handRig.Raised);
            float twist = Mathf.DeltaAngle(0f, ahead.Turn[(int)CharacterBone.Chest].eulerAngles.y);
            Quaternion calm = Yawed(-twist * 0.55f * aim);
            for (int b = (int)CharacterBone.Chest; b <= (int)CharacterBone.RightHand; b++)
                if (b != (int)CharacterBone.Head) ahead.Turn[b] = calm * ahead.Turn[b];
            float loose = 0.5f * Sideways + 0.15f * aim;
            for (int b = (int)CharacterBone.LeftUpperArm; b <= (int)CharacterBone.RightHand; b++) ahead.Turn[b] = Quaternion.Slerp(ahead.Turn[b], still.Turn[b], loose);
        }

        private void SampleStill()
        {
            float own = vitals != null && vitals.IsSpawned ? vitals.OwnerClientId * 3.7f : 0f;
            var idle = motion["Reposo"];
            idle.Sample((Time.time + own) / idle.Seconds, still);
            if (crouch > 0f)
            {
                var low = motion["AgachadoQuieto"];
                low.Sample((Time.time + own) / low.Seconds, spare);
                MotionPose.Mix(still, spare, crouch, still);
            }
            for (int i = 0; i < 2; i++)
            {
                stand[i] = still.Ankle[i];
                standTurn[i] = still.Turn[i == 0 ? (int)CharacterBone.LeftFoot : (int)CharacterBone.RightFoot];
            }
        }

        private void Pose(float dt, float speed, float fallen, float kneel)
        {
            // En el suelo, por estar derribado o por un escopetazo: ni pies plantados ni tronco que mire.
            float floor = Mathf.Max(fallen, knocked);
            SampleStill();
            if (move > 0.001f || going) SampleWalk(speed);
            bool planting = floor < 0.5f;
            if (airClock >= 0f) CarryFeet(); else feetAloft = false;
            if (airClock >= 0f) { }
            else if (planting) PlaceFeet(dt, going, ideal, idealTurn, contact, stand, standTurn); else feetPlaced = false;
            MotionPose.Mix(still, move > 0.001f ? ahead : still, move, pose);
            AddDip(pose, 1f - floor);
            AddLeap(pose, 1f - floor);

            float upright = 1f - floor;
            if (kneel > 0f) { motion["Reanimar"].Sample(Time.time * PushRate, spare); MotionPose.Mix(pose, spare, kneel, pose); }
            if (fallen > 0f) SampleFallen(speed, dt, fallen);
            if (knocked > 0f) MotionPose.Mix(pose, knockPose, knocked, pose);
            // La escopeta al hombro: espalda encorvada, cabeza sobre la culata (mover.py). Las piernas siguen con lo suyo.
            float mounted = handRig.Mounted * upright * (1f - kneel);
            if (mounted > 0f)
            {
                var stance = motion["ApuntarEscopeta"];
                stance.Sample(Time.time / stance.Seconds, spare);
                for (int b = (int)CharacterBone.Spine; b <= (int)CharacterBone.RightHand; b++) pose.Turn[b] = Quaternion.Slerp(pose.Turn[b], spare.Turn[b], mounted);
            }
            ChooseOverlay(dt, floor);
            bool pack = overlay != null && overlay.Name == "Bateria";
            if (!pack || changing > 0f || handRig.ItemGrip == null) changing = Mathf.MoveTowards(changing, pack ? 1f : 0f, dt * 3.4f); // primero guarda lo que lleva

            // ---- Cadera y tronco ----
            float turnToPatient = kneel > 0f && patient != null ? PatientYaw() * kneel : 0f, legs = upright * (1f - kneel) * (1f - air);
            float pitch = Mathf.Clamp(motor.AimPitch, -75f, 75f) * upright * (1f - kneel);
            float pant = Mathf.Sin(Time.time * 4.4f) * effort * 2.4f * upright;
            Vector3 lean = sway * upright;
            // Se echa un poco hacia donde camina: de lado, sobre ese costado; hacia atrás, el tronco va más recto.
            lean += new Vector3(-4f * backwards, 0f, -3f * goX) * (move * upright * (1f - kneel));
            // El hombro de la linterna, algo adelantado; apuntando, el del arma y bastante más.
            float raised = handRig.Raised * upright * (1f - kneel);
            float blade = Mathf.Lerp(-6f * Mathf.SmoothStep(0f, 1f, armed) * upright * (1f - kneel) * (1f - crouch), handRig.LongGun ? 0f : 15f, raised);
            Vector3 hips = rest[0] + Yawed(hipYaw * legs) * pose.Hips + hipDrift * legs + hipsNow * legs;
            hips.y += 0.03f * Mathf.Max(Sideways, 0.6f * backwards) * move * legs * (1f - crouch); // con el paso más corto se va más erguido
            float needed = legs > 0.01f ? Mathf.Max(0f, hips.y - HipsWithinReach(hips)) * legs : 0f;
            hipDrop = Mathf.SmoothDamp(hipDrop, needed, ref hipDropSpeed, needed > hipDrop ? 0.035f : 0.08f, 3f, dt);
            hips.y -= hipDrop;
            hipLevel = Mathf.Lerp(hipLevel, hips.y, 1f - Mathf.Exp(-4f * dt));
            Bounce = Mathf.Clamp(hips.y - hipLevel, -0.03f, 0.03f) * move;
            Set(CharacterBone.Hips, hips, Yawed(hipYaw * legs + turnToPatient * 0.5f) * Quaternion.Euler(lean.x * 0.4f, lean.y * 0.35f, lean.z * 0.5f) * trunkNow[0] * pose.Turn[0]);
            Rotate(CharacterBone.Spine, Yawed(hipYaw * 0.5f * legs + blade * 0.4f + turnToPatient * 0.8f) * Quaternion.Euler(pitch * Mathf.Lerp(0.12f, 0.22f, mounted) + lean.x * 0.7f, lean.y * 0.7f, lean.z * 0.8f) * trunkNow[1] * pose.Turn[1]);
            Quaternion chest = Yawed(hipYaw * 0.12f * legs + blade + turnToPatient) * Quaternion.Euler(pitch * Mathf.Lerp(0.28f, 0.62f, mounted) + lean.x - pant, lean.y, lean.z) * trunkNow[2];
            Rotate(CharacterBone.Chest, chest * pose.Turn[2]);
            Rotate(CharacterBone.Neck, Yawed(turnToPatient) * Quaternion.Euler(pitch * Mathf.Lerp(0.55f, 0.80f, mounted) + lean.x * 0.3f, 0f, 0f) * trunkNow[3] * pose.Turn[3]);
            Quaternion head = Yawed(turnToPatient) * Quaternion.Euler(pitch * Mathf.Lerp(0.85f, 1f, mounted) - lean.x * 0.35f, -lean.y * 0.5f, -lean.z * 0.4f) * trunkNow[4] * pose.Turn[4];
            Rotate(CharacterBone.Head, head);
            HeadYaw = Mathf.DeltaAngle(0f, head.eulerAngles.y);
            handRig.SeatGun(bones[(int)CharacterBone.LeftUpperArm].position, bones[(int)CharacterBone.Chest].position);

            // ---- Piernas ----
            // Al caer se sueltan los pies del suelo enseguida: con el cuerpo tumbado, la rodilla ya no tiene un «delante».
            for (int i = 0; i < 2; i++) PoseLeg(i, Mathf.SmoothStep(0f, 1f, 1f - floor * 2.4f) * (1f - kneel) * (1f - air));
            if (airClock >= 0f) FeetFollowLegs(dt);

            // ---- Brazos: cuelgan del pecho, pero la gravedad manda más que él ----
            Quaternion carried = Quaternion.Euler(pitch * 0.10f + lean.x * 0.3f + dangle.x, hipYaw * 0.12f * legs + turnToPatient + lean.y, lean.z * 0.4f + dangle.z) * Quaternion.Slerp(Quaternion.identity, trunkNow[2], 0.7f);
            for (int b = (int)CharacterBone.LeftUpperArm; b <= (int)CharacterBone.RightHand; b++) Rotate((CharacterBone)b, carried * pose.Turn[b]);
            if (kneel > 0f && patient != null) HandsOnPatient(kneel);
            PoseOverlayArm();
            if (carrying > 0f)
            {
                if (handRig.ItemGrip != null) carryAt = transform.InverseTransformPoint(handRig.ToBody(handRig.ItemGrip.position));
                // Para cambiar la batería suelta antes lo que llevaba: la mano baja con ello, no salta.
                float k = Mathf.SmoothStep(0f, 1f, carrying) * (1f - knocked) * (1f - Mathf.SmoothStep(0f, 1f, changing));
                BlendArm(CharacterBone.LeftUpperArm, carryAt, Vector3.Lerp(new Vector3(-0.20f, -0.60f, -0.80f), HandRig.TriggerElbow, mounted), k);
                // Apuntando sin linterna, la otra mano sujeta la del arma por debajo.
                float both = handRig.SupportAt(out Vector3 fore);
                if ((raised > 0f || both > 0f) && armed < 1f)
                    BlendArm(CharacterBone.RightUpperArm, both > 0f ? transform.InverseTransformPoint(fore) + LongGunHand : Local(CharacterBone.LeftHand) + SupportHand, Vector3.Lerp(new Vector3(0.55f, -0.85f, -0.35f), HandRig.ForeElbow, mounted), Mathf.Max(raised, both * upright) * k * (1f - Mathf.SmoothStep(0f, 1f, armed)));
            }
            if (armed > 0f)
            {
                float k = Mathf.SmoothStep(0f, 1f, armed) * (1f - knocked);
                Quaternion a = Turn(CharacterBone.RightUpperArm), b = Turn(CharacterBone.RightLowerArm), c = Turn(CharacterBone.RightHand), trunk = Turn(CharacterBone.Chest);
                if (handRig.ShowsTorch && fallen <= 0f)
                {
                    Solve(CharacterBone.RightUpperArm, transform.InverseTransformPoint(handRig.BodyGrip), new Vector3(0.7f, -0.8f, -0.55f));
                    GripTorch();
                    for (int i = 0; i < 3; i++) torchArm[i] = Quaternion.Inverse(trunk) * Turn(CharacterBone.RightUpperArm + i);
                }
                // Al soltarla, el brazo sale de donde estaba: la linterna ya no manda.
                else for (int i = 0; i < 3; i++) Rotate(CharacterBone.RightUpperArm + i, trunk * torchArm[i]);
                if (k < 1f) Chain(CharacterBone.RightUpperArm, trunk, trunk, a, b, c, 1f - k);
            }
            if (knocked > 0f && handRig.ShowsTorch) TorchInFall();
        }

        private void PoseLeg(int i, float k)
        {
            var upper = i == 0 ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg;
            float s = i == 0 ? -1f : 1f;
            if (k > 0.001f)
            {
                var f = feet[i];
                float yaw = Mathf.DeltaAngle(transform.eulerAngles.y, f.Yaw);
                // La rodilla va hacia donde apunta el pie.
                Vector3 pole = Yawed(yaw * 0.8f) * new Vector3(s * Mathf.Lerp(0.02f, 0.17f, crouch), 0.1f, 1f);
                Solve(upper, transform.InverseTransformPoint(f.At), pole);
                bones[(int)upper + 2].rotation = transform.rotation * Yawed(yaw) * f.Roll;
            }
            if (k >= 0.999f) return;
            Quaternion hips = Turn(CharacterBone.Hips);
            Chain(upper, hips, pose.Turn[0], pose.Turn[(int)upper], pose.Turn[(int)upper + 1], pose.Turn[(int)upper + 2], 1f - k);
        }

        /// <summary>Altura a la que las dos piernas llegan a los pies que están en el suelo.</summary>
        private float HipsWithinReach(Vector3 hips)
        {
            float top = float.MaxValue;
            for (int i = 0; i < 2; i++)
            {
                if (!FootDown(i)) continue;
                float reach = PlantedHipHeight(hips, Yawed(hipYaw), transform.InverseTransformPoint(feet[i].At), i == 0 ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg);
                // Si para no soltar el pie habría que hundir el cuerpo, el pie se despega ya: nadie anda a tirones.
                if (going && hips.y - reach > 0.05f) { feet[i].Loose = true; reach = hips.y - 0.05f; }
                top = Mathf.Min(top, reach);
            }
            return top;
        }

        /// <summary>Boca abajo: quieto respira y, si se mueve, se arrastra tirando de un brazo y empujando con la pierna contraria.</summary>
        private void SampleFallen(float speed, float dt, float k)
        {
            var lying = motion["Caido"];
            var crawling = motion["Arrastrarse"];
            crawl = Mathf.Repeat(crawl + speed / crawling.Metres * dt, 1f);
            bool dead = vitals != null && vitals.IsDead;
            lying.Sample(dead ? 0f : Time.time / lying.Seconds, spare);
            crawling.Sample(crawl, over);
            MotionPose.Mix(spare, over, move, spare);
            // Mientras otro le reanima, cada compresión le hunde el pecho y le mueve la cabeza.
            if (vitals != null && vitals.IsBeingRevived && vitals.ReviverId != vitals.OwnerClientId)
            {
                float push = Push(Time.time) * 6f;
                for (int b = (int)CharacterBone.Chest; b <= (int)CharacterBone.Head; b++) spare.Turn[b] = Quaternion.Euler(push, 0f, 0f) * spare.Turn[b];
            }
            MotionPose.Mix(pose, spare, k, pose);
        }

        private float PatientYaw()
        {
            Vector3 at = transform.InverseTransformPoint(patient.transform.position);
            return new Vector2(at.x, at.z).sqrMagnitude > 1e-3f ? Mathf.Clamp(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg * 0.6f, -50f, 50f) : 0f;
        }

        /// <summary>Manos una sobre otra en el pecho del herido.</summary>
        private void HandsOnPatient(float k)
        {
            Vector3 at = transform.InverseTransformPoint(patient.transform.position + Vector3.up * 0.22f);
            Vector3 chest = Vector3.ClampMagnitude(new Vector3(at.x, 0f, at.z), 0.62f) + Vector3.up * (0.30f - 0.035f * Push(Time.time));
            Quaternion left = Turn(CharacterBone.LeftHand), right = Turn(CharacterBone.RightHand);
            BlendArm(CharacterBone.LeftUpperArm, chest + new Vector3(-0.035f, 0.03f, 0f), new Vector3(-1f, -0.2f, -0.3f), k);
            BlendArm(CharacterBone.RightUpperArm, chest + new Vector3(0.035f, 0f, 0f), new Vector3(1f, -0.2f, -0.3f), k);
            Rotate(CharacterBone.LeftHand, left);
            Rotate(CharacterBone.RightHand, right);
        }

        /// <summary>Lleva un brazo desde donde lo ha puesto la animación hasta un punto, sin saltos.</summary>
        private void BlendArm(CharacterBone upper, Vector3 target, Vector3 pole, float k)
        {
            if (k <= 0f) return;
            Quaternion a = Turn(upper), b = Turn(upper + 1), c = Turn(upper + 2);
            Solve(upper, target, pole);
            if (k < 1f) Chain(upper, Turn(CharacterBone.Chest), Turn(CharacterBone.Chest), a, b, c, 1f - k);
        }

        /// <summary>Mezcla una extremidad con otra postura suya, articulación a articulación.</summary>
        private void Chain(CharacterBone upper, Quaternion parent, Quaternion otherParent, Quaternion a, Quaternion b, Quaternion c, float k)
        {
            Quaternion u = Turn(upper), l = Turn(upper + 1), e = Turn(upper + 2);
            Quaternion nu = parent * Quaternion.Slerp(Quaternion.Inverse(parent) * u, Quaternion.Inverse(otherParent) * a, k);
            Quaternion nl = nu * Quaternion.Slerp(Quaternion.Inverse(u) * l, Quaternion.Inverse(a) * b, k);
            Quaternion ne = nl * Quaternion.Slerp(Quaternion.Inverse(l) * e, Quaternion.Inverse(b) * c, k);
            Rotate(upper, nu); Rotate(upper + 1, nl); Rotate(upper + 2, ne);
        }

        // ---------------- Gestos, usar y cambiar la batería ----------------

        private void ChooseOverlay(float dt, float fallen)
        {
            MotionClip wanted = null;
            if (fallen < 0.5f && helping < 0.5f)
            {
                if (flashlight.IsRecharging) wanted = motion["Bateria"];
                else if (gestureTime >= 0f) wanted = motion["Usar"];
                else if (doing != IdleGesture.None) wanted = doingClip;
            }
            if (gestureTime >= 0f)
            {
                gestureTime += dt;
                if (gestureTime >= motion["Usar"].Seconds) gestureTime = -1f;
            }
            if (wanted != overlay)
            {
                // El cambio se funde desde donde esté ahora el brazo: nunca salta.
                System.Array.Copy(trunkNow, trunkGhost, 5);
                System.Array.Copy(armNow, armGhost, 3);
                hipsGhost = hipsNow;
                ghost = 1f;
                overlay = wanted;
                overlayTime = 0f;
            }
            else overlayTime += dt;
            if (wanted != null && wanted.Name == "Usar") overlayTime = Mathf.Max(0f, gestureTime);
            ghost = Mathf.MoveTowards(ghost, 0f, dt / 0.26f);
            float old = Reach(ghost);
            Vector3 hips = Vector3.zero;
            if (overlay != null)
            {
                overlay.Sample(overlayTime / overlay.Seconds, over);
                hips = over.Hips - overlay.Frames[0].Hips;
            }
            for (int i = 0; i < 5; i++)
                trunkNow[i] = Quaternion.Slerp(overlay != null ? over.Turn[i] * Quaternion.Inverse(overlay.Frames[0].Turn[i]) : Quaternion.identity, trunkGhost[i], old);
            hipsNow = Vector3.Lerp(hips, hipsGhost, old);
        }

        /// <summary>El brazo izquierdo del gesto, corregido para que la mano toque de verdad la cabeza, la cadera o la linterna de ahora.</summary>
        private void PoseOverlayArm()
        {
            const int first = (int)CharacterBone.LeftUpperArm;
            float w = overlay != null ? over.Extra[0] : 0f;
            if (w > 0.001f)
            {
                Vector3 hand = MotionSet.At(over, rest, first + 2), at = Vector3.zero;
                Quaternion turn = Quaternion.identity;
                float sum = 0f;
                for (int a = 1; a < MotionSet.Extras; a++)
                {
                    float k = over.Extra[a];
                    if (k <= 0.001f) continue;
                    Vector3 was, now;
                    Quaternion wasTurn = Quaternion.identity, nowTurn;
                    if (a == 4)
                    {
                        bool change = overlay.Name == "Bateria";
                        Vector3 held = change ? HandRig.ChangeAt : manner.Torch;
                        was = new Vector3(held.x, 1.66f + held.y, held.z);
                        if (change) wasTurn = HandRig.ChangeTurn;
                        now = transform.InverseTransformPoint(handRig.Body.position);
                        nowTurn = Quaternion.Inverse(transform.rotation) * handRig.Body.rotation;
                    }
                    else
                    {
                        var bone = a == 1 ? CharacterBone.Head : a == 2 ? CharacterBone.Chest : CharacterBone.Hips;
                        was = MotionSet.At(over, rest, (int)bone); wasTurn = over.Turn[(int)bone];
                        now = Local(bone); nowTurn = Turn(bone);
                    }
                    Quaternion moved = nowTurn * Quaternion.Inverse(wasTurn);
                    sum += k;
                    at = Vector3.Lerp(at, now + moved * (hand - was), k / sum);
                    turn = Quaternion.Slerp(turn, moved, k / sum);
                }
                if (overlay.Name == "Usar")
                    at = Vector3.Lerp(at, transform.InverseTransformPoint(handRig.Pivot.position + handRig.Pivot.forward * 0.55f) + new Vector3(-0.09f, -0.30f, -0.02f), w * w);
                Vector3 shoulder = MotionSet.At(over, rest, first), elbow = MotionSet.At(over, rest, first + 1);
                Vector3 pole = turn * Vector3.ProjectOnPlane(elbow - shoulder, (hand - shoulder).normalized);
                // El gesto entero, y se mezcla por articulaciones con lo que hacía el brazo.
                Quaternion looseUpper = Turn(CharacterBone.LeftUpperArm), looseLower = Turn(CharacterBone.LeftLowerArm), looseHand = Turn(CharacterBone.LeftHand), trunk = Turn(CharacterBone.Chest);
                Solve(CharacterBone.LeftUpperArm, at, pole);
                Rotate(CharacterBone.LeftHand, Turn(CharacterBone.LeftLowerArm) * Quaternion.Inverse(over.Turn[first + 1]) * over.Turn[first + 2]);
                if (w < 1f) Chain(CharacterBone.LeftUpperArm, trunk, trunk, looseUpper, looseLower, looseHand, 1f - w);
            }
            Quaternion chest = Turn(CharacterBone.Chest);
            float old = Reach(ghost);
            if (old > 0f) Chain(CharacterBone.LeftUpperArm, chest, Quaternion.identity, armGhost[0], armGhost[1], armGhost[2], old);
            for (int i = 0; i < 3; i++) armNow[i] = Quaternion.Inverse(chest) * Turn((CharacterBone)(first + i));
        }

        /// <summary>Los brazos sueltos se quedan atrás al arrancar, siguen al frenar y se asientan con un pequeño vaivén.</summary>
        private void Dangle(Vector3 change, float step)
        {
            var target = new Vector3(Mathf.Clamp(change.z * 1.3f, -16f, 16f), 0f, Mathf.Clamp(-change.x * 1.1f - turnRate * 0.02f, -12f, 12f));
            dangleVelocity += ((target - dangle) * 58f - dangleVelocity * 6.5f) * step;
            dangle += dangleVelocity * step;
        }
    }
}
