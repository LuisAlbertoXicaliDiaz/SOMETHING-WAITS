#if UNITY_EDITOR
using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cinta 5: «Verano en la 02 · Cuaderno de campo» (19 AGO 1991).
    /// Muestra la vida en la Estación Forestal 02 antes del cierre y la relación entre Vanesa y su abuelo Andrés,
    /// con pequeños presagios del cocinero de la cámara fría (El Carnicero).
    /// </summary>
    public sealed partial class ForestVhsTapeRecorder
    {
        private IEnumerable<Take> FifthTape()
        {
            HideDecalGroups(true);
            var warmGold = new Color(1.0f, 0.88f, 0.72f);
            var warmFire = new Color(1.0f, 0.74f, 0.48f);
            var warmRoom = new Color(1.0f, 0.92f, 0.80f);
            var coolCook = new Color(0.82f, 0.90f, 0.96f);
            var duskBlue = new Color(0.76f, 0.80f, 0.96f);

            TapeActor porter = Staff("Mozo"), worker = Staff("Operario"), intern = Staff("Becaria"),
                      helper = Staff("Ayudante"), chemist = Staff("Quimico"), guard = Staff("Guardia");

            Vector3 EyesH(ForestHeroActor a) => a.At(CharacterBone.Head) + Vector3.up * 0.06f;
            Vector3 EyesS(TapeActor a) => a.At(CharacterBone.Head) + Vector3.up * 0.06f;

            // 1. LLEGADA: puerta y carretera al atardecer dorado. Andrés recibe a Vanesa junto a la camioneta verde.
            yield return new Take
            {
                Name = "f5_llegada", Seconds = 7.5f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.0075f, indoor: 1.4f, rain: 0f);
                    andres.Stand(GroundAt(1.35f, -36.8f), -160f);
                    rim.transform.position = V(-1.6f, 2.8f, -40.5f);
                    rim.color = new Color(1.0f, 0.76f, 0.48f);
                    rim.intensity = 2.6f;
                },
                Play = t =>
                {
                    bool arrived = vanesa.Go("Andar", 1.22f * Mathf.Max(0f, t + 0.6f), Ground,
                        PathPt(-1.4f, -43.2f), PathPt(-0.1f, -39.2f), PathPt(0.45f, -36.8f));
                    if (arrived) vanesa.Do("Reposo", 0.35f);
                    vanesa.Look = EyesH(andres);
                    andres.Do(t > 4.2f ? "FixStrap" : "Reposo");
                    andres.Look = EyesH(vanesa);
                    float k = Ease(t / 7.5f);
                    Vector3 from = Vector3.Lerp(V(2.8f, 1.92f, -46.8f), V(1.65f, 1.62f, -41.4f), k);
                    Vector3 look = Vector3.Lerp(V(-0.6f, 1.45f, -38.8f), V(0.85f, 1.38f, -36.6f), k);
                    HandheldEye(from, look, Mathf.Lerp(50f, 44f, k), 1.8f, warmGold, t, 0.005f, 1.1f);
                },
            };

            // 2. HOGUERA DE LA ACAMPADA: Andrés y Vanesa comparten el fuego entre las tiendas al caer la tarde.
            yield return new Take
            {
                Name = "f5_hoguera_abuelo", Seconds = 9.5f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.0085f, indoor: 1.4f, rain: 0f);
                    andres.Stand(GroundAt(-25.35f, -25.60f), 148f);
                    vanesa.Stand(GroundAt(-24.05f, -24.85f), -162f);
                    rim.transform.position = V(-24.0f, 1.15f, -26.8f);
                    rim.color = new Color(1.0f, 0.56f, 0.22f);
                    rim.intensity = 5.5f;
                },
                Play = t =>
                {
                    andres.Do(t is > 2.2f and < 5.4f ? "RollShoulders" : t > 6.5f ? "HandOnHip" : "Reposo");
                    vanesa.Do(t is > 1.0f and < 3.6f ? "FixGlasses" : t is > 4.5f and < 8.0f ? "LookAround" : "Reposo");
                    andres.Look = t > 7.2f ? cam.transform.position : EyesH(vanesa);
                    vanesa.Look = t is > 4.8f and < 7.2f ? V(-24.0f, 0.5f, -27.0f) : EyesH(andres);
                    float ang = Mathf.Lerp(-0.22f, 0.08f, Ease(t / 9.5f));
                    Vector3 center = GroundAt(-24.45f, -25.6f) + Vector3.up * 1.32f;
                    Vector3 camAt = center + new Vector3(Mathf.Sin(ang) * 4.9f, 0.30f, -Mathf.Cos(ang) * 4.9f);
                    HandheldEye(camAt, center, 44f, 1.55f, warmFire, t, 0.004f, 2.4f);
                },
            };

            // 3. PASEO POR EL SENDERO: abuelo y nieta caminando juntos bajo los pinos junto a las cabañas.
            yield return new Take
            {
                Name = "f5_sendero_paseo", Seconds = 8.5f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.0085f, indoor: 1.4f, rain: 0f);
                    rim.color = new Color(1.0f, 0.72f, 0.42f);
                    rim.intensity = 2.4f;
                },
                Play = t =>
                {
                    float walk = 1.12f * (t + 0.8f);
                    andres.Go("Andar", walk, Ground, PathPt(-33.5f, 12.1f), PathPt(-29.0f, 11.4f), PathPt(-24.5f, 10.9f));
                    vanesa.Go("Andar", walk + 0.15f, Ground, PathPt(-33.1f, 13.05f), PathPt(-28.7f, 12.35f), PathPt(-24.2f, 11.85f));
                    andres.Look = t is > 2.2f and < 5.0f ? EyesH(vanesa) : null;
                    vanesa.Look = t is > 3.2f and < 6.4f ? EyesH(andres) : V(-29.8f, 1.6f, 15.2f);
                    Vector3 mid = (andres.transform.position + vanesa.transform.position) * 0.5f;
                    rim.transform.position = mid + V(-2.4f, 2.5f, 2.2f);
                    Vector3 camAt = mid + V(2.9f, 1.52f, -3.1f);
                    HandheldEye(camAt, mid + Vector3.up * 1.32f, 46f, 2.0f, warmGold, t, 0.006f, 3.8f);
                },
            };

            // 4. LAGO Y EMBARCADERO: junto a la orilla y el bote, Andrés mira el reloj y el agua.
            yield return new Take
            {
                Name = "f5_lago_muelle", Seconds = 8.5f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.0095f, indoor: 1.4f, rain: 0f);
                    // Orilla oeste del embarcadero, con el bote y el agua detrás.
                    andres.Stand(GroundAt(-5.9f, 25.0f), 18f);
                    vanesa.Stand(GroundAt(-4.8f, 25.3f), -12f);
                    rim.transform.position = V(-3.5f, 2.4f, 28.5f);
                    rim.color = new Color(1.0f, 0.72f, 0.50f);
                    rim.intensity = 2.8f;
                },
                Play = t =>
                {
                    andres.Do(t is > 2.0f and < 5.5f ? "CheckWrist" : "Reposo");
                    vanesa.Do(t is > 1.2f and < 5.8f ? "LookAround" : "FixStrap");
                    andres.Look = t < 2.2f ? V(-3.0f, 0.2f, 30.0f) : EyesH(vanesa);
                    vanesa.Look = t > 6.2f ? EyesH(andres) : V(2.0f, 0.4f, 35.0f);
                    float k = Ease(t / 8.5f);
                    Vector3 from = Vector3.Lerp(V(-6.9f, 1.55f, 21.8f), V(-6.4f, 1.52f, 22.8f), k);
                    Vector3 look = Vector3.Lerp(V(-4.9f, 1.25f, 25.5f), V(-4.4f, 1.32f, 26.2f), k);
                    HandheldEye(from, look, 50f, 2.1f, warmGold, t, 0.004f, 4.9f);
                },
            };

            // 5. TORRE DE VIGILANCIA: dentro de la caseta acristalada (y = 10.4), Vanesa aprende a leer el monte.
            yield return new Take
            {
                Name = "f5_torre_vigia", Seconds = 9.0f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.0075f, indoor: 1.5f, rain: 0f);
                    const float y = 10.4f;
                    vanesa.Stand(V(10.85f, y, -16.25f), 178f);
                    andres.Stand(V(12.20f, y, -16.05f), -162f);
                    rim.transform.position = V(11.4f, y + 2.2f, -13.6f);
                    rim.color = new Color(1.0f, 0.72f, 0.42f);
                    rim.intensity = 3.2f;
                },
                Play = t =>
                {
                    vanesa.Do(t is > 1.8f and < 5.6f ? "TouchEar" : "LookAround");
                    andres.Do(t is > 3.0f and < 6.4f ? "HandOnHip" : "Reposo");
                    vanesa.Look = t < 5.8f ? V(11.0f, 10.8f, -24.0f) : EyesH(andres);
                    andres.Look = t < 4.4f ? EyesH(vanesa) : V(11.5f, 11.4f, -24.0f);
                    float k = Ease(t / 9.0f);
                    const float y = 10.4f;
                    Vector3 from = Vector3.Lerp(V(9.6f, y + 1.52f, -13.1f), V(10.5f, y + 1.50f, -13.6f), k);
                    Vector3 look = Vector3.Lerp(V(11.4f, y + 1.35f, -16.4f), V(11.2f, y + 1.40f, -16.8f), k);
                    HandheldEye(from, look, 54f, 2.2f, warmGold, t, 0.003f, 5.5f);
                },
            };

            // 6. COMEDOR: vida cotidiana del campamento (solo mesas derechas, lejos de la mesa volcada en -25,-7.4).
            yield return new Take
            {
                Name = "f5_comedor_vida", Seconds = 8.0f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.0085f, indoor: 1.55f, rain: 0f);
                    intern.Stand(V(-27.2f, 0f, -13.2f), 115f);
                    helper.Stand(V(-25.8f, 0f, -12.1f), -55f);
                    rim.transform.position = V(-26.8f, 2.6f, -13.6f);
                    rim.color = warmRoom;
                    rim.intensity = 2.6f;
                },
                Play = t =>
                {
                    intern.Do("Reposo");
                    helper.Do("Cruzados");
                    intern.Face("Sonrisa", 0.72f);
                    helper.Face("Sonrisa", 0.65f);
                    intern.Look = t < 4.5f ? EyesS(helper) : EyesS(worker);
                    helper.Look = EyesS(intern);
                    if (worker.Go("Andar", 1.12f * (t + 0.6f), V(-23.0f, 0f, -10.6f), V(-26.4f, 0f, -10.8f), V(-29.8f, 0f, -11.4f)))
                        worker.Do("Reposo", 0.3f);
                    CrateFor(worker);
                    float k = Ease(t / 8.0f);
                    HandheldEye(Vector3.Lerp(V(-23.2f, 1.58f, -14.8f), V(-24.4f, 1.54f, -14.4f), k),
                        Vector3.Lerp(V(-26.8f, 1.25f, -12.3f), V(-27.8f, 1.25f, -11.8f), k), 54f, 2.2f, warmRoom, t, 0.004f, 6.2f);
                },
            };

            // 7. COCINA · EL COCINERO: el mozo deja cajas; al fondo, en la puerta de la cámara fría, se intuye la silueta quieta.
            yield return new Take
            {
                Name = "f5_cocina_cocinero", Seconds = 8.5f, Lead = 1.0f,
                Set = () =>
                {
                    DuskWarm(fog: 0.009f, indoor: 1.35f, rain: 0f);
                    SetDoorAngle("Camara", -46f);
                    var pig = Butcher();
                    Stand(pig.transform, V(-33.4f, 0f, -7.85f), 180f);
                    pig.Shown = CreatureState.Roam;
                    pig.LookAt = V(-33.4f, 1.2f, -12.0f);
                    rim.transform.position = V(-33.4f, 2.3f, -8.3f);
                    rim.color = new Color(0.55f, 0.72f, 0.88f);
                    rim.intensity = 1.4f;
                },
                Play = t =>
                {
                    bool stop = porter.Go("Andar", 1.15f * Mathf.Min(t + 0.6f, 3.2f), V(-31.8f, 0f, -13.4f), V(-33.5f, 0f, -13.4f), V(-33.8f, 0f, -10.8f));
                    if (stop) porter.Do("Reposo", 0.35f);
                    CarrySafe(porter, t < 3.6f);
                    porter.Look = t > 2.8f ? V(-33.4f, 1.3f, -7.85f) : null;
                    var pig = Butcher();
                    pig.Shown = CreatureState.Roam;
                    pig.LookAt = porter.At(CharacterBone.Head);
                    float k = Ease((t - 2.6f) / 4.8f);
                    HandheldEye(Vector3.Lerp(V(-34.9f, 1.56f, -14.0f), V(-34.1f, 1.48f, -12.2f), k),
                        Vector3.Lerp(V(-33.4f, 1.22f, -10.8f), V(-33.4f, 1.15f, -7.9f), k), Mathf.Lerp(52f, 40f, k), 1.9f, coolCook, t, 0.004f, 7.1f);
                },
            };

            // 8. COLONIA DEL OESTE AL ANOCHECER: último rato tranquilo junto al fuego de las cabañas del oeste.
            yield return new Take
            {
                Name = "f5_colonia_noche", Seconds = 8.5f, Lead = 1.0f,
                Set = () =>
                {
                    TwilightWarm(fog: 0.012f, indoor: 1.3f, rain: 0f);
                    andres.Stand(GroundAt(-56.2f, 11.45f), 152f);
                    vanesa.Stand(GroundAt(-54.7f, 11.35f), -148f);
                    rim.transform.position = GroundAt(-55.5f, 9.6f) + Vector3.up * 1.1f;
                    rim.color = new Color(1.0f, 0.54f, 0.22f);
                    rim.intensity = 6.2f;
                },
                Play = t =>
                {
                    andres.Do(t is > 2.0f and < 6.0f ? "RubNeck" : "Reposo");
                    vanesa.Do(t is > 1.5f and < 4.5f ? "WipeForehead" : "HandOnHip");
                    andres.Look = EyesH(vanesa);
                    vanesa.Look = t is > 5.0f ? EyesH(andres) : GroundAt(-55.5f, 9.6f) + Vector3.up * 0.6f;
                    float k = Ease(t / 8.5f);
                    Vector3 from = Vector3.Lerp(V(-54.2f, 1.55f, 6.2f), V(-56.3f, 1.50f, 6.4f), k);
                    Vector3 look = GroundAt(-55.6f, 10.4f) + Vector3.up * 1.25f;
                    HandheldEye(from, look, 46f, 1.35f, warmFire, t, 0.004f, 8.2f);
                },
            };

            // 9. BÚNKER · PRIMERAS GOTAS: ya es de noche; el personal mete cajas selladas con prisa.
            yield return new Take
            {
                Name = "f5_bunker_aviso", Seconds = 7.5f, Lead = 1.0f,
                Set = () =>
                {
                    TwilightWarm(fog: 0.015f, indoor: 1.3f, rain: 0.28f);
                    guard.Stand(GroundAt(34.9f, 22.8f), 165f);
                    rim.transform.position = V(36.4f, 2.7f, 23.6f);
                    rim.color = new Color(0.75f, 0.90f, 1.0f);
                    rim.intensity = 3.2f;
                },
                Play = t =>
                {
                    guard.Do("Cruzados");
                    guard.Look = t < 3.4f ? EyesS(chemist) : V(31.0f, 1.5f, 20.0f);
                    bool inside = chemist.Go("Andar", 1.25f * (t + 0.5f), Ground,
                        PathPt(36.4f, 19.6f), PathPt(36.4f, 23.6f), PathPt(36.4f, 26.2f));
                    if (inside) chemist.Do("Reposo", 0.3f);
                    CrateFor(chemist);
                    float k = Ease(t / 7.5f);
                    HandheldEye(Vector3.Lerp(V(39.4f, 1.62f, 19.2f), V(38.1f, 1.56f, 20.4f), k),
                        Vector3.Lerp(V(36.2f, 1.28f, 23.4f), V(36.2f, 1.32f, 24.4f), k), 48f, 1.85f, duskBlue, t, 0.006f, 9.0f);
                },
            };

            // 10. ÚLTIMA NOCHE · SILUETA JUNTO AL FUEGO: Vanesa nota algo entre los pinos y se gira; la silueta se levanta despacio.
            yield return new Take
            {
                Name = "f5_humo_torre", Seconds = 9.5f, Lead = 1.0f,
                Set = () =>
                {
                    NightStorm(fog: 0.019f, indoor: 1.2f, rain: 0.18f, moonInt: 2.8f);
                    vanesa.Stand(GroundAt(-25.8f, -31.2f), -68f);
                    var pig = Butcher();
                    Stand(pig.transform, GroundAt(-33.6f, -28.6f), 112f);
                    pig.Shown = CreatureState.Roam;
                    rim.transform.position = V(-33.6f, 2.3f, -28.0f);
                    rim.color = new Color(0.86f, 0.62f, 0.44f);
                    rim.intensity = 3.2f;
                },
                Play = t =>
                {
                    vanesa.Do(t is > 2.4f and < 6.0f ? "LookBehind" : "Reposo");
                    vanesa.Brow(t > 2.2f ? 0.8f : 0.2f);
                    vanesa.Look = t < 5.0f ? GroundAt(-33.6f, -28.6f) + Vector3.up * 1.4f : cam.transform.position;
                    var pig = Butcher();
                    pig.Shown = t > 3.8f ? CreatureState.Alert : CreatureState.Roam;
                    pig.LookAt = vanesa.At(CharacterBone.Head);
                    float k = Ease((t - 2.8f) / 5.5f);
                    Vector3 from = Vector3.Lerp(V(-23.2f, 1.56f, -32.2f), V(-24.4f, 1.52f, -31.8f), k);
                    Vector3 look = Vector3.Lerp(V(-29.2f, 1.35f, -30.0f), GroundAt(-33.6f, -28.6f) + Vector3.up * 1.42f, k);
                    HandheldEye(from, look, Mathf.Lerp(48f, 34f, k), 1.45f, duskBlue, t, 0.005f, 10.4f);
                },
            };
        }

        private void CarrySafe(TapeActor who, bool holding)
        {
            if (holding) CrateFor(who);
            else NoCrate();
        }
    }
}
#endif
