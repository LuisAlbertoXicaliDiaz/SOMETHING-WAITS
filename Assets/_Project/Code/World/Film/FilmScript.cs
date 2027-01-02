using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Una frase de una cinemática. Se lee en pantalla: no hay voces grabadas.</summary>
    public readonly struct FilmLine
    {
        public readonly float At, Until;
        /// <summary>0–7, el personaje (orden de PlayerLook); 8, Vanesa de niña; negativos, ver <see cref="FilmScript"/>.</summary>
        public readonly int Who;
        public readonly string Text;
        public FilmLine(float at, float until, int who, string text) => (At, Until, Who, Text) = (at, until, who, text);
    }

    /// <summary>
    /// El guion de las cuatro cinemáticas (usuario, 2027-01-01: «un buen final metiendo diálogos»). Cada personaje dice lo suyo solo si alguien
    /// lo lleva; con menos gente, habla la Central. Sale de quién hay y de cuántos son, así que todos los equipos leen lo mismo.
    /// Reglas de LORE.md: lo de abajo no se nombra ni se ve, ninguna criatura habla y no se dice dónde está nada.
    /// </summary>
    public static class FilmScript
    {
        public const int Central = -1, Report = -2, Nina = 8, Andres = 6, Vanesa = 7;

        // En el orden de PlayerLook: Tomás, Elena, Héctor, Damián, Valeria, Mateo, Andrés, Vanesa.
        private static readonly string[] LabArrival =
        {
            "Mi hermano sigue ahí abajo.", "Me escribía cada domingo. Ya no.", "Les dije que lo destruyeran.", "Esta vez llego a tiempo.",
            "Quiero saber quién respiraba.", "Ese viaje me tocaba a mí.", "Ya guardé una valla como esta.", "También me dijeron que esto no existe.",
        };
        private static readonly string[] LabLeaving =
        {
            "Marcos no estaba debajo del catre.", "Llevaba su bata. Era su bata.", "Tenía razón. Y lo he sacado yo.", "Los golpes seguían. No eran de nadie.",
            "Sigue en el canal. Aún respira.", "Su camión sigue ahí. Él no.", "Treinta años guardando la puerta equivocada.", "No querían que bajáramos. Querían que subiéramos.",
        };
        private static readonly string[] ForestArrival =
        {
            "Esa línea eléctrica no sale en ningún plano.", "En el parte ponía «desaparecidos». No «heridos».", "Seis muestras del 07. Aquí arriba. Sueltas.", "En una cueva, al menos, sabes por dónde se sale.",
            "Desde aquí también abren el canal. Nadie habla.", "El último camión que subió no ha bajado.", "Devolví las llaves. Y aquí estoy.", "El humo sale de ahí dentro.",
        };
        private static readonly string[] ForestLeaving =
        {
            "No era una avería. Era para que nos quedáramos.", "No había heridos. No había nadie.", "Seis muestras. Nunca fueron lo que buscaban.", "Hemos estado dando vueltas desde que llegamos.",
            "Ya no hay ruido en el canal. Están callados.", "Por aquí bajó él. Esta misma carretera.", "Esto no se cierra. Yo lo intenté.", "Nunca debí contestarle.",
        };

        // ---------------- Inicial ----------------

        /// <param name="cast">Quiénes van, por orden de llegada.</param>
        /// <param name="radio">El encargo de la misión sorpresa («Central: …»); vacío si no hay.</param>
        public static List<FilmLine> Intro(bool forest, IReadOnlyList<int> cast, string radio)
        {
            var script = new List<FilmLine>();
            float At(string shot) => IntroCamera.ShotNamed(shot).Start;
            float End(string shot) => IntroCamera.ShotNamed(shot).End;
            void Say(float at, float until, int who, string text) => script.Add(new FilmLine(at, until, who, text));
            int Cast(int i) => i < cast.Count ? cast[i] : -1;
            string Arrival(int who) => (forest ? ForestArrival : LabArrival)[Mathf.Clamp(who, 0, 7)];

            if (forest)
            {
                // Hoy, hace doce años, y hoy: lo que ve, lo que hizo de niña y por qué ha vuelto.
                float now = At("recuerdo_hoy"), face = At("recuerdo_hoy_cara"), a = At("recuerdo"), b = At("recuerdo_cara"), back = At("recuerdo_vuelta");
                Say(now + 0.5f, now + 1.8f, Central, "Torre, ¿qué ve?");
                Say(now + 2.1f, now + 5.0f, Vanesa, "Humo. En el mismo sitio de siempre.");
                Say(face + 0.4f, face + 3.0f, Vanesa, "La primera vez tenía ocho años.");
                Say(a + 1.1f, a + 2.9f, Nina, "Abuelo, ahí hay humo.");
                Say(a + 3.1f, a + 5.4f, Andres, "Ahí no vive nadie, niña.");
                Say(b + 0.3f, b + 3.0f, Nina, "Se apaga y se prende. Me hace señas.");
                Say(b + 3.2f, b + 5.0f, Andres, "¡No le contestes!");
                Say(b + 7.1f, End("recuerdo_cara") - 0.3f, Nina, "Ya me contestó.");
                Say(back + 1.0f, End("recuerdo_vuelta") - 0.3f, Vanesa, "Doce años después, me sigue llamando.");
                float road = At("carretera");
                Say(road + 0.3f, End("carretera") - 0.15f, Central, "En los mapas es la Estación Forestal 02. Hace once días que no responde.");
            }
            else
            {
                float yard = At("superficie");
                Say(0.7f, yard - 0.3f, Central, "En los mapas es una estación meteorológica.");
                Say(yard + 0.3f, yard + 2.9f, Central, "Treinta metros más abajo está la Instalación 04.");
                Say(yard + 3.1f, End("superficie") - 0.2f, Central, "Hace once días dejaron de contestar.");
            }

            // Tres caras: lo que trae cada uno. Si falta gente, la Central dice por qué.
            for (int i = 0; i < 3; i++)
            {
                float a = At("caras_" + (i + 1)) + 0.45f, b = End("caras_" + (i + 1)) - 0.25f;
                if (i < cast.Count) Say(a, b, cast[i], Arrival(cast[i]));
                else if (cast.Count == 1 && i == 1) Say(a, b, Central, "Pidieron seis nombres. Solo vino usted.");
                else if (cast.Count > 0) Say(a, b, cast[0], "¿Quién los pidió?");
            }
            if (cast.Count == 2) // con dos, la pregunta la hacen ellos y nadie contesta
                script[script.Count - 1] = new FilmLine(At("caras_3") + 0.45f, End("caras_3") - 0.25f, Cast(0), "¿Por qué pidieron que viniéramos nosotros?");

            float talk;
            if (forest) talk = At("hoguera") + 0.3f;
            else
            {
                float room = At("habitacion"), lift = At("ascensor");
                Say(room + 0.4f, room + 3.0f, Report, "Al excavar apareció una habitación sin puerta.");
                Say(room + 3.2f, lift - 0.2f, Report, "Tenía la mesa puesta. Para uno.");
                Say(lift + 0.3f, lift + 2.1f, Central, "El ascensor marca un pasajero.");
                Say(lift + 2.3f, End("ascensor") - 0.15f, Central, "En la cabina no hay nadie.");
                talk = At("seguridad") + 0.1f;
            }
            Radio(script, string.IsNullOrEmpty(radio) ? forest
                ? "Hay seis muestras del 07 repartidas por el bosque. Las queremos todas. Sin corriente no se levanta la barrera: enciendan los generadores. Y si oyen que alguien los llama... no contesten."
                : "La única salida es ese ascensor. Necesita energía y una muestra analizada. Algo se mueve ahí dentro, y no es del personal. No se separen. Abrimos la compuerta." : radio,
                talk, End("grupo") - 0.05f);
            return script;
        }

        /// <summary>Un encargo largo, en frases que dé tiempo a leer: cada una dura según lo que mide.</summary>
        private static void Radio(List<FilmLine> script, string text, float from, float to)
        {
            int colon = text.IndexOf(':');
            if (colon is > 0 and < 12) text = text.Substring(colon + 1);
            var parts = Sentences(text);
            float total = 0f, at = from;
            foreach (string p in parts) total += p.Length + 7f;
            foreach (string p in parts)
            {
                float long_ = (to - from) * (p.Length + 7f) / total;
                script.Add(new FilmLine(at, at + long_ - 0.12f, Central, p));
                at += long_;
            }
        }

        /// <summary>Parte por el final de las frases y junta las muy cortas con la siguiente.</summary>
        internal static List<string> Sentences(string text)
        {
            var parts = new List<string>();
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                bool dots = i + 1 < text.Length && text[i + 1] == '.' || i > 0 && text[i - 1] == '.';
                bool ends = i == text.Length - 1 || (text[i] is '.' or '?' or '!') && !dots && text[i + 1] == ' ';
                if (!ends) continue;
                string s = text.Substring(start, i + 1 - start).Trim();
                start = i + 1;
                if (s.Length == 0) continue;
                if (parts.Count > 0 && (parts[^1].Length < 26 || s.Length < 20) && parts[^1].Length + s.Length < 84) parts[^1] += " " + s;
                else parts.Add(s);
            }
            return parts;
        }

        // ---------------- Final ----------------

        private static readonly string[] Numbers = { "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho" };
        private static string Count(int n) => Numbers[Mathf.Clamp(n, 0, Numbers.Length - 1)];
        private static string Capital(string s) => char.ToUpper(s[0]) + s.Substring(1);

        /// <param name="cast">Quienes han salido, el primero es quien habla por la radio.</param>
        public static List<FilmLine> Ending(bool forest, IReadOnlyList<int> cast, int total)
        {
            var script = new List<FilmLine>();
            void Say(float at, float until, int who, string text) => script.Add(new FilmLine(at, until, who, text));
            if (cast.Count == 0) return script;
            int n = cast.Count, lead = cast[0], second = cast[n > 1 ? 1 : 0], last = cast[n - 1];
            string Leaving(int who) => (forest ? ForestLeaving : LabLeaving)[Mathf.Clamp(who, 0, 7)];

            if (forest)
            {
                float calm = ForestEscapeFilm.CalmAt, sign = ForestEscapeFilm.SignAt, cab = ForestEscapeFilm.CabAt, table = ForestEscapeFilm.TableAt, eyes = ForestEscapeFilm.EyesAt;
                Say(calm + 0.5f, calm + 2.6f, lead, "Ya está. Ya salimos.");
                Say(calm + 2.9f, sign - 0.2f, Central, "Sigan recto. No paren por nada.");
                Say(sign + 3.0f, cab - 0.2f, n > 2 ? cast[2] : second, "Ese cartel ya lo pasamos."); // el tercero va de copiloto
                Say(cab + 0.4f, cab + 2.7f, lead, "Central, ¿cuánto falta para el cruce?");
                Say(cab + 3.0f, table - 0.2f, Central, "No hay ningún cruce. Ese valle no existe.");
                int knows = Find(cast, Vanesa, Find(cast, Andres, last));
                Say(ForestEscapeFilm.PlatesAt + 1.3f, eyes - 0.5f, n > 1 ? lead : knows, n > 1 ? "Hay un plato para cada uno." : "Hay un plato. Y una silla para mí.");
                Say(eyes + 0.8f, eyes + 4.0f, knows, Leaving(knows));
                return script;
            }

            Say(0.9f, 2.2f, lead, "Cierra. ¡Cierra!");
            Say(EscapeCamera.FacesAt + 0.25f, EscapeCamera.ShaftAt - 0.3f, second, "¡Central, súbannos ya!");
            // Mientras suben, la Central cuenta qué había abajo (usuario, 2027-01-01: «debería explicar un poco más el lore»).
            float ask = EscapeCamera.AskAt, room = EscapeCamera.RoomTaleAt, lab = EscapeCamera.LabTaleAt, names = EscapeCamera.NamesAt;
            Say(ask + 0.5f, ask + 3.5f, lead, "Central. ¿Qué tenían ahí abajo?");
            Say(room + 0.3f, room + 3.0f, Central, "Al excavar apareció una habitación sin puerta.");
            Say(room + 3.2f, lab - 0.2f, Central, "Alguien tenía la mesa puesta. Para uno.");
            Say(lab + 0.2f, lab + 2.6f, Central, "Construimos el laboratorio encima.");
            Say(lab + 2.8f, names - 0.1f, Central, "Todo lo que dormía ahí aprendía a buscar gente.");
            Say(names + 0.3f, names + 1.5f, lead, n == 1 ? "¿Y yo?" : "¿Y nosotros?");
            Say(names + 1.7f, names + 5.2f, Central, n == 1 ? "Lo de esa habitación pidió su nombre. Se lo dimos." : "Lo de esa habitación pidió seis nombres. Se los dimos.");
            Say(EscapeCamera.CountAt + 1.7f, EscapeCamera.CornerAt - 0.1f, last, n == 1 ? "Aquí solo estoy yo." : $"Somos {Count(n)}.");
            Say(EscapeCamera.YardAt + 3.2f, EscapeCamera.RadioAt - 0.3f, lead, Leaving(lead));

            float r = EscapeCamera.RadioAt;
            Say(r + 0.3f, r + 1.7f, Central, "¿Cuántos son?");
            Say(r + 2.0f, r + 4.1f, lead, n == 1 ? "Uno. Solo salí yo." : n < total ? $"{Capital(Count(n))}. Salimos {Count(n)} de {Count(total)}." : $"{Capital(Count(n))}. Salimos {Count(n)}.");
            Say(r + 4.6f, EscapeCamera.VisitAt - 0.2f, Central, $"Nosotros contamos {Count(n + 1)}.");
            float v = EscapeCamera.VisitAt;
            Say(v + 1.9f, v + 3.6f, n > 1 ? last : lead, "¿Por qué no sale?");
            Say(v + 3.9f, EscapeCamera.ChairAt - 0.2f, Central, "No es eso lo que quería salir.");
            Say(EscapeCamera.PrintsAt + 1.6f, EscapeCamera.EndAt - 0.5f, Central, n == 1 ? "Buen trabajo. Ya puede volver a casa." : "Buen trabajo, equipo. Ya pueden volver a casa.");
            return script;
        }

        private static int Find(IReadOnlyList<int> cast, int who, int otherwise)
        {
            for (int i = 0; i < cast.Count; i++) if (cast[i] == who) return who;
            return otherwise;
        }
    }
}
