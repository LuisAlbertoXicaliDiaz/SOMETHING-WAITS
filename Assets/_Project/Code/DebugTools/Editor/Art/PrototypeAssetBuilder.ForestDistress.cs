using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// «Pedir auxilio» en el bosque: la mesa de radio en la sala de transmisión y tres interruptores (en la sala, por fuera y al pie de la antena).
    /// Modelos: ArtSource/Props/Auxilio; medidas en Docs/design/MISIONES_SORPRESA_PLAN.md.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Vector3 MastAt = new(34f, 0f, 9f);
        private static readonly Rect RadioRoom = Rect.MinMaxRect(24f, -3f, 32f, 3.5f);

        private static GameObject LooseTube(Parts parts, Material glass, Transform parent, Vector3 at, out Renderer filament)
        {
            var tube = Holder("Lampara", parent, at);
            parts.Put("Lampara", tube.transform);
            filament = parts.Put("Filamento", tube.transform, shadows: false).GetComponent<Renderer>();
            parts.Put("Ampolla", tube.transform, material: glass, shadows: false);
            return tube;
        }

        private static GameObject LooseKey(Parts parts, Transform parent, Vector3 at, out Transform arm)
        {
            var key = parts.Put("Manipulador", parent, at);
            arm = parts.Put("Brazo", key.transform, V(0f, 0.0405f, 0.018f)).transform;
            return key;
        }

        private static Material RadioGlass() => BakedProps.Skin("Auxilio", file: "Auxilio_vidrio", tint: new Color(0.75f, 0.72f, 0.62f), clear: 0.2f);

        /// <summary>El letrero «EN EL AIRE» encendido: su propia textura es la que brilla, si no el texto desaparece.</summary>
        private static Material OnAirLit()
        {
            var m = BakedProps.Skin("Auxilio", file: "Auxilio_en_el_aire");
            m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
            m.SetColor("_EmissionColor", new Color(5f, 2.2f, 1.6f));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static DistressMission BuildDistress(SurpriseSettings settings, Parts parts)
        {
            var probes = BuildProbes();
            var go = new GameObject("Sorpresa_Auxilio");
            go.transform.SetParent(labDynamic, false);
            go.AddComponent<NetworkObject>();
            var mission = go.AddComponent<DistressMission>();
            var props = new List<Object>();

            // ---- Mesa de radio ----
            FindWall("La mesa de radio", RadioRoom, 0f, V(24f, 0f, 0f), new WallNeed(-0.88f, 0.88f, 0f, 1.28f, 0.76f), out var at, out float yaw);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var desk = Interactive("Radio_Auxilio", at - turn * Vector3.forward * 0.38f, yaw, out var radioAudio);
            radioAudio.maxDistance = 16f;
            AddBox(desk, V(0f, 0.66f, 0f), V(1.74f, 1.30f, 0.76f), trigger: true);
            var body = Holder("Cuerpo", desk.transform);
            props.Add(body);
            parts.Put("Mesa", body.transform);
            Blocks(body, V(0f, 0.38f, 0.02f), V(1.70f, 0.76f, 0.68f));
            AddBox(body, V(0f, 1.0f, 0.15f), V(1.60f, 0.50f, 0.38f), trigger: false);
            var tube = LooseTube(parts, RadioGlass(), body.transform, V(0.175f, 0.915f, 0.04f), out var filament);
            var crystal = parts.Put("Cristal", body.transform, V(0.425f, 0.935f, -0.051f));
            var telegraph = LooseKey(parts, body.transform, V(0.12f, 0.76f, -0.215f), out var arm);
            foreach (var piece in new[] { tube, crystal, telegraph }) piece.SetActive(false);
            var needle = parts.Put("Aguja", body.transform, V(-0.245f, 0.984f, -0.0435f), V(0f, 0f, 50f), shadows: false).transform;
            var onAir = parts.Put("Testigo", body.transform, V(0.485f, 1.185f, -0.0515f), shadows: false).GetComponent<Renderer>();
            var tubeLight = PointLight(body.transform, V(0.175f, 1.02f, -0.16f), new Color(1f, 0.62f, 0.26f), 0.9f, 2.4f);
            tubeLight.name = "Luz_Lampara";
            tubeLight.enabled = false;
            AudioSource Loop(Transform parent, Vector3 where, float reach)
            {
                var a = AddAudio(Holder("Sonido", parent, where));
                a.loop = true;
                a.maxDistance = reach;
                return a;
            }
            var staticSource = Loop(desk.transform, V(-0.25f, 1.0f, 0f), 9f);
            var morseSource = Loop(desk.transform, V(0.12f, 0.8f, -0.2f), 12f);
            var radio = desk.AddComponent<DistressRadio>();
            SetRef(radio, "audioSource", radioAudio);
            SetRef(radio, "mission", mission);

            foreach (int side in new[] { -1, 1 })
            {
                Vector3 where = V(side < 0 ? -0.50f : -0.38f, 0.810f, -0.234f);
                var button = parts.Put(side < 0 ? "Boton_Izquierda" : "Boton_Derecha", body.transform, where, V(-28f, 0f, 0f), shadows: false).transform;
                var root = Interactive(side < 0 ? "Antena_Izquierda" : "Antena_Derecha", desk.transform.TransformPoint(where), yaw, out var audio);
                audio.maxDistance = 10f;
                AddBox(root, V(0f, 0.02f, -0.09f), V(0.118f, 0.16f, 0.20f), trigger: true); // por delante de la mesa: gana a la radio
                var knob = root.AddComponent<AntennaButton>();
                SetRef(knob, "audioSource", audio);
                SetRef(knob, "mission", mission);
                SetInt(knob, "side", side);
                SetRef(knob, "button", button);
            }

            // ---- Antena ----
            var mast = Holder("Antena_Auxilio", go.transform, V(MastAt.x, GroundHeight(MastAt.x, MastAt.z) + 3f, MastAt.z));
            var antennaSource = AddAudio(mast);
            antennaSource.loop = true;
            antennaSource.minDistance = 3f;
            antennaSource.maxDistance = 48f;

            // ---- Interruptores ----
            Physics.SyncTransforms();
            var need = new WallNeed(-0.40f, 0.20f, 1.12f, 1.68f, 0.28f);
            FindWall("El interruptor de la sala", RadioRoom, 0f, V(32f, 0f, -1f), need, out var inside, out float insideYaw);
            Breaker(0, "Sala", inside + Vector3.up * 1.40f, insideYaw);
            FindWall("El interruptor de fuera", RadioRoom, 0f, V(26f, 0f, -3f), need, out var outer, out float outerYaw, outside: true);
            Breaker(1, "Fuera", outer + Vector3.up * 1.40f, outerYaw);
            float ground = GroundHeight(32.55f, 9f);
            var post = Breaker(2, "Antena", V(32.55f, ground + 1.40f, 9f), 90f);
            var m = new PropMesh();
            m.Solid(M.MetalGrey, V(0f, -0.62f, 0.07f), V(0.10f, 2.1f, 0.10f), 0.01f);
            m.Solid(M.MetalDark, V(0f, 0f, 0.02f), V(0.34f, 0.52f, 0.03f), 0.005f);
            m.Build("Poste", post.transform, labMeshes, isStatic: false);

            GameObject Breaker(int index, string place, Vector3 where, float facing)
            {
                var root = Interactive("Interruptor_" + place, where, facing, out var audio);
                audio.maxDistance = 30f; // se tiene que poder ir de oído
                AddBox(root, V(0f, 0f, -0.12f), V(0.40f, 0.52f, 0.26f), trigger: true);
                var box = Holder("Cuerpo", root.transform);
                props.Add(box);
                parts.Put("Interruptor", box.transform);
                var lever = parts.Put("Palanca", box.transform, V(0f, -0.060f, -0.062f)).transform;
                var pilot = parts.Put("Piloto", box.transform, V(0.082f, 0.140f, -0.046f), shadows: false).GetComponent<Renderer>();
                var light = PointLight(box.transform, V(0f, 0.05f, -0.40f), new Color(1f, 0.24f, 0.12f), 2.4f, 5f);
                light.name = "Luz_Salto";
                light.enabled = false;
                var sparks = BuildSparks(Holder("Chispas", box.transform, V(0f, -0.02f, -0.10f)));
                sparks.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var sparkSource = AddAudio(sparks.gameObject);
                sparkSource.loop = true;
                sparkSource.maxDistance = 30f;
                var breaker = root.AddComponent<DistressBreaker>();
                SetRef(breaker, "audioSource", audio);
                SetRef(breaker, "mission", mission);
                SetInt(breaker, "index", index);
                SetRef(breaker, "lever", lever);
                SetRef(breaker, "pilot", pilot);
                SetRef(breaker, "pilotOn", M.GlowRed);
                SetRef(breaker, "pilotLight", light);
                SetRef(breaker, "sparks", sparks);
                SetRef(breaker, "sparkSource", sparkSource);
                Physics.SyncTransforms();
                return box;
            }

            Object.DestroyImmediate(probes.gameObject);
            SetRef(mission, "settings", settings);
            SetArray(mission, "props", props.ToArray());
            SetRef(mission, "crystal", crystal);
            SetRef(mission, "tube", tube);
            SetRef(mission, "telegraph", telegraph);
            SetRef(mission, "filament", filament);
            SetRef(mission, "filamentOn", M.GlowAmber);
            SetRef(mission, "tubeLight", tubeLight);
            SetRef(mission, "arm", arm);
            SetRef(mission, "needle", needle);
            SetRef(mission, "onAir", onAir);
            SetRef(mission, "onAirLit", OnAirLit());
            SetRef(mission, "radioAudio", radioAudio);
            SetRef(mission, "staticSource", staticSource);
            SetRef(mission, "morseSource", morseSource);
            SetRef(mission, "antenna", mast.transform);
            SetRef(mission, "antennaSource", antennaSource);
            return mission;
        }
    }
}
