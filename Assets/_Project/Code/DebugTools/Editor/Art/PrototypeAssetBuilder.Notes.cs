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
                "Turno de noche. Cierre de emergencia ordenado por Dirección.\n\nLa tarjeta roja no está en su cajetín. Quien la llevaba pasó por medio edificio antes del cierre: mirad en las mesas y los estantes de las salas abiertas.\n\nSin la roja no se entra en Observación ni en Criogenia.");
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
                "Cápsula 3: rota desde dentro. Las otras tres, estables.\n\nNo os quedéis mirándolas. No es una norma de seguridad, es un favor que os pido.\n\nEl sellado de la celda central de Contención sigue sin arreglar. Avisado tres veces.");
            Note("Quirofano", U(24.7f, 1.5f, -14.16f), Vector3.back, "Hoja clínica · Sujeto 07",
                "Hora 0: sin pulso.\nHora 2: sin pulso.\nHora 5: abre los ojos.\nHora 6: pide que apaguemos la lámpara. No tiene lengua.\nHora 7: la cirujana ya no contesta.");
            Note("Deposito", U(17.84f, 1.5f, -7.6f), Vector3.left, "Registro del depósito",
                "Nichos ocupados al empezar el turno: cinco.\nNichos ocupados al terminarlo: tres.\n\nNo ha entrado nadie. Las puertas se abren desde dentro, lo he comprobado.\n\nDejad el suelo mojado. Donde hay agua se pierde el rastro.");
            Note("Observacion", U(17.84f, 1.5f, 4.4f), Vector3.left, "Diario de observación",
                "El paciente solo dibuja a uno. Siempre el mismo, y cada día más cerca.\n\nLe hemos preguntado quién es. Ha señalado el cristal, a nuestra espalda.\n\nDesde hoy nadie se sienta en la cabina de espaldas a la puerta.");
            Note("Direccion", U(24.9f, 1.5f, 3.16f), Vector3.forward, "Último informe del director",
                "He quitado el fusible principal. Sin él no arranca ningún generador, y sin generadores no se abre Extracción. Que no salga nada de aquí.\n\nLo guardo en este despacho, tras la tarjeta negra y la credencial.\n\nSi leéis esto, lo habéis vuelto a abrir. La puerta de emergencia solo se abre desde este lado. Usadla.");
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
            var note = root.AddComponent<ReadableNote>();
            SetRef(note, "audioSource", audio);
            SetString(note, "title", title);
            SetString(note, "body", body);
        }
    }
}
