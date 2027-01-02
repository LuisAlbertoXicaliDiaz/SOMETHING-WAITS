using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// El final del bosque (usuario, 2026-12-26: «que no sea escapar en un ascensor»): la camioneta no arranca, la criatura sale por la verja,
    /// el motor prende en el último instante y la persigue por la carretera hasta quedarse atrás. Después (usuario, 2027-01-01: «un buen final»), el
    /// mismo cartel dos veces, un cruce que no existe y, en mitad de la carretera, la mesa puesta para los que van dentro; y el bosque abre los ojos.
    /// Lo dirige <see cref="EscapeCamera"/>. Todo sale del instante (nada acumulado), así que todos los equipos ven lo mismo.
    /// Metros del decorado: la carretera va hacia +Z, la camioneta espera en el origen y la verja queda detrás. Los tramos de bosque se
    /// recolocan por delante según avanza: con seis basta para no acabarse nunca.
    /// </summary>
    public sealed partial class ForestEscapeFilm : MonoBehaviour
    {
        public const float GateAt = 4.6f, BarrierAt = 8.3f, SideAt = 11.4f, BedAt = 14.2f, LeftBehindAt = 18.3f, CalmAt = 22.0f, SignAt = 27.6f, CabAt = 33.0f, TableAt = 38.2f, PlatesAt = 41.9f, EyesAt = 47.2f,
            EndAt = 57.0f, Length = EndAt + 4.2f;
        /// <summary>Cambios de plano: un instante de negro en cada uno.</summary>
        public static readonly float[] Cuts = { GateAt, BarrierAt, SideAt, BedAt, LeftBehindAt, CalmAt, SignAt, CabAt, TableAt, PlatesAt, EyesAt };

        private const float CreatureFrom = 5.5f, CreatureAtTail = 8.75f, Go = 8.95f, GivesUp = 17.9f, Cruise = 8.6f, Pull = 1.3f;
        private const float Tail = -2.46f, WheelRadius = 0.372f;
        private static readonly float[] Bangs = { 8.8f, 15.35f, 16.85f };
        /// <summary>Intentos de arrancar que no cuajan: los faros se encienden y se mueren.</summary>
        private static readonly (float from, float to)[] Tries = { (0.5f, 2.5f), (3.3f, 5.3f), (7.0f, 8.4f) };

        /// <summary>Metros de la criatura a la trasera de la camioneta mientras la persigue.</summary>
        private static readonly (float at, float gap)[] Chase = { (CreatureAtTail, 0.1f), (9.3f, 0.5f), (10.8f, 4.2f), (12.4f, 3.4f), (14.2f, 2.6f), (15.35f, 0.05f), (16.0f, 1.0f), (16.85f, 0f), (GivesUp, 1.7f) };
        /// <summary>A qué distancia se planta cada una (orden de MatchSetup.Creatures): unas llevan la cabeza muy por delante.</summary>
        private static readonly float[] StandOff = { 1.12f, 0.85f, 0.80f, 1.15f, 0.95f, 0.95f, 1.05f };

        /// <summary>El volante del modelo (camioneta.py), en metros de la camioneta: centro, hacia dónde mira y radio. Y el techo por dentro.</summary>
        public static readonly Vector3 WheelAt = new(-0.38f, 1.15f, 0.42f), WheelUp = new Vector3(0f, 0.40f, 0.17f).normalized;
        /// <summary>El eje del volante, de quien conduce hacia el salpicadero.</summary>
        public static readonly Vector3 WheelAxis = Vector3.Cross(Vector3.right, WheelUp);
        private const float WheelRim = 0.185f;
        public const float CabRoof = 1.745f;

        /// <summary>De un punto (en metros de la camioneta) al aro del volante.</summary>
        public static float ToWheel(Vector3 p)
        {
            Vector3 d = p - WheelAt, flat = new(d.x, Vector3.Dot(d, WheelUp), 0f);
            Vector3 rim = flat.normalized * WheelRim;
            return Vector3.Distance(d, Vector3.right * rim.x + WheelUp * rim.y);
        }

        [SerializeField] private Transform truck;
        [Tooltip("Origen en el buje; giran sobre X.")]
        [SerializeField] private Transform[] wheels = new Transform[0];
        [Tooltip("Origen en su centro; gira con las manos de quien conduce.")]
        [SerializeField] private Transform steering;
        [SerializeField] private Light[] headlights = new Light[0];
        [SerializeField] private Renderer headlightLenses;
        [SerializeField] private Light tailLight, cabLight;
        [Tooltip("Asientos en el orden en que se ocupan: al volante, en la batea, de copiloto…")]
        [SerializeField] private Transform[] seats = new Transform[0];
        [SerializeField] private int bedMask;
        [SerializeField] private Transform[] creatures = new Transform[0];
        [SerializeField] private Transform[] stretches = new Transform[0];
        [SerializeField, Min(1f)] private float stretchLength = 40f;
        [Tooltip("Verja, farola y barrera: solo se ven al principio.")]
        [SerializeField] private GameObject start;
        [SerializeField] private Transform[] eyes = new Transform[0];
        [SerializeField] private AudioSource engine;

        private Transform creature;
        private IEscapeFigure figure;
        private int kind, nextCue;
        private float mapFog = -1f;
        private float[] headFull;
        private Vector3[] hubs;
        private float tailFull, cabFull;
        private MaterialPropertyBlock lens;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor"), BaseId = Shader.PropertyToID("_BaseColor");

        public Transform[] Seats => seats;
        public Transform Truck => truck;
        public Transform Creature => creature;

        /// <summary>Orden de MatchSetup.Creatures: su grito al salir por la verja y el de cuando se queda atrás.</summary>
        internal static readonly (string charge, string lost)[] Voices =
        {
            ("rastreador_rugido", "rastreador_grito"), ("huesped_alarido", "huesped_llamada"), ("observador_grito", "observador_huida"), ("trepador_captura_grito", "trepador_huida"),
            ("residente_captura_grito", "residente_aviso"), ("cabrio_balido_1", "cabrio_balido_4"), ("cerdo_chillido_1", "cerdo_lejos_1"),
        };

        private static readonly (float at, string clip, float volume)[] Cues =
        {
            (0.4f, "camioneta_intento", 0.75f), (3.2f, "camioneta_intento", 0.8f), (5.7f, "!charge", 0.75f), (8.8f, "camioneta_golpe", 0.95f),
            (9.0f, "camioneta_derrape", 0.45f), (15.35f, "camioneta_golpe", 1f), (15.5f, "camioneta_derrape", 0.25f), (16.85f, "camioneta_golpe", 0.95f), (19.9f, "!lost", 0.55f),
            (CalmAt + 2.7f, "radio_ruido", 0.18f), (CabAt + 2.8f, "radio_ruido", 0.18f), (BrakeAt, "camioneta_derrape", 0.3f), (PlatesAt + 0.1f, "golpe_mirada", 0.3f),
            (DiesAt, "interruptor_salta", 0.4f), (EyesAt + 4.9f, "bosque_rama_1", 0.5f), (EyesAt + 6.3f, "bosque_rama_3", 0.6f), (EyesAt + 7.9f, "bosque_rama_2", 0.7f),
        };

        public void Prepare(byte index, Camera cam)
        {
            nextCue = 0;
            kind = Mathf.Clamp(index, 0, creatures.Length - 1);
            creature = creatures[kind];
            figure = creature != null ? creature.GetComponent<IEscapeFigure>() : null;
            if (headFull == null)
            {
                headFull = System.Array.ConvertAll(headlights, l => l.intensity);
                tailFull = tailLight.intensity;
                cabFull = cabLight.intensity;
            }
            foreach (var c in creatures) if (c != null) c.gameObject.SetActive(false);
            foreach (var e in eyes) if (e != null) e.gameObject.SetActive(false);
            Dress();
            if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
            if (mapFog < 0f) mapFog = RenderSettings.fogDensity;
        }

        public void Clear()
        {
            if (mapFog >= 0f) RenderSettings.fogDensity = mapFog;
            mapFog = -1f;
            foreach (var c in creatures) if (c != null) c.gameObject.SetActive(false);
            if (engine != null && engine.isPlaying) engine.Stop();
            Undress();
        }

        /// <summary>La pista del motor (make_truck_sounds.py) está hecha a la medida de la película: arranca aquí y acaba en <see cref="CalmAt"/>.</summary>
        private const float EngineFrom = 6.95f;

        /// <summary>
        /// Golpes sueltos y, debajo, el motor: una sola pista desde que prende hasta que se pierde de vista, con sus acelerones y cambios de marcha
        /// en su sitio, y después la marcha tranquila en bucle.
        /// </summary>
        public void Sound(float t, AudioSource shots)
        {
            while (nextCue < Cues.Length && t >= Cues[nextCue].at)
            {
                var cue = Cues[nextCue++];
                if (t - cue.at > 0.4f || shots == null) continue;
                var voice = Voices[Mathf.Clamp(kind, 0, Voices.Length - 1)];
                shots.PlayOneShot(SoundFiles.Get(cue.clip == "!charge" ? voice.charge : cue.clip == "!lost" ? voice.lost : cue.clip), cue.volume);
            }
            if (engine == null) return;
            bool calm = t >= CalmAt, stopped = t >= BrakeAt + 1.4f;
            // En la batea se oye con el escape al lado; con la criatura, alejándose; en calma, desde fuera; al final se pierde en el bosque.
            engine.volume = t < EngineFrom ? 0f : t < BedAt ? 0.80f : t < LeftBehindAt ? 0.90f : !calm ? Mathf.Lerp(0.72f, 0.2f, Mathf.InverseLerp(LeftBehindAt, CalmAt, t))
                : t < SignAt || t >= CabAt && t < TableAt ? 0.6f : t < DiesAt ? 0.45f : Mathf.Lerp(0.4f, 0f, Mathf.InverseLerp(DiesAt, DiesAt + 0.5f, t));
            if (engine.volume <= 0f) return;
            var clip = SoundFiles.Get(stopped ? "camioneta_ralenti" : calm ? "camioneta_marcha" : "camioneta_huida");
            if (clip == null) return;
            bool start = engine.clip != clip || !engine.isPlaying;
            if (start)
            {
                engine.clip = clip;
                engine.loop = calm;
                engine.pitch = 1f;
                engine.Play();
            }
            if (calm) return;
            // Un tirón de imagen no debe separar el motor de lo que se ve.
            float at = Mathf.Min(t - EngineFrom, clip.length - 0.05f);
            if (start || Mathf.Abs(engine.time - at) > 0.2f) engine.time = at;
        }

        // ---------------- Recorridos ----------------

        /// <summary>Metros recorridos por la camioneta.</summary>
        public static float TruckZ(float t)
        {
            float u = Mathf.Min(t, BrakeAt) - Go, braking = Mathf.Max(0f, t - BrakeAt);
            return u <= 0f ? 0f : Cruise * (u - Pull * (1f - Mathf.Exp(-u / Pull)) + Stops * (1f - Mathf.Exp(-braking / Stops)));
        }

        private static float TruckX(float t)
        {
            float x = 0.16f * Mathf.Sin((Mathf.Min(t, BrakeAt + 1.2f) - Go) * 0.9f) * Mathf.InverseLerp(Go + 0.5f, Go + 3f, t);
            for (int i = 1; i < Bangs.Length; i++) // cada golpe la saca de la línea
                if (t > Bangs[i]) x += (i % 2 == 0 ? -1f : 1f) * 0.34f * Mathf.Sin((t - Bangs[i]) * 4.4f) * Mathf.Exp(-(t - Bangs[i]) * 1.7f);
            return x;
        }

        /// <summary>Giro del volante, en grados: corrige cada bandazo y no se está quieto ni en la recta.</summary>
        private static float Steer(float t) =>
            Mathf.Clamp((TruckX(t + 0.15f) - TruckX(t)) * 220f, -40f, 40f) + (Mathf.PerlinNoise(t * 1.3f, 8f) - 0.5f) * 9f * Mathf.InverseLerp(Go, Go + 1f, t);

        private static float Gap(float t)
        {
            for (int i = 1; i < Chase.Length; i++)
                if (t < Chase[i].at) return Mathf.SmoothStep(Chase[i - 1].gap, Chase[i].gap, Mathf.InverseLerp(Chase[i - 1].at, Chase[i].at, t));
            return Chase[^1].gap;
        }

        private float Behind(float t) => TruckZ(t) + Tail - StandOff[Mathf.Clamp(kind, 0, StandOff.Length - 1)] - Gap(t);

        private Vector3 CreatureAt(float t)
        {
            if (t < CreatureAtTail)
            {
                float u = Mathf.InverseLerp(CreatureFrom, CreatureAtTail, t);
                return Vector3.Lerp(new Vector3(0.9f, 0f, -20f), new Vector3(0.05f, 0f, Behind(CreatureAtTail)), Mathf.Pow(u, 1.15f));
            }
            float x = 0.05f + 0.3f * Mathf.Sin(t * 0.8f) * Mathf.Clamp01(Gap(t));
            if (t < GivesUp) return new Vector3(x + TruckX(t) * 0.8f, 0f, Behind(t));
            const float slow = 0.75f;
            float from = Behind(GivesUp), speed = Cruise * 0.9f;
            return new Vector3(Mathf.Lerp(x, 0.35f, Mathf.InverseLerp(GivesUp, GivesUp + 1.5f, t)), 0f, from + speed * slow * (1f - Mathf.Exp(-(t - GivesUp) / slow)));
        }

        // ---------------- Cada instante ----------------

        public void Pose(float t, Camera cam, List<EscapeActor> actors)
        {
            float motion = AccessibilityPreferences.MotionScale, jolt = 0f;
            foreach (float b in Bangs) if (t >= b) jolt = Mathf.Max(jolt, Mathf.Exp(-(t - b) * 5.5f));
            float running = Mathf.InverseLerp(8.4f, 8.7f, t), going = Mathf.InverseLerp(Go, Go + 1.5f, t) * Mathf.InverseLerp(BrakeAt + 2.2f, BrakeAt + 0.4f, t);

            // ---- Camioneta: el motor la sacude, el suelo la mueve y los golpes la hunden de atrás ----
            float crank = 0f;
            foreach (var (from, to) in Tries) if (t > from && t < to) crank = Mathf.Sin((t - from) * 21f) * 0.5f;
            float z = TruckZ(t), x = TruckX(t), yaw = Mathf.Atan2(TruckX(t + 0.05f) - TruckX(t - 0.05f), Mathf.Max(0.3f, TruckZ(t + 0.05f) - TruckZ(t - 0.05f))) * Mathf.Rad2Deg;
            float bumps = (Mathf.PerlinNoise(t * 3.1f, 0.4f) - 0.5f) * going, sway = (Mathf.PerlinNoise(0.7f, t * 2.2f) - 0.5f) * going;
            float launch = t > Go ? 2.0f * Mathf.Exp(-(t - Go) * 1.4f) * Mathf.InverseLerp(Go, Go + 0.25f, t) : 0f;
            truck.localPosition = new Vector3(x, (bumps * 0.05f + (running * 0.002f * Mathf.Sin(t * 90f))) * motion, z);
            launch -= 2.4f * Mathf.InverseLerp(BrakeAt, BrakeAt + 0.3f, t) * Mathf.Exp(-Mathf.Max(0f, t - BrakeAt - 0.3f) * 1.1f); // el morro se hunde al frenar
            truck.localRotation = Quaternion.Euler((bumps * 1.6f - launch - jolt * 2.6f) * motion, yaw, (sway * 2.6f + crank * 0.5f + jolt * 1.5f * Mathf.Sin(t * 22f)) * motion);
            var roll = Quaternion.Euler(z / WheelRadius * Mathf.Rad2Deg + (t > Go && t < Go + 0.8f ? (t - Go) * 900f : 0f), 0f, 0f);
            // La carrocería cabecea sobre la suspensión; las ruedas no se despegan del suelo.
            Quaternion level = Quaternion.Euler(0f, yaw, 0f), body = Quaternion.Inverse(truck.localRotation);
            hubs ??= System.Array.ConvertAll(wheels, w => w.localPosition);
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 ground = new Vector3(x, 0.02f, z) + level * hubs[i];
                wheels[i].localPosition = body * (ground - truck.localPosition);
                wheels[i].localRotation = body * level * roll;
            }
            if (steering != null) steering.localRotation = Quaternion.AngleAxis(-Steer(t), WheelAxis);
            Lights(t, running, jolt);

            // ---- Criatura ----
            bool shown = creature != null && t >= CreatureFrom && t < CalmAt;
            if (creature != null && creature.gameObject.activeSelf != shown) creature.gameObject.SetActive(shown);
            if (shown) PoseCreature(t, cam);

            // ---- Los que han salido ----
            foreach (var a in actors) PoseActor(a, t, jolt);

            // ---- Bosque sin fin ----
            CameraAt(t, out var pos, out var look, out float fov, out float fog, out float shake);
            float span = stretchLength * stretches.Length;
            for (int i = 0; i < stretches.Length; i++)
            {
                float home = i * stretchLength;
                stretches[i].localPosition = new Vector3(0f, 0f, home + span * Mathf.Round((pos.z + 25f - home - stretchLength * 0.5f) / span));
            }
            if (start != null && start.activeSelf != (t < LeftBehindAt)) start.SetActive(t < LeftBehindAt);
            PoseEyes(t, pos);
            Props(t, pos);

            // ---- Cámara ----
            pos = transform.TransformPoint(pos);
            look = transform.TransformPoint(look);
            var rot = Quaternion.LookRotation(look - pos);
            shake = (shake + jolt * (t < CalmAt ? 0.9f : 0f)) * motion;
            if (shake > 0f) rot *= Quaternion.Euler((Mathf.PerlinNoise(t * 9f, 1f) - 0.5f) * 3f * shake, (Mathf.PerlinNoise(1f, t * 9f) - 0.5f) * 3f * shake, (Mathf.PerlinNoise(t * 7f, 5f) - 0.5f) * 2f * shake);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            RenderSettings.fogDensity = fog;
        }

        private void Lights(float t, float running, float jolt)
        {
            float k = running;
            foreach (var (from, to) in Tries)
                if (t > from && t < to) k = Mathf.Max(k, (AccessibilityPreferences.ReduceFlicker ? 0.35f : 0.25f + 0.3f * Mathf.PerlinNoise(t * 13f, 2f)) * Mathf.InverseLerp(to, to - 0.4f, t));
            k *= Alive(t);
            for (int i = 0; i < headlights.Length; i++) headlights[i].intensity = headFull[i] * k;
            tailLight.intensity = tailFull * (t < Go ? 1f : 0.8f + 0.5f * jolt) * (t >= DiesAt - 0.9f ? Alive(t) : 1f);
            cabLight.intensity = cabFull * (0.6f + 0.4f * k) * (t >= SignAt && t < CabAt ? 0.14f : t < DiesAt ? 1f : 0.10f);
            if (headlightLenses == null) return;
            lens ??= new MaterialPropertyBlock();
            var c = new Color(3.4f, 2.9f, 2.0f) * (0.04f + k);
            lens.SetColor(EmissionId, c);
            lens.SetColor(BaseId, c);
            headlightLenses.SetPropertyBlock(lens);
        }

        private void PoseCreature(float t, Camera cam)
        {
            Vector3 at = CreatureAt(t), ahead = CreatureAt(t + 0.05f) - CreatureAt(t - 0.05f);
            bool stopped = t > GivesUp + 1.9f;
            Quaternion facing = ahead.sqrMagnitude > 1e-4f && !stopped ? Quaternion.LookRotation(new Vector3(ahead.x, 0f, Mathf.Max(0.02f, ahead.z))) : Quaternion.identity;
            creature.SetLocalPositionAndRotation(at, facing);
            if (figure == null) return;
            float slam = 0f;
            foreach (float b in Bangs) if (t > b - 0.3f) slam = Mathf.Max(slam, Mathf.InverseLerp(b - 0.3f, b, t) * Mathf.Exp(-Mathf.Max(0f, t - b - 0.12f) * 3.2f));
            float shoulder = Mathf.Clamp(figure.ShoulderHeight, 0.7f, 1.6f), edge = Mathf.Min(1.10f, shoulder);
            Vector4 Hand(float side)
            {
                Vector3 p = truck.TransformPoint(new Vector3(side * 0.34f, edge, Tail - 0.05f));
                return new Vector4(p.x, p.y, p.z, slam);
            }
            // Cuando la da por perdida la mira irse y, al final, vuelve la cabeza hacia quien mira.
            bool turnsBack = t > CalmAt - 1.15f;
            Vector3 look = turnsBack && cam != null ? cam.transform.position : truck.TransformPoint(new Vector3(0f, 1.3f, -1.5f));
            figure.Show(stopped ? EscapeAct.Watch : slam > 0.3f ? EscapeAct.Slam : EscapeAct.Run, look, Hand(1f), Hand(-1f));
        }

        private void PoseActor(EscapeActor a, float t, float jolt)
        {
            int seat = System.Array.IndexOf(seats, a.Slot);
            bool bed = (bedMask & 1 << seat) != 0;
            float fear = t < CreatureFrom + 0.4f ? 0f : t < GivesUp ? 0.25f : 0f, flinch = Mathf.Clamp01(jolt * 0.9f + (bed ? fear : fear * 0.4f));
            if (!bed && Mathf.Abs(a.Slot.localPosition.x) < 0.2f) crowded = true;
            a.Alive(t, t < CalmAt ? 0.9f : t < TableAt ? 0.35f : 0.8f);
            if (bed)
            {
                // Agachados en la batea, agarrados al borde, mirando atrás hasta que ya no hay nada que mirar.
                float side = truck.InverseTransformPoint(a.Slot.position).x >= 0f ? 1f : -1f, calm = Mathf.InverseLerp(CalmAt - 0.5f, CalmAt + 1.5f, t);
                float glance = Mathf.Lerp(Mathf.Sin(t * 0.7f + a.Order * 2f) * Mathf.Lerp(12f, 30f, calm), 0f, Mathf.InverseLerp(BrakeAt, BrakeAt + 1f, t));
                a.Seat(t, new Vector3(0f, Mathf.Lerp(0.40f, 0.24f, calm), -0.06f), new Vector3(-0.17f, 0.10f, 0.22f), new Vector3(0.17f, 0.10f, 0.10f), Mathf.Lerp(16f, 24f, calm), glance, flinch);
                Vector3 rail = truck.TransformPoint(new Vector3(side * 0.825f, 1.112f, truck.InverseTransformPoint(a.Slot.position).z - 0.12f));
                a.Grip(a.Root.InverseTransformPoint(rail).x < 0f ? 0 : 1, rail, truck.TransformDirection(new Vector3(side, -0.12f, 0.25f)), -truck.up, 0.8f, 1f);
                return;
            }
            bool drives = seat == 0;
            float back = t > CreatureFrom + 0.5f && t < GivesUp ? Mathf.Max(0f, Mathf.Sin(t * (drives ? 1.1f : 1.7f) + a.Order)) : 0f; // de reojo, por la luna de atrás
            float turn = drives ? back * 34f : Mathf.Lerp(8f * Mathf.Sin(t * 0.6f), 82f, back) * (seat == 2 ? -1f : 1f);
            turn += SignGlance(t) * (drives ? 30f : 46f);
            a.Sit(t, new Vector3(0f, 0.93f, drives ? -0.15f : -0.24f), new Vector3(-0.15f, 0.57f, 0.50f), new Vector3(0.14f, 0.57f, 0.54f), CabRoof - 0.025f, turn, flinch * 0.6f);
            if (!drives) return;
            float steer = Steer(t) * Mathf.Deg2Rad, key = 0f;
            foreach (var (from, to) in Tries) key = Mathf.Max(key, Mathf.InverseLerp(from - 0.35f, from, t) * Mathf.InverseLerp(to + 0.3f, to, t));
            for (int s = 0; s < 2; s++)
            {
                // A las diez y a las dos: la palma por fuera del aro, los dedos en diagonal hacia el salpicadero y cerrados por detrás.
                float side = s == 0 ? -1f : 1f, angle = (s == 0 ? Mathf.PI - 0.30f : 0.30f) - steer, turned = s == 1 ? key : 0f;
                Vector3 out_ = Vector3.right * Mathf.Cos(angle) + WheelUp * Mathf.Sin(angle), away = WheelAxis;
                Vector3 along = Vector3.Cross(away, out_) * side, palm = (away * 0.55f - out_ * 0.85f).normalized, across = Vector3.Cross(along, palm) * side;
                Vector3 rim = WheelAt + out_ * WheelRim, fingers = along * 0.42f + across * 0.91f;
                a.Grip(s, truck.TransformPoint(Vector3.Lerp(rim, new Vector3(-0.22f, 1.05f, 0.60f), turned)), truck.TransformDirection(Vector3.Lerp(fingers, new Vector3(-0.25f, 0.05f, 1f), turned)),
                    truck.TransformDirection(Vector3.Lerp(palm, new Vector3(-0.8f, -0.5f, 0f), turned)), Mathf.Lerp(0.92f, 0.6f, turned), 1f);
            }
        }

        // ---------------- Planos ----------------

        /// <summary>Dónde se queda la cámara en los planos que no siguen a la camioneta.</summary>
        private static Vector3 Rolling(float t, Vector3 at) => at + new Vector3(0f, 0f, TruckZ(t));

        private void CameraAt(float t, out Vector3 pos, out Vector3 look, out float fov, out float fog, out float shake)
        {
            shake = 0f;
            if (t < GateAt)
            {
                // 1. Desde delante, a la altura del capó: el motor tose, los faros se mueren y detrás solo hay niebla y la farola de la verja.
                float u = Mathf.SmoothStep(0f, 1f, t / GateAt);
                pos = Vector3.Lerp(new Vector3(-3.3f, 1.05f, 6.0f), new Vector3(-2.35f, 1.35f, 4.4f), u);
                look = Vector3.Lerp(new Vector3(0.2f, 1.15f, -1.2f), new Vector3(0f, 1.32f, -0.8f), u);
                (fov, fog) = (42f, 0.032f);
            }
            else if (t < BarrierAt)
            {
                // 2. Desde la batea, por encima de quien vaya en ella: algo cruza la verja y viene corriendo.
                float u = Mathf.InverseLerp(GateAt, BarrierAt, t);
                pos = Vector3.Lerp(new Vector3(0.36f, 2.34f, -0.50f), new Vector3(0.28f, 2.24f, -0.74f), u);
                look = Vector3.Lerp(new Vector3(0.35f, 0.9f, -12f), new Vector3(0.15f, 0.8f, -7.5f), u);
                (fov, fog, shake) = (47f, 0.036f, 0.25f);
            }
            else if (t < SideAt)
            {
                // 3. A ras de carretera, pasada la barrera: prende el motor, los faros encima y la camioneta casi se lleva la cámara.
                float u = Mathf.InverseLerp(BarrierAt, SideAt, t), z = TruckZ(t);
                pos = new Vector3(-2.75f, 0.62f, 10.4f);
                look = Vector3.Lerp(new Vector3(0.2f, 0.95f, 0f), new Vector3(0f, 1.0f, z + 0.4f), Mathf.InverseLerp(Go, Go + 0.6f, t));
                (fov, fog, shake) = (Mathf.Lerp(44f, 54f, u), 0.034f, 0.2f + 1.1f * Mathf.InverseLerp(4f, 9f, z));
            }
            else if (t < BedAt)
            {
                // 4. En paralelo, entre los árboles: la distancia entre las dos se acorta.
                float u = Mathf.InverseLerp(SideAt, BedAt, t);
                pos = Rolling(t, Vector3.Lerp(new Vector3(-6.4f, 1.35f, -0.6f), new Vector3(-5.6f, 1.15f, -3.4f), u));
                look = Rolling(t, new Vector3(0f, 1.0f, -2.5f));
                (fov, fog, shake) = (56f, 0.030f, 0.45f);
            }
            else if (t < LeftBehindAt)
            {
                // 5. En la batea, con la criatura encima: dos golpes en el portón.
                float u = Mathf.InverseLerp(BedAt, LeftBehindAt, t);
                Vector3 at = Vector3.Lerp(new Vector3(0.34f, 2.30f, -0.52f), new Vector3(0.22f, 2.20f, -0.66f), u);
                pos = Rolling(t, at + new Vector3(TruckX(t), 0f, 0f));
                look = Rolling(t, new Vector3(TruckX(t) * 0.5f + 0.02f, 0.92f, -4.6f));
                (fov, fog, shake) = (56f, 0.034f, 0.55f);
            }
            else if (t < CalmAt)
            {
                // 6. Se queda en medio de la carretera, viendo irse los pilotos rojos. Y luego nos mira.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LeftBehindAt, CalmAt, t)), stop = Behind(GivesUp) + Cruise * 0.9f * 0.75f;
                pos = new Vector3(-1.35f, Mathf.Lerp(0.75f, 1.0f, u), stop - Mathf.Lerp(4.4f, 3.7f, u));
                look = new Vector3(0.45f, 1.25f, stop + 1.5f);
                (fov, fog, shake) = (46f, 0.026f, 0.12f);
            }
            else if (t < SignAt)
            {
                // 7. Calma: las caras tras el parabrisas y los de la batea, con la carretera corriendo por debajo.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CalmAt, SignAt, t));
                pos = Rolling(t, Vector3.Lerp(new Vector3(-1.95f, 1.72f, 4.5f), new Vector3(-1.05f, 1.66f, 3.7f), u));
                look = Rolling(t, new Vector3(-0.05f, 1.36f, -0.5f));
                (fov, fog, shake) = (38f, 0.030f, 0.16f);
            }
            else Epilogue(t, out pos, out look, out fov, out fog, out shake);
        }

        /// <summary>Solo para montar el decorado: dónde está la cámara del último plano, para poner los ojos a su alrededor.</summary>
        public static float EyesOrigin => TruckZ(EyesAt) - 5.5f;
    }
}
