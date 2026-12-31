#if UNITY_EDITOR
using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cinta 6: «Expediente 08 · Los ensayos de la 02 (The Butcher)».
    /// Documental nocturno y clasificado de la Estación Forestal 02 bajo lluvia y niebla:
    /// quietud vs. movimiento, cómo se levanta hueso a hueso, el matadero, la cabaña 8, la ronda de Andrés y el epílogo de Vanesa.
    /// </summary>
    public sealed partial class ForestVhsTapeRecorder
    {
        private IEnumerable<Take> SixthTape()
        {
            HideDecalGroups(false);
            var coldDoc = new Color(0.76f, 0.86f, 0.94f);
            var bunkerGreen = new Color(0.72f, 0.92f, 0.82f);
            var rainSteel = new Color(0.70f, 0.80f, 0.92f);
            var sickWarm = new Color(0.96f, 0.78f, 0.56f);
            var dawnGrey = new Color(0.84f, 0.88f, 0.92f);

            TapeActor guard = Staff("Guardia"), porter = Staff("Mozo"), worker = Staff("Operario"),
                      helper = Staff("Ayudante"), chemist = Staff("Quimico");

            Vector3 EyesS(TapeActor a) => a.At(CharacterBone.Head) + Vector3.up * 0.06f;

            // 1. BÚNKER · SALA DE CONTENCIÓN: El Carnicero agachado a cuatro patas junto a los tanques; un guardia observa.
            yield return new Take
            {
                Name = "f6_intro_bunker", Seconds = 9.5f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.012f, indoor: 1.15f, rain: 0f, moonInt: 0.6f);
                    guard.Stand(V(33.9f, 0f, 32.1f), 62f);
                    var pig = Butcher();
                    Stand(pig.transform, V(37.6f, 0f, 33.4f), -122f);
                    pig.Shown = CreatureState.Feed;
                    rim.transform.position = V(38.1f, 2.3f, 34.4f);
                    rim.color = new Color(0.55f, 0.92f, 0.72f);
                    rim.intensity = 3.2f;
                },
                Play = t =>
                {
                    guard.Do("Cruzados");
                    guard.Look = Butcher().transform.position + Vector3.up * 0.8f;
                    var pig = Butcher();
                    pig.Shown = t > 5.8f ? CreatureState.Roam : CreatureState.Feed;
                    pig.LookAt = t > 5.8f ? cam.transform.position : V(37.0f, 0.2f, 32.8f);
                    if (t > 6.2f && Once("bunker_grunt")) pig.Grunt();
                    float k = Ease(t / 9.5f);
                    Vector3 from = Vector3.Lerp(V(33.6f, 1.48f, 31.3f), V(35.1f, 1.24f, 31.8f), k);
                    Vector3 look = Vector3.Lerp(V(37.2f, 0.98f, 33.5f), V(37.5f, 0.88f, 33.4f), k);
                    HandheldEye(from, look, Mathf.Lerp(54f, 42f, k), 1.65f, bunkerGreen, t, 0.004f, 11.2f);
                },
            };

            // 2. COCINA · CÁMARA FRÍA: la puerta de acero golpea desde dentro; El Carnicero embiste el marco.
            yield return new Take
            {
                Name = "f6_caminata_cocina", Seconds = 9.0f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.014f, indoor: 1.05f, rain: 0f, moonInt: 0.6f);
                    SetDoorAngle("Camara", -28f);
                    var pig = Butcher();
                    Stand(pig.transform, V(-33.4f, 0f, -8.3f), 180f);
                    pig.Shown = CreatureState.Alert;
                    rim.transform.position = V(-33.4f, 2.2f, -7.8f);
                    rim.color = new Color(0.55f, 0.78f, 0.96f);
                    rim.intensity = 2.6f;
                },
                Play = t =>
                {
                    if (t < 3.4f)
                    {
                        porter.Go("Deprisa", 1.55f * (t + 0.2f), V(-33.2f, 0f, -10.8f), V(-33.6f, 0f, -13.6f), V(-31.8f, 0f, -13.6f));
                        porter.Look = V(-33.4f, 1.4f, -8.3f);
                    }
                    else
                    {
                        porter.Do("Susto", 0.2f);
                        porter.Look = V(-33.4f, 1.4f, -8.3f);
                    }
                    var pig = Butcher();
                    pig.Shown = t > 2.2f ? CreatureState.Attack : CreatureState.Alert;
                    pig.LookAt = porter.At(CharacterBone.Head);
                    if (t > 4.2f && Once("camara_golpe_1")) pig.OnActed(CreatureAction.Strike);
                    if (t > 5.8f && Once("camara_golpe_2")) pig.OnActed(CreatureAction.WindUp);
                    if (t > 6.7f && Once("camara_golpe_3")) pig.OnActed(CreatureAction.Strike);
                    if (t > 3.6f) AlongGround(pig.transform, Mathf.Min(1.25f, (t - 3.6f) * 0.9f), V(-33.4f, 0f, -8.3f), V(-33.4f, 0f, -9.4f));
                    float k = Ease((t - 2.0f) / 5.5f);
                    HandheldEye(Vector3.Lerp(V(-34.9f, 1.52f, -14.2f), V(-34.0f, 1.40f, -12.1f), k),
                        Vector3.Lerp(V(-33.3f, 1.25f, -10.2f), V(-33.4f, 1.32f, -8.8f), k), Mathf.Lerp(54f, 40f, k), 1.75f, coldDoc, t, 0.008f, 12.1f);
                },
            };

            // 3. ENSAYO 08-B · QUIETUD: el operario se queda inmóvil en la oscuridad; El Carnicero pasa oliéndole a cuatro patas sin atacar.
            yield return new Take
            {
                Name = "f6_prueba_quietud", Seconds = 10.5f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.025f, indoor: 1.0f, rain: 0.65f, moonInt: 2.6f);
                    worker.Stand(GroundAt(-23.1f, 12.2f), -135f);
                    rim.transform.position = GroundAt(-21.5f, 11.4f) + Vector3.up * 2.5f;
                    rim.color = new Color(0.62f, 0.78f, 0.96f);
                    rim.intensity = 3.2f;
                },
                Play = t =>
                {
                    worker.Do("Reposo");
                    worker.Face("Miedo", 0.85f);
                    var pig = Butcher();
                    pig.Shown = CreatureState.Roam;
                    float walked = 0.85f * Mathf.Max(0f, t + 0.4f);
                    AlongGround(pig.transform, walked, PathPt(-26.8f, 10.9f), PathPt(-22.2f, 10.9f), PathPt(-18.0f, 11.1f));
                    worker.Look = pig.transform.position + Vector3.up * 0.7f;
                    pig.LookAt = t is > 4.0f and < 6.4f ? worker.transform.position + Vector3.up * 0.4f : null;
                    if (t > 4.8f && Once("quietud_grunt")) pig.Grunt();
                    float k = Ease(t / 10.5f);
                    Vector3 from = Vector3.Lerp(V(-19.5f, 1.48f, 8.6f), V(-20.4f, 1.42f, 8.8f), k);
                    Vector3 look = Vector3.Lerp(GroundAt(-23.6f, 11.3f) + Vector3.up * 0.9f, GroundAt(-21.2f, 11.2f) + Vector3.up * 0.9f, k);
                    HandheldEye(from, look, 48f, 1.65f, rainSteel, t, 0.005f, 13.3f);
                },
            };

            // 4. ENSAYO 08-C · DESPERTAR: alguien corre frente a la estación; se levanta hueso a hueso, chilla, persigue y golpea.
            yield return new Take
            {
                Name = "f6_prueba_despertar", Seconds = 11.5f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.023f, indoor: 1.0f, rain: 0.75f, moonInt: 2.7f);
                    var pig = Butcher();
                    Stand(pig.transform, GroundAt(-6.8f, -14.0f), 88f);
                    pig.Shown = CreatureState.Roam;
                    rim.transform.position = GroundAt(-2.2f, -13.2f) + Vector3.up * 2.8f;
                    rim.color = new Color(1.0f, 0.62f, 0.34f);
                    rim.intensity = 4.2f;
                },
                Play = t =>
                {
                    var pig = Butcher();
                    if (t < 3.6f)
                    {
                        helper.Go("Correr", 1.35f * Mathf.Max(0f, t + 0.2f), Ground,
                            PathPt(-4.8f, -13.0f), PathPt(-1.8f, -13.8f), PathPt(-0.2f, -14.0f));
                        helper.Face("Miedo", 1f);
                        helper.Look = pig.transform.position + Vector3.up * 1.1f;
                    }
                    else if (!helper.Loose)
                    {
                        helper.Do("Susto", 0.15f);
                        helper.Face("Grito", 1f);
                        helper.Look = pig.transform.position + Vector3.up * 1.5f;
                    }

                    if (t < 1.3f)
                    {
                        pig.Shown = CreatureState.Roam;
                        pig.LookAt = helper.At(CharacterBone.Head);
                    }
                    else if (t < 4.3f)
                    {
                        pig.Shown = CreatureState.Alert;
                        pig.LookAt = helper.At(CharacterBone.Head);
                        if (t > 2.3f && Once("despertar_chilla")) pig.OnActed(CreatureAction.Screech);
                    }
                    else if (t < 6.4f)
                    {
                        pig.Shown = CreatureState.Chase;
                        pig.LookAt = helper.At(CharacterBone.Head);
                        AlongGround(pig.transform, (t - 4.3f) * 2.85f, GroundAt(-6.8f, -14.0f), helper.transform.position - V(0.85f, 0f, 0f));
                    }
                    else
                    {
                        pig.Shown = CreatureState.Attack;
                        pig.LookAt = helper.transform.position + Vector3.up * 0.6f;
                        if (t > 6.45f && Once("despertar_alza")) pig.OnActed(CreatureAction.WindUp);
                        if (t > 7.35f && Once("despertar_golpe"))
                        {
                            pig.OnActed(CreatureAction.Strike);
                            Vector3 hit = helper.At(CharacterBone.Chest);
                            helper.Drop(V(1.6f, 0.2f, -0.5f), hit, V(3.6f, -0.6f, -1.2f) * 65f, 0.18f);
                            blood.Burst(hit, V(1.0f, 0.2f, -0.35f), 42, 4.2f, 0.65f);
                            blood.Pool(helper.transform.position + V(0.4f, 0f, -0.1f), 1.45f, 3.6f);
                        }
                    }

                    Vector3 focus = Vector3.Lerp(GroundAt(-5.4f, -13.5f), GroundAt(0.2f, -14.0f), Ease((t - 2.0f) / 5.0f));
                    Vector3 from = Vector3.Lerp(V(-3.4f, 1.56f, -19.8f), V(-0.6f, 1.48f, -19.4f), Ease(t / 11.5f));
                    HandheldEye(from, focus + Vector3.up * 1.15f, Mathf.Lerp(52f, 44f, Ease((t - 4.5f) / 3.5f)), 1.95f, rainSteel, t, t is > 4.3f and < 7.6f ? 0.015f : 0.006f, 14.5f);
                },
            };

            // 5. EL MATADERO (-36.4, -27.4): caretas de cerdo clavadas, pileta de sangre, costillar colgando y El Carnicero emergiendo.
            yield return new Take
            {
                Name = "f6_matadero", Seconds = 10.5f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.022f, indoor: 1.0f, rain: 0.80f, moonInt: 2.7f);
                    rim.transform.position = GroundAt(-36.4f, -27.4f) + V(0.6f, 2.4f, -1.6f);
                    rim.color = new Color(0.86f, 0.34f, 0.30f);
                    rim.intensity = 3.2f;
                },
                Play = t =>
                {
                    var pig = Butcher();
                    pig.Shown = t > 3.6f ? CreatureState.Alert : CreatureState.Roam;
                    float move = Mathf.Clamp01((t - 1.5f) / 4.2f) * 2.4f;
                    AlongGround(pig.transform, move, PathPt(-38.6f, -29.2f), PathPt(-36.6f, -27.8f));
                    pig.LookAt = t > 5.0f ? cam.transform.position : GroundAt(-36.4f, -27.4f) + Vector3.up * 1.2f;
                    if (t > 6.8f && Once("matadero_grunt")) pig.Grunt();
                    float arc = Mathf.Lerp(-0.55f, 0.35f, Ease(t / 10.5f));
                    Vector3 center = GroundAt(-36.4f, -27.4f) + Vector3.up * 1.45f;
                    Vector3 from = center + new Vector3(Mathf.Sin(arc) * 4.9f, 0.08f, Mathf.Cos(arc) * 4.9f);
                    HandheldEye(from, center, 48f, 1.85f, rainSteel, t, 0.008f, 15.2f);
                },
            };

            // 6. CABAÑA 8 (-58, -18): sillas mirando a la pared; la luz parpadea y El Carnicero cierra la puerta.
            yield return new Take
            {
                Name = "f6_cabana8", Seconds = 10.0f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.018f, indoor: 0.9f, rain: 0.65f, moonInt: 1.6f);
                    SetDoorAngle("Cabana8", -85f);
                    rim.transform.position = V(-55.6f, 2.2f, -18.0f);
                    rim.color = new Color(0.95f, 0.56f, 0.36f);
                    rim.intensity = 2.6f;
                },
                Play = t =>
                {
                    var pig = Butcher();
                    bool flashOff = t is > 4.1f and < 4.55f or > 6.6f and < 6.82f;
                    if (t < 3.6f)
                    {
                        chemist.Go("Andar", 0.95f * (t + 0.3f), V(-55.4f, 0f, -18.0f), V(-57.6f, 0f, -18.0f));
                        chemist.Look = V(-60.6f, 1.2f, -18.4f);
                        pig.transform.position = Away;
                    }
                    else
                    {
                        if (!chemist.Loose)
                        {
                            chemist.Do(t > 4.5f ? "Susto" : "Reposo", 0.18f);
                            chemist.Face("Miedo", t > 4.5f ? 1f : 0.4f);
                            chemist.Look = t > 4.5f ? V(-55.5f, 1.6f, -18.0f) : V(-60.6f, 1.2f, -18.4f);
                        }
                        if (t > 4.1f)
                        {
                            Stand(pig.transform, V(-55.55f, 0f, -18.0f), -90f);
                            pig.Shown = t > 5.8f ? CreatureState.Attack : CreatureState.Alert;
                            pig.LookAt = chemist.At(CharacterBone.Head);
                            if (t > 5.85f && Once("cabana8_alza")) pig.OnActed(CreatureAction.WindUp);
                            if (t > 6.55f && Once("cabana8_golpe"))
                            {
                                pig.OnActed(CreatureAction.Strike);
                                Vector3 hit = chemist.At(CharacterBone.Chest);
                                chemist.Drop(V(-1.8f, 0.2f, 0.4f), hit, V(-3.8f, -0.4f, 0.8f) * 60f, 0.16f);
                                blood.Burst(hit, V(-1.0f, 0.25f, 0.25f), 36, 4.0f, 0.65f);
                                blood.Pool(chemist.transform.position + V(-0.3f, 0f, 0f), 1.35f, 3.0f);
                            }
                        }
                    }
                    Vector3 from = Vector3.Lerp(V(-58.8f, 1.48f, -15.9f), V(-58.4f, 1.45f, -16.1f), Ease(t / 10.0f));
                    Vector3 look = t < 4.3f ? V(-58.9f, 1.12f, -18.4f) : V(-56.6f, 1.32f, -18.0f);
                    HandheldEye(from, look, 56f, flashOff ? 0.25f : 1.75f, sickWarm, t, t > 6.5f ? 0.018f : 0.004f, 16.4f);
                },
            };

            // 7. RONDA DE ANDRÉS: junto al farol de las cabañas; mira el reloj, oye un chillido lejano y acelera.
            yield return new Take
            {
                Name = "f6_andres_reloj", Seconds = 9.5f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.022f, indoor: 1.0f, rain: 0.55f, moonInt: 2.5f);
                    andres.Stand(GroundAt(-30.2f, 9.8f), 15f);
                    rim.transform.position = V(-30.4f, 3.1f, 9.2f);
                    rim.color = new Color(1.0f, 0.78f, 0.48f);
                    rim.intensity = 3.8f;
                },
                Play = t =>
                {
                    if (t < 3.6f)
                    {
                        andres.Do("CheckWrist");
                        andres.Brow(0.35f);
                        andres.Look = t > 2.2f ? V(-34.0f, 1.4f, 14.0f) : andres.At(CharacterBone.LeftHand);
                    }
                    else if (t < 5.8f)
                    {
                        andres.Do("LookBehind", 0.25f);
                        andres.Brow(0.95f);
                        andres.Look = V(-38.0f, 1.5f, 12.0f);
                    }
                    else
                    {
                        andres.Go("Deprisa", 1.85f * (t - 5.8f), Ground,
                            PathPt(-30.2f, 9.8f), PathPt(-26.8f, 6.4f), PathPt(-23.2f, 2.2f));
                        andres.Brow(0.9f);
                        andres.Look = null;
                    }
                    Vector3 from = Vector3.Lerp(V(-27.8f, 1.56f, 6.2f), V(-26.2f, 1.52f, 5.4f), Ease(t / 9.5f));
                    Vector3 look = andres.transform.position + Vector3.up * 1.38f;
                    HandheldEye(from, look, 48f, 1.75f, sickWarm, t, 0.005f, 17.8f);
                },
            };

            // 8. A LA MAÑANA SIGUIENTE · CÁMARA VACÍA: rastro de sangre hacia la cámara fría abierta y vacía.
            yield return new Take
            {
                Name = "f6_camara_vacia", Seconds = 9.5f, Lead = 1.0f,
                Set = () =>
                {
                    OvercastCold(fog: 0.014f, indoor: 1.15f);
                    SetDoorAngle("Camara", -82f);
                    blood.Pool(V(-33.4f, 0f, -10.4f), 1.55f, 0.2f);
                    blood.Smear(V(-33.4f, 0f, -9.2f), V(0f, 0f, 1f), 0.72f, 2.3f);
                    blood.Wall(V(-32.85f, 1.25f, -9.16f), Vector3.back, 0.85f, "mano");
                    rim.transform.position = V(-33.4f, 2.3f, -7.2f);
                    rim.color = dawnGrey;
                    rim.intensity = 2.0f;
                },
                Play = t =>
                {
                    bool die = t > 7.4f;
                    if (die) SetMood(
                        new Color(0.18f, 0.22f, 0.26f), new Color(0.06f, 0.08f, 0.12f),
                        new Color(0.66f, 0.74f, 0.82f), 0.8f, new Vector3(0.35f, 0.55f, 0.70f),
                        new Color(0.14f, 0.16f, 0.19f), new Color(0.10f, 0.12f, 0.14f), new Color(0.05f, 0.06f, 0.07f),
                        new Color(0.10f, 0.12f, 0.14f), 0.018f, 0.22f, 0f);
                    float k = Ease(t / 9.5f);
                    Vector3 from = Vector3.Lerp(V(-33.5f, 1.38f, -13.6f), V(-33.4f, 1.22f, -10.5f), k);
                    Vector3 look = Vector3.Lerp(V(-33.4f, 0.72f, -9.6f), V(-33.4f, 1.12f, -6.8f), k);
                    HandheldEye(from, look, 50f, die ? 0.45f : 1.95f, dawnGrey, t, 0.003f, 18.6f);
                },
            };

            // 9. EPÍLOGO · VANESA EN LA VERJA: camina despacio bajo la lluvia, se gira; tras los pinos se levanta El Carnicero.
            yield return new Take
            {
                Name = "f6_epilogo_vanesa", Seconds = 11.0f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.025f, indoor: 1.0f, rain: 0.85f, moonInt: 2.9f);
                    var pig = Butcher();
                    Stand(pig.transform, GroundAt(1.65f, -31.8f), 192f);
                    pig.Shown = CreatureState.Roam;
                    rim.transform.position = V(1.65f, 2.5f, -30.5f);
                    rim.color = new Color(0.76f, 0.86f, 1.0f);
                    rim.intensity = 3.8f;
                },
                Play = t =>
                {
                    bool stopped = vanesa.Go("Andar", 1.08f * Mathf.Min(t + 0.3f, 3.8f), Ground,
                        PathPt(-0.6f, -35.8f), PathPt(-0.9f, -39.9f));
                    if (stopped)
                    {
                        vanesa.Do(t > 4.6f ? "LookBehind" : "Reposo", 0.3f);
                        vanesa.Brow(t > 4.6f ? 0.9f : 0.3f);
                        vanesa.Look = t > 4.6f ? GroundAt(1.65f, -31.8f) + Vector3.up * 1.55f : null;
                    }
                    var pig = Butcher();
                    pig.Shown = t > 4.8f ? CreatureState.Alert : CreatureState.Roam;
                    pig.LookAt = t > 7.8f ? cam.transform.position : vanesa.At(CharacterBone.Head);
                    if (t > 6.8f && Once("epilogo_chilla")) pig.Grunt();
                    float k = Ease((t - 4.2f) / 6.0f);
                    Vector3 from = Vector3.Lerp(V(-2.4f, 1.54f, -43.0f), V(-1.4f, 1.48f, -42.0f), k);
                    Vector3 look = Vector3.Lerp(V(-0.7f, 1.32f, -38.8f), GroundAt(1.2f, -32.4f) + Vector3.up * 1.42f, k);
                    HandheldEye(from, look, Mathf.Lerp(50f, 34f, k), 1.65f, rainSteel, t, 0.005f, 19.3f);
                },
            };
        }
    }
}
#endif
