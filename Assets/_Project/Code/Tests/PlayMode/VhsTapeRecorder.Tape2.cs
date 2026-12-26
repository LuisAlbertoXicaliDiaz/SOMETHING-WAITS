#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Cinta 2, «Noche del cierre»: las cámaras y una becaria con su videocámara graban cómo cae el personal. Aquí la sangre sí se ve.</summary>
    public sealed partial class VhsTapeRecorder
    {
        private static Vector4 Full(Vector3 p, float w = 1f) => new(p.x, p.y, p.z, w);

        /// <summary>Zarpazos alternos sobre la presa: levanta la garra, la clava, y cada golpe salpica.</summary>
        private void Claw(TapeCreature c, TapeActor prey, CharacterBone where, float t, float period, float lift = 0.75f)
        {
            Vector3 at = prey.At(where), away = (at - c.transform.position).normalized;
            for (int side = 0; side < 2; side++)
            {
                float k = t / period + side * 0.5f, p = Mathf.Repeat(k, 1f);
                float up = p < 0.55f ? Ease(p / 0.55f) : 1f - Mathf.Pow((p - 0.55f) / 0.45f, 2f);
                c.Hand[side] = Full(at + c.transform.right * (side == 0 ? 0.10f : -0.10f) + Vector3.up * (0.04f + lift * up) - away * 0.25f * up);
                if (t < 0.1f || p > 0.2f || !Once($"zarpa{c.name}{side}{Mathf.FloorToInt(k)}")) continue;
                blood.Burst(at + Vector3.up * 0.06f, Vector3.up * 1.1f + c.transform.right * (side == 0 ? -0.7f : 0.7f) - away * 0.3f, 34, 3.4f, 0.5f);
                if (prey.Loose) prey.Body(where).AddForce((Vector3.down * 0.4f + c.transform.right * (side == 0 ? -1f : 1f)) * 26f, ForceMode.Impulse);
            }
        }

        private IEnumerable<Take> SecondTape()
        {
            HideStains();
            foreach (var r in Object.FindObjectsByType<SomethingWaits.Inventory.NetworkPickup>().SelectMany(x => x.GetComponentsInChildren<Renderer>())) r.enabled = false;
            cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            Material glass = Of("Glass"), hazard = Of("Hazard");
            var grey = new Color(0.88f, 1f, 0.94f);
            TapeActor boss = Staff("Direccion"), doctor = Staff("Doctora"), intern = Staff("Becaria"), chemist = Staff("Quimico"), helper = Staff("Ayudante"), guard = Staff("Guardia"), worker = Staff("Operario"), desk = Staff("Recepcion");
            var tube = V(-18.95f, 1.35f, 19f);
            var intact = Prop(PrimitiveType.Cylinder, tube, V(0.84f, 0.93f, 0.84f), Of("GlassGreen"));
            var inside = new GameObject("Brillo_Tubo").AddComponent<Light>();
            inside.transform.position = tube + V(0.4f, 0.2f, 0f);
            inside.color = new Color(0.35f, 0.75f, 1f);
            inside.range = 4.5f;
            inside.intensity = 2.4f;
            var shards = Enumerable.Range(0, 70).Select(i => Prop(PrimitiveType.Cube, Away, V(0.05f + i % 5 * 0.03f, 0.05f + i % 7 * 0.025f, 0.008f), glass)).ToArray();
            var sleeper = Object.Instantiate(GameObject.Find("Sujeto_0").transform.Find("Dormido").gameObject); // el tercer tubo tenía a alguien, como los demás
            sleeper.transform.SetPositionAndRotation(V(-18.95f, 0f, 19f), Quaternion.Euler(0f, -76f, 0f));

            foreach (var take in ClosingRooms(grey)) yield return take;
            yield return new Take
            {
                Name = "ronda", Seconds = 5f, Lead = 1f,
                Set = () => { House(1.2f, 0.32f, 0f); Clipboard(doctor); },
                Play = t =>
                {
                    bool there = doctor.Go("Andar", 1.12f * (t + 1f), V(-15.4f, 0f, 23.2f), V(-16.6f, 0f, 20.6f), V(-17.55f, 0f, 19.15f));
                    if (there) { doctor.Stand(V(-17.55f, 0f, 19.15f), -112f); doctor.Do("Carpeta", 0.4f); }
                    else doctor.Arms("Carpeta", right: false);
                    if (there) doctor.Arms(null);
                    doctor.Look = t > 3.9f ? tube + Vector3.up * 0.2f : null;
                    Eye(V(-15.2f, 2.25f, 15.4f), V(-17.3f, 1.05f, 19.8f), 52f, 4.4f, grey);
                },
            };

            yield return new Take
            {
                // Se acerca al cristal porque algo ha golpeado dentro.
                Name = "capsula", Seconds = 9f, Lead = 0.8f,
                Set = () => { House(1.2f, 0.32f, 0f); NoClipboard(); doctor.Stand(V(-17.6f, 0f, 19.0f), -90f); },
                Play = t =>
                {
                    const float Break = 3.5f, Drag = 6.7f;
                    var c = Creature("trepador");
                    bool knock = t is (> 1.2f and < 1.34f) or (> 2.5f and < 2.62f) or (> 2.85f and < 2.97f), broken = t >= Break;
                    float shake = knock ? 0.03f : 0f;
                    intact.transform.position = tube + V(shake, 0f, -shake);
                    intact.SetActive(!broken);
                    sleeper.SetActive(!broken);
                    inside.intensity = knock ? 0.3f : broken ? 1f : 2.4f;
                    for (int i = 0; i < shards.Length; i++)
                    {
                        if (!broken) { shards[i].transform.position = Away; continue; }
                        float s = t - Break, a = i * 2.399f, up = 0.6f + i % 9 * 0.32f;
                        Vector3 p = V(-18.75f, 0.6f + i % 11 * 0.15f, 19f) + V(1.4f + i % 6 * 0.6f, up, Mathf.Sin(a) * 1.9f) * s + V(0f, -4.9f * s * s, 0f);
                        p.y = Mathf.Max(p.y, 0.02f);
                        if (p.y > 0.021f || Once("cristal" + i)) shards[i].transform.SetPositionAndRotation(p, Quaternion.Euler(s * 500f + i * 40f, i * 70f, s * 300f));
                    }
                    if (!broken)
                    {
                        c.transform.position = Away;
                        doctor.Look = tube + Vector3.up * 0.25f;
                        if (t < 1.25f) doctor.Do("Reposo");
                        else if (t < 2.0f) doctor.Do("Susto", 0.08f);
                        else
                        {
                            doctor.Do("Reposo", 0.5f);
                            float k = Ease((t - 2.1f) / 0.6f);
                            doctor.Stand(V(-17.6f - 0.42f * k, 0f, 19f), -90f);
                            doctor.Hand[1] = Full(V(-18.42f, 1.38f, 19.12f), k);
                        }
                        doctor.Face("Miedo", t > 1.2f ? 0.8f : 0f);
                    }
                    else
                    {
                        if (Once("salta"))
                        {
                            doctor.Hand[1] = default;
                            doctor.Face("Grito", 1f);
                            doctor.Drop(V(1.9f, 0.7f, -0.2f), doctor.At(CharacterBone.Chest), V(40f, 20f, 0f), 0.6f);
                            doctor.Wound(0.04f, 1.30f, 0.12f, 0.11f);
                            blood.Burst(V(-17.95f, 1.35f, 19f), V(1f, 0.4f, 0f), 60, 3.4f);
                        }
                        Vector3 body = doctor.At(CharacterBone.Chest);
                        if (t < Drag)
                        {
                            float k = Ease((t - Break) / 0.5f);
                            Vector3 over = new(body.x - 0.95f, 0f, body.z);
                            c.transform.SetPositionAndRotation(Vector3.Lerp(V(-18.75f, 0.45f, 19f), over, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f, Quaternion.Euler(0f, 90f, 0f));
                            c.State = CreatureState.Chase;
                            c.Look = body;
                            c.LookLimit = 70f;
                            c.Jaw = 25f;
                            c.Shake = t is > 5.4f and < 6.5f ? 1f : 0f;
                            if (t > Break + 0.7f) Claw(c, doctor, CharacterBone.Chest, t - Break - 0.7f, 0.56f);
                            if (t > Break + 1.0f && Once("abierta")) { doctor.Wound(-0.03f, 1.22f, 0.12f, 0.17f); blood.Gush(() => doctor.At(CharacterBone.Neck), () => Vector3.up + Vector3.right * 0.3f, 2.4f, 2f); blood.Pool(body, 1.3f, 3f); }
                            if (t > Break + 1.9f && Once("cuello")) doctor.Wound(0.02f, 1.46f, 0.05f, 0.11f);
                        }
                        else
                        {
                            // Se la lleva por la pierna hacia lo oscuro.
                            if (Once("arrastra")) { c.Free(); doctor.Hook(CharacterBone.LeftLowerLeg, () => c.Palm(0)); blood.Trail(() => doctor.At(CharacterBone.Chest), 0.42f); doctor.Die(); }
                            Along(c.transform, 1.5f * (t - Drag), V(-17.4f, 0f, 18.4f), V(-16.9f, 0f, 16.4f), V(-15.2f, 0f, 12.6f));
                            Vector3 back = c.transform.position - c.transform.forward * 0.15f + c.transform.right * 0.45f + Vector3.up * 0.42f;
                            c.Hand[0] = Full(back);
                        }
                    }
                    House(knock || t is > Break and < Break + 0.1f ? 0.15f : 1.2f, knock ? 0.10f : 0.32f, 0f);
                    float push = Ease((t - 1.6f) / 1.6f), hit = t is > Break and < Break + 0.5f ? 0.035f : 0f;
                    float after = Ease((t - Break) / 0.7f);
                    Eye(V(-14.7f, 1.95f, 21.3f) + Random.insideUnitSphere * hit, Vector3.Lerp(V(-18.0f, 1.15f, 19.0f), V(-16.9f, 0.45f, 18.9f), after), Mathf.Lerp(Mathf.Lerp(54f, 42f, push), 54f, after), 3.8f, grey);
                },
            };

            yield return new Take
            {
                // El guardia va a mirar por qué salta el sensor. Entre apagón y apagón, aquello avanza.
                Name = "sensor", Seconds = 8f, Lead = 1f,
                Set = () => House(1.2f, 0.28f, 0f),
                Play = t =>
                {
                    bool off = t is (> 1.5f and < 1.65f) or (> 2.5f and < 2.75f) or (> 3.4f and < 3.65f) or (> 6.2f and < 6.6f), snap = t > 5.2f;
                    House(off ? 0f : 1.2f, off ? 0.02f : 0.28f, 0f);
                    var c = Creature("observador");
                    c.State = CreatureState.Alert;
                    Vector3 neck = guard.At(CharacterBone.Neck);
                    if (t < 1.55f) c.transform.position = Away;
                    else if (t < 2.6f) Stand(c.transform, V(-0.2f, 0f, 1.8f), 0f);
                    else if (t < 3.5f) Stand(c.transform, V(-0.25f, 0f, 7.75f), 0f);
                    else if (t < 6.4f) Stand(c.transform, V(-0.98f, 0f, 8.0f), 62f); // de medio lado: se les ve a los dos
                    else Stand(c.transform, V(0.35f, 0f, 9.9f), 12f);
                    c.Look = t < 6.4f ? guard.At(CharacterBone.Head) : cam.transform.position;
                    if (t < 3.5f)
                    {
                        guard.Go("Andar", Mathf.Min(1.1f * (t + 1f), 2.0f), V(-0.1f, 0f, 10.9f), V(-0.2f, 0f, 8.8f));
                        if (1.1f * (t + 1f) >= 2.0f) { if (t < 2.7f) guard.Do("Reposo", 0.3f); else guard.Do("Susto", 0.08f); }
                        guard.Look = V(-0.2f, 1.7f, 2f);
                        guard.Face("Miedo", t > 1.6f ? 1f : 0f);
                    }
                    else if (!snap)
                    {
                        guard.Stand(V(-0.30f, 0.46f, 8.36f), 242f);
                        guard.Do("Colgado", 0.05f);
                        guard.Look = null;
                        guard.Face("Grito", 1f);
                        for (int i = 0; i < 2; i++) c.Hand[i] = Full(neck + V(i == 0 ? -0.05f : 0.01f, -0.02f, i == 0 ? -0.06f : 0.04f));
                        if (t > 4.3f && Once("dedos")) { guard.Wound(0f, 1.56f, 0.04f, 0.075f); blood.Gush(() => guard.At(CharacterBone.Neck), () => V(0.5f, 0.3f, 0.8f), 1.2f, 1.3f); }
                    }
                    else
                    {
                        if (Once("parte"))
                        {
                            guard.Drop(Vector3.zero, tense: 0.15f);
                            guard.Hook(CharacterBone.Head, () => c.Palm(0) + Vector3.up * 0.22f);
                            guard.Wound(0.03f, 1.52f, 0.08f, 0.16f);
                            blood.Burst(neck, V(0.2f, 0.7f, 1f), 110, 3.8f, 0.55f);
                            blood.Gush(() => guard.At(CharacterBone.Neck), () => V(0.2f, 1f, 0.6f), 2f, 2.3f);
                            blood.Pool(V(-0.3f, 0f, 8.4f), 1.5f, 3f);
                            guard.Die();
                        }
                        if (t < 6.0f) { c.Hand[0] = Full(V(-0.35f, 2.12f, 8.35f)); c.Hand[1] = default; }
                        else if (Once("suelta")) { guard.Unhook(); c.Free(); }
                    }
                    Eye(V(0.95f, 1.95f, 11.9f), Vector3.Lerp(V(-0.25f, 1.25f, 5f), V(-0.45f, 1.35f, 8.2f), Ease((t - 2.4f) / 0.8f)), Mathf.Lerp(58f, 48f, Ease((t - 2.4f) / 0.8f)), off ? 0.15f : 2.8f, grey);
                },
            };

            var door = Prop(PrimitiveType.Cube, V(-6f, 1.35f, 23.07f), V(1.08f, 2.66f, 0.03f), glass);
            var bar = Prop(PrimitiveType.Cube, V(-6f, 1.1f, 23.05f), V(1.08f, 0.10f, 0.05f), hazard);
            yield return new Take
            {
                Name = "celda", Seconds = 8.5f, Lead = 1f,
                Set = () => { House(1.2f, 0.34f, 0f); helper.Stand(V(-5.75f, 0f, 21.35f), -12f); Stand(Creature("huesped").transform, V(-6f, 0.08f, 24.3f), 180f); Clipboard(helper); },
                Play = t =>
                {
                    const float Grip = 3.7f, Slam = 5.3f;
                    var c = Creature("huesped");
                    float open = Ease((t - 1.6f) / 1.1f);
                    door.transform.position = V(-6f + open * 1.1f, 1.35f, 23.07f);
                    bar.transform.position = V(-6f + open * 1.1f, 1.1f, 23.05f);
                    c.State = CreatureState.Alert;
                    Vector3 neck = helper.At(CharacterBone.Neck);
                    float come = Ease((t - 2.5f) / 1.1f);
                    Stand(c.transform, Vector3.Lerp(V(-6f, 0.08f, 24.3f), V(-5.85f, 0.02f, 21.95f), come), 180f);
                    if (t < 1.8f) helper.Do("Carpeta");
                    else if (t < Grip)
                    {
                        if (Once("tira")) NoClipboard();
                        helper.Do("Susto", 0.12f);
                        helper.Look = Eyes2(c);
                        helper.Face("Miedo", 1f);
                        helper.Stand(V(-5.75f, 0f, 21.35f - 0.25f * Ease((t - 2.4f) / 1f)), -4f);
                    }
                    else if (t < Slam)
                    {
                        float k = Ease((t - Grip) / 0.45f);
                        helper.Do("Colgado", 0.15f);
                        helper.Look = null;
                        helper.Face("Miedo", 0f);
                        helper.Face("Grito", 1f);
                        helper.Stand(V(-5.80f, 0.55f * k, 21.22f), 0f);
                    }
                    if (t is > 3.2f and < Slam)
                        for (int i = 0; i < 2; i++) c.Hand[i] = Full(neck + V(i == 0 ? -0.05f : 0.05f, -0.01f, 0.05f), Ease((t - 3.2f) / 0.45f));
                    if (t >= Slam)
                    {
                        // Lo revienta contra el suelo, tres veces.
                        Vector3 high = V(-5.75f, 2.05f, 21.25f), low = V(-5.35f, 0.16f, 20.75f);
                        float u = (t - Slam) / 0.72f, p = Mathf.Repeat(u, 1f);
                        int n = Mathf.FloorToInt(u);
                        Vector3 at = n > 2 ? low : p < 0.28f ? Vector3.Lerp(high, low, Mathf.Pow(p / 0.28f, 2f)) : p < 0.45f || n == 2 ? low : Vector3.Lerp(low, high, Ease((p - 0.45f) / 0.5f));
                        if (Once("rompe")) { helper.Drop(V(0.5f, -2f, -1f), tense: 0.2f); helper.Hook(CharacterBone.Head, () => slamAt); }
                        slamAt = at;
                        if (p > 0.28f && n <= 2 && Once("golpe" + n))
                        {
                            blood.Burst(V(-5.35f, 0.12f, 20.7f), V(0.5f, 0.8f, -0.8f), 70 + n * 30, 3.6f, 0.7f);
                            blood.Splat(V(-5.35f + n * 0.12f, 0.5f, 20.7f), Vector3.down, "salpica_" + n, 1.3f + n * 0.3f);
                            helper.Wound(n * 0.03f - 0.03f, 1.62f - n * 0.13f, 0.06f, 0.13f + n * 0.02f);
                            if (n == 1) blood.Pool(V(-5.3f, 0f, 20.65f), 1.6f, 3f);
                        }
                        if (n <= 2) for (int i = 0; i < 2; i++) c.Hand[i] = Full(at + V(i == 0 ? -0.05f : 0.05f, 0.05f, 0.05f));
                        else { if (Once("deja")) { helper.Unhook(); helper.Die(); c.Free(); } }
                        c.Lean = n > 2 ? 0f : Mathf.Clamp01((1.6f - at.y) / 1.4f) * 48f;
                    }
                    c.Look = t > 7.6f ? cam.transform.position : helper.At(CharacterBone.Head);
                    float jolt = t > Slam && Mathf.Repeat((t - Slam) / 0.72f, 1f) is > 0.28f and < 0.42f && t < Slam + 2.1f ? 0.03f : 0f;
                    Eye(V(-3.3f, 1.75f, 18.9f) + Random.insideUnitSphere * jolt, V(-5.75f, 1.12f, 21.9f), 55f, 4.2f, grey);
                    aid.transform.position = V(-3.9f, 2.5f, 19.6f);
                },
            };

            yield return new Take
            {
                // Se va la luz. La primera pasa; al segundo lo coge por el tobillo.
                Name = "laboratorio", Seconds = 9f, Lead = 0.8f,
                Set = () => House(1.2f, 0.30f, 0f),
                Play = t =>
                {
                    const float Trip = 3.0f, Rip = 5.4f;
                    bool off = t > 0.9f;
                    House(off ? 0f : 1.2f, off ? 0.16f : 0.30f, 1.8f);
                    var c = Creature("rastreador");
                    Vector3 from = V(-13.33f, 0f, 3.43f), to = V(-4.0f, 0f, -4.02f), dir = (to - from).normalized; // entre las dos islas
                    desk.Go("Correr", 4.1f * (t + 0.3f), from + V(0.3f, 0f, 0.1f), V(-5.6f, 0f, -1.35f), V(-2.4f, 0f, -2f), V(1f, 0f, -2f)); // sale por la puerta del pasillo
                    desk.Face("Grito", 1f);
                    float ran = 3.55f * (Mathf.Min(t, Trip) - 0.2f);
                    if (t < Trip)
                    {
                        chemist.Go("Correr", ran, from, to);
                        chemist.Face("Miedo", 1f);
                        chemist.Look = t is > 1.6f and < 2.4f ? c.transform.position + Vector3.up : null;
                    }
                    Vector3 fell = from + dir * ran, pulled = fell - dir * 1.5f * Ease((t - Trip - 0.45f) / 1.9f);
                    if (t is >= Trip and < Rip)
                    {
                        chemist.Stand(pulled, Quaternion.LookRotation(dir).eulerAngles.y);
                        chemist.Do("Arrastrado", 0.28f, 1.25f);
                        chemist.Look = t < 4.2f ? cam.transform.position : null;
                        chemist.Face("Miedo", 0f);
                        chemist.Face("Grito", 1f);
                        if (Once("tobillo")) { chemist.Wound(-0.10f, 0.22f, 0f, 0.10f); blood.Burst(fell - dir * 0.8f + Vector3.up * 0.3f, Vector3.up - dir, 40, 2.6f); }
                        if (t > Trip + 0.45f && Once("reguero")) blood.Trail(() => chemist.At(CharacterBone.LeftLowerLeg), 0.30f);
                    }
                    Quaternion face = Quaternion.LookRotation(dir);
                    if (t < 1.5f) c.transform.position = Away;
                    else if (t < Trip) c.transform.SetPositionAndRotation(Vector3.Lerp(from - dir * 0.5f, fell - dir * 2.15f, (t - 1.5f) / (Trip - 1.5f)), face);
                    else if (t < Rip) c.transform.SetPositionAndRotation(pulled - dir * 2.0f, face);
                    else c.transform.SetPositionAndRotation(Vector3.Lerp(pulled - dir * 2.0f, pulled - dir * 0.85f, Ease((t - Rip) / 0.3f)) + Vector3.up * Mathf.Sin(Mathf.Clamp01((t - Rip) / 0.3f) * Mathf.PI) * 0.3f, face);
                    c.State = t < Trip ? CreatureState.Chase : t < 8.1f ? CreatureState.Stalk : CreatureState.Alert;
                    c.LookLimit = 60f;
                    c.Jaw = 24f;
                    if (t is >= Trip and < Rip)
                    {
                        c.Look = chemist.At(CharacterBone.LeftLowerLeg);
                        c.Hand[0] = Full(chemist.At(CharacterBone.LeftFoot) + Vector3.up * 0.03f, Ease((t - Trip) / 0.2f));
                    }
                    if (t >= Rip)
                    {
                        if (Once("encima"))
                        {
                            c.Free();
                            chemist.Drop(Vector3.zero, tense: 0.9f);
                            chemist.Wound(-0.04f, 1.38f, -0.14f, 0.19f);
                            chemist.Wound(0.02f, 1.54f, -0.02f, 0.15f);
                            blood.Gush(() => chemist.At(CharacterBone.Chest) + Vector3.up * 0.1f, () => Vector3.up + dir * 0.4f, 3f, 2.4f);
                            blood.Pool(chemist.At(CharacterBone.Chest) + dir * 0.2f, 1.6f, 3f);
                        }
                        if (t < 8.1f)
                        {
                            c.Look = chemist.At(CharacterBone.Neck);
                            c.Shake = t is > 6.9f and < 7.9f ? 1f : 0f;
                            Claw(c, chemist, CharacterBone.Chest, t - Rip, 0.50f, 0.62f);
                            if (t > 6.6f && Once("espalda")) { chemist.Wound(0.05f, 1.22f, -0.13f, 0.18f); chemist.Die(); }
                        }
                        else { c.Hand[0] = c.Hand[1] = default; c.Look = cam.transform.position; }
                    }
                    float follow = Ease((t - 2.6f) / 1.0f);
                    Eye(V(-3.9f, 1.55f, -4.5f), Vector3.Lerp(V(-9.4f, 0.95f, -0.8f), fell - dir * 0.9f + Vector3.up * Mathf.Lerp(0.55f, 1.0f, Ease((t - 7.9f) / 0.5f)), follow), Mathf.Lerp(58f, 48f, follow) + 8f * Ease((t - 7.9f) / 0.5f), off ? 5f : 3.4f, grey);
                    aid.transform.position = V(-5.0f, 2.5f, -3.4f);
                },
            };

            var pane = GameObject.CreatePrimitive(PrimitiveType.Cube); // el cristal de la puerta: recibe la sangre
            pane.transform.localScale = V(1.5f, 2.6f, 0.02f);
            var dull = new Material(glass); // sin brillos: tapaban las caras
            dull.SetFloat("_Smoothness", 0.1f);
            dull.SetFloat("_SpecularHighlights", 0f);
            dull.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            pane.GetComponent<Renderer>().sharedMaterial = dull;
            pane.transform.position = Away;
            var gate = new GameObject("Puerta_Cerrada").transform; // chapa abajo, marco y barra: que se vea que es una puerta y que está cerrada
            Material sheet = Of("MetalTeal"), steel = Of("MetalBare");
            void Piece(Vector3 at, Vector3 size, Material m) => Prop(PrimitiveType.Cube, at, size, m).transform.SetParent(gate);
            Piece(V(0f, 0.39f, -14f), V(1.56f, 0.78f, 0.06f), sheet);
            Piece(V(0f, 2.42f, -14f), V(1.56f, 0.28f, 0.06f), sheet);
            foreach (float x in new[] { -0.71f, 0.71f }) Piece(V(x, 1.3f, -14f), V(0.14f, 2.6f, 0.062f), sheet);
            Piece(V(0f, 0.80f, -14.02f), V(1.30f, 0.05f, 0.05f), steel);
            Piece(V(0f, 0.98f, -13.94f), V(1.28f, 0.05f, 0.04f), steel);
            Piece(V(0.42f, 0.64f, -14.05f), V(0.16f, 0.12f, 0.05f), steel);
            var red = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(5f, 0.15f, 0.1f) };
            Piece(V(0.42f, 0.64f, -14.08f), V(0.07f, 0.035f, 0.02f), red);
            var front_ = new GameObject("Luz_Puerta").AddComponent<Light>();
            front_.transform.SetParent(gate);
            front_.transform.position = V(-0.7f, 2.3f, -15.7f);
            front_.type = LightType.Point;
            front_.range = 3.5f;
            front_.intensity = 1.7f;
            gate.gameObject.SetActive(false);
            const float Beat = 0.36f, First = 0.95f;
            // Golpes alternos contra el cristal: la mano llega, se queda un instante y vuelve atrás.
            void Pound(TapeActor who, float since, float period, float high, float wide, float touch)
            {
                for (int i = 0; i < 2; i++)
                {
                    float p = Mathf.Repeat(since / period + i * 0.5f, 1f), away = p < 0.16f ? 0f : p < 0.62f ? Ease((p - 0.16f) / 0.46f) : 1f - Mathf.Pow((p - 0.62f) / 0.38f, 2f);
                    who.Hand[i] = Full(V(who.transform.position.x + (i == 0 ? wide : -wide), high + (i == 0 ? 0.05f : -0.03f) + 0.07f * away, touch + 0.24f * away), Ease((since + 0.25f) / 0.25f)); // de cara a la cámara, su izquierda queda a la derecha
                }
            }
            var leaf = Object.FindObjectsByType<Renderer>().Where(r => Mathf.Abs(r.bounds.center.z + 14f) < 0.35f && Mathf.Abs(r.bounds.center.x) < 0.75f && r.bounds.center.y < 2.1f && r.bounds.size.x < 1.7f).ToArray();
            yield return new Take
            {
                // Llegan corriendo a la puerta de Recepción, cerrada, y la aporrean. Nadie va a abrir. La cámara está al otro lado del cristal: se les ve la cara, y lo que viene detrás.
                Name = "huida", Seconds = 8f, Lead = 0.8f,
                Set = () => { House(0f, 0.18f, 1.7f); foreach (var r in leaf) r.enabled = false; pane.transform.position = V(0f, 1.3f, -14f); gate.gameObject.SetActive(true); blood.Wall(V(0f, 1.53f, -14.012f), Vector3.back, 1.5f, "malla"); },
                Play = t =>
                {
                    const float Hit = 4.0f, Grab = 5.9f;
                    var c = Creature("cabrio");
                    Vector3 stop = V(-0.32f, 0f, -12.45f);
                    if (t < 1.6f) c.transform.position = Away;
                    else if (t < Hit) Stand(c.transform, stop + V(0f, 0f, 7.2f * (Hit - t)), 180f);
                    else Stand(c.transform, Vector3.Lerp(stop, V(0.10f, 0f, -12.35f), Ease((t - 5.0f) / 0.6f)), Mathf.LerpAngle(180f, 172f, Ease((t - 5.0f) / 0.5f)));
                    c.State = t < Hit + 0.25f ? CreatureState.Chase : CreatureState.Alert;
                    if (t < First - 0.1f)
                    {
                        worker.Go("Correr", 3.9f * (t + 0.8f), V(-0.32f, 0f, -6.98f), V(-0.32f, 0f, -13.42f));
                        desk.Go("Correr", 3.9f * (t + 0.8f), V(0.34f, 0f, -6.6f), V(0.34f, 0f, -13.42f));
                    }
                    if (t < Hit) { if (t >= First - 0.1f) { worker.Stand(V(-0.32f, 0f, -13.42f), 180f); worker.Do("Aporrear"); Pound(worker, t - First, Beat * 2f, 1.33f, 0.21f, -13.89f); } worker.Face("Grito", Mathf.Repeat(t, 1.1f) < 0.7f ? 1f : 0.3f); }
                    worker.Look = t is > 2.2f and < 2.9f ? V(-1.6f, 1.6f, -11f) : cam.transform.position;
                    if (t < Grab)
                    {
                        if (t >= First - 0.1f)
                        {
                            desk.Stand(V(0.34f, 0f, -13.42f - 0.04f * Ease((t - Hit) / 0.3f)), 182f);
                            desk.Do("Aporrear", 0.2f, 0.9f);
                            desk.Palms = true;
                            Pound(desk, t < 4.4f ? t - First - Beat * 0.5f : t - 4.4f, t < 4.4f ? Beat * 2f : 0.42f, 1.27f, 0.20f, -13.95f);
                        }
                        desk.Face("Grito", t > 2.6f ? 1f : 0.35f);
                        desk.Look = t is > 2.5f and < 3.4f ? V(1.4f, 1.6f, -11f) : t is > 4.3f and < 4.9f ? V(-0.5f, 0.9f, -13.4f) : cam.transform.position;
                    }
                    for (int i = 0; i < 4; i++) if (t > First + Beat * (0.5f + i) && Once("huella" + i)) blood.Wall(V(0.34f + (i % 2 == 0 ? 0.20f : -0.20f) + i * 0.012f, 1.37f - i * 0.02f, -13.987f), Vector3.forward, 0.27f, "huella");
                    if (t > First + Beat * 4f && Once("raja1")) blood.Wall(V(-0.11f, 1.36f, -13.988f), Vector3.forward, 0.36f, "grieta_0");
                    if (t > First + Beat * 7f && Once("raja2")) blood.Wall(V(-0.53f, 1.34f, -13.9882f), Vector3.forward, 0.50f, "grieta_1");
                    if (t >= Hit && Once("embiste"))
                    {
                        worker.Drop(V(0f, 0.5f, -3f), worker.At(CharacterBone.Chest), V(0f, 10f, -90f), 0.1f);
                        worker.Wound(0f, 1.25f, 0.13f, 0.2f);
                        worker.Wound(0f, 1.52f, 0.06f, 0.13f);
                        blood.Burst(V(-0.32f, 1.3f, -13.4f), V(0.15f, 0.15f, -1f), 150, 4.2f, 0.75f);
                        blood.Wall(V(-0.28f, 1.28f, -13.985f), Vector3.forward, 1.15f);
                        blood.Wall(V(-0.22f, 1.42f, -13.984f), Vector3.forward, 0.9f, "salpica_1");
                        blood.Pool(V(-0.3f, 0f, -13.3f), 1.6f, 3f);
                        worker.Die();
                    }
                    c.Look = t < 5.0f ? V(-0.3f, 1.0f, -13.6f) : desk.At(CharacterBone.Head);
                    if (t is > Grab - 0.5f and < Grab) for (int i = 0; i < 2; i++) c.Hand[i] = Full(desk.At(CharacterBone.Head) + V(i == 0 ? -0.09f : 0.09f, 0.02f, 0.06f), Ease((t - Grab + 0.5f) / 0.35f));
                    if (t >= Grab)
                    {
                        // Le estrella la cabeza contra el cristal, dos veces.
                        float u = (t - Grab) / 0.8f, p = Mathf.Repeat(u, 1f);
                        int n = Mathf.FloorToInt(u);
                        Vector3 back = V(0.22f, 1.72f, -13.05f), front = V(0.24f, 1.5f, -13.86f);
                        slamAt = n > 1 ? Vector3.Lerp(front, V(0.24f, 0.5f, -13.75f), Ease((u - 2f) / 0.5f)) : p < 0.5f ? Vector3.Lerp(n == 0 ? V(0.34f, 1.55f, -13.4f) : front, back, Ease(p / 0.45f)) : Vector3.Lerp(back, front, Mathf.Pow((p - 0.5f) / 0.2f, 2f));
                        if (Once("agarra")) { desk.Drop(Vector3.zero, tense: 0.5f); desk.Hook(CharacterBone.Head, () => slamAt); }
                        if (n < 2 && p > 0.68f && Once("cristalazo" + n))
                        {
                            desk.Wound(0f, 1.52f - n * 0.1f, 0.09f, 0.12f + n * 0.04f);
                            blood.Burst(front + V(0f, 0f, 0.05f), V(0f, 0.2f, -1f), 90, 3.2f, 0.9f);
                            blood.Wall(V(0.24f, 1.46f - n * 0.05f, -13.983f), Vector3.forward, 0.65f + n * 0.35f, "salpica_" + (n + 2));
                            blood.Wall(V(0.24f, 1.5f, -13.9884f + n * 0.0003f), Vector3.forward, 0.6f + n * 0.35f, "grieta_" + n);
                            if (n == 1) blood.Wall(V(0.26f, 1.2f, -13.982f), Vector3.forward, 1.0f);
                        }
                        if (n > 1 && Once("cae")) { c.Free(); blood.Wall(V(0.02f, 1.22f, -13.981f), Vector3.forward, 0.3f, "mano"); desk.Die(); }
                        if (n < 2) for (int i = 0; i < 2; i++) c.Hand[i] = Full(desk.At(CharacterBone.Head) + V(i == 0 ? -0.09f : 0.09f, 0.04f, 0.06f));
                        if (n > 1 && u > 2.4f) { desk.Unhook(); c.Look = cam.transform.position; }
                    }
                    bool blink = Mathf.Repeat(t * 1.7f, 1f) < 0.1f;
                    float jolt = t is > Hit and < Hit + 0.4f || t > Grab && t < Grab + 1.7f && Mathf.Repeat((t - Grab) / 0.8f, 1f) > 0.68f ? 0.022f : t > First && t < Hit && Mathf.Repeat(t - First, Beat) < 0.09f ? 0.005f : 0f; // cada golpe sacude la puerta y la cámara
                    Eye(V(0.16f, 1.68f, -15.75f) + Random.insideUnitSphere * jolt, V(0f, 1.33f, -13.6f), 50f, 0f, grey);
                    aid.transform.position = V(0.1f, 2.35f, -13.65f);
                    aid.intensity = blink ? 1.8f : 4.8f;
                },
            };

            yield return new Take
            {
                // La becaria corre con su cámara. El director viene detrás; no llega.
                Name = "mano", Seconds = 13f, Lead = 0.5f,
                Set = () => { House(0f, 0.15f, 1.7f); foreach (var r in leaf) r.enabled = true; pane.transform.position = Away; gate.gameObject.SetActive(false); },
                Play = t =>
                {
                    const float Stop = 3.2f, Caught = 3.0f, Tear = 5.1f, Charge = 7.1f, Down = 7.75f, Kill = 9.6f;
                    var c = Creature("rastreador");
                    float s = Mathf.Min(t, Stop) * 3.3f, bob = t < Stop ? 1f : t < Down ? 0.25f : 0f;
                    Vector3 eye = V(0.25f + Mathf.Sin(t * 5.6f) * 0.08f * bob, 1.48f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.08f * bob, -10.5f + s);
                    float turn = Ease((t - 1.3f) / 0.25f) - Ease((t - 2.2f) / 0.25f) + Ease((t - Stop + 0.15f) / 0.35f), fall = Ease((t - Down) / 0.45f);
                    eye.z += 0.5f * Ease((t - Stop) / 0.8f) + 0.5f * Ease((t - Charge) / 0.6f);
                    eye.y = Mathf.Lerp(eye.y, 0.20f, fall);
                    eye.x = Mathf.Lerp(eye.x, 0.95f, fall);
                    float yaw = 180f * turn + Mathf.Sin(t * 7f) * 4f * bob + (Mathf.PerlinNoise(t * 1.7f, 2f) - 0.5f) * 6f * (1f - fall) + 60f * fall, roll = Mathf.Sin(t * 8f) * 5f * bob + 14f * fall;
                    float pitch = Mathf.Sin(t * 11f) * 3f * bob + 5f * (1f - fall) + (t is > 3.4f and < Down ? 7f : 0f) - 10f * fall;
                    cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, roll));
                    float zoom = Ease((t - 3.7f) / 0.7f) - Ease((t - Charge) / 0.3f);
                    cam.fieldOfView = Mathf.Lerp(62f, 34f, zoom);
                    aid.transform.position = eye + V(-0.5f * fall, 0.15f + 0.6f * zoom + 1.5f * fall, -2.0f * zoom - 0.6f * fall);
                    aid.intensity = Mathf.Lerp(5f, 1.1f, fall);
                    aid.color = Color.white;

                    // El director, de frente a la cámara, hasta que lo cogen.
                    float bz = -13.4f + 3.45f * Mathf.Min(t, Caught), pull = 1.7f * Ease((t - Caught - 0.4f) / 1.5f);
                    if (t < Caught) { boss.Go("Correr", 3.45f * (t + 0.5f), V(-0.3f, 0f, -15.1f), V(-0.25f, 0f, 4f)); boss.Face("Miedo", 1f); bz = boss.transform.position.z; bossAt = bz; }
                    else if (t < Tear)
                    {
                        boss.Stand(V(-0.25f, 0f, bossAt - pull), 0f);
                        boss.Do("Arrastrado", 0.28f, 1.3f);
                        boss.Look = eye;
                        boss.Face("Miedo", 0f);
                        boss.Face("Grito", 1f);
                        if (Once("j1")) { boss.Wound(-0.1f, 0.25f, 0f, 0.11f); blood.Burst(V(-0.35f, 0.3f, bossAt - 0.8f), V(0f, 1f, 0.6f), 40, 2.6f); blood.Trail(() => boss.At(CharacterBone.LeftLowerLeg), 0.3f); }
                    }
                    if (t >= Tear && Once("j2"))
                    {
                        c.Free();
                        boss.Look = null;
                        boss.Drop(Vector3.zero, tense: 0.9f);
                        boss.Wound(0.03f, 1.38f, -0.14f, 0.19f);
                        boss.Wound(0.02f, 1.54f, -0.02f, 0.15f);
                        blood.Gush(() => boss.At(CharacterBone.Chest) + Vector3.up * 0.1f, () => V(0.2f, 1f, 0.5f), 2.2f, 2.5f);
                        blood.Pool(boss.At(CharacterBone.Chest), 1.6f, 3f);
                    }

                    // La criatura: siempre entera en el cuadro; nunca encima de la cámara.
                    float lie = bossAt - pull;
                    Vector3 girl = V(-0.45f, 0f, eye.z - 1.35f);
                    c.LookLimit = 60f;
                    c.Jaw = 24f;
                    c.Shake = 0f;
                    if (t < 0.4f) c.transform.position = Away;
                    else if (t < Caught) { Stand(c.transform, V(-0.3f, 0f, Mathf.Lerp(-18f, bossAt - 2.2f, (t - 0.4f) / (Caught - 0.4f))), 0f); c.State = CreatureState.Chase; }
                    else if (t < Tear) { Stand(c.transform, V(-0.3f, 0f, lie - 2.0f), 0f); c.State = CreatureState.Stalk; c.Look = boss.At(CharacterBone.LeftLowerLeg); c.Hand[0] = Full(boss.At(CharacterBone.LeftFoot) + Vector3.up * 0.03f, Ease((t - Caught) / 0.2f)); }
                    else if (t < Charge - 0.6f) { Stand(c.transform, V(-0.3f, 0f, Mathf.Lerp(lie - 2.0f, lie - 0.8f, Ease((t - Tear) / 0.3f))), 0f); c.Look = boss.At(CharacterBone.Neck); c.Shake = t > 5.8f ? 0.9f : 0f; Claw(c, boss, CharacterBone.Chest, t - Tear, 0.46f, 0.62f); }
                    else if (t < Charge) { c.Hand[0] = c.Hand[1] = default; c.Look = eye; c.State = CreatureState.Stalk; boss.Die(); } // la ha visto
                    else if (t < Down + 0.1f) { c.State = CreatureState.Chase; c.Look = eye; c.transform.position += V(0f, 0f, 2.4f / Fps); }

                    // La cámara ha caído de lado. Ella recula por el suelo, de cara a lo que viene.
                    if (t > Down + 0.1f)
                    {
                        float back = 0.45f * (Mathf.Min(t, Kill) - Down);
                        if (t < Kill)
                        {
                            intern.Stand(girl + V(0f, 0f, back), 180f);
                            intern.Do("Recular", 0f, 1.2f);
                            intern.LookLimit = 85f;
                            intern.Look = t < 8.9f ? eye : c.transform.position + V(0f, 0.9f, 0.8f); // busca a quien la mira
                            intern.Face("Grito", t > 8.6f ? 1f : 0.35f);
                            intern.Face("Miedo", t > 8.6f ? 0f : 1f);
                        }
                        Vector3 prey = intern.At(CharacterBone.Chest);
                        if (t < Kill) spot = Vector3.Lerp(girl + V(-0.1f, 0f, -4.2f), girl + V(-0.1f, 0f, -1.45f), (t - 8.0f) / 1.5f);
                        else if (t < 11.6f) spot = Vector3.MoveTowards(spot, V(prey.x - 0.05f, 0f, prey.z - 0.95f), 3f / Fps);
                        Stand(c.transform, spot, t < 11.6f ? 0f : 34f * Ease((t - 11.6f) / 0.5f));
                        c.State = CreatureState.Stalk;
                        c.Look = prey;
                        if (t > Kill && t < 11.6f)
                        {
                            if (Once("j3"))
                            {
                                intern.Drop(V(0f, 0f, 0.5f), tense: 1.2f);
                                intern.Wound(0f, 1.2f, 0.11f, 0.15f);
                                intern.Wound(-0.13f, 1.27f, 0f, 0.17f);
                                blood.Gush(() => intern.At(CharacterBone.Chest), () => V(0.5f, 1f, 0.1f), 2f, 2.3f);
                                blood.Pool(intern.At(CharacterBone.Chest), 1.7f, 3f);
                            }
                            Claw(c, intern, CharacterBone.Chest, t - Kill, 0.44f, 0.65f);
                            c.Shake = t > 10.5f ? 1f : 0f;
                            if (t > 10.1f && Once("j4")) { blood.Lens(cam.transform, 0, V(0.018f, 0.014f, 0f), 0.030f); intern.Wound(0.02f, 1.36f, 0.05f, 0.13f); }
                            if (t > 10.9f && Once("j5")) { blood.Lens(cam.transform, 3, V(-0.030f, -0.012f, 0f), 0.026f); intern.Die(); }
                        }
                        if (t >= 11.6f) { c.Hand[0] = c.Hand[1] = default; c.Look = eye; c.LookLimit = 95f; c.Jaw = 34f; }
                    }
                },
            };

            yield return new Take
            {
                // Nadie. Solo lo que ha quedado, y uno que mira.
                Name = "final", Seconds = 8f, Lead = 3.5f,
                Set = () =>
                {
                    House(0f, 0.19f, 1.2f);
                    guard.Stand(V(-0.75f, 0f, 8.7f), 70f);
                    worker.Stand(V(0.85f, 0f, 5.2f), -140f);
                    boss.Stand(V(-0.5f, 0f, 2.2f), 10f);
                    desk.Stand(V(1.25f, 0f, 8.6f), 200f);
                },
                Play = t =>
                {
                    if (t > -3.3f && Once("caen"))
                    {
                        guard.Drop(V(0.8f, 0f, -0.3f), tense: 0.1f);
                        worker.Drop(V(-0.6f, 0f, -0.8f), tense: 0.1f);
                        boss.Drop(V(0f, 0f, 1f), tense: 0.1f);
                        desk.Drop(V(0.8f, 0f, 0.5f), tense: 0.1f);
                        foreach (var a in new[] { guard, worker, boss, desk }) { a.Wound(0.03f, 1.38f, 0.10f, 0.18f); a.Wound(-0.04f, 1.2f, -0.12f, 0.17f); a.Wound(0f, 1.55f, 0.07f, 0.10f); a.Die(); }
                        for (int i = 0; i < 14; i++) blood.Splat(V(-1.2f + i % 5 * 0.55f, 0.6f, 9.4f - i * 0.65f), Vector3.down, "salpica_" + i % 4, 0.5f + i % 3 * 0.35f);
                        blood.Splat(V(0f, 1.5f, 7.4f), Vector3.left, "pared", 1.7f);
                        blood.Splat(V(0f, 1.35f, 4.6f), Vector3.right, "pared", 1.5f);
                        blood.Splat(V(0f, 1.25f, 8.9f), Vector3.left, "mano", 0.36f);
                        for (int i = 0; i < 16; i++) blood.Smear(V(0.1f + Mathf.Sin(i * 0.35f) * 0.12f, 0f, 7.6f - i * 0.42f), V(Mathf.Cos(i * 0.35f) * 0.1f, 0f, -1f), 0.42f, 0.5f);
                    }
                    if (t > -2.4f && Once("charcos")) foreach (var a in new[] { guard, worker, boss, desk }) blood.Pool(a.At(CharacterBone.Chest), 1.5f, 1.6f);
                    var c = Creature("observador");
                    Stand(c.transform, t < 2.2f ? Away : t < 3.8f ? V(0.1f, 0f, 1.2f) : t < 5.4f ? V(-0.1f, 0f, 6.6f) : V(0.25f, 0f, 10.3f), 0f);
                    c.State = CreatureState.Alert;
                    c.Look = cam.transform.position;
                    Eye(V(0.9f, 2.2f, 12.4f), V(-0.15f, 0.9f, 5f), 54f, 3.6f, grey);
                    aid.transform.position = V(0.2f, 2.5f, 9.6f);
                },
            };
        }

        private Vector3 slamAt, spot;
        private float bossAt;
    }
}
#endif
