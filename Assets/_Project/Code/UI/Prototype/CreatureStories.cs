using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Lo que se lee de cada criatura en «Crear partida»: descripción e historia. Textos PROVISIONALES, enlazados con las notas del laboratorio.
    /// NUNCA dicen cómo se comporta ni cómo librarse de ella (usuario, 2026-12-23): eso se descubre jugando.
    /// </summary>
    public static class CreatureStories
    {
        public readonly struct Story
        {
            /// <summary>De dónde salió, qué aspecto tiene y su historia.</summary>
            public readonly string Origin, Looks, Text;
            public Story(string origin, string looks, string text)
            {
                Origin = origin;
                Looks = looks;
                Text = text;
            }
        }

        // En el orden de MatchSetup.Creatures.
        private static readonly Story[] All =
        {
            new("Expediente 01. Procedencia: Bioterio.",
                "Piel sin pelo, siempre mojada. Nadie ha conseguido contarle los dientes: el último que lo intentó dejó la cuenta en cuarenta y uno.",
                "Nació en el Bioterio, según la primera página de su expediente. La segunda dice que ya estaba allí cuando levantaron el edificio.\n\n" +
                "El cuidador le puso un nombre y lo escribió en la pared de la jaula. A la mañana siguiente la pared estaba limpia, lamida hasta el cemento. Nadie ha querido decir qué nombre era."),
            new("Expediente 02. Procedencia: no consta.",
                "Alto, de pelo largo, con una bata que nunca fue de su talla. Sonríe en todas las fotos, también en las que se hicieron sin avisar.",
                "En la lista de personal hay treinta y un nombres. En la foto de Navidad hay treinta y dos personas.\n\n" +
                "La cirujana fue la primera en darse cuenta. Preguntó quién era el del fondo y todos le contestaron lo mismo: que llevaba años trabajando allí. La bata que viste tiene bordado el nombre de ella."),
            new("Expediente 03. Procedencia: un dibujo.",
                "Hueso, alambre y ojos donde no tendría que haberlos. La persona que hizo esta foto no recuerda haberla hecho.",
                "El paciente de Observación llenó cuatro cuadernos con la misma figura antes de que nadie la hubiera visto. Las fechas están comprobadas.\n\n" +
                "En el último dibujo, la figura ocupa la hoja entera. Al pie, con letra de niño, pone la fecha de mañana. Lleva tres años clavada en el corcho y la fecha siempre está bien."),
            new("Expediente 04. Procedencia: cápsula 3.",
                "Un cráneo demasiado grande y demasiadas articulaciones. En la báscula pesa menos que su propia sombra.",
                "Vino en la tercera de las cuatro cápsulas. Llegó con el cristal empañado por dentro, y en el vaho alguien había escrito al revés, para que se leyera desde fuera: «¿ya es de noche?».\n\n" +
                "Marcos, el de mantenimiento, contestó que sí. Dos días después la cápsula estaba rota y vacía, y en el cristal quedaba una sola palabra: «gracias»."),
            new("Expediente 05. Procedencia: la propia obra.",
                "La cara está agrietada como la loza. Por las grietas se ve otra, más vieja, con los ojos abiertos.",
                "Los planos de la Instalación 04 llevan la firma del maestro de obras. Cobró el último pago, recogió sus herramientas y nadie lo vio salir.\n\n" +
                "Su mujer escribió a Dirección durante años. Solo le contestaron una vez: su marido seguía en el edificio y estaba contento con la casa. Era su letra."),
            new("Expediente 06. Procedencia: corral norte.",
                "Cuernos de animal, manos de persona. La placa de su jaula lleva nombre y apellido.",
                "Lo compraron en una subasta, con otras once cabras, para las primeras pruebas. Las once murieron la misma noche, de rodillas y mirando hacia él.\n\n" +
                "Cuando cambiaron la placa de su jaula, el cuidador reconoció el nombre: era el de su hermano, que había salido a buscar trabajo y nunca escribió. Pidió que lo dejaran a solas con él. Se lo concedieron."),
            new("Expediente 08. Procedencia: Estación Forestal 02. El 07 no está en el archivador.",
                "Una careta de cerdo que no lleva costuras por detrás. En la oreja tiene una chapa amarilla con un número que no es el suyo.",
                "La Estación 02 tuvo cocinero durante cuatro años. Llegó con su propia careta y su propio delantal, y pidió dormir en la cámara fría. Nadie le vio nunca comer.\n\n" +
                "Cuando cerraron, el inventario de la cámara no cuadraba: sobraba carne. Pesaron las piezas una a una y las juntaron sobre la mesa para ver qué faltaba. No faltaba nada. Por la mañana la mesa estaba vacía y el delantal, colgado en su sitio."),
        };

        /// <summary>Dogdi: solo se lee, no se elige. Aquí no se dice su nombre: está en el diario de su celda.</summary>
        public static readonly Story Hound = new("Sin expediente. Procedencia: el cuidador de noche.",
            "Un perro, o lo que dejaron de él. Enseña los dientes como si se alegrara de verte.",
            "No consta en ninguna compra. Entró de cachorro en el Bioterio, dentro del abrigo del cuidador de noche, y durante meses nadie preguntó quién se comía la mitad de su cena.\n\n" +
            "Cuando Dirección lo encontró, lo apuntaron como «ejemplar disponible». El cuidador tachó las dos palabras y escribió un nombre encima. La hoja está arañada justo por ahí, y ya no se lee.");

        public static int Count => All.Length;
        public static Story Of(int index) => All[Mathf.Clamp(index, 0, All.Length - 1)];
    }
}
