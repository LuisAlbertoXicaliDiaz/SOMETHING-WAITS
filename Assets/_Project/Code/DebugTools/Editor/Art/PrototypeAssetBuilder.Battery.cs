using System.Collections.Generic;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using UnityEditor;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>La pila de la linterna y la tapa por la que entra: modeladas en Blender (ArtSource/Props/Pila) (usuario, 2026-12-31).</summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>En el suelo va mayor, para que se vea. En la mano, a su tamaño: es la que cabe en el mango de la linterna.</summary>
        internal const float BatteryOnFloor = 1.9f;

        private static Dictionary<string, Mesh> BatteryParts() => BakedProps.Load("ArtSource/Props/Pila/salida/Pila.bin", MeshContainer("Assets/_Project/Art/Models/Pila/Pila.asset"));

        private static Transform Cell(string name, Transform parent, Dictionary<string, Mesh> parts, bool shadows)
        {
            // Del disco: LabMaterials solo lo tiene a mano cuando se genera todo el laboratorio.
            var glow = M.GlowAmber != null ? M.GlowAmber : AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Lab/GlowAmber.mat");
            if (glow == null) throw new System.InvalidOperationException("Falta el material de la luz de la pila");
            var cell = new GameObject(name).transform;
            cell.SetParent(parent, false);
            BakedProps.Put("Pila", cell, parts["Pila"], BakedProps.Skin("Pila"), Vector3.zero, Quaternion.identity, isStatic: false, shadows);
            BakedProps.Put("PilaLuz", cell, parts["PilaLuz"], glow, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            return cell;
        }

        /// <summary>El modelo del suelo y de la mano, en el mismo prefab: no hay que regenerar las escenas.</summary>
        internal static void BuildBattery()
        {
            batteryParts = BatteryParts();
            var root = new GameObject("Model_Bateria");
            var cell = Cell("Celda", root.transform, batteryParts, shadows: true);
            cell.localScale = Vector3.one * BatteryOnFloor;
            cell.localRotation = Quaternion.Euler(0f, 15f, 0f);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/Model_Bateria.prefab");
            Object.DestroyImmediate(root);
            SetModel(ItemNamed("Bateria"), saved, "icon_bateria");
        }

        private static Dictionary<string, Mesh> batteryParts;

        /// <summary>Pone en la linterna del jugador la boca, la tapa con su bisagra y la pila que entra y sale.</summary>
        internal static void DressTorch(GameObject player)
        {
            batteryParts ??= BatteryParts();
            var hand = player.GetComponent<HandRig>();
            var torch = (GameObject)new SerializedObject(hand).FindProperty("torch").objectReferenceValue;
            foreach (string old in new[] { "Boca", "Tapa", "Celda" })
                if (torch.transform.Find(old) is { } was) Object.DestroyImmediate(was.gameObject);
            // La malla de la linterna y del fusible del cinturón es siempre la de su modelo: nada de cambios guardados aquí.
            foreach (var part in player.GetComponentsInChildren<MeshFilter>(true))
                if (PrefabUtility.GetCorrespondingObjectFromSource(part) is { } source) part.sharedMesh = source.sharedMesh;
            var skin = BakedProps.Skin("Pila");
            BakedProps.Put("Boca", torch.transform, batteryParts["Boca"], skin, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            var lid = BakedProps.Put("Tapa", torch.transform, batteryParts["Tapa"], skin, new Vector3(0f, 0.0243f, -0.1075f), Quaternion.identity, isStatic: false, shadows: false);
            var cell = Cell("Celda", torch.transform, batteryParts, shadows: false);
            cell.gameObject.SetActive(false);
            var battery = torch.GetComponent<TorchBattery>();
            if (battery == null) battery = torch.AddComponent<TorchBattery>();
            SetRef(battery, "lid", lid.transform);
            SetRef(battery, "cell", cell);
            SetRef(battery, "charge", cell.Find("PilaLuz").GetComponent<Renderer>());
            SetRef(hand, "battery", battery);
        }
    }
}
