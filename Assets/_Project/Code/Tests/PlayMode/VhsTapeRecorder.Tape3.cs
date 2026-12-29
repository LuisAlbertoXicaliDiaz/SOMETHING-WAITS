#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Hound;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cinta 3, «Inspección · Bioterio y anexos»: registro interno con cámara de mano semanas antes del escape.
    /// Enfocada en el Bioterio (recepción, jaulas, comedor, corral norte con Dogdi, quirófano y frigorífica)
    /// y zonas que no salieron en «Bienvenida» (muelle de carga, sótano seco con bombas de achique y ala oeste).
    /// </summary>
    public sealed partial class VhsTapeRecorder
    {
        private HoundAnimator tapeHound;
        private Transform[] tapePumpWheels;
        private Quaternion[] tapePumpWheelsRest;

        private HoundAnimator SpawnTapeHound()
        {
            if (tapeHound != null) return tapeHound;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Creatures/Hound.prefab");
            var go = Object.Instantiate(prefab, Away, Quaternion.identity);
            go.name = "Dogdi_Cinta3";
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c is HoundAnimator) continue;
                c.enabled = false;
            }
            if (go.TryGetComponent(out NavMeshAgent nav)) nav.enabled = false;
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            tapeHound = go.GetComponentInChildren<HoundAnimator>(true);
            tapeHound.UpClose = false;
            tapeHound.EyesOpen = true;
            tapeHound.SmileGlow = 0f;
            return tapeHound;
        }

        private void PrepareCleanPreEscapeStage()
        {
            HideStains();
            Renovate();
            cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            // Oculta todo lo que pertenece a después del escape (cadáveres, sangre suelta, candado, agua inundada).
            HideMesh(
                "Rastros_DE", "Alta_Observacion_Sala",
                "Muelle_Detalles_Norte",
                "Alta_Celdas_Manchas", "Alta_Terapia_Manchas", "Alta_Oeste_Pasillo_Manchas",
                "Alta_Archivo_Medico_Manchas", "Alta_Enlace_Oeste_Manchas",
                "Alta_Oeste_Pasillo_Restos", "Alta_Terapia_Sillon", "Bata_Corro",
                "Superficie_Agua"
            );
            foreach (string goName in new[] { "Cuidador_de_noche", "Nota_DiarioNoche", "Candado_CeldaDogdi", "AvisoCelda", "Bata_Corro", "Agua_Sotano" })
            {
                var found = GameObject.Find(goName);
                if (found != null) found.SetActive(false);
            }
            // Abre la reja del corral noreste: antes del incidente no estaba cerrada con candado.
            var gate = GameObject.Find("Puerta_CeldaDogdi");
            if (gate != null)
            {
                var hinge = gate.transform.Find("Hinge");
                if (hinge != null) hinge.localRotation = Quaternion.Euler(0f, 96f, 0f);
            }
            // Desactiva PumpWheels de red para girar manualmente los volantes durante la toma del sótano.
            foreach (var pw in Object.FindObjectsByType<PumpWheels>(FindObjectsInactive.Include)) pw.enabled = false;
            var wheels = new List<Transform>();
            foreach (string wn in new[] { "Volante_Achique_1", "Volante_Achique_5", "Volante_Achique_9" })
            {
                var w = GameObject.Find(wn);
                if (w != null) wheels.Add(w.transform);
            }
            tapePumpWheels = wheels.ToArray();
            tapePumpWheelsRest = tapePumpWheels.Select(w => w.localRotation).ToArray();
        }

        /// <summary>Cámara de mano de inspección: respiración orgánica y leve balanceo al caminar, distinta del trípode y CCTV.</summary>
        private void HandheldEye(Vector3 at, Vector3 look, float fov, float fill, Color tone, float t, float walkBob = 0f, float seed = 0f)
        {
            float sx = (Mathf.PerlinNoise(t * 0.85f + seed, 1.3f) - 0.5f) * 0.032f;
            float sy = (Mathf.PerlinNoise(t * 0.95f + seed, 4.7f) - 0.5f) * 0.026f + Mathf.Sin(t * 6.8f) * walkBob;
            float roll = (Mathf.PerlinNoise(t * 0.7f + seed, 9.1f) - 0.5f) * 1.6f + Mathf.Cos(t * 3.4f) * walkBob * 32f;
            Vector3 swayLook = look + new Vector3(
                (Mathf.PerlinNoise(t * 0.65f + seed, 12.4f) - 0.5f) * 0.08f,
                (Mathf.PerlinNoise(t * 0.65f + seed, 18.9f) - 0.5f) * 0.06f,
                0f);
            Eye(at + new Vector3(sx, sy, 0f), swayLook, fov, fill, tone, roll);
        }

        private IEnumerable<Take> ThirdTape()
        {
            PrepareCleanPreEscapeStage();
            if (carton == null) Carton();
            var coolDoc = new Color(0.92f, 0.98f, 0.96f);
            var warmInd = new Color(1.0f, 0.94f, 0.84f);
            var frost = new Color(0.76f, 0.90f, 1.0f);
            var contra = new GameObject("Contraluz_Cinta3").AddComponent<Light>();
            contra.type = LightType.Point;
            contra.range = 6f;
            contra.shadows = LightShadows.None;
            contra.intensity = 0f;

            TapeActor doctor = Staff("Doctora"), intern = Staff("Becaria"), chemist = Staff("Quimico"),
                      helper = Staff("Ayudante"), guard = Staff("Guardia"), worker = Staff("Operario"),
                      porter = Staff("Mozo"), vet = Staff("Veterinario"), nurse = Staff("Enfermera");
            Vector3 Eyes(TapeActor a) => a.At(CharacterBone.Head) + Vector3.up * 0.07f;
            KibbleFall kibble = Object.FindAnyObjectByType<KibbleFall>();

            void ResetExtras()
            {
                NoClipboard();
                NoCarton();
                contra.intensity = 0f;
                if (tapeHound != null)
                {
                    tapeHound.transform.position = Away;
                    tapeHound.SmileGlow = 0f;
                    tapeHound.EyesOpen = true;
                }
            }

            // 1. BIOTERIO · RECEPCIÓN (x -14..-2, z 32..46): báscula industrial, mostrador y tránsito limpio de cajas.
            yield return new Take
            {
                Name = "viv_recepcion", Seconds = 6.0f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.8f, 0.78f, 0f);
                    vet.Stand(V(-7.1f, 0f, 38.4f), -35f);
                },
                Play = t =>
                {
                    vet.Do("Cruzados");
                    vet.Look = t < 2.4f ? Eyes(porter) : t < 4.5f ? V(-5.2f, 0.5f, 41.2f) : cam.transform.position;
                    vet.Face("Habla", t is > 1.2f and < 3.4f ? Mathf.PerlinNoise(t * 7f, 2f) : 0f);
                    vet.Face("Sonrisa", t > 4.6f ? 0.55f : 0.15f);
                    if (porter.Go("Andar", 1.15f * (t + 1.0f), V(-11.4f, 0f, 34.4f), V(-9.2f, 0f, 39.2f), V(-3.8f, 0f, 38.2f)))
                        porter.Do("Reposo", 0.3f);
                    Carry(porter);
                    porter.Look = t is > 1.5f and < 3.5f ? Eyes(vet) : null;
                    Vector3 from = Vector3.Lerp(V(-10.8f, 1.58f, 42.4f), V(-9.4f, 1.56f, 41.2f), Ease(t / 6f));
                    Vector3 to = Vector3.Lerp(V(-6.8f, 1.18f, 37.8f), V(-4.8f, 0.95f, 39.8f), Ease(t / 6f));
                    HandheldEye(from, to, Mathf.Lerp(54f, 46f, Ease((t - 2.5f) / 3.5f)), 2.8f, coolDoc, t, 0.008f, 1.1f);
                },
            };

            // 2. BIOTERIO · GALERÍA DE JAULAS (x -2..22, z 32..46, calle central z 39): andar natural sin mezclar brazos de carpeta.
            yield return new Take
            {
                Name = "viv_galeria", Seconds = 6.5f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.8f, 0.74f, 0f);
                    guard.Stand(V(18.6f, 0f, 39.4f), -95f);
                },
                Play = t =>
                {
                    vet.Go("Andar", 1.05f * (t + 1.0f), V(4.2f, 0f, 38.6f), V(15.2f, 0f, 38.6f));
                    vet.Look = t < 2.8f ? V(9.5f, 1.2f, 36.6f) : Eyes(intern);
                    vet.Face("Habla", Mathf.PerlinNoise(t * 6.5f, 4f));
                    intern.Go("Andar", 1.05f * (t + 0.7f), V(3.3f, 0f, 39.45f), V(14.3f, 0f, 39.45f));
                    intern.Look = t is > 1.0f and < 3.6f ? V(11.2f, 1.1f, 41.3f) : Eyes(vet);
                    guard.Do("Cruzados");
                    guard.Look = cam.transform.position;
                    float k = Ease(t / 6.5f);
                    Vector3 camAt = Vector3.Lerp(V(1.8f, 1.56f, 39.0f), V(9.4f, 1.54f, 39.05f), k);
                    Vector3 look = Vector3.Lerp(V(10.5f, 1.25f, 38.8f), V(16.0f, 1.25f, 39.4f), k);
                    HandheldEye(camAt, look, 52f, 2.8f, coolDoc, t, 0.014f, 2.3f);
                },
            };

            // 3. BIOTERIO · CORRALES Y COMEDOR (x 4..24, z 46..62, comedor en (14, 0, 54)): caída real de pienso + Cabrío al fondo.
            yield return new Take
            {
                Name = "viv_comedor", Seconds = 7.5f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.9f, 0.76f, 0f);
                    vet.Stand(V(14.95f, 0f, 53.55f), -58f);
                    helper.Stand(V(12.65f, 0f, 53.15f), 42f);
                    Stand(Creature("cabrio").transform, V(8.8f, 0f, 58.9f), 142f);
                },
                Play = t =>
                {
                    if (t >= 0.45f && Once("servir_pienso") && kibble != null) kibble.Serve();
                    vet.Do("Reposo");
                    vet.Look = t < 3.2f ? V(14.0f, 0.7f, 54.0f) : Eyes(helper);
                    vet.Face("Habla", t is > 2.8f and < 5.0f ? Mathf.PerlinNoise(t * 7f, 6f) : 0f);
                    helper.Do("Cruzados");
                    helper.Look = t < 4.8f ? V(14.0f, 0.65f, 54.0f) : V(8.8f, 1.5f, 58.9f);
                    var cabrio = Creature("cabrio");
                    cabrio.State = CreatureState.Alert;
                    cabrio.LookLimit = 65f;
                    cabrio.Look = t < 4.5f ? V(14.0f, 0.8f, 54.0f) : cam.transform.position;
                    float pan = Ease((t - 3.9f) / 2.6f);
                    Vector3 camAt = Vector3.Lerp(V(13.35f, 1.25f, 52.1f), V(12.2f, 1.58f, 52.2f), pan);
                    Vector3 look = Vector3.Lerp(V(14.0f, 0.78f, 53.55f), V(9.2f, 1.38f, 58.6f), pan);
                    float fov = Mathf.Lerp(50f, 34f, Ease((t - 4.4f) / 2.5f));
                    HandheldEye(camAt, look, fov, 3.4f, warmInd, t, 0.004f, 3.7f);
                    contra.transform.position = V(10.0f, 2.3f, 56.8f);
                    contra.intensity = 2.8f;
                },
            };

            // 4. BIOTERIO · CORRAL NORTE (Dogdi vivo con su cuidador antes del incidente, sin candado ni cadáver).
            yield return new Take
            {
                Name = "viv_perro", Seconds = 7.5f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.75f, 0.72f, 0f);
                    var dog = SpawnTapeHound();
                    Stand(dog.transform, V(22.15f, 0f, 59.85f), -138f);
                    dog.Shown = CreatureState.Stalk;
                    dog.EyesOpen = true;
                    dog.SmileGlow = 0f;
                    worker.Stand(V(23.0f, 0f, 59.1f), -48f); // a la derecha del hueco: la hoja abierta tapa el otro lado
                },
                Play = t =>
                {
                    bool dip = t is > 5.75f and < 6.55f;
                    House(dip ? 0.08f : 1.75f, dip ? 0.08f : 0.72f, dip ? 0.9f : 0f);
                    worker.Do("Reposo");
                    worker.Face("Sonrisa", t < 5.5f ? 0.7f : 0f);
                    worker.Face("Habla", t is > 0.3f and < 3.4f ? Mathf.PerlinNoise(t * 6.5f, 8f) : 0f);
                    var dog = SpawnTapeHound();
                    Vector3 dogHead = dog.Head != null ? dog.Head.position : V(22.15f, 0.95f, 59.85f);
                    worker.Look = t < 5.2f ? dogHead : cam.transform.position;
                    Vector3 target = t < 3.8f ? Eyes(worker) : cam.transform.position;
                    dog.LookAt = dog.transform.position + (target - dog.transform.position).normalized * 12f;
                    dog.SmileGlow = dip ? 1f : 0f;
                    float zoom = Ease((t - 3.6f) / 3.2f);
                    Vector3 camAt = Vector3.Lerp(V(22.6f, 1.48f, 55.3f), V(22.45f, 1.32f, 56.85f), zoom);
                    Vector3 look = Vector3.Lerp(V(22.55f, 1.05f, 59.35f), dogHead + Vector3.up * 0.04f, zoom);
                    HandheldEye(camAt, look, Mathf.Lerp(50f, 34f, zoom), dip ? 0.3f : 3.2f, warmInd, t, 0.005f, 4.9f);
                    contra.transform.position = V(21.5f, 2.2f, 58.6f);
                    contra.intensity = dip ? 0.15f : 3.0f;
                },
            };

            // 5. BIOTERIO · QUIRÓFANO VETERINARIO (x 24..36, z 46..62, mesa en (30, 0, 54)).
            yield return new Take
            {
                Name = "viv_quirofano", Seconds = 6.5f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.8f, 0.78f, 0f);
                    doctor.Stand(V(28.65f, 0f, 54.4f), 92f);
                    nurse.Stand(V(31.35f, 0f, 53.7f), -85f);
                },
                Play = t =>
                {
                    doctor.Do("Reposo");
                    doctor.Face("Habla", t is > 0.8f and < 3.8f ? Mathf.PerlinNoise(t * 7f, 11f) : 0f);
                    doctor.Look = t < 2.2f ? V(30.0f, 0.95f, 54.0f) : t < 4.5f ? Eyes(nurse) : V(24.2f, 1.4f, 54.0f);
                    nurse.Do("Cruzados");
                    nurse.Look = t < 4.4f ? Eyes(doctor) : V(24.2f, 1.4f, 54.0f);
                    nurse.Face("Sonrisa", t < 4.2f ? 0.45f : 0f);
                    float k = Ease(t / 6.5f);
                    Vector3 camAt = Vector3.Lerp(V(27.8f, 1.60f, 50.6f), V(31.8f, 1.56f, 50.8f), k);
                    Vector3 look = Vector3.Lerp(V(29.8f, 1.15f, 54.1f), V(29.6f, 1.25f, 54.3f), k);
                    HandheldEye(camAt, look, 50f, 3.0f, coolDoc, t, 0.008f, 5.5f);
                },
            };

            // 6. BIOTERIO · CÁMARA FRIGORÍFICA (x -6..4, z 46..62): el Rastreador camina físicamente hacia el fondo/esquina y sale de cuadro sin desaparecer jamás.
            yield return new Take
            {
                Name = "viv_frigorifica", Seconds = 6.0f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.6f, 0.64f, 0f);
                    Stand(Creature("rastreador").transform, V(0.35f, 0f, 59.3f), 180f);
                },
                Play = t =>
                {
                    if (porter.Go("Andar", 1.15f * (t + 1.0f), V(-2.2f, 0f, 57.6f), V(-2.2f, 0f, 51.0f), V(-3.6f, 0f, 47.4f)))
                        porter.Do("Reposo", 0.3f);
                    Carry(porter);
                    porter.Look = t is > 0.6f and < 2.2f ? cam.transform.position : null;
                    // El Rastreador observa agachado y luego se marcha andando a cuatro patas hacia la izquierda detrás de la bancada/canales sin teletransportarse.
                    var stalk = Creature("rastreador");
                    if (t < 3.0f)
                    {
                        Stand(stalk.transform, V(0.35f, 0f, 59.3f), 180f);
                        stalk.State = CreatureState.Alert;
                        stalk.Look = cam.transform.position;
                    }
                    else
                    {
                        stalk.State = CreatureState.Stalk;
                        Along(stalk.transform, (t - 3.0f) * 1.75f, V(0.35f, 0f, 59.3f), V(-1.2f, 0f, 59.8f), V(-4.9f, 0f, 59.8f));
                        stalk.Look = t < 4.2f ? cam.transform.position : V(-5.2f, 0.8f, 59.8f);
                    }
                    float k = Ease(t / 6.0f);
                    Vector3 camAt = Vector3.Lerp(V(0.2f, 1.56f, 48.6f), V(0.2f, 1.54f, 51.6f), k); // entre los dos raíles, sin rozar las canales
                    Vector3 look = Vector3.Lerp(V(-0.7f, 1.32f, 57.0f), V(-0.9f, 1.15f, 59.4f), k);
                    HandheldEye(camAt, look, Mathf.Lerp(54f, 44f, Ease((t - 2.6f) / 3.0f)), 2.5f, frost, t, 0.011f, 6.2f);
                },
            };

            // 7. MUELLE DE CARGA (x 36..66, z -32..22): pasillo central despejado (x=51), estanterías y un golpe que los dos oyen.
            yield return new Take
            {
                Name = "muelle", Seconds = 6.5f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.85f, 0.80f, 0f);
                    worker.Stand(V(50.2f, 0f, 2.2f), 145f);
                },
                Play = t =>
                {
                    worker.Do("Cruzados");
                    // Un golpe entre las estanterías (3,9 s): los dos se vuelven hacia el mismo sitio.
                    worker.Look = t < 4.05f ? Eyes(porter) : V(56.0f, 1.6f, 0.4f);
                    worker.Face("Habla", t is > 1.0f and < 3.2f ? Mathf.PerlinNoise(t * 7f, 13f) : 0f);
                    if (porter.Go("Andar", 1.2f * (t + 1.0f), V(51.4f, 0f, -6.2f), V(51.4f, 0f, 1.2f)))
                        porter.Do("Reposo", 0.3f);
                    Carry(porter);
                    porter.Look = t > 4.2f ? V(56.0f, 1.6f, 0.4f) : t > 2.2f ? Eyes(worker) : null;
                    Vector3 camAt = Vector3.Lerp(V(50.85f, 1.62f, -9.2f), V(50.75f, 1.60f, -2.6f), Ease(t / 5.5f));
                    Vector3 look = Vector3.Lerp(V(51.0f, 1.38f, 1.5f), V(52.0f, 1.42f, 1.6f), Ease((t - 4.3f) / 1.4f));
                    HandheldEye(camAt, look, 58f, 3.8f, warmInd, t, 0.012f, 7.1f);
                },
            };

            // 8. SÓTANO · SALA DE BOMBAS DE ACHIQUE (y = -4, x 14..30, z -10..12): SECO, bombas de Blender con volantes girando y poses limpias.
            yield return new Take
            {
                Name = "sotano_achique", Seconds = 7.0f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.95f, 0.78f, 0f);
                    worker.Stand(V(26.1f, -3.82f, 3.8f), 72f);
                    helper.Stand(V(25.4f, -3.82f, 6.4f), 115f);
                },
                Play = t =>
                {
                    if (tapePumpWheels != null)
                    {
                        var spin = Quaternion.AngleAxis(t * 95f, Vector3.forward);
                        for (int i = 0; i < tapePumpWheels.Length; i++)
                            tapePumpWheels[i].localRotation = tapePumpWheelsRest[i] * spin;
                    }
                    bool knock = t > 4.6f;
                    worker.Do("Reposo");
                    worker.Look = knock ? V(29.8f, -2.5f, 8.6f) : V(27.8f, -2.4f, 5.0f);
                    worker.Face("Miedo", knock ? 0.55f : 0f);
                    helper.Do("Cruzados");
                    helper.Look = knock ? V(29.8f, -2.5f, 8.6f) : Eyes(worker);
                    float k = Ease(t / 7.0f);
                    Vector3 camAt = Vector3.Lerp(V(23.85f, -2.35f, 2.75f), V(24.15f, -2.32f, 6.35f), k);
                    Vector3 look = Vector3.Lerp(V(27.8f, -2.58f, 4.6f), V(28.0f, -2.50f, 8.4f), k);
                    HandheldEye(camAt, look, 58f, 4.4f, warmInd, t, 0.008f, 8.4f);
                    contra.transform.position = V(26.5f, -1.6f, 5.5f);
                    contra.intensity = 3.8f;
                },
            };

            // 9. ALA OESTE (PLANTA ALTA) · TERAPIA (y = 4, x -12..-4, z -24..-10): poses naturales y El Observador en el parpadeo final.
            yield return new Take
            {
                Name = "ala_oeste", Seconds = 7.0f, Lead = 1.0f,
                Set = () =>
                {
                    ResetExtras();
                    House(1.75f, 0.78f, 0f);
                    // La melena de la enfermera le tapa la cara por la derecha: se la rueda por la izquierda.
                    nurse.Stand(V(-8.7f, Up, -14.2f), 112f);
                    doctor.Stand(V(-6.2f, Up, -15.4f), -56f);
                },
                Play = t =>
                {
                    bool flicker = t is (> 5.2f and < 5.38f) or (> 5.72f and < 5.95f) or > 6.45f;
                    House(flicker ? 0.14f : 1.75f, flicker ? 0.14f : 0.78f, 0f);
                    doctor.Do("Cruzados");
                    doctor.Look = t < 4.5f ? Eyes(nurse) : V(-8.1f, Up + 1.5f, -20.2f);
                    doctor.Face("Habla", t is > 0.5f and < 4.0f ? Mathf.PerlinNoise(t * 7f, 15f) : 0f);
                    nurse.Do("Reposo");
                    nurse.Look = t < 4.8f ? Eyes(doctor) : V(-8.1f, Up + 1.5f, -20.2f);
                    chemist.Go("Andar", 1.15f * (t + 1.0f), V(-5.2f, Up, -16.2f), V(-9.8f, Up, -16.4f), V(-11.0f, Up, -11.4f));
                    chemist.Look = t is > 1.2f and < 3.0f ? Eyes(doctor) : null;
                    var watcher = Creature("observador");
                    watcher.State = CreatureState.Alert;
                    watcher.Look = cam.transform.position;
                    Stand(watcher.transform, t > 5.20f ? V(-8.1f, Up, -20.2f) : Away, 0f);
                    float pan = Ease((t - 3.6f) / 2.6f);
                    Vector3 camAt = Vector3.Lerp(V(-6.8f, Up + 1.58f, -12.4f), V(-7.75f, Up + 1.56f, -15.2f), pan);
                    Vector3 look = Vector3.Lerp(V(-7.8f, Up + 1.32f, -15.6f), V(-8.1f, Up + 1.45f, -20.8f), pan);
                    HandheldEye(camAt, look, Mathf.Lerp(54f, 40f, pan), flicker ? 0.8f : 2.8f, coolDoc, t, 0.006f, 9.6f);
                    contra.transform.position = V(-8.1f, Up + 2.3f, -21.8f);
                    contra.intensity = t > 5.20f ? 4.2f : 0f;
                },
            };
        }
    }
}
#endif
