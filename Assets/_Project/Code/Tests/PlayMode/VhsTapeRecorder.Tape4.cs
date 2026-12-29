#if UNITY_EDITOR
using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cinta 4, «Expediente 02 · The Guest (El Huésped)»: archivo interno del Programa VIGIL sobre El Huésped,
    /// fiel a su lore (CreatureStories, Lore_Cirujana, Criatura_Huesped, Celda 02):
    /// 31 nombres y 32 en la foto, la bata de la cirujana, se asoma por esquinas, acelera cuanto más te ve y aprende tu ruta.
    /// </summary>
    public sealed partial class VhsTapeRecorder
    {
        private IEnumerable<Take> FourthTape()
        {
            PrepareCleanPreEscapeStage();
            HideMaterial("Alta_Quirofano", "BodyBag"); // las bolsas del suelo llegaron después
            var archiveCool = new Color(0.90f, 0.94f, 0.96f);
            var clinical = new Color(0.96f, 0.96f, 0.90f);
            var coldNight = new Color(0.76f, 0.84f, 0.92f);
            var contra = new GameObject("Contraluz_Cinta4").AddComponent<Light>();
            contra.type = LightType.Point;
            contra.range = 7f;
            contra.shadows = LightShadows.None;
            contra.intensity = 0f;

            TapeActor boss = Staff("Direccion"), doctor = Staff("Doctora"), intern = Staff("Becaria"),
                      chemist = Staff("Quimico"), helper = Staff("Ayudante"), guard = Staff("Guardia"),
                      worker = Staff("Operario"), nurse = Staff("Enfermera");

            void ClearStage()
            {
                NoClipboard();
                if (carton != null) NoCarton();
                contra.intensity = 0f;
                if (tapeHound != null) tapeHound.transform.position = Away;
            }

            // 1. LA FOTO DEL PERSONAL (31 nombres en la lista, 32 en la foto; El Huésped sonríe al fondo, la cirujana lo nota).
            yield return new Take
            {
                Name = "guest_foto", Seconds = 7.0f, Lead = 1.0f,
                Set = () =>
                {
                    ClearStage();
                    House(1.65f, 0.68f, 0f);
                    var row = new[] { worker, chemist, doctor, boss, nurse, guard };
                    float[] xs = { -1.45f, -0.92f, -0.35f, 0.25f, 0.85f, 1.40f };
                    for (int i = 0; i < row.Length; i++)
                        row[i].Stand(V(xs[i], 0f, -5.2f + (i % 2) * 0.22f), 180f - xs[i] * 8f);
                    Stand(Creature("huesped").transform, V(-0.08f, 0f, -1.6f), 180f);
                },
                Play = t =>
                {
                    foreach (var a in new[] { worker, chemist, doctor, boss, nurse, guard })
                    {
                        a.Do(a == guard ? "Cruzados" : "Reposo");
                        a.Face("Sonrisa", a == doctor && t > 3.6f ? 0f : a == guard ? 0.3f : 0.75f);
                        a.Look = cam.transform.position;
                    }
                    // La cirujana se gira despacio hacia atrás: fue la primera en preguntar quién era el del fondo.
                    if (t > 3.6f)
                    {
                        // Gira el cuerpo y la cabeza va por delante, siempre a la altura de los ojos: nunca pasa por encima del hombro ni por el techo.
                        float turn = Ease((t - 3.6f) / 1.5f), yaw = Mathf.Lerp(182.8f, 138f, turn);
                        doctor.Stand(V(-0.35f, 0f, -5.2f), yaw);
                        doctor.LookLimit = 72f;
                        doctor.Look = doctor.At(CharacterBone.Head) + Quaternion.Euler(0f, yaw - 50f * turn, 0f) * V(0f, 0.12f * turn, 2f);
                        doctor.Face("Miedo", Ease((t - 3.6f) / 1.5f) * 0.6f);
                    }
                    var g = Creature("huesped");
                    g.State = CreatureState.Alert;
                    g.Look = cam.transform.position;
                    float zoom = Ease((t - 2.2f) / 4.2f);
                    Eye(Vector3.Lerp(V(0f, 1.58f, -10.2f), V(-0.05f, 1.62f, -8.2f), zoom),
                        Vector3.Lerp(V(0f, 1.32f, -5.2f), V(-0.08f, 1.68f, -1.6f), zoom),
                        Mathf.Lerp(44f, 22f, zoom), 2.8f, clinical);
                    contra.transform.position = V(0.35f, 2.3f, -2.9f);
                    contra.intensity = 2.8f;
                },
            };

            // 2. QUIRÓFANO · LA BATA DE LA CIRUJANA (a media luz, El Huésped espera en el marco con la bata puesta).
            yield return new Take
            {
                Name = "guest_bata", Seconds = 7.0f, Lead = 1.0f,
                Set = () =>
                {
                    ClearStage();
                    House(0.32f, 0.24f, 0f);
                    doctor.Stand(V(24.9f, Up, -18.0f), -62f);
                    Stand(Creature("huesped").transform, V(20.9f, Up, -16.8f), 95f);
                },
                Play = t =>
                {
                    doctor.Do("Reposo");
                    doctor.Look = t < 2.2f ? V(24.0f, Up + 1.05f, -19.0f) : V(21.2f, Up + 1.75f, -16.8f);
                    doctor.Face("Miedo", t > 2.6f ? 0.7f : 0f);
                    var g = Creature("huesped");
                    g.State = CreatureState.Alert;
                    g.Look = t < 3.6f ? doctor.At(CharacterBone.Head) : cam.transform.position;
                    float step = Ease((t - 2.4f) / 3.8f);
                    Stand(g.transform, Vector3.Lerp(V(20.9f, Up, -16.8f), V(22.15f, Up, -16.85f), step), 96f);
                    float zoom = Ease((t - 1.8f) / 4.4f);
                    // Cámara al lado norte de la doctora (z=-15.9 -> -16.3) para dejar a The Guest completamente despejado en el zoom.
                    Eye(Vector3.Lerp(V(26.3f, Up + 1.56f, -15.85f), V(25.2f, Up + 1.58f, -16.35f), zoom),
                        Vector3.Lerp(V(22.9f, Up + 1.42f, -17.15f), V(22.0f, Up + 1.62f, -16.85f), zoom),
                        Mathf.Lerp(54f, 34f, zoom), 2.2f, archiveCool);
                    contra.transform.position = V(22.6f, Up + 2.3f, -17.6f);
                    contra.intensity = 2.6f;
                },
            };

            // 3. SE ASOMA EN SILENCIO POR ESQUINAS Y MARCOS (pasillo central: alguien cruza mientras él observa desde el marco).
            yield return new Take
            {
                Name = "guest_asoma", Seconds = 7.0f, Lead = 1.0f,
                Set = () =>
                {
                    ClearStage();
                    House(1.25f, 0.42f, 0f);
                    Stand(Creature("huesped").transform, V(-1.45f, 0f, -2.35f), 145f);
                },
                Play = t =>
                {
                    chemist.Go("Andar", 1.18f * (t + 1.0f), V(0.55f, 0f, -1.5f), V(0.55f, 0f, -12.5f));
                    chemist.Look = V(0.55f, 1.45f, -14f);
                    var g = Creature("huesped");
                    g.State = CreatureState.Stalk;
                    // Primero asoma pegado a la pared mirando pasar al químico; cuando se aleja, sale al centro del pasillo detrás de él.
                    float emerge = Ease((t - 3.0f) / 3.2f);
                    Vector3 pos = Vector3.Lerp(V(-1.45f, 0f, -2.35f), V(0.25f, 0f, -4.4f), emerge);
                    Stand(g.transform, pos, Mathf.LerpAngle(145f, 178f, emerge));
                    g.Look = t < 5.0f ? chemist.At(CharacterBone.Head) : cam.transform.position;
                    Eye(V(0.2f, 1.62f, -11.4f), Vector3.Lerp(V(-0.35f, 1.38f, -4.0f), V(0.15f, 1.58f, -4.4f), emerge),
                        Mathf.Lerp(48f, 36f, emerge), 2.4f, archiveCool);
                    contra.transform.position = V(-0.6f, 2.3f, -4.8f);
                    contra.intensity = 2.4f;
                },
            };

            // 4. CONTENCIÓN · CELDA 02 ("Dice que no está enfermo: dice que es una puerta y alguien tiene que sujetarla").
            yield return new Take
            {
                Name = "guest_celda", Seconds = 7.5f, Lead = 1.2f,
                Set = () =>
                {
                    ClearStage();
                    House(1.35f, 0.48f, 0f);
                    Stand(Creature("huesped").transform, V(-10.1f, 0.08f, 24.4f), 180f);
                },
                Play = t =>
                {
                    var g = Creature("huesped");
                    g.State = t < 3.6f ? CreatureState.Roam : CreatureState.Alert;
                    if (t < 3.6f)
                    {
                        float sway = Mathf.Sin(t * 0.9f) * 0.45f;
                        Stand(g.transform, V(-10.1f + sway, 0.08f, 24.4f), 180f + sway * 18f);
                        g.Look = V(-13f, 1.3f, 22f);
                    }
                    else
                    {
                        float approach = Ease((t - 3.6f) / 2.8f);
                        Stand(g.transform, Vector3.Lerp(V(-10.1f, 0.08f, 24.4f), V(-9.95f, 0.08f, 23.38f), approach), 180f);
                        g.Look = cam.transform.position;
                    }
                    float zoom = Ease((t - 3.2f) / 3.8f);
                    Eye(Vector3.Lerp(V(-9.8f, 1.56f, 18.8f), V(-9.9f, 1.62f, 20.4f), zoom),
                        V(-10.0f, Mathf.Lerp(1.52f, 1.86f, zoom), 23.6f), Mathf.Lerp(44f, 33f, zoom), 0f, coldNight);
                    aid.transform.position = V(-4.2f, 2.7f, 20.5f); // lateral para no reflejar en el cristal
                    aid.intensity = 6.0f;
                    contra.transform.position = V(-9.8f, 2.35f, 23.6f);
                    contra.intensity = 2.8f;
                },
            };

            // 5. ACELERA CUANTO MÁS TE VE (pasillo largo de la planta alta: empieza andando despacio y pasa a persecución directa).
            yield return new Take
            {
                Name = "guest_acelera", Seconds = 7.0f, Lead = 0.8f,
                Set = () =>
                {
                    ClearStage();
                    House(0.95f, 0.25f, 0.4f);
                    Stand(Creature("huesped").transform, V(20.0f, Up, 2.6f), 180f);
                },
                Play = t =>
                {
                    bool dip = t is (> 4.2f and < 4.35f) or > 6.55f;
                    House(dip ? 0.1f : 0.95f, dip ? 0.05f : 0.25f, 0.45f);
                    var g = Creature("huesped");
                    // Velocidad creciente: despacio al principio (0,9 m/s) y a la carrera (3,6 m/s) al final, hacia cámara.
                    float dist = t < 2.5f ? t * 0.9f : 2.5f * 0.9f + (t - 2.5f) * (0.9f + (t - 2.5f) * 0.34f);
                    float z = Mathf.Max(-9.0f, 2.6f - dist); // llega con el corte; más cerca se le ven las mangas huecas
                    Stand(g.transform, V(20.0f, Up, z), 180f);
                    g.State = t < 2.6f ? CreatureState.Roam : t < 5.6f ? CreatureState.Stalk : CreatureState.Chase;
                    g.Look = cam.transform.position;
                    float tremble = t > 4.5f ? (t - 4.5f) * 0.008f : 0f;
                    HandheldEye(V(20.1f, Up + 1.54f, -12.4f), V(20.0f, Mathf.Lerp(Up + 1.48f, g.Head != null ? g.Head.position.y + 0.02f : Up + 1.9f, Ease((t - 3.2f) / 2f)), z), Mathf.Lerp(46f, 38f, Ease(t / 6.5f)),
                        dip ? 0.4f : 2.6f, coldNight, t, tremble, 14.2f);
                    contra.transform.position = V(20.0f, Up + 2.4f, z - 1.8f);
                    contra.intensity = dip ? 0.3f : 2.6f;
                },
            };

            // 6. REGISTRA Y APRENDE (Vestuarios, x -14..-6, z -24..-15: revisa taquillas en la penumbra y se inclina mirando a cámara).
            yield return new Take
            {
                Name = "guest_registra", Seconds = 6.5f, Lead = 0.8f,
                Set = () =>
                {
                    ClearStage();
                    House(0.30f, 0.20f, 0.50f);
                    Stand(Creature("huesped").transform, V(-8.2f, 0f, -16.8f), 180f); // por el pasillo libre, a la vista desde el principio
                },
                Play = t =>
                {
                    var g = Creature("huesped");
                    if (t < 3.6f)
                    {
                        g.State = CreatureState.Stalk;
                        Along(g.transform, t * 0.92f, V(-8.2f, 0f, -16.8f), V(-8.2f, 0f, -18.8f), V(-8.35f, 0f, -20.4f));
                        g.Look = t < 2.6f ? V(-10.2f, 1.2f, -19.4f) : cam.transform.position;
                    }
                    else
                    {
                        g.State = CreatureState.Alert;
                        g.Look = cam.transform.position;
                        g.Lean = Ease((t - 3.6f) / 1.4f) * 18f;
                    }
                    HandheldEye(V(-8.5f, 1.35f, -23.1f), g.Head != null ? g.Head.position : V(-8.35f, 1.6f, -20.4f),
                        Mathf.Lerp(52f, 32f, Ease((t - 3.0f) / 3.0f)), 2.6f, coldNight, t, 0.004f, 18.7f);
                    contra.transform.position = g.transform.position + V(0.7f, 2.2f, -1.5f);
                    contra.intensity = 3.0f;
                },
            };
        }
    }
}
#endif
