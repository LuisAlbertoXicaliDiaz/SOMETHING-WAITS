using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.World
{
    /// <summary>
    /// Las escenas con actores de la cinemática inicial (usuario, 2027-01-01: «digna de una buena historia de terror… metiendo diálogos»):
    /// el grupo llega bajo la lluvia, tres caras con su motivo, la habitación sin puerta y el ascensor que cuenta a alguien que no está.
    /// En el bosque, antes de todo, Vanesa de niña con su abuelo en la torre: el humo que se apaga y se enciende.
    /// </summary>
    public sealed partial class IntroCamera
    {
        private static readonly Vector3 RoomAt = new(300f, -60f, 0f);
        /// <summary>El balcón de la torre, por el lado que mira al valle.</summary>
        private static readonly Vector3 Lookout = new(7.02f, 10.4f, -15.9f), Smoke = new(-21.5f, 2f, 15.5f);
        /// <summary>Dónde espera el grupo en la carretera, ante la barrera.</summary>
        private static readonly Vector3 RoadStand = new(1.1f, 0f, -45.4f);

        /// <summary>El guion de esta partida; null si no hay cinemática en marcha.</summary>
        public static IReadOnlyList<FilmLine> Script { get; private set; }

        private readonly List<EscapeActor> cast = new();
        private Transform stage, smoke;
        private FilmTable room;
        private FilmCounter counter;
        private EscapeActor girl, grandfather, grown; // Vanesa, con ocho años y hoy
        private FilmLook memory; // en el bosque, solo para el recuerdo y las caras: el resto ya tiene su imagen aprobada
        private bool plainPost;
        private AntialiasingMode plainEdges;

        /// <summary>Quién está, en qué orden y qué dice cada uno. Una sola vez por cinemática.</summary>
        private void Hire()
        {
            if (stage != null) return;
            stage = new GameObject("Reparto_Intro").transform;
            bool forest = MatchMaps.InForest;
            var players = FilmCast.Players();
            for (int i = 0; i < players.Count && i < 6; i++)
            {
                var actor = FilmCast.Hire(players[i], stage, i);
                if (actor != null) cast.Add(actor);
            }
            if (forest)
            {
                smoke = FilmProps.Make("Humo", stage);
                if (smoke != null) smoke.position = Smoke;
                var child = Resources.Load<GameObject>("Cine/VanesaNina");
                if (child != null && players.Count > 0)
                {
                    girl = EscapeActor.Create(child.transform, stage, 7);
                    var carried = players[0].GetComponent<ICarriedInFilm>();
                    if (girl != null && carried != null) girl.GiveTorch(carried.Torch, false);
                    grandfather = EscapeActor.Create(players[0], stage, 8, "Guardabosques");
                    Younger(grandfather);
                    grown = EscapeActor.Create(players[0], stage, 9, "Vigia");
                }
                if (memory == null)
                {
                    var data = cam.GetUniversalAdditionalCameraData();
                    (plainPost, plainEdges) = (data.renderPostProcessing, data.antialiasing);
                    memory = new FilmLook(transform, cam);
                }
            }
            else
            {
                room = new FilmTable("Sala", stage);
                if (room.Root != null) room.Root.position = RoomAt;
                room.Lay(0);
                counter = new FilmCounter(stage);
                PlaceCounter();
            }
            var surprise = SurpriseMission.Active;
            string radio = surprise != null && surprise.IsActiveMission ? SurpriseRules.RadioOf(surprise.Kind) : string.Empty;
            Script = FilmScript.Intro(forest, cast.ConvertAll(a => a.Person), radio);
        }

        /// <summary>A la izquierda de las puertas del ascensor, pegado a la pared que haya: encima está el rótulo de Extracción.</summary>
        private void PlaceCounter()
        {
            if (counter.Root == null) return;
            Vector3 from = new(9.45f, 1.92f, 23f);
            float z = Physics.Raycast(from, Vector3.forward, out var wall, 6f, ~0, QueryTriggerInteraction.Ignore) ? wall.point.z : 25.9f;
            counter.Root.SetPositionAndRotation(new Vector3(from.x, from.y, z - 0.035f), Quaternion.LookRotation(Vector3.back));
            counter.Root.localScale = Vector3.one * 1.25f;
        }

        private void Dismiss()
        {
            if (stage != null) Destroy(stage.gameObject);
            (stage, smoke, room, counter, girl, grandfather, grown) = (null, null, null, null, null, null, null);
            cast.Clear();
            Script = null;
            PlainLook();
        }

        /// <summary>El acabado de cine del laboratorio, para el recuerdo y las caras del bosque.</summary>
        private void FilmedLook()
        {
            memory.Begin();
            var data = cam.GetUniversalAdditionalCameraData();
            (data.renderPostProcessing, data.antialiasing) = (true, AntialiasingMode.SubpixelMorphologicalAntiAliasing);
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        /// <summary>La imagen de siempre del bosque.</summary>
        private void PlainLook()
        {
            if (memory == null) return;
            memory.Off();
            var data = cam.GetUniversalAdditionalCameraData();
            (data.renderPostProcessing, data.antialiasing) = (plainPost, plainEdges);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        /// <summary>Enciende solo lo que sale en este plano.</summary>
        private void Stage(string name)
        {
            bool group = name == "superficie" || name.StartsWith("caras"), tower = name.StartsWith("recuerdo"), past = name is "recuerdo" or "recuerdo_cara";
            foreach (var a in cast) Seen(a, group);
            Seen(girl, past);
            Seen(grandfather, past);
            Seen(grown, tower && !past);
            FilmProps.Show(smoke, tower);
            if (room != null) FilmProps.Show(room.Root, name == "habitacion");
            if (counter != null) FilmProps.Show(counter.Root, name == "ascensor");

            static void Seen(EscapeActor a, bool on)
            {
                if (a != null && a.Root != null && a.Root.gameObject.activeSelf != on) a.Root.gameObject.SetActive(on);
            }
        }

        // ---------------- Laboratorio ----------------

        /// <summary>De la camioneta al portón, en fila, detrás de sus linternas.</summary>
        private void Arrive(float t)
        {
            const float speed = 1.25f;
            for (int i = 0; i < cast.Count; i++)
            {
                var a = cast[i];
                float gone = speed * t, side = i % 2 == 0 ? 0f : 0.94f;
                var turn = Quaternion.Euler(0f, 15f, 0f);
                Vector3 way = turn * Vector3.forward, from = Yard + new Vector3(-2.3f, 0.02f, -9.6f) + turn * new Vector3(side + 0.13f * (i % 3), 0f, -0.92f * i);
                a.Root.SetPositionAndRotation(from + way * gone, Quaternion.LookRotation(way));
                float sweep = Mathf.Sin(t * 0.9f + i * 1.9f);
                Vector3 beam = a.Root.position + way * 6.5f + a.Root.right * (sweep * 1.6f) + Vector3.up * (0.2f + 0.5f * Mathf.Max(0f, sweep));
                float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f + i * 0.3f, 3.4f + i * 0.3f, t)); // el número del portón
                a.Pace("AndarLinterna", gone + i * 0.47f).Look(Vector3.Lerp(beam, Yard + new Vector3(0f, 4.7f, 10.7f), up), 0.75f).Show(t).Shine(beam, cam, 1f);
            }
        }

        /// <summary>Alrededor de <paramref name="centre"/>, mirando a la puerta cerrada; el primero, en medio.</summary>
        private static Vector3 Mark(Vector3 centre, int i) => centre + i switch
        {
            0 => new Vector3(0f, 0f, 0f), 1 => new Vector3(-0.88f, 0f, -0.34f), 2 => new Vector3(0.90f, 0f, -0.30f),
            3 => new Vector3(-1.66f, 0f, -0.95f), 4 => new Vector3(1.70f, 0f, -0.90f), _ => new Vector3(0.38f, 0f, -1.35f),
        };

        /// <summary>Tres caras: lo que trae cada uno. Con menos de tres personas, las mismas desde otro lado.</summary>
        private void Faces(in Shot shot, float t, Vector3 centre, FilmLook light, ref Vector3 pos, ref Vector3 look, ref float fov)
        {
            int n = shot.Name[^1] - '1', who = n < cast.Count ? n : 0;
            // En el bosque se vuelven hacia la barrera que acaba de bajar: detrás quedan la camioneta, la verja y los pinos.
            float u = Mathf.InverseLerp(shot.Start, shot.End, t), spoken = t - shot.Start;
            bool forest = MatchMaps.InForest;
            var turn = Quaternion.Euler(0f, forest ? 188f : 0f, 0f);
            for (int i = 0; i < cast.Count; i++)
            {
                var a = cast[i];
                Vector3 place = Mark(Vector3.zero, i), at = centre + turn * place;
                if (forest) at = OnGround(at);
                a.Root.SetPositionAndRotation(at, turn * Quaternion.Euler(0f, -place.x * 9f, 0f));
                bool speaks = i == who && (n < cast.Count || n == 2);
                // Mira lo que tiene delante; antes de hablar baja los ojos y, al terminar, los vuelve a la puerta.
                Vector3 door = at + turn * new Vector3(0.25f - place.x, forest ? 1.55f : 2.6f, 5f), ground = at + turn * new Vector3(0.35f, 0.15f, 2.2f), mate = cast[who].Eyes;
                float down = speaks ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.75f, spoken)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(2.0f, 2.7f, spoken)) : 0f;
                float glance = !speaks && i != who ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1.2f, spoken)) * 0.8f : 0f;
                Vector3 gaze = Vector3.Lerp(Vector3.Lerp(door, ground, down * 0.55f), mate, glance);
                float word = speaks ? Mathf.Sin(spoken * 7.3f) * Mathf.Sin(spoken * 2.9f) * Mathf.InverseLerp(0.4f, 0.7f, spoken) * Mathf.InverseLerp(3.1f, 2.7f, spoken) : 0f;
                a.Act("Reposo", t + i * 3.1f).Mix("Alerta", t + i * 1.7f, 0.55f).Look(gaze, 0.85f).Nod(0f, word * 1.6f).Feel(speaks ? 0.35f + 0.4f * down : 0.3f, speaks ? 0.25f * down : 0f)
                    .Show(t).Shine(at + a.Root.forward * 2.4f + a.Root.right * 0.5f, cam, 1f);
            }
            if (cast.Count == 0) return;

            Vector3 eye = cast[who].Eyes;
            bool repeat = n >= cast.Count;
            Vector3 off = n switch { 0 => new Vector3(0.44f, -0.05f, 1.28f), 1 => repeat ? new Vector3(-1.45f, -0.30f, 1.55f) : new Vector3(-0.40f, 0.02f, 1.18f), _ => new Vector3(repeat ? -0.16f : 0.36f, -0.02f, 1.02f) };
            pos = eye + turn * off * Mathf.Lerp(1.10f, 0.97f, u);
            look = eye + turn * new Vector3(-off.x * 0.14f, -0.085f, 0f);
            fov = 27f;
            Color warm = forest ? new Color(1f, 0.80f, 0.56f) : new Color(1f, 0.72f, 0.42f), cold = new(0.56f, 0.72f, 1f);
            light.Key(eye + turn * new Vector3(off.x > 0f ? -1.25f : 1.25f, forest ? 0.45f : 1.15f, 1.5f), eye, warm, forest ? 10f : 15f, 62f, 6f); // en el bosque, por debajo de las alas de los sombreros
            light.Back(eye + turn * new Vector3(off.x > 0f ? 1.3f : -1.3f, 1.35f, -2.1f), eye, cold, 46f, 60f, 8f);
            light.Fill(eye + turn * new Vector3(off.x * 0.6f, -0.9f, 0.9f), cold, 0.35f, 3f);
            light.Focus(Vector3.Distance(pos, eye), 52f);
        }

        /// <summary>La habitación de debajo: una mesa, una silla y un plato. La lámpara se mece sin que haya corriente.</summary>
        private void BrickRoom(in Shot shot, float t, ref Vector3 pos, ref Vector3 look)
        {
            float u = Mathf.InverseLerp(shot.Start, shot.End, t), left = shot.End - t;
            pos = RoomAt + Vector3.Lerp(new Vector3(2.35f, 1.75f, -1.75f), new Vector3(0.62f, 1.22f, -0.86f), Mathf.SmoothStep(0f, 1f, u));
            look = RoomAt + Vector3.Lerp(new Vector3(-0.35f, 0.95f, 0f), new Vector3(-0.82f, 0.74f, 0.02f), Mathf.SmoothStep(0f, 1f, u));
            bool blink = !AccessibilityPreferences.ReduceFlicker && left is > 0.75f and < 0.87f;
            room.Pull(0f, 0f);
            room.Lamp(t, 3.2f, left < 0.34f ? 0f : blink ? 0.12f : 1f);
            film.Focus(Vector3.Distance(pos, RoomAt + new Vector3(-0.75f, 0.8f, 0f)), 40f);
        }

        /// <summary>Segundo del plano del ascensor en que la cifra pasa de 0 a 1.</summary>
        public const float CountsSomeone = 1.9f;

        // ---------------- Bosque: el recuerdo ----------------

        /// <summary>Hace doce años aún no era cano (usuario, 2027-01-01): pelo, barba y cejas oscuros, solo en el recuerdo. Los pinta abuelo_joven.py.</summary>
        private static void Younger(EscapeActor old)
        {
            if (old == null || old.Root == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in old.Root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string part = mats[i] == null ? null : mats[i].name.StartsWith("M_Guardabosques_Cabeza") ? "Cabeza" : mats[i].name.StartsWith("M_Guardabosques_Pelo") ? "Pelo" : null;
                    var paint = part != null ? Resources.Load<Texture2D>("Cine/Abuelo_Joven_" + part) : null;
                    if (paint == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetTexture("_BaseMap", paint);
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        /// <summary>Cuánto hay de recuerdo en la imagen: 0, hoy; 1, hace doce años. Entre medias, la vista se va y vuelve.</summary>
        public static float Past(float t)
        {
            float from = ShotNamed("recuerdo").Start, to = ShotNamed("recuerdo_vuelta").Start;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from - 1.1f, from, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(to, to + 0.8f, t));
        }

        /// <summary>El paso de un tiempo a otro (0–1, máximo justo en el corte): IntroHud lo llena de luz y cuenta los años.</summary>
        public static float Crossing(float t)
        {
            float from = ShotNamed("recuerdo").Start, to = ShotNamed("recuerdo_vuelta").Start;
            return Mathf.Max(Around(from, 1.5f, 1.1f), Around(to, 0.55f, 0.7f));

            float Around(float at, float before, float after) => t < at ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(at - before, at, t)) : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(at, at + after, t));
        }

        private void Remember(in Shot shot, float t, ref Vector3 pos, ref Vector3 look, ref float fov)
        {
            if (girl == null || grandfather == null || grown == null) return;
            bool close = shot.Name.EndsWith("_cara") || shot.Name == "recuerdo_vuelta", past = shot.Name is "recuerdo" or "recuerdo_cara";
            float u = Mathf.InverseLerp(shot.Start, shot.End, t), into = t - shot.Start;
            var west = Quaternion.Euler(0f, -84f, 0f);
            // La seña: al otro lado del valle el fuego se apaga y se enciende. De niña le contestó con la linterna, y el fuego le respondió a ella.
            float far = shot.Name switch
            {
                "recuerdo_hoy" => Beats(into, 1.0f, 2.1f, 3.2f), "recuerdo_hoy_cara" => Beats(into, 0.5f, 1.3f, 2.1f), "recuerdo" => Beats(into, 0.9f, 1.9f, 2.9f),
                "recuerdo_cara" => Beats(into, 5.3f, 6.0f, 6.7f), _ => Beats(into, 1.0f, 1.9f, 2.8f),
            };
            float hers = shot.Name == "recuerdo_cara" ? Beats(into, 1.3f, 2.0f, 2.7f) : 0f;
            memory.Old(Past(t));

            EscapeActor her = past ? girl : grown;
            Vector3 stand = Lookout + (close && past ? new Vector3(0.24f, 0f, 0f) : close ? new Vector3(0.10f, 0f, 0f) : Vector3.zero), valley = close ? Lookout + west * new Vector3(0f, -1.5f, 40f) : Smoke + Vector3.up * 9f;
            her.Root.SetPositionAndRotation(stand, close ? west : Quaternion.Euler(0f, -60f, 0f));
            Vector3 his = Vector3.zero;
            if (past)
            {
                // El abuelo tarda en entender por qué la niña ha levantado la linterna; cuando el fuego contesta, ya no la mira a ella.
                float stops = close ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 3.1f, into)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.0f, 2.7f, into)) * 0.8f, answered = close ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.35f, 5.9f, into)) : 0f;
                grandfather.Root.SetPositionAndRotation(Lookout + new Vector3(0.34f, 0f, 1.02f), Quaternion.Euler(0f, -96f, 0f));
                grandfather.Act("Reposo", t + 5f).Mix("Alerta", t, 0.2f + 0.35f * answered).Mix("Paralizado", t, 0.5f * answered).Look(Vector3.Lerp(valley, girl.Eyes, stops * (1f - answered)), 0.95f).Feel(0.25f + 0.3f * stops + 0.4f * answered).Show(t);
                his = grandfather.Eyes;
                float points = close ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1.2f, into)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(3.4f, 4.3f, into)), scolded = close ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.2f, 3.7f, into)) * (1f - answered) : 0f;
                girl.Act("Reposo", t).Mix("Alerta", t, close ? 0.75f : 0.2f).Mix("Senalar", t, points).Look(Vector3.Lerp(valley, his, 0.5f * scolded), 1f).Feel(0.15f + 0.45f * answered).Show(t);
                if (close && into < 4.6f) girl.Shine(valley, cam, hers);
                else girl.HideTorch();
            }
            else
            {
                float knows = shot.Name == "recuerdo_vuelta" ? 1f : 0f;
                grown.Act("Reposo", t).Mix("Alerta", t, 0.35f + 0.3f * knows).Look(valley, 0.95f).Feel(0.35f + 0.25f * knows, 0.15f).Show(t);
            }

            Color lamp = new(1f, 0.66f, 0.34f), moon = new(0.52f, 0.68f, 1f), fire = new(1f, 0.46f, 0.18f);
            if (!close)
            {
                // Hoy y entonces, la misma esquina del balcón y el mismo movimiento de cámara: solo cambia quién está en la baranda.
                memory.Fill(Smoke + new Vector3(0f, 7f, 0f), fire, 900f * far, 30f);
                pos = Lookout + Vector3.Lerp(new Vector3(0.74f, 1.62f, -3.15f), new Vector3(0.66f, 1.50f, -2.45f), Mathf.SmoothStep(0f, 1f, u));
                look = Lookout + Vector3.Lerp(new Vector3(-1.5f, 1.35f, 1.6f), new Vector3(-1.25f, 1.25f, 1.4f), u);
                fov = 46f;
                memory.Key(Lookout + new Vector3(0.85f, 1.95f, -0.9f), Lookout + new Vector3(0f, 0.9f, 0.4f), past ? lamp : new Color(0.72f, 0.82f, 1f), past ? 15f : 5f, 92f, 7f); // de niña había una lámpara encendida
                memory.Back(Lookout + new Vector3(-4f, 4.2f, 3.5f), Lookout + new Vector3(0.1f, 1f, 0.5f), moon, 60f, 50f, 12f);
                memory.Focus(Mathf.Lerp(3.0f, 0.35f, Crossing(t)), 34f);
                return;
            }
            Vector3 eye = her.Eyes;
            float rack = past ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 3.1f, into)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.5f, 7.1f, into))) : 0f;
            pos = eye + Vector3.Lerp(new Vector3(-1.06f, past ? 0.24f : 0.05f, -0.52f), new Vector3(-0.90f, past ? 0.20f : 0.02f, -0.44f), u); // asomada por encima de la baranda
            look = past ? Vector3.Lerp(eye, his, Mathf.Lerp(0.16f, 0.46f, rack)) + Vector3.down * (0.05f * (1f - rack)) : eye + new Vector3(0f, -0.055f, 0.10f);
            fov = Mathf.Lerp(40f, 34f, Mathf.InverseLerp(0.6f, 1f, u));
            // El fuego de lejos se les enciende en la cara: se ve sin enseñarlo.
            memory.Key(eye + (past ? new Vector3(-1.75f, 0.35f, 0.15f) : new Vector3(-1.35f, 0.55f, 0.75f)), past ? Vector3.Lerp(eye, his, 0.4f) : eye, past ? lamp : new Color(0.80f, 0.88f, 1f), past ? 7.0f : 3.0f, past ? 84f : 46f, 6f);
            memory.Fill(eye + new Vector3(-1.1f, -0.1f, 0.55f), fire, 2.6f * far, 3.4f);
            memory.Back(eye + new Vector3(0.5f, 1.2f, -2.3f), eye, moon, 22f, 60f, 7f);
            memory.Focus(Mathf.Lerp(Mathf.Lerp(Vector3.Distance(pos, eye), past ? Vector3.Distance(pos, his) : 1f, rack), 0.30f, Crossing(t)), 50f);
        }

        /// <summary>Tres veces encendida: 1 mientras luce, 0 mientras no.</summary>
        private static float Beats(float t, float a, float b, float c)
        {
            float k = 0f;
            foreach (float at in new[] { a, b, c }) k = Mathf.Max(k, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(at, at + 0.12f, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(at + 0.5f, at + 0.66f, t)));
            return k;
        }

        private static Vector3 OnGround(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out var ground, 5f, ~0, QueryTriggerInteraction.Ignore)) at.y = ground.point.y;
            return at;
        }
    }
}
