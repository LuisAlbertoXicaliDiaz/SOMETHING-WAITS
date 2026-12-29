#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las tomas del almacén, el Bioterio y la planta alta, para las dos cintas. Su sitio en cada cinta lo decide Tools/make-vhs-tapes.py.</summary>
    public sealed partial class VhsTapeRecorder
    {
        private const float Up = 4f; // suelo de la planta alta
        private GameObject carton;
        private Vector3 boxAt;

        /// <summary>Brazos de «Cargar» (posados en Blender); la caja va entre las dos manos.</summary>
        private void Carry(TapeActor who)
        {
            who.Arms("Cargar");
            carton.GetComponent<BoxInHands>().Who = who;
        }

        [DefaultExecutionOrder(300)]
        private sealed class BoxInHands : MonoBehaviour
        {
            public TapeActor Who;

            private void LateUpdate()
            {
                if (Who == null) return;
                Vector3 left = Who.At(CharacterBone.LeftHand), right = Who.At(CharacterBone.RightHand), ahead = Vector3.Cross(right - left, Vector3.up).normalized;
                transform.SetPositionAndRotation((left + right) * 0.5f + ahead * 0.10f + Vector3.up * 0.075f, Quaternion.LookRotation(ahead)); // las mismas medidas que en brazos.py
            }
        }

        private void Carton() { carton = Prop(PrimitiveType.Cube, Away, V(0.42f, 0.30f, 0.32f), Of("Cardboard")); carton.AddComponent<BoxInHands>(); }
        private void NoCarton() { carton.GetComponent<BoxInHands>().Who = null; carton.transform.position = Away; }

        /// <summary>Apaga solo las lámparas que se le digan.</summary>
        private void Dim(Func<Vector3, bool> off)
        {
            foreach (var l in bulbs.Keys) if (l != null && l.name == "Foco" && off(l.transform.position)) l.intensity = 0f;
            foreach (var r in tubes) if (r != null && off(r.transform.position)) r.SetPropertyBlock(darkTube ??= DarkTube());
        }

        private MaterialPropertyBlock darkTube;
        private static MaterialPropertyBlock DarkTube() { var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f)); return b; }

        private static void HideMesh(params string[] names) { foreach (var r in Object.FindObjectsByType<MeshRenderer>()) if (names.Contains(r.name)) r.enabled = false; }

        /// <summary>Hace invisible un solo material de una malla que lleva varios.</summary>
        private static void HideMaterial(string mesh, string material)
        {
            var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            var clear = new Material(all.SelectMany(r => r.sharedMaterials).First(m => m != null && m.name.StartsWith("Image_decal"))) { color = Color.clear };
            foreach (var r in all.Where(r => r.name == mesh))
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.Contains(material) ? clear : m).ToArray();
        }

        // ---------------- «Bienvenida» ----------------

        private IEnumerable<Take> WelcomeRooms(Color warm)
        {
            HideMesh("Rastros_DE", "Alta_Observacion_Sala"); // los muertos vinieron después
            Carton();
            TapeActor boss = Staff("Direccion"), doctor = Staff("Doctora"), chemist = Staff("Quimico"), helper = Staff("Ayudante"), worker = Staff("Operario"), porter = Staff("Mozo"), vet = Staff("Veterinario"), nurse = Staff("Enfermera");
            Vector3 Eyes(TapeActor a) => a.At(CharacterBone.Head) + Vector3.up * 0.07f;

            yield return new Take
            {
                // El mozo trae una caja; el encargado la apunta.
                Name = "almacen", Seconds = 5f, Lead = 1f,
                Set = () => { House(1.9f, 0.85f, 0f); worker.Stand(V(7.15f, 0f, -11.3f), 20f); Clipboard(worker); },
                Play = t =>
                {
                    worker.Do("Carpeta");
                    worker.Look = t is > 1.6f and < 4.2f ? Eyes(porter) : null;
                    worker.Face("Habla", t > 2.2f ? Mathf.PerlinNoise(t * 7f, 3f) : 0f);
                    if (porter.Go("Andar", 1.15f * (t + 1f), V(9.6f, 0f, -6.2f), V(7.0f, 0f, -8.8f), V(6.75f, 0f, -10.0f))) porter.Do("Reposo", 0.35f);
                    Carry(porter);
                    porter.Look = t > 2.4f ? Eyes(worker) : null;
                    porter.Face("Sonrisa", 0.8f);
                    Eye(V(4.35f + t * 0.07f, 1.6f, -12.9f), V(7.5f, 1.12f, -9.6f), 52f, 3.2f, warm);
                },
            };
            yield return new Take
            {
                // En el corral hay un animal que no es de granja. Ellos ni lo miran.
                Name = "corrales", Seconds = 5.5f, Lead = 1f,
                Set = () => { House(1.9f, 0.85f, 0f); NoCarton(); vet.Stand(V(9.55f, 0f, 50.75f), 205f); porter.Stand(V(8.45f, 0f, 50.7f), 150f); Clipboard(vet); Stand(Creature("cabrio").transform, V(8.0f, 0f, 53.6f), 100f); },
                Play = t =>
                {
                    vet.Do("Carpeta");
                    porter.Do("Hablar");
                    porter.Look = Eyes(vet);
                    porter.Face("Habla", Mathf.PerlinNoise(t * 7f, 7f));
                    vet.Look = t is > 0.8f and < 3f ? Eyes(porter) : null;
                    vet.Face("Sonrisa", 0.7f);
                    var c = Creature("cabrio");
                    Stand(c.transform, V(8.0f, 0f, 53.6f), Mathf.LerpAngle(100f, 150f, Ease((t - 3.2f) / 1.1f)));
                    c.State = CreatureState.Alert;
                    c.Look = t < 3.2f ? V(14f, 0.8f, 53f) : cam.transform.position;
                    c.LookLimit = 65f;
                    Eye(V(10.3f - t * 0.06f, 1.62f, 47.3f), V(8.75f, 1.15f, 52f), 50f, 3.6f, warm);
                },
            };
            yield return new Take
            {
                // Revisión médica: el paciente es uno de ellos.
                Name = "quirofano", Seconds = 5.5f, Lead = 1f,
                Set = () => { House(1.7f, 0.8f, 0f); NoClipboard(); NoCarton(); doctor.Stand(V(24.25f, Up, -18.95f), 75f); nurse.Stand(V(25.78f, Up, -18.55f), 262f); },
                Play = t =>
                {
                    helper.transform.SetPositionAndRotation(V(25f, Up + 1.05f, -19.66f), Quaternion.LookRotation(Vector3.up, Vector3.forward));
                    helper.Do("Reposo");
                    helper.LookLimit = 80f;
                    helper.Look = t < 3.4f ? Eyes(doctor) : cam.transform.position;
                    helper.Face("Sonrisa", t < 3.4f ? 0.5f : 0f);
                    helper.Face("Miedo", t > 3.8f ? 0.7f : 0f);
                    doctor.Do("Hablar");
                    doctor.Look = t < 3.2f ? Eyes(helper) : Eyes(nurse);
                    doctor.Face("Habla", Mathf.PerlinNoise(t * 7f, 4f));
                    nurse.Do("Cruzados");
                    nurse.Look = t is > 1.6f and < 3f ? Eyes(doctor) : Eyes(helper);
                    nurse.Face("Sonrisa", 0.8f);
                    Eye(V(24.35f + t * 0.04f, Up + 1.86f, -16.1f), V(25.05f, Up + 1.08f, -18.9f), 52f, 2.4f, warm); // desde la cabecera: se le ve la cara, y al fondo la camilla tapada
                },
            };
            yield return new Take
            {
                // Al otro lado del cristal, los que miran.
                Name = "observacion", Seconds = 5.5f, Lead = 1f,
                Set = () => { House(0.45f, 0.95f, 0f); NoClipboard(); chemist.Stand(V(15.92f, Up, -1.65f), -90f); boss.Stand(V(16.35f, Up, -0.5f), -98f); },
                Play = t =>
                {
                    chemist.Do("Reposo");
                    boss.Do("Cruzados");
                    chemist.Look = t < 3.6f ? V(15.2f, Up + 1f, -1.9f) : cam.transform.position;
                    boss.Look = t < 2.3f ? V(15.2f, Up + 1f, -1.2f) : cam.transform.position;
                    boss.Face("Sonrisa", t > 2.7f ? 0.9f : 0f);
                    Eye(Vector3.Lerp(V(11.7f, Up + 1.6f, -1.4f), V(12.4f, Up + 1.55f, -1.4f), t / 5.5f), V(16f, Up + 1.38f, -1.15f), 40f, 0f, warm);
                    aid.transform.position = V(14.5f, Up + 2.5f, -1.1f); // dentro de la cabina: desde fuera se refleja en el cristal
                    aid.intensity = 2.2f;
                },
            };
        }

        // ---------------- «Noche del cierre» ----------------

        private IEnumerable<Take> ClosingRooms(Color grey)
        {
            HideMesh("Rastros_DE"); // aún no había nadie muerto allí
            Carton();
            TapeActor porter = Staff("Mozo"), vet = Staff("Veterinario"), nurse = Staff("Enfermera");

            yield return new Take
            {
                // Vuelve con una caja. Lo que hay encima de la estantería lo vemos nosotros antes que él.
                Name = "almacen", Seconds = 8.5f, Lead = 1f,
                Set = () => House(1.3f, 0.32f, 0f),
                Play = t =>
                {
                    const float Grab = 3.7f, Rip = 5.7f, Leap = 6.5f;
                    bool off = t is (> 1.2f and < 1.4f) or (> 2.4f and < 2.5f);
                    House(off ? 0f : 1.3f, off ? 0.03f : 0.32f, 0f);
                    var c = Creature("trepador");
                    Vector3 perch = V(8.72f, 2.04f, -11.35f), stop = V(9.72f, 0f, -11.35f);
                    c.LookLimit = 75f;
                    Vector3 neck = porter.At(CharacterBone.Neck);
                    if (t < 1.3f) c.transform.position = Away;
                    else if (t < Leap) Stand(c.transform, perch, 95f);
                    c.State = t < Grab - 0.3f ? CreatureState.Alert : CreatureState.Stalk;
                    c.Look = porter.At(CharacterBone.Head);
                    if (t < Grab)
                    {
                        if (porter.Go("Andar", 1.3f * (t + 1f), V(10.4f, 0f, -7.0f), V(9.9f, 0f, -9.6f), stop)) porter.Do(t > 3.0f ? "Susto" : "Reposo", 0.2f);
                        Carry(porter);
                        porter.Look = t > 2.6f ? t < 3.2f ? cam.transform.position : c.Head.position : null;
                        porter.Face("Miedo", t > 2.6f ? 1f : 0f);
                    }
                    else
                    {
                        float s = t - Grab;
                        if (Once("caja")) { carton.GetComponent<BoxInHands>().Who = null; boxAt = carton.transform.position; }
                        carton.transform.position = V(boxAt.x, Mathf.Max(0.15f, boxAt.y - 4.9f * s * s), boxAt.z);
                    }
                    if (t > Grab - 0.3f && t < Rip) for (int i = 0; i < 2; i++) c.Hand[i] = Full(porter.At(CharacterBone.Head) + V(-0.04f, 0.04f, i == 0 ? -0.09f : 0.09f), Ease((t - Grab + 0.3f) / 0.3f));
                    if (t >= Grab && t < Rip)
                    {
                        // Lo sube cogido por la cabeza; las piernas patalean en el aire.
                        if (Once("coge")) { porter.Arms(null); porter.Look = null; }
                        porter.Stand(Vector3.Lerp(stop, V(9.42f, 0.62f, -11.35f), Ease((t - Grab) / 0.7f)), 200f);
                        porter.Do("Colgado", 0.12f);
                        porter.Face("Miedo", 0f);
                        porter.Face("Grito", 1f);
                        if (t > 4.7f && Once("sangra")) { porter.Wound(0f, 1.58f, 0.03f, 0.10f); blood.Gush(() => porter.At(CharacterBone.Neck), () => V(0.6f, 0.2f, -0.7f), 1.4f, 1.6f); }
                    }
                    if (t >= Rip && Once("suelta"))
                    {
                        c.Free();
                        porter.Drop(V(0.9f, -1f, -0.9f), tense: 0.1f);
                        porter.Wound(0.02f, 1.48f, 0.08f, 0.18f);
                        porter.Wound(-0.05f, 1.30f, 0.12f, 0.14f);
                        porter.Die();
                        blood.Burst(neck, V(0.8f, 0.5f, -0.8f), 130, 4f, 0.6f);
                        blood.Gush(() => porter.At(CharacterBone.Neck), () => V(0.3f, 1f, -0.3f), 2.4f, 2.4f);
                        blood.Pool(V(9.95f, 0f, -11.8f), 1.5f, 2.5f);
                    }
                    if (t >= Leap)
                    {
                        Vector3 prey = porter.At(CharacterBone.Chest);
                        if (Once("salta")) spot = V(prey.x - 0.1f, 0f, prey.z + 0.95f);
                        float k = Mathf.Clamp01((t - Leap) / 0.4f);
                        Stand(c.transform, Vector3.Lerp(perch, spot, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f, Mathf.LerpAngle(95f, 180f, k));
                        c.Jaw = 24f;
                        if (k >= 1f && t < 8.0f) { c.Look = prey; Claw(c, porter, CharacterBone.Chest, t - Leap - 0.4f, 0.42f); }
                        else { c.Hand[0] = c.Hand[1] = default; c.Look = cam.transform.position; }
                    }
                    float down = Ease((t - Rip) / 0.7f);
                    float jolt = t is > Rip and < Rip + 0.3f or > Leap + 0.35f and < Leap + 0.6f ? 0.02f : 0f;
                    Eye(V(11.0f, 1.75f, -13.6f) + Random.insideUnitSphere * jolt, Vector3.Lerp(V(9.35f, 1.72f, -11.1f), V(9.75f, 0.75f, -11.5f), down), 66f, off ? 0.2f : 4.4f, grey);
                },
            };

            yield return new Take
            {
                // Se ha encerrado en una jaula. Aquello pasa de largo. Y vuelve.
                Name = "jaulas", Seconds = 9.5f, Lead = 0.8f,
                Set = () => { House(0f, 0.17f, 1.5f); vet.Stand(V(11.2f, 0.08f, 36.75f), 180f); },
                Play = t =>
                {
                    const float Pass = 4.1f, Grab = 5.6f, Slam = 0.62f;
                    var c = Creature("cabrio");
                    float walk = (t + 0.8f) / (Pass + 0.8f);
                    if (t < Pass) { Stand(c.transform, V(Mathf.Lerp(5.6f, 14.6f, walk), 0f, 34.45f), 90f); c.State = CreatureState.Stalk; c.Look = t is > 1.6f and < 2.9f ? vet.At(CharacterBone.Head) : null; }
                    else if (t < Grab - 0.35f) c.transform.position = Away;
                    else { Stand(c.transform, Vector3.Lerp(V(13.4f, 0f, 34.5f), V(10.72f, 0f, 35.02f), Ease((t - Grab + 0.35f) / 0.35f)), t < 8.5f ? Mathf.LerpAngle(-70f, 32f, Ease((t - Grab + 0.35f) / 0.35f)) : Mathf.LerpAngle(32f, 125f, Ease((t - 8.5f) / 0.6f))); c.State = CreatureState.Alert; }
                    c.LookLimit = 70f;
                    if (t < Grab)
                    {
                        float near = Ease((t - 4.4f) / 0.8f);
                        vet.Stand(V(11.2f, 0.08f, Mathf.Lerp(36.75f, 36.12f, near)), 180f);
                        vet.Do(t < 4.3f ? "Proteger" : "Barrotes", 0.45f);
                        vet.Face("Miedo", 1f);
                        vet.Look = t < 4.3f ? c.Head.position : V(14.5f, 1.4f, 34.2f);
                    }
                    if (t > Grab - 0.15f)
                    {
                        c.Look = vet.At(CharacterBone.Head);
                        float u = (t - Grab) / Slam, p = Mathf.Repeat(u, 1f);
                        int n = Mathf.FloorToInt(u);
                        Vector3 back = V(11.36f, 1.60f, 36.42f), front = V(11.36f, 1.54f, 35.90f);
                        if (t >= Grab)
                        {
                            slamAt = n > 3 ? front : p < 0.55f ? Vector3.Lerp(front, back, Ease(p / 0.5f)) : Vector3.Lerp(back, front, Mathf.Pow(Mathf.Clamp01((p - 0.55f) / 0.2f), 2f));
                            if (Once("coge")) { vet.Look = null; vet.Face("Miedo", 0f); vet.Face("Grito", 1f); vet.Drop(Vector3.zero, tense: 0.6f); vet.Hook(CharacterBone.Head, () => slamAt); }
                            if (n < 4 && p > 0.74f && Once("barrote" + n))
                            {
                                vet.Wound(n * 0.03f - 0.04f, 1.58f - n * 0.06f, 0.09f, 0.10f + n * 0.03f);
                                blood.Burst(front, V(0.25f, 0.25f, -1f), 60 + n * 25, 3.2f, 0.7f);
                                blood.Splat(V(11.2f + n * 0.15f, 0.6f, 35.2f), Vector3.down, "salpica_" + n % 4, 0.8f + n * 0.25f);
                                if (n == 2) { vet.Die(); blood.Gush(() => vet.At(CharacterBone.Neck), () => V(0.3f, 0.5f, -1f), 2f, 2f); blood.Pool(V(11.2f, 0.1f, 36.1f), 1.3f, 2.5f); }
                            }
                        }
                        if (t < Grab + 4.2f * Slam) for (int i = 0; i < 2; i++) c.Hand[i] = Full(vet.At(CharacterBone.Head) + V(i == 0 ? 0.10f : -0.10f, 0.02f, -0.02f), Ease((t - Grab + 0.15f) / 0.15f));
                        else { if (Once("deja")) { vet.Unhook(); c.Free(); } c.Look = cam.transform.position; }
                    }
                    float hit = t > Grab && t < Grab + 4f * Slam && Mathf.Repeat((t - Grab) / Slam, 1f) > 0.74f ? 0.02f : 0f;
                    Eye(V(13.0f, 1.8f, 32.6f) + Random.insideUnitSphere * hit, V(11.05f, 1.18f, 35.9f), Mathf.Lerp(54f, 43f, Ease((t - Grab) / 0.8f)), 0f, grey);
                    aid.transform.position = V(12.6f, 2.5f, 33.6f);
                    aid.intensity = 4.2f;
                },
            };

            yield return new Take
            {
                // Las luces de reserva se van apagando detrás de ella. En lo oscuro hay dos ojos.
                Name = "pasillo_alto", Seconds = 5.2f, Lead = 0.6f,
                Set = () => House(0.9f, 0.10f, 0.6f),
                Play = t =>
                {
                    float edge = t < 0.5f ? 99f : t < 1.6f ? 4f : t < 2.7f ? -2f : t < 3.7f ? -8f : -99f; // de aquí para allá, sin luz
                    House(0.9f, t < 3.7f ? 0.10f : 0.03f, t < 3.7f ? 0.6f : 0.1f);
                    Dim(p => p.z > edge);
                    nurse.Go("Correr", 4.2f * (t + 0.6f), V(20.3f, Up, 3.4f), V(20.0f, Up, -8.5f), V(19.1f, Up, -14.6f));
                    nurse.Face("Grito", t > 1.8f ? 1f : 0f);
                    nurse.Face("Miedo", t > 1.8f ? 0f : 1f);
                    nurse.Look = t is > 1.7f and < 2.4f ? V(20.2f, Up + 1.6f, 8f) : null;
                    var c = Creature("huesped");
                    c.State = CreatureState.Alert;
                    c.Look = cam.transform.position;
                    float z = t < 0.7f ? 99f : t < 1.8f ? 7.4f : t < 2.9f ? 2.2f : t < 3.9f ? -3.4f : Mathf.Lerp(-8.6f, -10.4f, (t - 3.9f) / 1.3f);
                    Stand(c.transform, z > 50f ? Away : V(20.6f, Up, z), 180f);
                    Eye(V(21.3f, Up + 1.95f, -12.9f), V(20.0f, Up + 1.2f, -4f), 52f, t < 3.7f ? 1.5f : 0.12f, grey);
                },
            };

            yield return new Take
            {
                // Mira hacia la puerta por la que ha entrado. Está detrás.
                Name = "quirofano", Seconds = 9f, Lead = 0.8f,
                Set = () => House(0f, 0.16f, 1.5f),
                Play = t =>
                {
                    const float Dark = 2.6f, Grab = 4.1f, Slam = 4.7f, Beat = 0.68f, Claws = Slam + 3f * Beat;
                    bool off = t is > Dark and < 3.35f;
                    House(0f, off ? 0.015f : 0.16f, off ? 0f : 1.5f);
                    var c = Creature("huesped");
                    Vector3 place = V(25.0f, Up, -17.35f), behind = V(25.05f, Up, -16.62f);
                    c.State = CreatureState.Alert;
                    c.LookLimit = 60f;
                    if (t < Dark + 0.2f) c.transform.position = Away; else Stand(c.transform, t < Grab ? behind : V(25.02f, Up, -16.85f), 180f);
                    c.Look = t < 3.5f ? cam.transform.position : nurse.At(CharacterBone.Head);
                    if (t < Grab)
                    {
                        if (nurse.Go("Deprisa", 2.4f * (t + 0.8f), V(21.6f, Up, -16.9f), V(23.6f, Up, -16.9f), V(24.7f, Up, -17.15f), place)) { nurse.Stand(place, Mathf.MoveTowardsAngle(nurse.transform.eulerAngles.y, 190f, 260f / Fps)); nurse.Do("Susto", 0.3f); }
                        nurse.Face("Miedo", 1f);
                        nurse.Look = t < 1.2f ? null : t < 3.75f ? V(21.5f, Up + 1.5f, -19.5f) : c.Head.position;
                    }
                    else if (t < Slam)
                    {
                        nurse.Stand(place + Vector3.up * 0.35f * Ease((t - Grab) / 0.4f), 185f);
                        nurse.Do("Colgado", 0.12f);
                        nurse.Look = null;
                        nurse.Face("Miedo", 0f);
                        nurse.Face("Grito", 1f);
                    }
                    if (t > Grab - 0.3f && t < Slam) for (int i = 0; i < 2; i++) c.Hand[i] = Full(nurse.At(CharacterBone.Neck) + V(i == 0 ? -0.07f : 0.07f, 0.02f, 0.03f), Ease((t - Grab + 0.3f) / 0.3f));
                    if (t >= Slam)
                    {
                        float u = (t - Slam) / Beat, p = Mathf.Repeat(u, 1f);
                        int n = Mathf.FloorToInt(u);
                        Vector3 high = V(25.0f, Up + 1.46f, -17.85f), low = V(25.0f, Up + 1.04f, -18.15f);
                        slamAt = n > 2 ? low : p < 0.28f ? Vector3.Lerp(high, low, Mathf.Pow(p / 0.28f, 2f)) : p < 0.42f || n == 2 ? low : Vector3.Lerp(low, high, Ease((p - 0.42f) / 0.5f));
                        if (Once("cae")) { nurse.Drop(V(0f, 0f, -0.6f), tense: 0.25f); nurse.Hook(CharacterBone.Head, () => slamAt); }
                        if (n <= 2 && p > 0.28f && Once("mesa" + n))
                        {
                            nurse.Wound(n * 0.03f - 0.03f, 1.56f - n * 0.08f, 0.08f, 0.12f + n * 0.03f);
                            blood.Burst(low, V(0f, 0.6f, -1f), 80 + n * 30, 3.4f, 0.8f);
                            blood.Splat(low + V(n * 0.08f - 0.08f, 0.4f, -0.1f), Vector3.down, "salpica_" + n, 0.45f + n * 0.12f);
                            blood.Splat(V(24.4f + n * 0.3f, Up + 1f, -20.3f), Vector3.down, "salpica_" + (n + 1), 0.9f + n * 0.3f);
                        }
                        if (t < Claws)
                        {
                            for (int i = 0; i < 2; i++) c.Hand[i] = Full(slamAt + V(i == 0 ? -0.07f : 0.07f, 0.06f, 0.08f));
                            c.Lean = Mathf.Clamp01((Up + 1.55f - slamAt.y) / 0.5f) * 34f;
                        }
                        else if (t < 8.3f)
                        {
                            if (Once("abre")) { nurse.Wound(0f, 1.36f, -0.14f, 0.19f); blood.Gush(() => nurse.At(CharacterBone.Neck), () => V(0.2f, 1f, -0.5f), 1.6f, 2.2f); nurse.Die(); }
                            c.Lean = 30f;
                            Claw(c, nurse, CharacterBone.Chest, t - Claws, 0.46f, 0.5f);
                        }
                        else { c.Hand[0] = c.Hand[1] = default; c.Lean = Mathf.MoveTowards(c.Lean, 0f, 80f / Fps); c.Look = cam.transform.position; if (Once("resbala")) { nurse.Unhook(); blood.Pool(V(25f, Up, -17.2f), 1.3f, 2f); } }
                    }
                    float jolt = t > Slam && t < Claws && Mathf.Repeat((t - Slam) / Beat, 1f) is > 0.28f and < 0.42f ? 0.025f : 0f;
                    Eye(V(25.6f, Up + 1.72f, -21.9f) + Random.insideUnitSphere * jolt, V(25.0f, Up + 1.2f, -17.5f), Mathf.Lerp(54f, 40f, Ease((t - 3.2f) / 1.2f)), 0f, grey);
                    aid.transform.position = V(24.0f, Up + 2.5f, -19.9f);
                    aid.intensity = off ? 0.02f : 4.6f;
                },
            };
        }
    }
}
#endif
