using SomethingWaits.World;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Notas que se leen sin pausar la partida (propuesta 001 §7.2). Textos PROVISIONALES. Las pistas dicen la verdad
    /// sobre el mapa y las reglas; ninguna da la posición de un objeto ni qué criatura ha tocado (D-07).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static void BuildNotes()
        {
            Note("Seguridad", V(-1.2f, 1.5f, -14.16f), Vector3.back, "Orden de turno · Seguridad",
                "Turno de noche. Cierre de emergencia ordenado por Dirección.\n\nLa tarjeta roja no está en su cajetín. Quien la llevaba pasó por medio edificio antes del cierre: miren en las mesas y los estantes de las salas abiertas.\n\nSin la roja no se entra en Observación ni en la Subestación.");
            Note("Almacen", V(2.16f, 1.5f, -4.4f), Vector3.right, "Albarán 0417 · Almacén",
                "Recibido: cuatro cápsulas de criogenia, selladas.\n\nPesan más de lo que pone en la hoja. Una golpea por dentro al moverla. El transportista no ha querido firmar.\n\nAl irse tiró una caja de latas y nadie las ha recogido. Si las pisas, se entera todo el pasillo.");
            Note("Taller", V(15.5f, 1.5f, -14.16f), Vector3.back, "Parte de mantenimiento",
                "El conducto de este taller sale a la sala de bombas. Solo se cabe agachado.\n\nLa puerta del invernadero está atascada: hace falta el desarmador. La del despacho del laboratorio, con palanca.\n\nFaltan las dos del tablero. Quien las tenga, que las devuelva.");
            Note("Dormitorios", V(-10.4f, 1.5f, -14.84f), Vector3.forward, "Hoja arrancada de un cuaderno",
                "Martes. Otra vez pasos en el techo. Arriba no queda nadie desde el jueves.\n\nMarcos apaga la linterna y se mete debajo del catre. Dice que, si no te ve entrar, pasa de largo.\n\nHoy Marcos no ha salido de debajo del catre.");
            Note("Laboratorio", V(-2.16f, 1.5f, -4.0f), Vector3.left, "Informe de conducta 12",
                "Reacciona al ruido antes que a la luz. Una carrera la oye desde la otra sala.\n\nSigue el rastro de quien ha pasado hace poco. Pierde la pista cuando alguien cruza agua.\n\nAgachado y despacio, el cuidador salió sin que se girara.");
            Note("Archivo", V(16.16f, 1.5f, 4.9f), Vector3.right, "Expediente sin clasificar",
                "Falta la página de los responsables. Han recortado los nombres con cuidado, uno a uno.\n\nQueda una orden de Dirección: la tarjeta negra y la credencial nunca se guardan en la misma zona.\n\nAl pie, a lápiz: «da igual dónde las escondamos».");
            Note("Invernadero", V(23.4f, 1.5f, 10.16f), Vector3.forward, "Cultivos · Nota interna",
                "Las lámparas violetas tienen circuito propio: aquí siempre habrá algo de luz.\n\nCuidado con los cristales entre bancales. Crujen mucho más de lo que parece.\n\nLas plantas se inclinan hacia la pared este. Al otro lado no hay nada.");
            Note("Criogenia", V(-13.4f, 1.5f, 12.16f), Vector3.forward, "Criogenia · Revisión",
                "Cápsula 3: rota desde dentro. Las otras tres, estables.\n\nNo se queden mirándolas. No es una norma de seguridad, es un favor que les pido.\n\nEl sellado de la celda central de Contención sigue sin arreglar. Avisado tres veces.");
            // El susto de los tubos (CapsuleScare): cambia de tubo cada partida y despierta al que lo mira de cerca unos diez segundos.
            Note("Criogenia_Tubos", V(-12.16f, 1.5f, 16.0f), Vector3.left, "Criogenia · Escrito a mano",
                "Tres tubos ocupados. Dos duermen. El otro lo finge, y cada noche es uno distinto.\n\nTiene los ojos cosidos y aun así sabe quién lo mira. Si te acercas y le aguantas la mirada, empieza a contar. Yo conté con él.\n\nLlegamos a diez.\n\nEl cristal aguantó. Yo no he vuelto a dormir.");
            Note("Quirofano", U(24.7f, 1.5f, -14.16f), Vector3.back, "Hoja clínica · Sujeto 07",
                "Hora 0: sin pulso.\nHora 2: sin pulso.\nHora 5: abre los ojos.\nHora 6: pide que apaguemos la lámpara. No tiene lengua.\nHora 7: la cirujana ya no contesta.");
            Note("Deposito", U(17.84f, 1.5f, -7.6f), Vector3.left, "Registro del depósito",
                "Nichos ocupados al empezar el turno: cinco.\nNichos ocupados al terminarlo: tres.\n\nNo ha entrado nadie. Las puertas se abren desde dentro, lo he comprobado.\n\nDejad el suelo mojado. Donde hay agua se pierde el rastro.");
            // Ala oeste (2026-12-23). Enlazan con CharacterStories: Marcos es el hermano del técnico; la cirujana, la maestra de la médica.
            Note("Celdas", U(-9.3f, 1.5f, -8.84f), Vector3.forward, "Relevo de celadores · Ala oeste",
                "Ocho celdas, siete ingresados. En la quinta no hay nadie desde el lunes y aun así alguien se come la bandeja.\n\nMarcos, el de mantenimiento, ha pedido dormir aquí. Dice que los barrotes son lo único que no cruje por la noche. Le he dejado la primera, la de la cama.\n\nSi se esconden en una celda, apaguen la linterna: la reja no tapa la luz.");
            Note("Terapia", U(-10.0f, 1.5f, -9.16f), Vector3.back, "Actas de grupo · Sesión 14",
                "Nueve sillas, ocho pacientes. Al sentarse, todos han dejado libre la misma.\n\nLes pido que me cuenten qué ven en ella. Contestan a la vez y con las mismas palabras. Ninguno mueve la boca.\n\nSuspendo la hidroterapia: la número tres ha roto la lona desde dentro. Que nadie llene las bañeras.");
            Note("ArchivoMedico", U(-0.84f, 1.5f, -11.95f), Vector3.right, "Archivo médico · Nota sin firma",
                "El conducto de este archivo da la vuelta por fuera: Depósito, Recepción y Quirófano. Se cabe agachado. Es la única salida si alguien se queda en la puerta.\n\nMe mandan retirar las seis fichas del corcho antes de que lleguen. No son pacientes. No lo han sido nunca.\n\nHe mirado las fechas. Los eligieron antes de que pasara nada.");
            Note("Observacion", U(17.84f, 1.5f, 4.4f), Vector3.left, "Diario de observación",
                "El paciente solo dibuja a uno. Siempre el mismo, y cada día más cerca.\n\nLe hemos preguntado quién es. Ha señalado el cristal, a nuestra espalda.\n\nDesde hoy nadie se sienta en la cabina de espaldas a la puerta.");
            Note("Direccion", U(24.9f, 1.5f, 3.16f), Vector3.forward, "Último informe del director",
                "He quitado el fusible principal. Sin él no arranca ningún generador, y sin generadores no se abre Extracción. Que no salga nada de aquí.\n\nLo guardo en este despacho, tras la tarjeta negra y la credencial.\n\nSi leen esto, lo volvieron a abrir. La puerta de emergencia solo se abre desde este lado. Úsenla.");

            // ---- Documentos de criaturas (6 salas sin nota previa) ----
            Note("Criatura_Rastreador", V(16.16f, 1.5f, -10.5f), Vector3.right, "Expediente 01 · El Rastreador",
                "Va a cuatro patas y caza por oído y olfato. Oye una carrera desde la otra sala y sigue tu rastro reciente por el suelo.\n\nCruza un charco de agua para cortar la pista y muévete agachado. Si te metes en un conducto agachado, se agacha para seguirte o te espera en la otra boca.\n\nNo entres en un escondite a su vista ni con la linterna encendida.");
            Note("Criatura_Huesped", V(-11.4f, 1.5f, -15.16f), Vector3.back, "Nota de vigilancia · El Huésped",
                "Alto, con bata blanca. Se asoma en silencio por esquinas y marcos antes de lanzarse.\n\nSi siempre huyes por el mismo pasillo o das vueltas al mismo mueble, aprende tu ruta e intenta cortarte el paso. Cambia de dirección para despistarlo.\n\nAbre los escondites donde te vea entrar o donde note luz, y entra a cuatro patas en los conductos agachados.");
            Note("Criatura_Observador", U(19.84f, 1.5f, -22.4f), Vector3.left, "Hoja de observación · El Observador",
                "Mientras alguien lo mira se queda quieto como una estatua. En cuanto apartas la vista, se acerca.\n\nAlúmbralo de cerca con la linterna para quemarlo y obligarlo a huir. Si lo vigilas a oscuras demasiado rato apaga las lámparas cercanas, y si aguantas la mirada mucho tiempo te rodea por la espalda al girarte.\n\nTambién gatea por los conductos agachados.");
            Note("Criatura_Trepador", U(29.84f, 1.5f, -11.4f), Vector3.left, "Parte de seguridad · El Trepador",
                "Camina pegado al techo y se adelanta para caer justo delante de ti. Si oyes pasos arriba o cae polvo, mira al techo y apártate.\n\nLa luz directa de la linterna lo obliga a esquivar; si insistes, lo espantas. No te confíes en los conductos agachados: dentro baja al suelo y repta detrás de ti.");
            Note("Criatura_Residente", V(2.16f, 1.5f, 1.5f), Vector3.right, "Registro técnico · El Residente",
                "Ya no anda por los pasillos: vive dentro de las paredes de su zona. Si falta la energía su territorio crece, y al volver la luz se encoge.\n\nCasi no ve, pero oye el ruido a través del muro. Si la pared se abomba o cruje, apártate hacia el centro: saca medio cuerpo y golpea con el brazo grande. Agáchate, calla y espera a que el bulto se aleje.\n\nNo abuses del ruido: a la tercera revienta el muro y sale entera. Corre; al rato vuelve a meterse.");
            Note("Criatura_Cabrio", V(5.84f, 1.5f, 22.4f), Vector3.left, "Hoja de contención · El Cabrío",
                "Antes de embestir rasca el suelo y se agacha. Corre en línea recta y no gira en seco: apártate a un lado o pon un mueble entre los dos para que frene y falle.\n\nLo atrae el olor a sangre cuando alguien cae herido. Si te ve esconderte irá directo a sacarte, y también se mete a cuatro patas en los conductos.");
            Note("Contenedor_Muelle", V(55.2f, 1.45f, CargoZ + CargoWidth * 0.5f - 0.09f), Vector3.back, "Nota arrugada · Muelle",
                "Creí que aquí dentro no entraría, pero la puerta no cierra por dentro.\n\nHe oído rascar la chapa toda la noche. Si entra detrás de ti, al fondo solo hay cajas: no es un escondite, es una trampa.");
            Note("Bioterio_Cuidador_1", V(-13.84f, 1.5f, 56.8f), Vector3.right, "Cuaderno del cuidador · Bioterio",
                "Semana 14. El ejemplar del corral norte ha doblado los barrotes de dos dedos de grosor con la cabeza.\n\nNo come pienso desde el martes, pero en cuanto suena el dispensador baja directo hacia la tolva. Si necesitas sacarlo de un pasillo, dale a la palanca y corre.\n\nLas puertas de las jaulas chirrían demasiado: ábrelas despacio o lo traerás encima.");
            Note("Bioterio_Cuidador_2", V(-13.84f, 1.5f, 53.5f), Vector3.right, "Hoja manchada · Último turno",
                "Alguien cambió la placa de la última jaula de la galería. Ya no pone el número del animal, pone un nombre de persona.\n\nLas canales de la cámara fría no se mueven solas: si las ves balancearse, no es el ventilador. Sal por la otra puerta.");
            Note("Sotano_Archivo_1", B(-19.84f, 1.5f, 0.5f), Vector3.right, "Parte de inundación · Planta −1",
                "Se rompió el colector norte y el sótano tiene quince centímetros de agua. No ahoga, pero cada paso suena el doble.\n\nSi corres por la cisterna, te oyen desde la otra punta. Bordea por las pasarelas secas o ve agachado.");
            Note("Sotano_Archivo_2", B(-8.0f, 1.5f, 11.84f), Vector3.back, "Nota pegada con cinta · Bombas",
                "El panel de la sala de achique vacía el sótano en menos de un minuto, pero las bombas hacen un escándalo terrible.\n\nNo hace falta secarlo para escapar, así que piénsalo bien antes de darle al botón. Y mira las tuberías del techo.");

            // ---- Encargo 010: 3 notas de fallos por zona (Cuidador, Cuadros eléctricos y Dirección) ----
            Note("Bioterio_Cuidador_Fallo", V(-6.16f, 1.5f, 56.4f), Vector3.left, "Parte de avería · Bioterio",
                "Las válvulas de lavado perdieron el cierre automático: al abrirlas el vapor tapa la vista un buen rato, pero el silbido avisa a lo que ande cerca.\n\nLos sensores viejos de los pasillos siguen con corriente. Si cruzas agachado no saltan, y con herramienta se pueden dejar mudos.");
            Note("Sotano_Cuadros_Fallo", B(16.4f, 1.80f, -10.16f), Vector3.back, "Aviso eléctrico · Cuadros del Sótano",
                "El agua alcanzó los relés del colector y fundió parte del alumbrado. Las escaleras mantienen circuito propio, pero varias salas quedan a oscuras.\n\nCuando las bombas bajan el agua a menos de la mitad, el panel de achique empieza a chisporrotear. No hace falta vaciar el sótano para salir.");
            Note("Direccion_Fallo", U(28.2f, 1.5f, 3.16f), Vector3.forward, "Acta de cierre · Dirección",
                "El bloqueo automático cerró atajos y rejillas al azar al caer la red principal. Las rutas principales y las escaleras del sótano siguen libres, pero conviene revisar las herramientas antes de adentrarse.\n\nLos sensores viejos quedaron armados: agachado se pasan sin ruido.");

            // ---- Encargo 013 Parte 3: historia de la Muestra 07 ----
            Note("Muestras_07", U(30.16f, 1.5f, -11.35f), Vector3.right, "Registro de laboratorio · Muestra 07",
                "Del Sujeto 07 antes de que cerraran Quirófano. La muestra no deja de reaccionar.\n\nAl principio creímos que vibraba el suelo, pero el líquido se agita y golpea el cristal cada vez que algo se acerca por el pasillo, incluso al otro lado del muro o en otra planta.\n\nAl final del turno empezamos a llevar el tubo en la mano solo para saber cuándo callarnos. Guardado en el bolsillo no sirve de nada.");
            Note("Direccion_Muestra07", U(29.84f, 1.45f, 8.75f), Vector3.left, "Nota ensangrentada · Dirección",
                "Llegué hasta la puerta del despacho con la Muestra 07 en la mano. No dejaba de tintinear contra el cristal.\n\nEl director no se fiaba de nadie: ató el ascensor al escáner para comprobar qué sigue vivo ahí abajo antes de dejar salir la cabina. Sin ese filtro no responde.\n\nMe faltan dos pasos para el lector y ya no puedo levantarme. Si encuentran el tubo, métanlo y apártense.");
        }

        /// <summary>Tablilla con una hoja, sujeta a la pared. <paramref name="normal"/> mira hacia la sala.</summary>
        private static void Note(string id, Vector3 position, Vector3 normal, string title, string body)
        {
            var root = Interactive("Nota_" + id, position, Quaternion.LookRotation(-normal).eulerAngles.y, out var audio);
            audio.maxDistance = 8f;
            var m = new PropMesh(); // hacia la sala es -Z
            m.Box(M.Cardboard, V(0f, 0f, -0.008f), V(0.27f, 0.37f, 0.014f), 0.003f);
            m.Box(M.Paper, V(0f, -0.012f, -0.017f), V(0.225f, 0.315f, 0.003f), 0f);
            m.Box(M.MetalBare, V(0f, 0.165f, -0.022f), V(0.10f, 0.035f, 0.016f), 0.004f);
            m.Box(M.Rubber, V(-0.035f, 0.105f, -0.0190f), V(0.12f, 0.012f, 0.001f), 0f);
            for (int i = 0; i < 9; i++)
            {
                float width = 0.185f - (i * 37 % 5) * 0.016f - (i % 4 == 3 ? 0.06f : 0f);
                m.Box(M.Rubber, V(-0.0925f + width * 0.5f, 0.075f - i * 0.024f, -0.0190f), V(width, 0.004f, 0.001f), 0f);
            }
            m.Fill(root, labMeshes);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = V(0f, 0f, -0.04f);
            box.size = V(0.34f, 0.44f, 0.08f);
            WriteNote(root, audio, title, body);
        }

        private static void WriteNote(GameObject root, AudioSource audio, string title, string body)
        {
            var note = root.AddComponent<ReadableNote>();
            SetRef(note, "audioSource", audio);
            SetString(note, "title", title);
            SetString(note, "body", body);
        }
    }
}
