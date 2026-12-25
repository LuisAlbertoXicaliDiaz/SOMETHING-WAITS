using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Quién es cada uno: lo que se lee en «Leer historia». Textos PROVISIONALES, enlazados con las notas del laboratorio
    /// (PrototypeAssetBuilder.Notes): si cambia una nota, conviene mirar aquí.
    /// </summary>
    public static class CharacterStories
    {
        public readonly struct Story
        {
            public readonly string Name, Surname, Job, Text;
            public readonly int Age;
            public Story(string name, string surname, int age, string job, string text)
            {
                Name = name;
                Surname = surname;
                Age = age;
                Job = job;
                Text = text;
            }
        }

        // En el orden de PlayerLook.
        private static readonly Story[] All =
        {
            new("Tomás", "Herrera", 54, "Técnico de mantenimiento",
                "Veintiséis años arreglando lo que otros daban por perdido. Montó el cuadro eléctrico de la Instalación 04 y firmó su última revisión antes de que lo trasladaran.\n\n" +
                "Dejó en su puesto a Marcos, su hermano pequeño. Hablaban cada noche. Hace once días Marcos le contó que oía pasos en el techo y que dormía debajo del catre. Fue la última llamada."),
            new("Elena", "Vidal", 33, "Médica de urgencias",
                "Nueve años en una ambulancia le enseñaron a no correr y a no prometer nada.\n\n" +
                "La cirujana que la formó aceptó un puesto en la Instalación 04 y le escribía todos los domingos. Las cartas se fueron acortando. La última traía una sola línea: «Me pide que apague la lámpara. Creo que voy a hacerlo»."),
            new("Héctor", "Salas", 47, "Biólogo e investigador",
                "Firmó el primer informe sobre la Muestra 07 y recomendó destruirla. Lo despidieron al día siguiente y recortaron su nombre del expediente.\n\n" +
                "Guarda una copia desde hace tres años y se la sabe de memoria. No baja a rescatar a nadie. Baja a comprobar que tenía razón, y a acabar lo que no le dejaron hacer."),
            new("Damián", "Rojas", 39, "Espeleólogo de rescate",
                "Ha sacado a once personas de cuevas donde no cabía una camilla. A la duodécima la oyó durante dos días y no llegó a tiempo.\n\n" +
                "Desde entonces duerme poco y camina sin hacer ruido. No preguntó cuánto pagaban por esto. Solo pidió los planos de los conductos, y se los dieron con una hoja arrancada."),
            new("Valeria", "Montes", 29, "Operadora de radio",
                "Estaba de guardia en Central la noche en que la Instalación 04 dejó de emitir. A las 3:12 alguien abrió el canal y respiró durante cuatro minutos. Ella le habló hasta que se cortó.\n\n" +
                "Su informe desapareció del registro. Cuando buscaron voluntarios firmó sin leer: quiere saber a quién le estuvo hablando."),
            new("Mateo", "Cruz", 35, "Transportista y encargado de carga",
                "Ha firmado todas sus entregas menos una: cuatro cápsulas selladas para la Instalación 04. Una golpeaba por dentro. Dejó el albarán en blanco, tiró una caja de latas al salir y no aceptó más viajes allí.\n\n" +
                "La semana siguiente fue su compañero en su lugar. El camión sigue en el Muelle. Él no."),
            new("Andrés", "Robles", 61, "Guardabosques",
                "Treinta años cuidando el mismo monte, hasta que vallaron la mitad y le enseñaron un papel con el nombre de una estación que nadie había construido. Se quedó de guarda. Aguantó cuatro inviernos.\n\n" +
                "Una noche ardieron tres tiendas en un claro y al amanecer volvían a estar en pie. En una había una mochila con su nombre bordado. Devolvió las llaves ese mismo día. Todavía sueña con una luz en el agua."),
            new("Vanesa", "Robles", 20, "Guardabosques, vigía de incendios",
                "Aprendió a leer el monte antes que los libros, subida a los hombros de su abuelo Andrés. A los dieciocho pidió la torre que nadie quería: cuatro meses sola, unos prismáticos y una radio.\n\n" +
                "La última noche de temporada apuntó una columna de humo donde no hay camino. La vio encenderse, apagarse y volver a encenderse en el mismo sitio, tres veces. Avisó. Le contestaron que ese valle no existe. " +
                "Su abuelo leyó el cuaderno, se quedó blanco y le pidió que no volviera. Ella ya tenía hecha la mochila."),
        };

        public static Story Of(PlayerLook look) => All[Mathf.Clamp((int)look, 0, All.Length - 1)];
    }
}
