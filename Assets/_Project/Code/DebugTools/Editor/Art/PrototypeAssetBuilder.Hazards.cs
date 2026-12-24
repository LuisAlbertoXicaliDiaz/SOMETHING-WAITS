using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Peligros y sustos del escenario (propuesta 001): suelos ruidosos, salida de emergencia y cápsulas.</summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Cerca del paso natural, pero siempre se pueden rodear.</summary>
        private static void BuildDebris()
        {
            var root = new GameObject("Restos").transform;
            Debris(root, "Cristales_Contencion_Celda", DebrisKind.Glass, new Vector3(-6.0f, 0f, 22.2f), new Vector2(1.5f, 0.9f), 1);
            Debris(root, "Cristales_Contencion_Tanque", DebrisKind.Glass, new Vector3(-10.4f, 0f, 16.5f), new Vector2(1.0f, 0.8f), 2);
            Debris(root, "Cristales_Criogenia", DebrisKind.Glass, new Vector3(-17.8f, 0f, 19.0f), new Vector2(0.9f, 0.8f), 3);
            Debris(root, "Cristales_Invernadero", DebrisKind.Glass, new Vector3(24.7f, 0f, 15.4f), new Vector2(0.75f, 1.1f), 4);
            Debris(root, "Cristales_Quirofano", DebrisKind.Glass, U(23.4f, -18.2f), new Vector2(1.0f, 0.9f), 5);
            Debris(root, "Cristales_Terapia", DebrisKind.Glass, U(-14.3f, -11.2f), new Vector2(0.8f, 0.7f), 9);
            Debris(root, "Latas_Almacen", DebrisKind.Cans, new Vector3(5.4f, 0f, -7.6f), new Vector2(0.9f, 0.7f), 6);
            Debris(root, "Latas_Vestuarios", DebrisKind.Cans, new Vector3(-8.6f, 0f, -18.6f), new Vector2(0.8f, 0.7f), 7);
            Debris(root, "Latas_Nido", DebrisKind.Cans, U(24.4f, -7.4f), new Vector2(0.8f, 0.7f), 8);
        }

        private static void Debris(Transform parent, string name, DebrisKind kind, Vector3 position, Vector2 radii, int seed)
        {
            var rng = new System.Random(seed * 977);
            float Next(float from, float to) => from + (to - from) * (float)rng.NextDouble();
            var m = new PropMesh();
            int count = kind == DebrisKind.Glass ? Mathf.RoundToInt(radii.x * radii.y * 46f) : Mathf.RoundToInt(radii.x * radii.y * 14f);
            for (int i = 0; i < count; i++)
            {
                float a = Next(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Next(0f, 1f)) * 0.95f;
                var at = new Vector3(Mathf.Cos(a) * radii.x * r, 0f, Mathf.Sin(a) * radii.y * r);
                float yaw = Next(0f, 360f);
                if (kind == DebrisKind.Glass)
                {
                    float size = Next(0.06f, 0.20f);
                    m.Box(i % 3 == 0 ? M.Visor : i % 3 == 1 ? M.GlassGreen : M.Glass, // el oscuro se ve en suelos claros y brilla con la linterna
                        at + Vector3.up * 0.010f, new Vector3(size, 0.006f, size * Next(0.3f, 0.75f)), 0f, Quaternion.Euler(Next(-7f, 7f), yaw, Next(-7f, 7f)));
                }
                else
                {
                    const float radius = 0.033f, length = 0.118f;
                    var axis = i % 4 == 0 ? Vector3.up : Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                    Vector3 from = at + (i % 4 == 0 ? Vector3.zero : Vector3.up * radius);
                    m.Cylinder(i % 3 == 0 ? M.MetalRed : i % 3 == 1 ? M.MetalBare : M.MetalTeal, from, from + axis * length, radius, 14, 0.004f);
                }
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            m.Fill(go, labMeshes);
            var ground = go.AddComponent<NoisyGround>();
            SetInt(ground, "kind", (int)kind);
            SetVector2(ground, "radii", radii);
        }

        /// <summary>Dirección tenía una sola puerta y ahí está el fusible: con esta no es una ratonera.</summary>
        private static void BuildDirectorExit()
        {
            var door = LabDoor("Puerta_Alta_Direccion_Emergencia", U(22f, 7.2f), -90f, 1.2f, -100f, locked: true);
            door.gameObject.AddComponent<EmergencyExit>();
            // Barra antipánico, solo por dentro (-Z).
            var m = new PropMesh();
            m.Box(M.Hazard, new Vector3(0.55f, 1.0f, -0.036f), new Vector3(0.96f, 0.16f, 0.006f), 0f);
            m.Box(M.MetalBare, new Vector3(0.55f, 1.0f, -0.085f), new Vector3(0.86f, 0.05f, 0.03f), 0.008f);
            foreach (float x in new[] { 0.16f, 0.94f }) m.Box(M.MetalDark, new Vector3(x, 1.0f, -0.06f), new Vector3(0.05f, 0.09f, 0.06f), 0.006f);
            var bar = new GameObject("Barra");
            bar.transform.SetParent(door.transform.Find("Hinge"), false);
            m.Fill(bar, labMeshes);
            var sign = new PropMesh();
            Sign(sign, "pasillo", U(22.17f, 2.55f, 7.8f), Vector3.right);
            sign.Build("Cartel_Emergencia", labStatic, labMeshes);
        }

        private static void BuildCapsules()
        {
            var root = Interactive("Capsulas_Criogenia", new Vector3(-18.95f, 0f, 17.85f), 0f, out var audio);
            var speaker = new GameObject("Golpe").transform;
            speaker.SetParent(root.transform, false);
            var thud = AddAudio(speaker.gameObject);
            Object.DestroyImmediate(audio);
            var figures = new List<Object>();
            List<Object> lights = new(), sleepers = new(), awakes = new();
            foreach (int i in new[] { 0, 1, 3 })
            {
                var figure = new GameObject($"Sujeto_{i}");
                figure.transform.SetParent(root.transform, false);
                figure.transform.SetPositionAndRotation(new Vector3(-18.95f, 0f, 14.4f + i * 2.3f), Quaternion.Euler(0f, -90f + (i - 1) * 14f, 0f)); // de cara a la sala
                foreach (bool awake in new[] { false, true })
                {
                    var pose = new GameObject(awake ? "Despierto" : "Dormido");
                    pose.transform.SetParent(figure.transform, false);
                    var m = new PropMesh();
                    H.Subject(m, awake, i == 1 ? -1f : 1f);
                    m.Fill(pose, labMeshes);
                    pose.SetActive(!awake);
                    (awake ? awakes : sleepers).Add(pose);
                }
                figures.Add(figure.transform);
                var glow = PointLight(root.transform, new Vector3(0.33f, 1.12f, 14.4f + i * 2.3f - 17.85f), new Color(0.35f, 0.75f, 1f), 2.4f, 4.5f);
                glow.name = $"Brillo_Criogenia_{i}";
                lights.Add(glow);
            }
            var scare = root.AddComponent<CapsuleScare>();
            SetArray(scare, "figures", figures.ToArray());
            SetArray(scare, "sleeping", sleepers.ToArray());
            SetArray(scare, "awake", awakes.ToArray());
            SetArray(scare, "lights", lights.ToArray());
            SetRef(scare, "audioSource", thud);
        }
    }
}
