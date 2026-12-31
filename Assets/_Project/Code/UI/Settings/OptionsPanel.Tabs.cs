using System;
using SomethingWaits.Players;
using SomethingWaits.Voice;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    internal static partial class OptionsPanel
    {
        private static readonly string[] QualityLabels = { "Muy bajo", "Bajo", "Medio", "Alto", "Personalizado" };
        private static readonly string[] TextureLabels = { "Bajas", "Medias", "Altas" };
        private static readonly string[] AntiAliasingLabels = { "No", "FXAA", "SMAA" };
        private static readonly string[] EffectsLabels = { "Bajos", "Medios", "Altos" };
        private static readonly string[] WindowLabels = { "Completa sin bordes", "Completa", "Ventana" };
        private static readonly string[] TextSizeLabels = { "Normal", "Grande", "Muy grande" };

        private static readonly Func<float, string> Percent = v => $"{v * 100f:0} %", Signed = v => $"{v:+0.0;-0.0;0.0}", Degrees = v => $"{v:0}°",
            Times = v => $"{v:0.0}×", Turn = v => $"{v:0}°/s", Plain = v => $"{v:0.00}", Curve = v => $"{v:0.0}";

        // ---------------- Gráficos ----------------

        private static void Graphics(Rows row)
        {
            row.Section("Calidad", OptionIcons.Gem);
            int level = (int)GraphicsPreferences.Level;
            int next = row.Step("Calidad general", i => QualityLabels[i], level, (int)GraphicsLevel.Custom, (int)GraphicsPreferences.ForThisComputer,
                "Cambia de una vez la nitidez, las sombras, las texturas, los bordes y los efectos. Si el juego va a tirones, baja a Bajo o Muy bajo.", new Extra { Cost = 3 });
            var factory = GraphicsPreferences.Defaults;
            if (next != level) GraphicsPreferences.Level = (GraphicsLevel)next;
            GraphicsPreferences.RenderScale = row.Slider("Nitidez", GraphicsPreferences.RenderScale, 0.5f, 1f, factory.Scale, Percent,
                "Resolución a la que se dibuja la escena. Es lo que más fluidez da al bajarla, a cambio de una imagen más blanda.", new Extra { Cost = 3 });
            GraphicsPreferences.Shadows = row.Step("Sombras", TextureLabels, GraphicsPreferences.Shadows, factory.Shadows,
                "Definición de las sombras que dejan las linternas y las lámparas.", new Extra { Cost = 2 });
            GraphicsPreferences.Textures = row.Step("Texturas", TextureLabels, GraphicsPreferences.Textures, factory.Textures,
                "Detalle de paredes, suelos y criaturas. Bájalo si tu gráfica tiene poca memoria.", new Extra { Cost = 1 });
            GraphicsPreferences.Antialiasing = row.Step("Bordes suaves", AntiAliasingLabels, GraphicsPreferences.Antialiasing, factory.Antialiasing,
                "Quita los dientes de sierra. FXAA es ligero; SMAA se ve más limpio.", new Extra { Cost = 1 });
            GraphicsPreferences.Effects = row.Step("Efectos", EffectsLabels, GraphicsPreferences.Effects, factory.Effects,
                "Rincones sombreados, polvo en el aire y cuántas lámparas dan sombra. En Bajos el juego va mucho más fluido.", new Extra { Cost = 3 });

            row.Section("Imagen", OptionIcons.Sun);
            GraphicsPreferences.Brightness = row.Slider("Brillo", GraphicsPreferences.Brightness, -1f, 1.5f, 0f, Signed,
                "Aclara u oscurece toda la imagen. El laboratorio está pensado para verse oscuro.");
            GraphicsPreferences.ShadowLight = row.Slider("Luz en las sombras", GraphicsPreferences.ShadowLight, -0.3f, 0.5f, 0f, Percent,
                "Aclara solo lo más oscuro, sin quemar las luces. Súbelo si tu pantalla no distingue los rincones.");
            GraphicsPreferences.ColorIntensity = row.Slider("Intensidad del color", GraphicsPreferences.ColorIntensity, 0f, 1.6f, 1f, Percent,
                "Al mínimo, el laboratorio se ve en blanco y negro.", new Extra { Icon = OptionIcons.Palette, Preview = ColorPreview });
            GraphicsPreferences.Bloom = row.Toggle("Resplandor de las luces", GraphicsPreferences.Bloom, true,
                "El halo alrededor de lámparas y linternas. Con Efectos en Bajos no se dibuja.");
            GraphicsPreferences.Vignette = row.Toggle("Bordes oscurecidos", GraphicsPreferences.Vignette, true,
                "Oscurece las esquinas de la imagen, como el objetivo de una cámara.");
            GraphicsPreferences.Grain = row.Toggle("Grano de película", GraphicsPreferences.Grain, true,
                "Textura fina de cinta antigua. Solo se dibuja con Efectos en Altos.");
            PlayerPreferences.FieldOfView = Mathf.Round(row.Slider("Campo de visión", PlayerPreferences.FieldOfView, 55f, 95f, PlayerPreferences.DefaultFov, Degrees,
                "Cuánto abarca tu vista. Si te mareas, prueba a subirlo.", new Extra { Icon = OptionIcons.Eye }));

            row.Section("Pantalla", OptionIcons.Screen);
            Display(row);
            GraphicsPreferences.VSync = row.Toggle("Sincronización vertical", GraphicsPreferences.VSync, true,
                "Evita que la imagen se corte al girar deprisa. A cambio, limita los fotogramas a los de tu monitor. Sin límite propio, se suelta sola si el equipo no llega.");
            GraphicsPreferences.FrameLimit = row.Step("Límite de fotogramas", i => GraphicsPreferences.FrameLimits[i] == 0 ? "Sin límite" : $"{GraphicsPreferences.FrameLimits[i]} fps",
                GraphicsPreferences.FrameLimit, GraphicsPreferences.FrameLimits.Length, 0, "Tope por segundo. Ponerlo reduce el calor y el ruido del ordenador.", new Extra { Icon = OptionIcons.Gauge });
            GraphicsPreferences.ShowFps = row.Toggle("Mostrar fotogramas", GraphicsPreferences.ShowFps, false,
                "Un contador pequeño en la esquina superior derecha.", new Extra { Icon = OptionIcons.Gauge });

            row.Section("Durante la partida", OptionIcons.Aim);
            GraphicsPreferences.Crosshair = row.Step("Punto de mira", Crosshair.Names, GraphicsPreferences.Crosshair, 0,
                "Se vuelve ámbar cuando puedes usar lo que tienes delante.", new Extra { Preview = CrosshairPreview });
            GraphicsPreferences.HudOpacity = row.Slider("Visibilidad de los paneles", GraphicsPreferences.HudOpacity, 0.3f, 1f, HudSkin.DefaultCornerRest, Percent,
                "Cuánto se ven la linterna y tu habilidad mientras nada cambia en ellas.", new Extra { Preview = PanelPreview });
            GraphicsPreferences.ShowAbilityCard = row.Toggle("Ficha de tu habilidad", GraphicsPreferences.ShowAbilityCard, true,
                "Explica encima de la linterna qué hace tu habilidad. En la partida se muestra y se oculta con su botón.");

            row.Section("Accesibilidad", OptionIcons.Person);
            AccessibilityPreferences.TextSize = (TextSizeOption)row.Step("Tamaño del texto", TextSizeLabels, (int)AccessibilityPreferences.TextSize, 0,
                "Agranda los textos de los menús, los avisos y las notas.", new Extra { Icon = OptionIcons.Letter });
            GraphicsPreferences.ColorFilter = row.Step("Ayuda para daltonismo", ColorVision.Names, GraphicsPreferences.ColorFilter, 0,
                "Separa los colores que se confunden: las tarjetas de acceso y las luces de aviso, por ejemplo.", new Extra { Icon = OptionIcons.Palette, Preview = ColorPreview });
            AccessibilityPreferences.ReduceCameraMotion = row.Toggle("Reducir movimiento", AccessibilityPreferences.ReduceCameraMotion, false,
                "Quita el vaivén al andar, las inclinaciones y las sacudidas de los sustos.");
            AccessibilityPreferences.ReduceFlicker = row.Toggle("Reducir parpadeos", AccessibilityPreferences.ReduceFlicker, false,
                "Cambia los destellos rápidos de luces y sustos por variaciones lentas.");

            row.Space(16f);
            if (!row.Link("Restablecer gráficos", "Devuelve los ajustes de esta pestaña a como venían. No cambia la resolución.")) return;
            GraphicsPreferences.ResetToDefaults();
            PlayerPreferences.FieldOfView = PlayerPreferences.DefaultFov;
            AccessibilityPreferences.TextSize = TextSizeOption.Normal;
            AccessibilityPreferences.ReduceCameraMotion = false;
            AccessibilityPreferences.ReduceFlicker = false;
        }

        private static void Display(Rows row)
        {
            if (Application.isEditor)
            {
                row.Info("Resolución y ventana", "Las fija la vista Game", "Dentro de Unity manda la vista Game. En el juego compilado se eligen aquí.");
                return;
            }
            var sizes = GraphicsPreferences.Resolutions;
            if (sizes.Length == 0) return;
            if (resolution < 0 || resolution >= sizes.Length)
            {
                resolution = Array.FindIndex(sizes, s => s.x == Screen.width && s.y == Screen.height);
                if (resolution < 0) resolution = sizes.Length - 1;
            }
            if (window < 0) window = Screen.fullScreenMode == FullScreenMode.Windowed ? 2 : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 1 : 0;

            // Un paso por pulsación: mantener la dirección no encadena cambios de resolución.
            int r = row.Step("Resolución", i => $"{sizes[i].x} × {sizes[i].y}", resolution, sizes.Length, -1,
                "Tamaño de la imagen. Tienes 15 segundos para confirmarla; si no, vuelve sola a la anterior.", new Extra { OncePerPress = true, Cost = 3 });
            int m = row.Step("Modo de pantalla", i => WindowLabels[i], window, WindowLabels.Length, -1,
                "Sin bordes deja cambiar rápido a otra ventana. Completa reserva la pantalla para el juego.", new Extra { OncePerPress = true });
            if (r == resolution && m == window) return;

            displayConfirm.Begin(Screen.width, Screen.height, Screen.fullScreenMode, resolution, window);
            confirmFocus = 0;
            resolution = r;
            window = m;
            Screen.SetResolution(sizes[r].x, sizes[r].y, ModeFromIndex(m));
        }

        // ---------------- Muestras de la ficha ----------------

        private static void CrosshairPreview(Rect r, float alpha)
        {
            HudSkin.FadeCenterRect(r, new Color(0.10f, 0.12f, 0.13f, 0.85f * alpha));
            Crosshair.Draw(r.x + r.width * 0.33f, r.center.y, GraphicsPreferences.Crosshair, false, alpha);
            Crosshair.Draw(r.x + r.width * 0.67f, r.center.y, GraphicsPreferences.Crosshair, true, alpha);
        }

        private static void PanelPreview(Rect r, float alpha)
        {
            HudSkin.FadeCenterRect(r, new Color(0.30f, 0.33f, 0.33f, 0.60f * alpha));
            float a = GraphicsPreferences.HudOpacity * alpha, s = HudSkin.S(34f);
            var area = new Rect(r.center.x - HudSkin.S(96f), r.center.y - HudSkin.S(24f), HudSkin.S(192f), HudSkin.S(48f));
            HudSkin.CornerShade(area, a);
            InputPromptIcons.DrawTexture(new Rect(area.x, area.center.y - s * 0.5f, s, s), ProceduralUiIcons.TorchOn, Fade(HudSkin.Accent, a));
            Fit(new Rect(area.x + s + HudSkin.S(12f), area.y, area.width - s, area.height), "Encendida 81 %", 15f, Fade(HudSkin.Text, a), TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
        }

        private static readonly Color[] Swatches =
        {
            new(0.80f, 0.14f, 0.12f), new(0.95f, 0.76f, 0.10f), new(0.14f, 0.62f, 0.27f), new(0.15f, 0.36f, 0.88f), new(0.89f, 0.66f, 0.32f),
        };

        /// <summary>Las cuatro tarjetas y el ámbar de las luces, como se verán en la partida.</summary>
        private static void ColorPreview(Rect r, float alpha)
        {
            var rows = ColorVision.Matrix(GraphicsPreferences.ColorFilter, GraphicsPreferences.ColorIntensity);
            float gap = HudSkin.S(8f), w = (r.width - gap * (Swatches.Length - 1)) / Swatches.Length, h = Mathf.Min(r.height * 0.62f, w * 1.3f);
            for (int i = 0; i < Swatches.Length; i++)
            {
                var c = ColorVision.Apply(rows, Swatches[i].linear).gamma;
                c.a = alpha;
                var at = new Rect(r.x + i * (w + gap), r.center.y - h * 0.5f, w, h);
                GUI.DrawTexture(at, HudSkin.White, ScaleMode.StretchToFill, true, 0f, c, 0f, HudSkin.S(5f));
                HudSkin.Rect(new Rect(at.x + w * 0.18f, at.y + h * 0.20f, w * 0.64f, h * 0.16f), new Color(0f, 0f, 0f, 0.38f * alpha));
            }
        }

        // ---------------- Sonido ----------------

        private static void Sound(Rows row)
        {
            row.Section("Volumen", OptionIcons.Speaker);
            float before = PlayerPreferences.Volume;
            PlayerPreferences.Volume = row.Slider("General", before, 0f, 1f, 1f, Percent, "Sube o baja todo a la vez.");
            if (!Mathf.Approximately(before, PlayerPreferences.Volume)) QueueSample(scare: false);
            AudioMix.Music = row.Slider("Música", AudioMix.Music, 0f, 1f, AudioMix.DefaultMusic, Percent,
                "La melodía del menú y las cuerdas que crecen cuando algo se acerca. Bajarla te quita un aviso.", new Extra { Icon = OptionIcons.Note });
            AudioMix.Ambience = row.Slider("Ambiente", AudioMix.Ambience, 0f, 1f, 1f, Percent,
                "El zumbido del laboratorio, el aire y los ruidos lejanos. No delatan nada: puedes bajarlos sin perder pistas.", new Extra { Icon = OptionIcons.Wind });
            before = AudioMix.Effects;
            AudioMix.Effects = row.Slider("Efectos", before, 0f, 1f, 1f, Percent,
                "Pasos, puertas, máquinas y criaturas. Es lo que te dice dónde está el peligro. Suena una muestra al soltarlo.");
            if (!Mathf.Approximately(before, AudioMix.Effects)) QueueSample(scare: false);
            before = AudioMix.Scares;
            AudioMix.Scares = row.Slider("Sustos", before, 0.2f, 1f, 1f, Percent,
                "El golpe y el grito cuando te atrapan. Bájalo si juegas de noche o con auriculares. Suena una muestra al soltarlo.", new Extra { Icon = OptionIcons.Jaws });
            if (!Mathf.Approximately(before, AudioMix.Scares)) QueueSample(scare: true);

            Voice(row);

            row.Section("Escucha", OptionIcons.Headphones);
            AudioMix.PlayInBackground = row.Toggle("Sonar en segundo plano", AudioMix.PlayInBackground, true,
                "Sigue sonando al cambiar a otra ventana. Si lo quitas, el juego calla hasta que vuelvas.");
            AccessibilityPreferences.SoundSubtitles = row.Toggle("Subtítulos de sonidos", AccessibilityPreferences.SoundSubtitles, false,
                "Escribe qué suena cerca y hacia qué lado: puertas, máquinas, alarmas y tu propio corazón.", new Extra { Icon = OptionIcons.Person });
            row.Info("Mejor con auriculares", "Recomendado", "Con auriculares sabes por qué lado viene cada ruido. En este juego eso salva vidas.");
            row.Info("Sustos repentinos", "Aviso", "El juego tiene golpes de sonido fuertes. Su volumen se baja arriba, en Sustos.");

            row.Space(16f);
            if (!row.Link("Restablecer sonido", "Devuelve los ajustes de esta pestaña a como venían.")) return;
            PlayerPreferences.Volume = AudioMix.Ambience = AudioMix.Effects = AudioMix.Scares = AudioMix.Voice = 1f;
            AudioMix.Music = AudioMix.DefaultMusic;
            AudioMix.PlayInBackground = true;
            AccessibilityPreferences.SoundSubtitles = false;
            VoicePreferences.OpenMicrophone = false;
            VoicePreferences.Microphone = string.Empty;
            VoicePreferences.Filter = VoicePreferences.DefaultFilter;
        }

        private static readonly string[] FilterLabels = { "Apagado", "Normal", "Fuerte" };
        private static readonly string[] TalkLabels = { "Mantener una tecla", "Micrófono abierto" };
        private static readonly System.Collections.Generic.List<string> microphones = new();
        private static float microphonesAt = -1f;

        private static void Voice(Rows row)
        {
            row.Section("Voz del equipo", OptionIcons.Microphone);
            AudioMix.Voice = row.Slider("Voces", AudioMix.Voice, 0f, AudioMix.MostVoice, 1f, Percent,
                "Volumen de tus compañeros. Bajar los efectos no las baja. Se oyen menos cuanto más lejos y tras una pared.");
            VoicePreferences.Filter = row.Step("Filtro de ruido", FilterLabels, VoicePreferences.Filter, VoicePreferences.DefaultFilter,
                "Quita a la gente y los ruidos que se cuelan por los micrófonos de tus compañeros. Fuerte puede cortar a quien susurra.");
            VoicePreferences.OpenMicrophone = row.Step("Hablar", TalkLabels, VoicePreferences.OpenMicrophone ? 1 : 0, 0,
                "Mantén la tecla o el botón de hablar, o deja el micrófono abierto todo el rato. Abierto y con altavoces, tus compañeros pueden oírse a sí mismos.") == 1;

            if (Time.unscaledTime >= microphonesAt) // enchufar uno lo añade sin salir de aquí
            {
                microphonesAt = Time.unscaledTime + 2f;
                VoiceChat.ListMicrophones(microphones);
            }
            int chosen = microphones.IndexOf(VoicePreferences.Microphone) + 1;
            int next = row.Step("Micrófono", i => i == 0 ? "El de Windows" : microphones[i - 1], chosen, microphones.Count + 1, 0,
                microphones.Count == 0 ? "No hay ninguno conectado. Puedes jugar y oír a los demás igualmente." : "El que oyen tus compañeros. Si se desenchufa, se usa el de Windows.");
            if (next != chosen) VoicePreferences.Microphone = next == 0 ? string.Empty : microphones[next - 1];
            row.Info("Estado de la voz", VoiceChat.StateText, "La voz funciona en las salas con código. Pasa por los servidores de Epic y el juego no la graba. Las criaturas no la oyen.");
            row.Info("Tu micrófono", VoiceChat.MicrophoneText, "Habla y míralo: debe decir que te oyen. Si dice que no capta nada, elige arriba otro micrófono.");
            foreach (var other in VoiceChat.Others)
            {
                row.Info($"Oyes a {HudNames.Of(other)}", VoiceChat.HearingText(other), "A qué distancia está y con qué volumen te llega. Cerca, 100 %; a partir de 35 m, nada. Provisional: para comprobar la voz.");
                bool muted = VoiceChat.IsMuted(other);
                if (row.Toggle($"Silenciar a {HudNames.Of(other)}", muted, false, "Solo dejas de oírlo tú, hasta que cierres el juego. Esa persona te sigue oyendo.") != muted) VoiceChat.SetMuted(other, !muted);
            }
        }

        private static AudioSource sample;
        private static float sampleAt;
        private static bool sampleScare;

        /// <summary>Al dejar de mover el volumen suena una muestra: en el menú no hay otra forma de juzgarlo.</summary>
        private static void QueueSample(bool scare)
        {
            sampleAt = Time.unscaledTime + 0.35f;
            sampleScare = scare;
        }

        private static void PlayDueSample()
        {
            if (sampleAt <= 0f || Time.unscaledTime < sampleAt || GUIUtility.hotControl != 0) return;
            sampleAt = 0f;
            if (sample == null)
            {
                var go = new GameObject("Muestra de volumen") { hideFlags = HideFlags.DontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                sample = go.AddComponent<AudioSource>();
                sample.playOnAwake = false;
                sample.spatialBlend = 0f;
            }
            sample.Stop();
            sample.clip = SoundFiles.Get(sampleScare ? "golpe_caza" : "lata_1");
            sample.ignoreListenerVolume = sampleScare; // como el grito de la captura
            sample.volume = sampleScare ? AudioMix.ScareGain : 0.8f;
            if (sample.clip != null) sample.Play();
        }

        // ---------------- Controles ----------------

        private static void Controls(Rows row)
        {
            bool keyboard = (InputPromptIcons.PreviewDevice ?? ControlInput.LastDevice) == ControlInput.DeviceKind.KeyboardMouse;

            row.Section("Ratón", OptionIcons.Mouse);
            PlayerPreferences.LookMultiplier = row.Slider("Sensibilidad", PlayerPreferences.LookMultiplier, 0.2f, 3f, 1f, Times,
                "Cuánto gira la vista al mover el ratón.");
            PlayerPreferences.LookVertical = row.Slider("Sensibilidad vertical", PlayerPreferences.LookVertical, 0.4f, 1.6f, 1f, Percent,
                "Mirar arriba y abajo, comparado con girar a los lados.");
            PlayerPreferences.InvertMouseY = row.Toggle("Invertir arriba y abajo", PlayerPreferences.InvertMouseY, false,
                "Al empujar el ratón hacia delante, miras hacia abajo.");

            row.Section("Apuntar y moverse", OptionIcons.Aim);
            PlayerPreferences.AimLook = row.Slider("Sensibilidad al apuntar", PlayerPreferences.AimLook, 0.2f, 1f, 1f, Percent,
                "Frena la vista mientras apuntas con el lanzadardos. Sirve para el ratón y para el mando.");
            PlayerPreferences.SprintToggle = row.Toggle("Correr con un toque", PlayerPreferences.SprintToggle, false,
                "Una pulsación empieza a correr y otra lo deja; también al pararte. Con el mando ya funciona así.");
            PlayerPreferences.CrouchToggle = row.Toggle("Agacharse con un toque", PlayerPreferences.CrouchToggle, false,
                "Una pulsación te agacha y otra te levanta. Echar a correr también te levanta.");

            row.Section("Mando", OptionIcons.Pad);
            GamepadLayouts.Current = row.Step("Distribución", i => GamepadLayouts.All[i].Name, GamepadLayouts.Current, GamepadLayouts.All.Length, 0,
                GamepadLayouts.All[GamepadLayouts.Current].Description);
            PlayerPreferences.StickLookSensitivity = row.Slider("Velocidad de giro", PlayerPreferences.StickLookSensitivity, 60f, 360f, 180f, Turn,
                "Lo más deprisa que gira la vista con el stick a fondo.");
            PlayerPreferences.StickDeadzone = row.Slider("Zona muerta", PlayerPreferences.StickDeadzone, 0.05f, 0.4f, 0.18f, Plain,
                "Cuánto hay que mover el stick para que cuente. Súbela si la vista se mueve sola.");
            PlayerPreferences.StickCurve = row.Slider("Curva del stick", PlayerPreferences.StickCurve, 1f, 2.5f, 1.5f, Curve,
                "Más alta: más precisión con movimientos pequeños.");
            PlayerPreferences.InvertY = row.Toggle("Invertir arriba y abajo", PlayerPreferences.InvertY, false,
                "Al empujar el stick hacia delante, miras hacia abajo.");

            row.Section(keyboard ? "Teclas" : "Botones", keyboard ? OptionIcons.Keyboard : OptionIcons.Pad);
            if (keyboard)
            {
                row.Binding("Avanzar", "Caminar hacia delante. La flecha arriba también sirve.", KeyboardBindings.Forward);
                row.Binding("Retroceder", "Caminar hacia atrás. La flecha abajo también sirve.", KeyboardBindings.Back);
                row.Binding("Ir a la izquierda", "Caminar de lado. La flecha izquierda también sirve.", KeyboardBindings.Left);
                row.Binding("Ir a la derecha", "Caminar de lado. La flecha derecha también sirve.", KeyboardBindings.Right);
            }
            else row.Binding("Moverse", "Camina por el laboratorio.", "Move");
            row.Binding("Mirar", "Gira la vista.", "Look");
            row.Binding("Correr", "Más rápido, más ruido y menos aliento.", "Sprint");
            row.Binding("Agacharse", "Tus pasos suenan mucho menos.", "Crouch");
            row.Binding("Saltar", keyboard ? "Gasta algo de aliento, y al caer se te oye más que corriendo." : "El mismo botón de usar, cuando no tienes nada que usar delante. Al caer se te oye.", keyboard ? "Jump" : "Interact");
            row.Binding("Usar y recoger", "Puertas, objetos, consolas, escondites y compañeros caídos.", "Interact");
            row.Binding("Linterna", "Enciéndela o apágala. Dentro de un escondite puede delatarte.", "Flashlight");
            row.Binding("Cambiar batería", "Gasta una batería de repuesto.", "Battery");
            row.Binding("Usar el objeto", "Usa lo que llevas en la mano; con el lanzadardos, dispara.", "UseSelected");
            row.Binding("Apuntar", "Levanta el lanzadardos. Tus compañeros también lo ven.", "Aim");
            row.Binding("Cambiar de objeto", "Pasa al hueco anterior o al siguiente.", "Previous", "Next");
            if (keyboard) row.Binding("Elegir hueco", "Saca directamente lo que hay en ese hueco.", "Select1", "Select2", "Select3", "Select4");
            row.Binding("Soltar", "Deja en el suelo lo que llevas en la mano.", "Drop");
            row.Binding("Habilidad", "La habilidad de tu personaje.", "Ability");
            row.Binding("Ficha de la habilidad", "Muestra u oculta en pantalla qué hace tu habilidad.", "AbilityInfo");
            row.Binding("Hablar", "Mantén para que te oigan los que estén cerca. Con el mando, en los menús es Y (△ en PlayStation).", "Talk");
            row.Binding("Frases rápidas", "Mantén, apunta a una frase y suelta. La lee todo el equipo, sin micrófono, y las criaturas no se enteran.", "Phrases");
            row.Binding("Pausa", "Abre este menú. La partida sigue en marcha.", "Pause");

            row.Space(16f);
            if (!row.Link("Restablecer controles", "Devuelve las teclas, la distribución del mando y los ajustes de esta pestaña a como venían.")) return;
            PlayerPreferences.LookMultiplier = PlayerPreferences.LookVertical = PlayerPreferences.AimLook = 1f;
            PlayerPreferences.StickLookSensitivity = 180f;
            PlayerPreferences.StickDeadzone = 0.18f;
            PlayerPreferences.StickCurve = 1.5f;
            PlayerPreferences.InvertMouseY = PlayerPreferences.InvertY = PlayerPreferences.CrouchToggle = PlayerPreferences.SprintToggle = false;
            GamepadLayouts.Current = 0;
            KeyboardBindings.ResetToDefaults();
        }

        private static void Listen(string action)
        {
            listening = action;
            listenFrame = Time.frameCount;
            noticeUntil = 0f;
        }

        private static void ReadNewKey()
        {
            navFrame = Time.frameCount;
            if (Time.frameCount <= listenFrame) return; // la pulsación que lo abrió no cuenta
            string path = KeyboardBindings.PressedThisFrame();
            if (path == null || path == "<Keyboard>/escape") return; // Esc lo cancela el menú
            ControlInput.BlockGameplayThisFrame();
            submitFrame = Time.frameCount;
            string key = KeyboardBindings.NameOf(path);
            if (!KeyboardBindings.Set(listening, path, out string swapped))
            {
                Say($"{key} ya tiene un uso fijo. Elige otra tecla.");
                return;
            }
            if (swapped != null) Say($"{key} estaba ocupada: se han intercambiado las dos teclas.");
            listening = null;
        }

        private static void Say(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + 5f;
        }

        // ---------------- Créditos ----------------

        private static void Credits(Rows row)
        {
            for (int g = 0; g < GameCredits.Groups.Length; g++)
            {
                var (title, entries) = GameCredits.Groups[g];
                row.Section(title, g == 0 ? OptionIcons.Quill : g == 1 ? OptionIcons.Speaker : g == 2 ? OptionIcons.Letter : OptionIcons.Cube);
                foreach (var e in entries) row.Credit(e);
            }
            row.Space(16f);
            row.Info("Gracias por jugar", "Algo te espera", "Y gracias a quienes comparten su trabajo para que otros hagan juegos.");
        }
    }
}
