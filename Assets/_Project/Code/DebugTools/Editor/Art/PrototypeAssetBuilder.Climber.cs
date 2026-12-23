using SomethingWaits.Creatures.Climber;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Trepador: el objeto de red se queda en el suelo y lo que cuelga del techo es su hijo «Lift».</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string ClimberPrefabPath = "Assets/_Project/Prefabs/Creatures/Climber.prefab";

        /// <summary>Solo el Trepador y la lista, para iterar deprisa. Las escenas no cambian: aparece por la lista.</summary>
        public static void BuildClimberOnly()
        {
            M.Build();
            BuildRoster(("trepador", BuildClimberPrefab()));
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildClimberPrefab()
        {
            var root = new GameObject("Climber");
            try
            {
                var lift = new GameObject("Lift").transform;
                lift.SetParent(root.transform, false);
                ClimberFactory.Build(lift, out var bones, out var skin);
                var agent = WalkingCreature(root, GetOrCreate<ClimberDefinition>("Assets/_Project/Data/Creatures/Climber.asset"), 1.0f, 0.72f);
                Object.DestroyImmediate(root.GetComponent<CapsuleCollider>());
                var box = lift.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.55f, 0.05f);
                box.size = new Vector3(0.40f, 0.60f, 1.10f);
                var sense = root.transform.Find("Senses");
                sense.SetParent(lift, false);
                sense.localPosition = new Vector3(0f, 0.72f, 0.45f);

                var body = root.AddComponent<ClimberBody>();
                SetRef(body, "agent", agent);
                SetRef(body, "lift", lift);
                var animator = root.AddComponent<ClimberAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "body", body);
                SetRef(animator, "root", lift);
                SetArray(animator, "bones", bones);
                var head = animator.Bone(ClimberBone.Head).gameObject;
                var presence = root.AddComponent<ClimberPresence>();
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "body", body);
                SetRef(presence, "claws", CreatureAudio(lift.gameObject, 14f));
                SetRef(presence, "throat", CreatureAudio(head, 20f));
                SetRef(presence, "breath", CreatureAudio(head, 9f));
                SetRef(presence, "dust", FallingDust(lift));
                var scare = root.AddComponent<ClimberJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                CreatureModels.Dress("Climber", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, ClimberPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Polvo que se desprende del techo. Sale solo cuando se le pide.</summary>
        private static ParticleSystem FallingDust(Transform parent)
        {
            var go = new GameObject("Polvo");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.055f);
            main.startColor = new Color(0.80f, 0.77f, 0.70f, 0.9f);
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0.08f, 0.34f);
            main.maxParticles = 160;
            main.playOnAwake = true;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.9f, 0.05f, 1.2f);
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = M.Dust;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }
    }
}
