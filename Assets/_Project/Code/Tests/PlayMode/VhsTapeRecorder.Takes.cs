#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las tomas de las dos cintas: qué se ve, quién sale y desde dónde. Los tiempos se repiten en Tools/make-vhs-tapes.py.</summary>
    public sealed partial class VhsTapeRecorder
    {
        private readonly Dictionary<Light, float> bulbs = new();
        private readonly List<Renderer> tubes = new();
        private MaterialPropertyBlock tubeBlock;

        /// <summary>Corriente del edificio: tubos y focos a la vez; lo demás (cápsulas, celdas) va por su cuenta.</summary>
        private void House(float lamps, float air, float red)
        {
            if (bulbs.Count == 0)
            {
                foreach (var c in Object.FindObjectsByType<MonoBehaviour>())
                    if (c is PoweredLights or FlickerLight or LampShadows) c.enabled = false;
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                {
                    if (l == aid || l.type == LightType.Directional || l.GetComponentInParent<PlayerVitals>() != null) continue;
                    bulbs[l] = l.intensity;
                    if (l.name == "Foco") foreach (var r in l.transform.parent.GetComponentsInChildren<Renderer>()) if (r.name == "Tubos") tubes.Add(r);
                }
            }
            foreach (var (l, full) in bulbs)
            {
                if (l == null) continue;
                bool foco = l.name == "Foco", alarm = l.name.StartsWith("Emergencia") || l.transform.parent != null && l.transform.parent.name.StartsWith("Emergencia");
                bool cell = l.name.StartsWith("Brillo_Celda");
                l.enabled = true;
                l.intensity = full * (foco ? lamps : alarm ? red : cell ? 0.4f : 1f);
                if (foco) l.shadows = lamps > 0f && (l.transform.position - cam.transform.position).sqrMagnitude < 140f ? LightShadows.Soft : LightShadows.None;
            }
            tubeBlock ??= new MaterialPropertyBlock();
            tubeBlock.SetColor("_BaseColor", lamps > 0f ? new Color(2.4f, 2.6f, 2.5f) : new Color(0.05f, 0.05f, 0.05f));
            foreach (var r in tubes) if (r != null) r.SetPropertyBlock(tubeBlock);
            RenderSettings.ambientSkyColor = new Color(0.95f, 1f, 0.98f) * air;
            RenderSettings.ambientEquatorColor = new Color(0.82f, 0.88f, 0.86f) * air;
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.58f, 0.57f) * air;
        }

        /// <summary>Antes de aquello estaba nuevo: paredes pintadas, suelo fregado y nada por el suelo.</summary>
        private void Renovate()
        {
            Texture2D Load(string f) { var t = new Texture2D(2, 2) { wrapMode = TextureWrapMode.Repeat }; t.LoadImage(File.ReadAllBytes("BuildLogs/Cintas/" + f)); return t; }
            var clean = new Dictionary<string, Texture2D> { ["WallLab"] = Load("wall_lab.png"), ["FloorTile"] = Load("floor_tile.png") };
            var copies = new Dictionary<Material, Material>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (r.name.StartsWith("Cristales") || r.name.StartsWith("Latas") || r.name.StartsWith("Restos") || r.GetComponentInParent<SomethingWaits.Inventory.NetworkPickup>() != null) { r.enabled = false; continue; }
                var mats = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !clean.TryGetValue(mats[i].name, out var tex)) continue;
                    if (!copies.TryGetValue(mats[i], out var copy))
                    {
                        copies[mats[i]] = copy = new Material(mats[i]);
                        copy.SetTexture("_BaseMap", tex);
                        copy.SetTexture("_BumpMap", null);
                    }
                    mats[i] = copy;
                    any = true;
                }
                if (any) r.sharedMaterials = mats;
            }
        }

        /// <summary>Las manchas van en la misma malla que los papeles: se cambia solo su material.</summary>
        private static void HideStains()
        {
            var clear = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m != null && m.name.StartsWith("Image_decal"));
            if (clear == null) return;
            clear = new Material(clear) { color = Color.clear };
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials;
                if (!mats.Any(m => m != null && m.name.StartsWith("Image_decal"))) continue;
                r.sharedMaterials = mats.Select(m => m != null && m.name.StartsWith("Image_decal") ? clear : m).ToArray();
            }
        }

        /// <summary>El Bioterio y la planta alta se apagan cuando no hay un jugador cerca: para rodar allí se dejan encendidos.</summary>
        private static void OpenWings()
        {
            const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (var wing in Object.FindObjectsByType<WingVisibility>())
            {
                wing.GetType().GetMethod("Show", Own).Invoke(wing, new object[] { true });
                wing.enabled = false;
                foreach (var (light, full) in (List<(Light, float)>)wing.GetType().GetField("lights", Own).GetValue(wing)) if (light != null) { light.enabled = true; light.intensity = full; }
            }
        }

        private static GameObject Prop(PrimitiveType type, Vector3 at, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        private static Material Of(string name) => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).SelectMany(r => r.sharedMaterials).First(m => m != null && m.name == name);

        /// <summary>Uno de los tubos abre los ojos.</summary>
        private static void Wake(int i, bool awake)
        {
            var subject = GameObject.Find("Sujeto_" + i).transform;
            subject.Find("Despierto").gameObject.SetActive(awake);
            subject.Find("Dormido").gameObject.SetActive(!awake);
        }

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    }
}
#endif
