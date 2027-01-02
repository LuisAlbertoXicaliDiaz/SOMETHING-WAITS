using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// El giro del final del laboratorio y la actuación del grupo. Mientras suben, la Central confiesa qué había abajo y quién pidió sus nombres. Lo que sube
    /// con ellos no es la criatura: el contador suma uno, notan la esquina vacía, la Central cuenta uno más, abajo la silla está retirada y unas pisadas
    /// descalzas salen de la trampilla hacia el bosque. Nunca se ve a quién pertenecen.
    /// </summary>
    public sealed partial class EscapeCamera
    {
        private static readonly Vector3 RoomAt = new(0f, -60f, 0f);
        /// <summary>Contención, en el laboratorio de verdad: la silla donde los sujetaban (PrototypeAssetBuilder.Laboratory.cs).</summary>
        private static readonly Vector3 ChairWhereTheyWatched = new(2.5f, 1.0f, 23.0f);
        private const int PrintsAlready = 5;
        private const float PrintsFrom = PrintsAt + 0.9f, PrintEvery = 0.47f;

        private FilmTable room;
        private FilmCounter counter;
        private FilmPrints trail, roomTrail;
        private int nextFoot;

        private void Dress()
        {
            counter = new FilmCounter(cabin);
            if (counter.Root != null)
            {
                counter.Root.localPosition = new Vector3(0f, 2.43f, 0.075f);
                counter.Root.localScale = Vector3.one * 0.72f;
            }
            room = new FilmTable("Sala", set.transform);
            if (room.Root != null) room.Root.localPosition = RoomAt;
            // De la silla a la pared más cercana a la cámara, y ahí se acaban: no hay puerta.
            roomTrail = new FilmPrints(room.Root, 4, 0.40f, u => new Vector3(-1.50f - 0.16f * u, 0f, -0.62f - u));
            trail = new FilmPrints(set.transform, 14, 0.55f, u => new Vector3(0.28f + 0.035f * u + 0.07f * Mathf.Sin(u * 0.6f), shaftHeight + 0.022f, -1.12f - u));
            nextFoot = PrintsAlready;
            if (actors.Count > 0) actors[0].GiveRadio();
        }

        private void Undress()
        {
            if (counter?.Root != null) Destroy(counter.Root.gameObject);
            if (room?.Root != null) Destroy(room.Root.gameObject);
            trail?.Discard();
            (counter, room, trail, roomTrail) = (null, null, null, null);
        }

        private static int PrintsBy(float t) => t < PrintsAt ? 0 : PrintsAlready + Mathf.Max(0, Mathf.FloorToInt((t - PrintsFrom) / PrintEvery) + 1);

        private void Props(float t)
        {
            counter.Show(actors.Count + (t >= CountsOneMore ? 1 : 0));
            bool told = t >= RoomTaleAt && t < LabTaleAt, below = t >= ChairAt && t < PrintsAt;
            FilmProps.Show(room.Root, told || below);
            if (told || below)
            {
                // Primero, como la encontraron: una mesa puesta para uno. Al final, un sitio para cada uno de ellos, y la silla retirada.
                room.Lay(told ? 0 : Mathf.Clamp(actors.Count, 1, 6));
                room.Pull(told ? 0f : 0.52f, told ? 0f : 24f);
                room.Lamp(t, told ? 2.2f : 6.5f, below && t > PrintsAt - 0.3f ? 0f : 1f);
                roomTrail.Show(below ? roomTrail.Count : 0);
            }
            trail.Show(PrintsBy(t));
        }

        /// <summary>Cada pisada nueva, con su chapoteo.</summary>
        private void Footfalls(float t)
        {
            int now = Mathf.Min(PrintsBy(t), trail.Count);
            if (now <= nextFoot) return;
            nextFoot = now;
            if (audioSource != null && t < EndAt) audioSource.PlayOneShot(SoundFiles.Get($"pisada_agua_{now % 4 + 1}"), Mathf.Lerp(0.28f, 0.75f, (now - PrintsAlready) / 9f));
        }

        // ---------------- Planos ----------------

        private bool Epilogue(float t, out Vector3 pos, out Vector3 aim, out float fov, out float shake)
        {
            (pos, aim, fov, shake) = (default, default, 40f, 0f);
            if (t < AskAt) return false;
            var root = set.transform;
            Vector3 up = Vector3.up * shaftHeight, lift = cabin.localPosition;
            var cold = new Color(0.62f, 0.80f, 1f);
            Vector3 World(Vector3 local) => root.TransformPoint(local);
            Vector3 Local(Vector3 world) => root.InverseTransformPoint(world);

            if (t < RoomTaleAt || t >= NamesAt && t < CountAt)
            {
                // 9 y 12. Quien habla con la Central, de cara al intercomunicador de la pared. La segunda vez, más cerca y más abajo: ya lo entiende.
                bool again = t >= NamesAt;
                float u = Mathf.SmoothStep(0f, 1f, again ? Mathf.InverseLerp(NamesAt, CountAt, t) : Mathf.InverseLerp(AskAt, RoomTaleAt, t));
                Vector3 eye = actors.Count > 0 ? Local(actors[0].Eyes) : lift + new Vector3(0f, 1.6f, 0.85f);
                pos = again ? lift + Vector3.Lerp(new Vector3(-1.10f, 1.44f, 1.42f), new Vector3(-0.90f, 1.47f, 1.28f), u) : lift + Vector3.Lerp(new Vector3(-1.40f, 1.62f, 0.34f), new Vector3(-1.28f, 1.58f, 0.40f), u);
                aim = eye + new Vector3(0f, -0.055f, again ? 0.02f : -0.02f);
                fov = again ? Mathf.Lerp(34f, 29f, u) : Mathf.Lerp(36f, 33f, u);
                shake = 0.07f;
                look.Key(World(lift + new Vector3(-1.1f, 2.2f, again ? 0.5f : 1.5f)), World(eye), new Color(0.90f, 0.95f, 1f), 3.8f, 62f, 5f);
                look.Fill(World(lift + new Vector3(-1.35f, 1.25f, 0.75f)), new Color(1f, 0.42f, 0.22f), 0.45f, 2.4f); // el piloto del intercomunicador
                look.Focus(Vector3.Distance(pos, eye), 44f);
                return true;
            }
            if (t < LabTaleAt)
            {
                // 10. Lo que encontraron al excavar.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoomTaleAt, LabTaleAt, t));
                pos = RoomAt + Vector3.Lerp(new Vector3(2.25f, 1.95f, -1.72f), new Vector3(1.05f, 1.42f, -1.10f), u);
                aim = RoomAt + Vector3.Lerp(new Vector3(-0.45f, 0.72f, 0f), new Vector3(-0.90f, 0.76f, 0.02f), u);
                fov = 42f;
                look.Focus(Vector3.Distance(pos, RoomAt + new Vector3(-0.8f, 0.8f, 0f)), 36f);
                return true;
            }
            if (t < NamesAt)
            {
                // 11. Lo que construyeron encima: la silla de Contención, en el laboratorio del que acaban de salir.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LabTaleAt, NamesAt, t));
                pos = Local(Vector3.Lerp(new Vector3(0.10f, 1.30f, 19.2f), new Vector3(0.75f, 1.16f, 20.6f), u));
                aim = Local(ChairWhereTheyWatched + Vector3.Lerp(new Vector3(-0.15f, 0.05f, 0f), new Vector3(0f, 0.12f, 0f), u));
                fov = Mathf.Lerp(46f, 40f, u);
                look.Key(ChairWhereTheyWatched + new Vector3(-1.6f, 1.9f, -1.9f), ChairWhereTheyWatched, cold, 34f, 54f, 8f);
                look.Focus(Vector3.Distance(pos, Local(ChairWhereTheyWatched)), 34f);
                return true;
            }
            if (t < CornerAt)
            {
                // 13. Por encima de los hombros: la cifra sobre las puertas. Son los que son… y el número cambia.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CountAt, CornerAt, t));
                pos = lift + Vector3.Lerp(new Vector3(0.50f, 1.66f, 2.66f), new Vector3(0.40f, 1.78f, 2.10f), u);
                aim = lift + Vector3.Lerp(new Vector3(0.02f, 2.10f, 0f), new Vector3(0f, 2.36f, 0f), u);
                fov = Mathf.Lerp(44f, 36f, u);
                shake = 0.12f;
                look.Focus(Vector3.Distance(pos, lift + new Vector3(0f, 2.43f, 0.07f)), 40f);
                return true;
            }
            if (t < SurfaceAt)
            {
                // 14. Desde la esquina que nadie ocupa, a la altura de unos ojos que respiran. Uno a uno, se vuelven hacia aquí.
                float u = Mathf.InverseLerp(CornerAt, SurfaceAt, t), breath = Mathf.Sin(t * 1.9f) * AccessibilityPreferences.MotionScale;
                bool full = actors.Count >= 5;
                pos = lift + new Vector3(1.40f, (full ? 2.12f : 1.52f) + 0.014f * breath, 2.66f) + new Vector3(-0.16f, 0f, -0.14f) * u;
                aim = lift + Vector3.Lerp(new Vector3(-0.20f, 1.46f, 0.75f), new Vector3(-0.16f, 1.50f, 0.85f), u);
                fov = Mathf.Lerp(64f, 56f, u);
                look.Fill(World(lift + new Vector3(0.9f, 1.9f, 2.1f)), new Color(0.80f, 0.90f, 1f), 1.5f, 4f);
                look.Focus(2.1f, 24f);
                return true;
            }
            if (t < YardAt)
            {
                // 15. Entre los pinos, al pie de la montaña, el suelo se abre y la cabina sale de la tierra.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SurfaceAt, YardAt, t));
                pos = up + Vector3.Lerp(new Vector3(5.1f, 0.78f, -8.6f), new Vector3(3.9f, 1.05f, -7.0f), u);
                aim = up + Vector3.Lerp(new Vector3(0.2f, 0.95f, 1.4f), new Vector3(0f, 1.55f, 1.4f), u);
                fov = Mathf.Lerp(44f, 41f, u);
                shake = 0.35f * Mathf.Exp(-Mathf.Abs(t - HatchFrom - 0.1f) * 3f) + 0.25f * Mathf.Exp(-Mathf.Abs(t - EmergeTo) * 4f);
                look.Night();
                look.Key(World(up + new Vector3(-13f, 15f, -16f)), World(up + new Vector3(0f, 2f, 4f)), cold, 1100f, 62f, 60f);
                look.Back(World(lift + new Vector3(0f, 0.6f, 1.4f)), World(lift + new Vector3(0f, 6f, 1.4f)), new Color(1f, 0.78f, 0.50f), 46f * Mathf.InverseLerp(HatchFrom, HatchTo, t), 84f, 9f); // la luz que sube por el hueco
                look.Focus(Vector3.Distance(pos, up + new Vector3(0f, 1f, 1.4f)), 30f);
                return true;
            }
            if (t < RadioAt)
            {
                // 16. Salen despacio, sosteniéndose; la cámara retrocede ante ellos y la cabina encendida se queda atrás.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(YardAt, RadioAt, t));
                Vector3 walkers = Middle();
                pos = up + Vector3.Lerp(new Vector3(1.55f, 1.05f, -4.5f), new Vector3(1.35f, 1.36f, -7.9f), u);
                aim = Vector3.Lerp(new Vector3(walkers.x + 0.25f, shaftHeight + 1.18f, walkers.z), up + new Vector3(0.1f, 1.3f, 0f), 0.3f);
                fov = Mathf.Lerp(44f, 34f, u);
                CabinSpill();
                look.Key(World(up + new Vector3(6.2f, 4.4f, -8.5f)), World(walkers + Vector3.down * 0.1f), new Color(0.80f, 0.88f, 1f), 150f, 44f, 26f);
                look.Focus(Mathf.Abs(pos.z - walkers.z), 62f);
                return true;
            }
            if (t < VisitAt)
            {
                // 17. La radio. Detrás, desenfocada, la cabina abierta y vacía: hacia ella se va el foco cuando la Central da su número.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RadioAt, VisitAt, t)), rack = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RadioAt + 5.0f, RadioAt + 5.8f, t));
                Vector3 eye = actors.Count > 0 ? Local(actors[0].Eyes) : up + Vector3.up * 1.6f, door = up + new Vector3(0.05f, 1.35f, 0.4f);
                pos = eye + Vector3.Lerp(new Vector3(0.98f, -0.10f, -1.95f), new Vector3(0.74f, -0.04f, -1.42f), u);
                Vector3 toFace = (eye + Vector3.down * 0.06f - pos).normalized, toDoor = (door - pos).normalized;
                aim = pos + Vector3.Lerp(toFace, toDoor, Mathf.Lerp(0.42f, 0.60f, rack));
                fov = 36f;
                CabinSpill();
                look.Key(World(eye + new Vector3(1.5f, 1.1f, -1.7f)), World(eye), new Color(0.84f, 0.90f, 1f), 14f, 56f, 7f);
                look.Fill(World(eye + new Vector3(-0.9f, -0.2f, -0.8f)), new Color(1f, 0.62f, 0.38f), 0.5f, 3f);
                look.Focus(Mathf.Lerp(Vector3.Distance(pos, eye), Vector3.Distance(pos, door), rack), 58f);
                return true;
            }
            if (t < ChairAt)
            {
                // 18. Desde detrás de todos: se va la luz, vuelve roja y la que trepaba está ahí dentro, quieta. No sale. La tierra se la vuelve a tragar.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VisitAt, ChairAt, t));
                pos = up + Vector3.Lerp(new Vector3(0.12f, 1.42f, -7.3f), new Vector3(0.06f, 1.46f, -6.2f), u);
                aim = up + new Vector3(0.03f, 1.32f, 0f);
                fov = Mathf.Lerp(40f, 35f, u);
                shake = 0.05f;
                CabinSpill();
                look.Key(World(up + new Vector3(-5.5f, 4.2f, -7.5f)), World(up + new Vector3(0f, 0.9f, -3.8f)), cold, 70f, 50f, 18f);
                look.Focus(Mathf.Abs(pos.z), 50f);
                return true;
            }
            if (t < PrintsAt)
            {
                // 19. Abajo, donde empezó todo: la mesa puesta para los que han salido y la silla de la cabecera, retirada. Del asiento a la pared, pisadas.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ChairAt, PrintsAt, t));
                pos = RoomAt + Vector3.Lerp(new Vector3(-0.45f, 1.72f, -1.62f), new Vector3(1.85f, 2.05f, -1.80f), u);
                aim = RoomAt + Vector3.Lerp(new Vector3(-1.62f, 0.30f, -0.12f), new Vector3(-0.66f, 0.50f, 0.05f), u);
                fov = 44f;
                look.Focus(Vector3.Distance(pos, RoomAt + new Vector3(-1.4f, 0.6f, 0f)), 32f);
                return true;
            }
            // 20. A ras del agua: miran la trampilla cerrada. A su espalda, las pisadas siguen solas hasta el objetivo.
            {
                float u = Mathf.InverseLerp(PrintsAt, EndAt, t);
                pos = up + Vector3.Lerp(new Vector3(0.84f, 0.46f, -9.25f), new Vector3(0.66f, 0.36f, -9.05f), u);
                aim = up + Vector3.Lerp(new Vector3(0.10f, 0.72f, -3f), new Vector3(0.46f, 0.16f, -6.2f), Mathf.SmoothStep(0f, 1f, u));
                fov = 38f;
                look.Night();
                look.Key(World(up + new Vector3(-4.5f, 5.0f, -12.5f)), World(up + new Vector3(0.45f, 0f, -7.2f)), cold, 230f, 62f, 20f);
                look.Back(World(up + new Vector3(0.4f, 2.8f, -1.0f)), World(up + new Vector3(0.3f, 0f, -5.5f)), new Color(1f, 0.72f, 0.42f), 60f, 84f, 14f);
                look.Focus(Mathf.Lerp(6f, 1.4f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.95f, u))), 34f);
                return true;
            }
        }

        /// <summary>El centro de quienes caminan, en metros del decorado.</summary>
        private Vector3 Middle()
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < actors.Count && i < 2; i++, n++) sum += set.transform.InverseTransformPoint(actors[i].Eyes);
            return n > 0 ? sum / n : new Vector3(0f, shaftHeight + 1.5f, -2f);
        }

        // ---------------- El grupo ----------------

        /// <summary>Dónde se paran en el patio (x, z): el primero sostiene al segundo; en medio queda libre la vista de la cabina.</summary>
        private static readonly Vector2[] Dock = { new(-1.02f, -4.10f), new(-0.42f, -4.14f), new(1.02f, -3.35f), new(-1.95f, -3.30f), new(1.85f, -4.20f), new(-2.55f, -4.35f) };

        /// <summary>
        /// Ya están en la cabina y la puerta no cierra: el primero aporrea el botón y todos retroceden cuando el pasillo empieza a apagarse. Falso al acabar.
        /// </summary>
        private bool Cornered(EscapeActor a, int i, float t)
        {
            if (t >= CabinAt) return false;
            Vector3 slot = a.Slot.localPosition;
            float retreat = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.3f + 0.12f * i, 3.5f + 0.12f * i, t)), fright = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 3.4f, t));
            float yaw = a.Slot.localEulerAngles.y;
            Vector3 at = slot;
            string holds = "Jadear";
            if (i == 0)
            {
                // Del botón a su sitio.
                float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.95f, 2.85f, t));
                at = Vector3.Lerp(new Vector3(1.02f, 0f, 0.50f), slot, back);
                yaw = Mathf.LerpAngle(96f, yaw, back);
                a.Act("Pulsar", t).Mix("Jadear", t, back);
            }
            else a.Act(holds, t + i * 0.8f);
            at.z += 0.16f * (retreat - 1f);
            a.Root.SetPositionAndRotation(cabin.TransformPoint(at), cabin.rotation * Quaternion.Euler(0f, yaw, 0f));
            Vector3 hall = cabin.TransformPoint(new Vector3(0.1f, 1.25f, -9f));
            a.Mix("Alerta", t + i, 0.45f * fright).Look(hall, i == 0 && t < 1.9f ? 0f : 0.75f).Flinch(0.35f * Pulse(t, 1.3f) + 0.45f * Pulse(t, 2.4f) + 0.6f * Pulse(t, 3.5f)).Feel(0.55f + 0.4f * fright, 0.2f).Show(t);
            return true;

            static float Pulse(float now, float when) => now < when ? 0f : Mathf.Exp(-(now - when) * 4f);
        }

        private void AnimateActors(float t, float jolt)
        {
            bool pair = actors.Count >= 2;
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (a.Root == null) continue;
                bool visible = !SeenFromInside(t) && !(t >= ChairAt && t < PrintsAt) && !(t >= RoomTaleAt && t < NamesAt) && !(t >= SurfaceAt && t < DoorsOpenFrom) && !(i > 0 && AgainstTheLens(a, t));
                if (a.Root.gameObject.activeSelf != visible) a.Root.gameObject.SetActive(visible);
                a.HideTorch();
                if (!visible || Cornered(a, i, t)) continue;
                a.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (t >= AskAt && t < CountAt) Ask(a, i, t);
                else if (t < SurfaceAt) Ride(a, i, t, jolt);
                else if (t < RadioAt) WalkOut(a, i, t, pair);
                else Wait(a, i, t, pair);
                a.HoldRadio(i == 0 && t >= RadioAt && t < ChairAt, Speaks(t));
            }
        }

        /// <summary>En los dos retratos la cámara se mete entre ellos: quien quedaría pegado al objetivo no sale.</summary>
        private static bool AgainstTheLens(EscapeActor a, float t)
        {
            if (t < AskAt || t >= RoomTaleAt && t < NamesAt || t >= CountAt) return false;
            Vector2 lens = t < RoomTaleAt ? new Vector2(-1.34f, 0.37f) : new Vector2(-1.00f, 1.35f);
            Vector3 slot = a.Slot.localPosition;
            return Vector2.Distance(lens, new Vector2(slot.x, slot.z)) < 0.85f;
        }

        /// <summary>Subiendo: el primero habla con la Central por el intercomunicador; los demás escuchan. «Se los dimos.»</summary>
        private void Ask(EscapeActor a, int i, float t)
        {
            bool again = t >= NamesAt;
            Vector3 speaker = cabin.TransformPoint(new Vector3(-1.56f, 1.48f, again ? 0.95f : 0.62f)), first = actors[0].Eyes;
            float told = again ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(NamesAt + 3.75f, NamesAt + 4.25f, t)) : 0f;
            if (i == 0)
            {
                a.Root.localRotation = Quaternion.Euler(0f, again ? 96f : 62f, 0f); // de cara a la pared, desde su hueco (que mira a la puerta)
                float asks = again ? Bump(t, NamesAt + 0.35f, NamesAt + 1.45f) : Bump(t, AskAt + 0.55f, AskAt + 3.4f);
                a.Act("Reposo", t + 2f).Mix("Alerta", t, 0.5f).Mix("Paralizado", t, told * 0.8f).Look(Vector3.Lerp(speaker, actors.Count > 1 ? actors[1].Eyes : cabin.TransformPoint(new Vector3(0.4f, 1.2f, 0f)), told * 0.6f), 0.85f)
                    .Nod(0f, asks * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 2.9f) * 1.6f).Feel(0.35f + 0.6f * told, 0.30f * (1f - told)).Show(t);
                return;
            }
            a.Act("Reposo", t + i * 2.7f).Mix("Abrazo", t + i, 0.5f).Mix("Paralizado", t + i, told * 0.8f).Look(Vector3.Lerp(speaker, first, told), 0.8f).Feel(0.35f + 0.6f * told, 0.2f).Show(t);

            static float Bump(float now, float from, float to) => Mathf.InverseLerp(from, from + 0.2f, now) * Mathf.InverseLerp(to, to - 0.2f, now);
        }

        /// <summary>En la cabina: se encogen con cada golpe, miran arriba cuando arranca y, al final, notan la esquina.</summary>
        private void Ride(EscapeActor a, int i, float t, float jolt)
        {
            bool hurt = i == 1;
            float ready = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsCloseTo + 0.5f, DoorsCloseTo - 0.6f, t)); // aún sin aliento
            float above = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseFrom + 0.15f + i * 0.14f, RiseFrom + 0.95f + i * 0.14f, t)) * (t < AskAt ? 1f : 0f);
            float cower = Mathf.Clamp01(jolt * 1.25f);
            if (t < CornerAt)
            {
                Vector3 doors = cabin.TransformPoint(new Vector3(0f, 1.35f, -0.4f)), sign = cabin.TransformPoint(new Vector3(0f, 2.42f, 0.05f));
                Vector3 mate = actors[(i + 1) % actors.Count].Eyes;
                float glance = actors.Count > 1 && t > FacesAt ? Mathf.Clamp01(Mathf.Sin(t * 1.1f + i * 2.1f) * 1.6f - 0.5f) * (1f - above) * (1f - cower) * (t < AskAt ? 0.8f : 0f) : 0f;
                float reads = t >= CountAt ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CountsOneMore + 0.1f + i * 0.16f, CountsOneMore + 0.5f + i * 0.16f, t)) : 0f;
                a.Act(hurt ? "Jadear" : "Reposo", t + i * 2.7f).Mix("Alerta", t + i, 0.35f).Mix("Paralizado", t + i, hurt ? 0.25f : 0.22f).Mix("Jadear", t + i * 0.8f, ready).Mix("MirarArriba", t + i, above * 0.9f)
                    .Mix("Encogido", t + i * 0.3f, cower)
                    .Look(Vector3.Lerp(Vector3.Lerp(doors, mate, glance), sign, reads), 0.8f * (1f - above) * (1f - cower * 0.6f)).Feel(0.55f + 0.45f * cower).Show(t);
                return;
            }
            // 10. Se vuelven hacia la esquina, cada uno a su tiempo.
            float from = CornerAt + 0.55f + 0.42f * i, into = t - from;
            Vector3 corner = cabin.TransformPoint(new Vector3(1.34f, 1.56f, 2.6f));
            bool turned = into >= 1.9f;
            if (turned) a.Root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            float sees = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.0f, 2.1f, into));
            if (turned) a.Act("Alerta", t + i * 0.9f).Mix("Paralizado", t + i * 0.9f, 0.3f); else if (into > 0f) a.Act("Volverse", into); else a.Act("Reposo", t + i * 2.7f).Mix("Alerta", t + i, 0.35f).Mix("Paralizado", t + i, 0.22f);
            a.Look(corner, sees).Feel(0.6f + 0.4f * sees).Show(t);
        }

        /// <summary>Hacia la lluvia: el segundo cojea apoyado en el primero; los demás, sin fuerzas.</summary>
        private void WalkOut(EscapeActor a, int i, float t, bool pair)
        {
            Vector3 slot = a.Slot.localPosition;
            Vector2 end = Dock[Mathf.Min(i, Dock.Length - 1)];
            if (!pair) end = new Vector2(-0.75f, -4.1f);
            bool arm = pair && i < 2;
            float from = WalkOutFrom + (arm ? 0f : 0.35f + 0.55f * (i - 1)), until = WalkOutTo + (arm ? 0f : 0.15f * i);
            float length = slot.z - end.y, u = Mathf.InverseLerp(from, until, t), walked = length * u, z = slot.z - walked;
            // La pareja se junta ya en la cabina; por la puerta pasan de uno en uno.
            float inside = arm ? (i == 0 ? -0.34f : 0.26f) : Mathf.Sign(end.x) * 0.55f, near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(slot.z, arm ? slot.z - 0.55f : 0f, z));
            float x = Mathf.Lerp(Mathf.Lerp(slot.x, inside, near), end.x, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.5f, end.y, z)));
            float moving = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from - 0.1f, from + 0.35f, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(until - 0.3f, until + 0.2f, t));
            a.Root.SetPositionAndRotation(cabin.TransformPoint(new Vector3(x, 0f, z)), cabin.rotation * Quaternion.Euler(0f, 180f, 0f));
            Vector3 sky = set.transform.TransformPoint(new Vector3(x * 1.5f, shaftHeight + 4.5f, z - 7f));
            float lifts = arm ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(until - 1.6f, until - 0.5f, t)) * 0.75f; // la lluvia en la cara
            float behind = totalCount > escapedCount && pair && i == actors.Count - 1 ? Mathf.Sin(Mathf.InverseLerp(YardAt + 2.6f, YardAt + 5.2f, t) * Mathf.PI) : 0f; // falta alguien
            string gait = !pair ? "Agotado" : i == 0 ? "Sostener" : i == 1 ? "Cojear" : "Agotado";
            a.Act(i == 1 && pair ? "Jadear" : "Reposo", t + i * 2.7f).Mix("Paralizado", t + i, t < from ? 0.5f : 0f);
            if (arm) a.MixPace(gait, walked, Mathf.Max(moving, Mathf.InverseLerp(from, from + 0.35f, t))); // parados siguen abrazados
            else a.MixPace(gait, walked + i * 0.31f, moving);
            a.Look(sky, lifts).Nod(66f * behind, 0f).Feel(0.35f + 0.3f * behind, 0.4f).Show(t);
        }

        /// <summary>El tramo en que el primero contesta a la Central.</summary>
        private static float Speaks(float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RadioAt + 1.4f, RadioAt + 2.0f, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(RadioAt + 4.1f, RadioAt + 4.7f, t));

        /// <summary>En el patio. Primero, la radio; después, todos de cara a la cabina.</summary>
        private void Wait(EscapeActor a, int i, float t, bool pair)
        {
            Vector2 end = Dock[Mathf.Min(i, Dock.Length - 1)];
            if (!pair) end = new Vector2(-0.75f, -4.1f);
            bool hurt = pair && i == 1, toCabin = t >= VisitAt;
            float yaw = toCabin ? (hurt ? 58f : -end.x * 6f) : hurt ? 205f : 180f + (i >= 2 ? Mathf.Sign(end.x) * 26f : 0f);
            // Sobre el patio, no sobre la cabina: cuando la cabina se hunde, ellos se quedan.
            Vector3 Ground(Vector3 at) => set.transform.TransformPoint(at + Vector3.up * shaftHeight);
            a.Root.SetPositionAndRotation(Ground(new Vector3(end.x, 0f, end.y)), set.transform.rotation * Quaternion.Euler(0f, yaw, 0f));
            Vector3 door = Ground(new Vector3(0.05f, Mathf.Lerp(1.55f, 0.1f, Mathf.InverseLerp(SinkFrom, SinkTo, t)), 0.9f)), far = a.Root.position + a.Root.forward * 5f + Vector3.up * 1.2f;
            float chill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RadioAt + 5.0f + 0.12f * i, RadioAt + 5.7f + 0.12f * i, t)); // «nosotros contamos…»
            float fright = toCabin ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VisitorAt + 0.05f * i, VisitorAt + 0.3f + 0.05f * i, t)) : 0f;
            if (i == 0)
            {
                float says = Speaks(t);
                a.Act("RadioEscucha", t).Mix("RadioHabla", t, says).Look(toCabin ? door : far, toCabin ? 0.9f : 0.35f * (1f - says)).Feel(Mathf.Max(0.3f + 0.7f * chill, fright), 0.3f * (1f - chill)).Show(t);
                return;
            }
            if (hurt) a.Act("DeRodillas", t);
            else a.Act("Reposo", t + i * 2.7f).Mix("Abrazo", t + i, toCabin ? 0.25f : 0.85f).Mix("Paralizado", t + i, Mathf.Max(chill * 0.6f, fright * 0.9f));
            Vector3 first = actors[0].Eyes;
            a.Look(toCabin ? door : first, toCabin ? 0.95f : 0.4f + 0.5f * chill).Flinch(toCabin ? 0.5f * fright * Mathf.Exp(-Mathf.Max(0f, t - VisitorAt - 0.3f) * 2f) : 0f).Feel(Mathf.Max(0.3f + 0.6f * chill, fright), 0.3f).Show(t);
        }
    }
}
