using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>La cápsula de «El traslado» a dos manos: lee la postura de Blender (llevar_capsula.py) y recorta los brazos de la vista propia.</summary>
    internal static partial class CharacterModels
    {
        [Serializable]
        private sealed class CapsuleGrip
        {
            public float[] capsule, turn, turns;
            public float lean;
            public string[] bones;
        }

        /// <summary>Solo esto, sin volver a hacer los personajes: la postura y los brazos de la cápsula en el jugador que ya hay.</summary>
        [UnityEditor.MenuItem("SOMETHING WAITS/Prototipo/Poner la postura de la cápsula en el jugador")]
        public static void InstallCapsule()
        {
            var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrototypeAssetBuilder.PlayerPrefabPath);
            try
            {
                var made = new List<(Mesh, Material[])>();
                foreach (PlayerLook look in Enum.GetValues(typeof(PlayerLook)))
                {
                    var s = root.GetComponentsInChildren<CharacterSkeleton>(true).First(x => x.name == "Look_" + look);
                    s.Capsule = CapsuleOf(look.ToString(), s);
                    UnityEditor.EditorUtility.SetDirty(s);
                    made.Add(CapsuleArms(look.ToString(), s));
                }
                SetCapsuleArms(root, made);
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, PrototypeAssetBuilder.PlayerPrefabPath);
            }
            finally
            {
                UnityEditor.PrefabUtility.UnloadPrefabContents(root);
            }
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log("[Cápsula] La postura está en Player.prefab");
        }

        private static CharacterSkeleton.CapsulePose CapsuleOf(string name, CharacterSkeleton s)
        {
            string path = $"ArtSource/Characters/Comun/Agarres/salida/Capsula_{name}.json";
            var g = JsonUtility.FromJson<CapsuleGrip>(File.ReadAllText(path));
            var rest = RestTurns(name);
            var all = s.GetComponentsInChildren<Transform>(true);
            var bones = g.bones.Select(b => all.First(t => t.name == b)).ToArray();
            return new CharacterSkeleton.CapsulePose
            {
                At = CardGrip.Vector(g.capsule),
                Turn = CardGrip.Turn(g.turn),
                Lean = g.lean,
                ChestRest = Quaternion.Inverse(rest["SW_Chest"]),
                Bones = bones,
                From = g.bones.Select(b => Array.IndexOf(g.bones, Before(b))).ToArray(),
                Turns = bones.Select((_, i) => CardGrip.Turn(g.turns, i * 4)).ToArray(),
                Rests = g.bones.Select(b => rest[b]).ToArray(),
            };
        }

        /// <summary>De qué hueso cuelga cada uno en el archivo: brazo del pecho, antebrazo del brazo, mano del antebrazo y dedos de la mano o de la falange anterior.</summary>
        private static string Before(string bone)
        {
            string side = bone.StartsWith("SW_Left", StringComparison.Ordinal) ? "SW_Left" : "SW_Right", part = bone.Substring(side.Length);
            return part switch
            {
                "UpperArm" => "SW_Chest",
                "LowerArm" => side + "UpperArm",
                "Hand" => side + "LowerArm",
                _ => part[^1] == '1' ? side + "Hand" : side + part[..^1] + (char)(part[^1] - 1),
            };
        }

        /// <summary>Los dos antebrazos cerrados en las asas, con el centro de la cápsula en el origen.</summary>
        private static (Mesh mesh, Material[] materials) CapsuleArms(string name, CharacterSkeleton source)
        {
            var copy = Object.Instantiate(source.gameObject);
            try
            {
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.SetActive(true);
                var s = copy.GetComponent<CharacterSkeleton>();
                var at = s.PoseCapsule(s.Real[(int)CharacterBone.Chest], 1f);
                var skin = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body_LOD0");
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var made = Cut(baked, skin, new[] { s.Real[(int)CharacterBone.LeftLowerArm], s.Real[(int)CharacterBone.RightLowerArm] }, false, out var used);
                Object.DestroyImmediate(baked);
                Quaternion back = Quaternion.Inverse(at.rotation);
                made.vertices = made.vertices.Select(v => back * (v - at.position)).ToArray();
                made.normals = made.normals.Select(n => back * n).ToArray();
                made.tangents = made.tangents.Select(t => { Vector3 d = back * (Vector3)t; return new Vector4(d.x, d.y, d.z, t.w); }).ToArray();
                made.RecalculateBounds();
                var b = made.bounds;
                Debug.Log($"[Cápsula] {name}: antebrazos {made.triangles.Length / 3} triángulos, de {b.min:0.00} a {b.max:0.00}");
                return (Save(made, $"FP_{name}_Capsula"), used.Select(i => skin.sharedMaterials[i]).ToArray());
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        private static void SetCapsuleArms(GameObject root, List<(Mesh mesh, Material[] materials)> made)
        {
            var hands = root.GetComponent<HandRig>();
            foreach (var old in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "FirstPersonArms_Capsule").ToArray()) Object.DestroyImmediate(old.gameObject);
            var model = root.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "FirstPersonArm");
            var go = new GameObject("FirstPersonArms_Capsule", typeof(MeshFilter), typeof(MeshRenderer)) { layer = model.gameObject.layer };
            go.transform.SetParent(hands.Pivot, false);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = model.receiveShadows;
            r.renderingLayerMask = model.renderingLayerMask;
            r.sharedMaterials = made[0].materials;
            go.GetComponent<MeshFilter>().sharedMesh = made[0].mesh;
            go.SetActive(false);
            hands.SetCapsuleArms(go.GetComponent<MeshFilter>(), made.Select(m => m.mesh).ToArray(), made.Select(m => new PlayerAppearance.ArmMaterials { Materials = m.materials }).ToArray());
            UnityEditor.EditorUtility.SetDirty(hands);
        }
    }
}
