using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Notas que cuentan la historia (usuario, 2026-12-24: «mas notas interactivas en todo el mapa explicando el LORE»). Textos PROVISIONALES.
    /// Hilo común: la Instalación 04 se levantó sobre una habitación sin puerta donde algo espera; las criaturas aprenden de la gente y él se queda
    /// con lo aprendido; los seis del equipo estaban elegidos desde el principio. Enlazan con CharacterStories y CreatureStories.
    /// No dicen dónde hay objetos, cómo se comporta una criatura ni cuál ha tocado (D-07).
    /// El sitio se busca solo: pared lisa y libre de su zona, lejos de otras notas, puertas y escondites.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float LoreNoteHeight = 1.5f;

        private static readonly (string id, string zone, string title, string body)[] LoreNotes =
        {
            ("Lore_Bienvenida", "Recepcion", "Hoja de bienvenida · Personal nuevo",
                "Bienvenido a la Instalación 04. Aquí no se pregunta por la 01, la 02 ni la 03.\n\nSi golpean la puerta de una sala vacía, no abra. Si oye que alguien espera abajo, avise a su supervisor y no baje.\n\nSu contrato no tiene fecha de salida. No es una errata."),
            ("Lore_Obra_1", "Sotano", "Cuaderno de obra · Hoja 1",
                "Al excavar los cimientos hemos dado con una pared. No es roca: son ladrillos, y están colocados desde el otro lado.\n\nHe mandado parar y he avisado a Dirección de madrugada. Contestaron al instante, como si llevaran toda la noche despiertos: «sigan bajando»."),
            ("Lore_Obra_2", "Sotano", "Cuaderno de obra · Hoja 2",
                "Detrás de la pared hay una habitación. Una mesa, una silla y un plato puesto. Ni una mota de polvo.\n\nNo tiene puerta. Nunca la ha tenido. Los hombres quieren marcharse y no se lo discuto.\n\nEsta mañana la silla estaba apartada de la mesa, como cuando alguien se levanta a recibirte."),
            ("Lore_Compuerta", "Sotano", "Orden de trabajo · Compuerta de la Cisterna",
                "La compuerta del suelo de la Cisterna no está atascada: la aprieta el agua. Dejad de darle con la maza.\n\nCon las bombas en marcha se suelta sola. El piloto pasa de rojo a verde.\n\nLo que guardamos ahí dentro es para quien tenga que bajar cuando ya no quede nadie arriba. Dejadlo donde está."),
            ("Lore_Obra_3", "Generador", "Cuaderno de obra · Última hoja",
                "La Instalación no se ha hecho para guardar nada. Los planos los he dibujado yo y no lo he visto hasta hoy: es una casa levantada alrededor de una espera.\n\nHe cobrado y he recogido las herramientas. Antes de irme voy a bajar a despedirme.\n\nMe parecería de mala educación no hacerlo."),
            ("Lore_Programa_1", "Archivo", "Programa Espera · Memoria interna",
                "Unas las compramos, otras las trajeron y alguna ya estaba aquí. Da igual de dónde vengan. A las pocas semanas de dormir encima de la habitación de abajo, todas cambian de la misma manera.\n\nDejan de cazar por hambre. Miran. Prueban. Ensayan.\n\nLa pregunta del Programa no es qué son. Es para quién ensayan."),
            ("Lore_Programa_2", "Laboratorio", "Programa Espera · Conclusiones",
                "Lo que una de ellas aprende de nosotros le dura una noche. Al amanecer lo ha olvidado todo.\n\nNo lo olvida: alguien se lo lleva. Cada mañana hay algo ahí abajo que sabe un poco mejor cómo huimos, dónde nos escondemos y a quién volvemos a buscar.\n\nCreíamos que las estudiábamos. Le hemos enseñado a encontrarnos."),
            ("Lore_Fax_03", "PasilloOeste", "Fax · Instalación 03",
                "Última hoja recibida de la 03. Es la misma frase repetida hasta que se acaba el papel: «ya hemos abierto».\n\nLa 01 duró nueve años. La 02, cuatro. La 03, siete meses.\n\nDebajo, en bolígrafo rojo: «no es que tengamos peor suerte. Es que cada vez aprende más deprisa»."),
            ("Lore_Paciente", "Observacion", "Transcripción · Paciente de Observación",
                "—¿Qué hay abajo?\n—Una silla.\n—¿Quién se sienta en ella?\n—Nadie. Está esperando.\n—¿A quién?\n(El paciente levanta seis dedos.)\n—¿Los conoces?\n—Yo sí. Ellos todavía no saben que vienen."),
            ("Lore_Celda_5", "Celdas", "Copiado de la pared · Celda quinta",
                "En la celda vacía hay algo rascado en el yeso. Lo copio tal cual:\n\n«yo no soy el que espera. yo guardo el sitio. cuando vengan los seis me dejará levantarme».\n\nEstá escrito por dentro y a más de dos metros y medio del suelo. La cama sigue hecha."),
            ("Lore_Central", "Direccion", "Dirección · Carta a la Central",
                "Lo de abajo no nos quiere a nosotros. Por eso seguimos vivos los que seguimos.\n\nNos pedisteis seis nombres y os los di. A cada uno le falta alguien que entró aquí, o le falta dormir por algo que oyó. Vendrán solos y creerán que ha sido idea suya.\n\nNo los mandéis. Os lo pido por escrito, porque sé que ya habéis redactado la orden de entrada."),
            ("Lore_Marcos", "Vestuarios", "Carta sin enviar · Marcos",
                "Tomás: no es el catre lo que me protege. Lo he entendido hoy. Pasa de largo porque no me busca a mí.\n\nAnoche me dejó las herramientas junto a la cama, ordenadas por tamaños y con los mangos hacia la puerta. Solo tú las pones así.\n\nSi te piden que vengas, di que no. Si ya has venido, no me busques."),
            ("Lore_Cirujana", "Quirofano", "Carta sin enviar · Domingo",
                "Querida Elena: he apagado la lámpara, como me pedía. A oscuras se le entiende mejor. Escribe con el dedo en la sábana.\n\nDice que no está enfermo. Dice que es una puerta y que alguien tiene que quedarse sujetándola.\n\nEsta mañana me faltaba la bata. Hace un rato he visto a quién le queda bien."),
            ("Lore_Informe_07", "Muestras", "Informe 07 · Copia recuperada",
                "«No es tejido de un organismo. Es tejido de un lugar. Crece hacia la gente que lo recuerda. Recomiendo destruir la muestra y no volver a hablar de ella.»\n\nLa firma está recortada con cuidado.\n\nAl margen, otra letra: «despedidlo, pero no lo perdáis de vista. Lo necesitaremos dentro de tres años»."),
            ("Lore_Conductos", "Deposito", "Plano de conductos · Hoja retirada",
                "Esta hoja no se entrega a nadie de fuera.\n\nHay un tramo tapiado que no construimos nosotros. Al otro lado alguien golpea la piedra, tres golpes y una pausa, como quien lleva dos días atrapado en una cueva.\n\nNo piquéis la pared. Ya la hemos abierto cuatro veces y nunca había nadie. Los golpes empezaron el día en que pusimos ese nombre en la lista."),
            ("Lore_Radio", "Entreplanta", "Registro de radio · 3:12",
                "El canal se abre solo. Nadie ha tocado el aparato.\n\nAl otro lado hay una mujer, de la Central. Nos pregunta los nombres y nos pide que aguantemos. No contestamos: lo que respira junto al micrófono no es ninguno de nosotros.\n\nLa escucha con mucha atención. Cuando se corta, se queda al lado de la radio, por si vuelve."),
            ("Lore_Ruta", "Muelle", "Hoja de ruta · Muelle",
                "Me ha tocado el viaje de Cruz. Dice que no vuelve aquí y que no le pregunte.\n\nLa persiana ha bajado detrás del camión. El de la garita me ha hecho una seña con la mano: tranquilo, espera.\n\nLlevo aquí toda la noche. He ido a la garita. El café tiene un dedo de moho y en la silla no se ha sentado nadie en meses."),
            ("Lore_Hermano", "Bioterio", "Cuaderno del cuidador · Última página",
                "Me han dejado a solas con él, como pedí. Le he hablado de casa: del río, de la yegua de padre, del verano en que se rompió el brazo.\n\nMientras lo contaba se ha tocado el brazo.\n\nVoy a dejar la jaula abierta. A un hermano no se le tiene encerrado."),
            ("Lore_Brotes", "Invernadero", "Cultivos · Fuera de inventario",
                "Han salido seis brotes que nadie ha plantado, uno en cada bancal. No son de ninguna especie del catálogo.\n\nLos mido cada mañana. Hoy han dejado de crecer los seis a la vez, cada uno a una altura distinta.\n\nHe apuntado las medidas y me he quedado un rato mirando la hoja. No son alturas de planta. Son estaturas."),
            ("Lore_Nido", "Nido", "Parte de limpieza · Nido",
                "En cada capullo hemos encontrado un objeto personal: un reloj, una alianza, unas llaves de casa. Todos limpios. No los pierde nadie, los guarda.\n\nNos llevamos los llenos. Quedan seis vacíos que no sabemos cómo descolgar.\n\nEstán abiertos, y por dentro están tibios."),
            ("Lore_Ascensor", "Extraccion", "Extracción · Para quien vaya a subir",
                "El escáner no busca enfermos. Busca a quien ya no sube solo.\n\nSi la cabina tarda en cerrar no es una avería: os está contando. Si le sale uno de más, volverá a empezar.\n\nY si conseguís salir, no digáis en voz alta cómo lo hicisteis. Hay alguien abajo que todavía no lo sabe."),
        };

        /// <summary>Al final de la construcción, con los muebles, las puertas y la navegación ya puestos.</summary>
        private static void BuildLoreNotes()
        {
            var zones = LabScatterZones().ToDictionary(z => z.Name, z => (z.Area, z.Floor));
            if (!forest) zones["Extraccion"] = (Rect.MinMaxRect(6.2f, 14.2f, 15.8f, 25.8f), 0f); // sin reparto de objetos: no está en la lista
            var taken = Object.FindObjectsByType<ReadableNote>().Select(n => n.transform.position).ToList();
            var doors = Object.FindObjectsByType<NetworkDoor>().Select(d => d.transform.position).ToArray();
            var hides = Object.FindObjectsByType<HidingSpot>().Select(h => h.transform.position).ToArray();
            var probes = BuildProbes();
            Physics.SyncTransforms();
            var placed = new List<(string id, string title, string body, Vector3 at, Vector3 normal)>();
            foreach (var (id, zone, title, body) in forest ? ForestLore : LoreNotes)
            {
                var (area, floor) = zones[zone];
                float best = -1f;
                Vector3 spot = default, facing = default;
                for (float x = area.xMin + 0.5f; x < area.xMax; x += 0.45f)
                    for (float z = area.yMin + 0.5f; z < area.yMax; z += 0.45f)
                        for (int side = 0; side < 4; side++)
                        {
                            Vector3 outward = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward;
                            if (!NoteFits(new Vector3(x, floor, z), outward, doors, hides, out var at) || Carved(zone, at.x + outward.x, at.z + outward.z)) continue;
                            float away = taken.Count == 0 ? 6f : Mathf.Min(6f, taken.Min(t => Vector3.Distance(t, at)));
                            if (away < 1.6f || away <= best + 0.01f) continue;
                            best = away;
                            spot = at;
                            facing = outward;
                        }
                if (best < 0f)
                {
                    Debug.LogError($"[PrototypeAssetBuilder] Ninguna pared libre para la nota {id} en {zone}");
                    continue;
                }
                taken.Add(spot);
                placed.Add((id, title, body, spot, facing));
            }
            Object.DestroyImmediate(probes.gameObject);
            foreach (var n in placed) Note(n.id, n.at, n.normal, n.title, n.body);
            Debug.Log($"[PrototypeAssetBuilder] Notas de historia: {placed.Count}. " + string.Join(", ", placed.Select(n => $"{n.id} {n.at}")));
        }

        private static bool NoteFits(Vector3 floor, Vector3 outward, Vector3[] doors, Vector3[] hides, out Vector3 at)
        {
            const int probe = 1 << ProbeLayer;
            at = default;
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            // Pared lisa de arriba abajo: así no vale el costado de un armario, un marco ni un cartel.
            float face = 0f;
            for (int i = 0; i < 20; i++)
            {
                Vector3 from = floor + side * (-0.28f + i % 5 * 0.14f) + Vector3.up * (0.95f + i / 5 * 0.45f);
                if (!Physics.Raycast(from, -outward, out var hit, 1.3f, probe) || Vector3.Dot(hit.normal, outward) < 0.98f) return false;
                if (i == 0) face = hit.distance;
                else if (Mathf.Abs(hit.distance - face) > 0.006f) return false;
            }
            at = floor + Vector3.up * LoreNoteHeight - outward * (face - 0.01f);
            // La pared también tiene que serlo para el juego, y delante cabe quien la lee.
            if (!Physics.Raycast(at + outward * 0.3f, -outward, out var solid, 0.6f, ~probe, QueryTriggerInteraction.Ignore) || Mathf.Abs(Vector3.Dot(solid.point - at, outward)) > 0.04f) return false;
            var turn = Quaternion.LookRotation(outward);
            if (Physics.CheckBox(at + outward * 0.40f, new Vector3(0.26f, 0.34f, 0.34f), turn, ~0, QueryTriggerInteraction.Collide)) return false;
            Vector3 stand = new Vector3(at.x, floor.y, at.z) + outward * 1.1f;
            if (Physics.CheckBox(stand + Vector3.up * 1.0f, new Vector3(0.35f, 0.80f, 0.40f), turn, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!NavMesh.SamplePosition(stand, out var near, 0.35f, NavMesh.AllAreas) || Mathf.Abs(near.position.y - floor.y) > 0.25f) return false;
            Vector3 here = at;
            bool Close(Vector3 p, float reach) => Mathf.Abs(p.y - floor.y) < 2f && new Vector2(p.x - here.x, p.z - here.z).magnitude < reach;
            return !doors.Any(d => Close(d, 1.9f)) && !hides.Any(h => Close(h, 1.2f));
        }
    }
}
