using System.Collections.Generic;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Fuego de las hogueras del bosque (usuario, 2026-12-24): llamas, chispas, humo y luz.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private static void BuildCampfire(string name, Vector3 at, float size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(labDynamic, false);
            root.transform.position = at;

            // Lenguas: una alta en medio y seis alrededor, cada una con su semilla.
            var flames = new GameObject("Llamas");
            flames.transform.SetParent(root.transform, false);
            flames.AddComponent<MeshFilter>().sharedMesh = FlameMesh(name, size);
            var renderer = flames.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = M.Flame;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var glow = PointLight(root.transform, V(0f, 0.62f * size + 0.12f, 0f), new Color(1f, 0.50f, 0.17f), 9f * size, 11f * size);
            glow.name = "Luz_Hoguera";
            glow.shadowStrength = 0.9f;

            var fire = root.AddComponent<Campfire>();
            SetRef(fire, "glow", glow);
            SetArray(fire, "particles", new Object[] { CampSparks(root.transform, size), CampSmoke(root.transform, size) });
        }

        private static Mesh FlameMesh(string name, float size)
        {
            var rng = new System.Random(name.Length * 31);
            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            var wide = new List<Vector2>();
            var seed = new List<Vector2>();
            var tris = new List<int>();
            const int rows = 6; // varias filas: la lengua se curva
            void Tongue(Vector3 foot, float width, float height)
            {
                var s = new Vector2((float)rng.NextDouble() * 9f, 0f);
                int start = pos.Count;
                for (int i = 0; i <= rows; i++)
                    foreach (float x in new[] { -1f, 1f })
                    {
                        pos.Add(foot);
                        uv.Add(new Vector2(x, (float)i / rows));
                        wide.Add(new Vector2(width, height));
                        seed.Add(s);
                    }
                for (int i = 0; i < rows; i++)
                {
                    int q = start + i * 2;
                    tris.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 });
                }
            }
            Tongue(V(0f, 0.05f, 0f), 0.80f * size, 1.28f * size);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.4f, r = 0.17f * size;
                Tongue(V(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r), (0.40f + 0.16f * (float)rng.NextDouble()) * size, (0.55f + 0.34f * (float)rng.NextDouble()) * size);
            }
            var mesh = new Mesh { name = "Llamas_" + name };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, wide);
            mesh.SetUVs(2, seed);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(V(0f, 0.7f, 0f) * size, V(1.6f, 1.9f, 1.6f) * size); // el sombreador abre las lenguas
            AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            return mesh;
        }

        private static ParticleSystem CampSparks(Transform parent, float size)
        {
            var system = CampParticles(parent, "Chispas", 0.35f * size, 46, 9f, out var main, out var renderer);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 2.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 2.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.032f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.20f), new Color(1f, 0.34f, 0.08f));
            main.gravityModifier = -0.05f;
            var emission = system.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(1.5f, 4, 11, 0, 3.1f) { probability = 0.6f } }); // cruje un tronco
            var drift = system.noise;
            drift.enabled = true;
            drift.strength = 0.55f;
            drift.frequency = 0.9f;
            drift.scrollSpeed = 0.6f;
            Fade(system, 0.05f, 1f, 0.55f);
            renderer.sharedMaterial = M.CampSpark;
            return system;
        }

        private static ParticleSystem CampSmoke(Transform parent, float size)
        {
            var system = CampParticles(parent, "Humo", 0.95f * size, 26, 4.5f, out var main, out var renderer);
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 5.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f * size, 0.8f * size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.10f, 0.105f, 0.12f, 0.34f);
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.7f));
            var turn = system.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            var wind = system.velocityOverLifetime; // el mismo aire que mueve el bosque
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            wind.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            wind.z = new ParticleSystem.MinMaxCurve(0.02f, 0.16f);
            Fade(system, 0.22f, 1f, 0.5f);
            renderer.sharedMaterial = M.CampSmoke;
            return system;
        }

        private static ParticleSystem CampParticles(Transform parent, string name, float y, int max, float rate, out ParticleSystem.MainModule main, out ParticleSystemRenderer renderer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = V(0f, y, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // el cono, hacia arriba
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.14f;
            renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static void Fade(ParticleSystem system, float full, float peak, float hold)
        {
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, full), new GradientAlphaKey(peak * 0.7f, hold), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
        }
    }
}
