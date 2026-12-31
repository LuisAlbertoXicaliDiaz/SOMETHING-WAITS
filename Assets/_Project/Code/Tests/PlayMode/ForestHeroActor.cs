#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Actor para las cintas VHS del bosque que clona un personaje jugable real (Andrés / Look_Guardabosques o Vanesa / Look_Vigia)
    /// desde Player.prefab, con sus shaders, blendshapes, dedos relajados y física de pelo (HairSwing), sin lógica de red.
    /// </summary>
    [DefaultExecutionOrder(90)]
    internal sealed class ForestHeroActor : MonoBehaviour
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Players/Player.prefab";
        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        private Transform[] bone;
        private Quaternion[] rest;
        private Vector3 restHips;
        private MotionSet motion;
        private MotionClip clip;
        private readonly MotionPose now = new(), old = new();
        private float clock, speed = 1f, fadeLeft, fadeFull;
        private bool driven;
        private CharacterSkeleton.Finger[] fingers;
        private Transform[] toes;
        private Quaternion[] toeRest;
        private SkinnedMeshRenderer face;
        private int blinkIdx = -1, lookXIdx = -1, lookYIdx = -1, browIdx = -1;
        private Quaternion neckTurn = Quaternion.identity;
        private float blinkSeed, browNow, browWanted, blinkNow;
        private readonly List<GameObject> spawnedFollowers = new();

        public string Who { get; private set; }
        public Vector3? Look;
        public float LookLimit = 58f;
        public Transform Bone(CharacterBone b) => bone[(int)b];
        public Vector3 At(CharacterBone b) => bone[(int)b].position;

        public static ForestHeroActor Create(string lookName, Color accentTint, string actorName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null) throw new InvalidOperationException($"No existe {PlayerPrefabPath}");
            var template = prefab.GetComponentsInChildren<CharacterSkeleton>(true).FirstOrDefault(s => s.name == lookName);
            if (template == null) throw new InvalidOperationException($"No existe {lookName} en Player.prefab");

            var before = new HashSet<GameObject>(FindObjectsByType<HairSwing>(FindObjectsInactive.Include).Select(h => h.gameObject));

            var root = new GameObject(actorName);
            var model = Instantiate(template.gameObject, root.transform, false);
            model.name = lookName;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.SetActive(true);

            // Quitamos LODGroup y dejamos solo LOD0 con máximo detalle en todas las distancias.
            foreach (var lod in model.GetComponentsInChildren<LODGroup>(true)) Destroy(lod);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("LOD1") || r.name.Contains("LOD2")) { r.enabled = false; continue; }
                r.enabled = true;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                if (r.name == "Accent")
                {
                    var m = new Material(r.sharedMaterial);
                    m.SetColor("_BaseColor", accentTint);
                    r.sharedMaterial = m;
                }
            }

            var actor = root.AddComponent<ForestHeroActor>();
            actor.Setup(model, lookName, before);
            return actor;
        }

        private void Setup(GameObject model, string lookName, HashSet<GameObject> hairBefore)
        {
            Who = lookName;
            blinkSeed = lookName.Length * 1.91f + lookName[^1];
            var skel = model.GetComponent<CharacterSkeleton>();
            bone = new Transform[17];
            rest = new Quaternion[17];
            for (int i = 0; i < 17; i++)
            {
                bone[i] = skel.Real[i];
                rest[i] = Quaternion.Inverse(transform.rotation) * bone[i].rotation;
            }
            restHips = transform.InverseTransformPoint(bone[0].position);
            motion = MotionSet.Of(skel.Motion, skel.RestPose);
            fingers = skel.Fingers ?? Array.Empty<CharacterSkeleton.Finger>();
            toes = skel.Toes ?? Array.Empty<Transform>();
            toeRest = skel.ToeRest ?? Array.Empty<Quaternion>();

            // Desactivamos los scripts del jugador para conducir huesos y cara nosotros (HairSwing sí sigue activo en Vanesa).
            skel.enabled = false;
            foreach (var cf in model.GetComponentsInChildren<CharacterFace>(true)) cf.enabled = false;

            foreach (var h in FindObjectsByType<HairSwing>(FindObjectsInactive.Include))
                if (!hairBefore.Contains(h.gameObject) && h.gameObject.name.StartsWith("Seguidor_Pelo_"))
                    spawnedFollowers.Add(h.gameObject);

            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0 || !smr.enabled) continue;
                face = smr;
                blinkIdx = FindShape("Parpadeo");
                lookXIdx = FindShape("MiradaX");
                lookYIdx = FindShape("MiradaY");
                browIdx = FindShape("Cejas");
                break;
            }

            Do("Reposo", 0f, 1f, blinkSeed % 9f);
        }

        private int FindShape(string suffix)
        {
            if (face == null) return -1;
            for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
                if (face.sharedMesh.GetBlendShapeName(i).EndsWith(suffix, StringComparison.Ordinal)) return i;
            return -1;
        }

        private void OnDestroy()
        {
            foreach (var f in spawnedFollowers)
                if (f != null) Destroy(f);
            spawnedFollowers.Clear();
        }

        public void Do(string name, float fade = 0.25f, float rate = 1f, float from = 0f)
        {
            speed = rate;
            driven = false;
            if (clip != null && clip.Name == name) return;
            Switch(name, fade);
            clock = from;
        }

        private void Switch(string name, float fade)
        {
            if (clip != null && fade > 0f)
            {
                MotionPose.Mix(now, now, 0f, old);
                fadeLeft = fadeFull = fade;
            }
            else fadeLeft = 0f;
            clip = motion[name];
        }

        /// <summary>Avanza por un camino en XZ a velocidad constante; la fase del paso sale de los metros (sin patinar). Opcional: altura del suelo.</summary>
        public bool Go(string gait, float walked, Func<float, float, float> groundY, params Vector3[] path)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            float s = Mathf.Min(walked, total);
            Vector3 p = Vector3.zero;
            for (int i = -3; i <= 3; i++) p += PathAt(path, s + i * 0.12f) / 7f;
            Vector3 way = PathAt(path, s + 0.45f) - PathAt(path, s - 0.45f);
            if (groundY != null) p.y = groundY(p.x, p.z);
            Vector3 flat = new(way.x, 0f, way.z);
            Quaternion rot = flat.sqrMagnitude > 1e-5f ? Quaternion.LookRotation(flat) : transform.rotation;
            transform.SetPositionAndRotation(p, rot);
            if (clip == null || clip.Name != gait) Switch(gait, 0.25f);
            float metres = Mathf.Max(0.1f, Mathf.Abs(clip.Metres));
            clock = walked / metres * clip.Seconds + blinkSeed;
            driven = true;
            return walked >= total;
        }

        private static Vector3 PathAt(Vector3[] path, float s)
        {
            if (s <= 0f) return path[0] + (path[1] - path[0]).normalized * s;
            for (int i = 1; i < path.Length; i++)
            {
                float leg = Vector3.Distance(path[i - 1], path[i]);
                if (s <= leg || i == path.Length - 1) return path[i - 1] + (path[i] - path[i - 1]).normalized * s;
                s -= leg;
            }
            return path[^1];
        }

        public void Stand(Vector3 at, float yaw) => transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        public void Brow(float weight) => browWanted = Mathf.Clamp01(weight);

        public void ResetPose()
        {
            Look = null;
            browWanted = 0f;
            neckTurn = Quaternion.identity;
            clip = null;
            Do("Reposo", 0f, 1f, blinkSeed % 9f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!driven) clock += dt * speed;
            clip.Sample(clock / clip.Seconds, now);
            if (fadeLeft > 0f)
            {
                fadeLeft -= dt;
                MotionPose.Mix(old, now, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Max(0f, fadeLeft) / fadeFull), now);
            }

            bone[0].position = transform.TransformPoint(restHips + now.Hips);
            for (int i = 0; i < 17; i++) bone[i].rotation = transform.rotation * now.Turn[i] * rest[i];
            for (int i = 0; i < 2 && i < toes.Length && i < toeRest.Length; i++)
            {
                if (toes[i] == null) continue;
                int foot = i == 0 ? (int)CharacterBone.LeftFoot : (int)CharacterBone.RightFoot;
                toes[i].rotation = bone[foot].rotation * toeRest[i];
            }

            TurnHead(dt);
            foreach (var f in fingers)
                if (f.Bone != null) f.Bone.localRotation = f.Rest * Quaternion.AngleAxis(f.Relaxed, f.Axis);

            UpdateFace(dt);
        }

        private void TurnHead(float dt)
        {
            Quaternion want = Quaternion.identity;
            if (Look is { } to)
            {
                Vector3 local = transform.InverseTransformDirection(to - bone[4].position);
                if (local.sqrMagnitude > 1e-4f)
                {
                    Vector3 ahead = transform.InverseTransformDirection(bone[4].rotation * Quaternion.Inverse(rest[4]) * Vector3.forward);
                    want = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(ahead, local.normalized), LookLimit);
                }
            }
            neckTurn = Quaternion.Slerp(neckTurn, want, 1f - Mathf.Exp(-6.5f * dt));
            Quaternion half = transform.rotation * Quaternion.Slerp(Quaternion.identity, neckTurn, 0.45f) * Quaternion.Inverse(transform.rotation);
            Quaternion restTurn = transform.rotation * Quaternion.Slerp(Quaternion.identity, neckTurn, 0.55f) * Quaternion.Inverse(transform.rotation);
            bone[3].rotation = half * bone[3].rotation;
            bone[4].rotation = restTurn * bone[4].rotation;
        }

        private void UpdateFace(float dt)
        {
            if (face == null) return;
            float phase = Mathf.Repeat(Time.time + blinkSeed, 3.9f);
            float wantBlink = phase < 0.14f ? Mathf.Sin(phase / 0.14f * Mathf.PI) : 0f;
            blinkNow = Mathf.MoveTowards(blinkNow, wantBlink, dt * 15f);
            browNow = Mathf.MoveTowards(browNow, browWanted, dt * 3f);

            if (blinkIdx >= 0) face.SetBlendShapeWeight(blinkIdx, blinkNow * 100f);
            if (browIdx >= 0) face.SetBlendShapeWeight(browIdx, browNow * 100f);
            if (Look is { } to)
            {
                Vector3 local = bone[4].InverseTransformDirection((to - bone[4].position).normalized);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.2f, local.z)) * Mathf.Rad2Deg, -18f, 18f);
                float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(local.y, -0.5f, 0.5f)) * Mathf.Rad2Deg, -12f, 12f);
                if (lookXIdx >= 0) face.SetBlendShapeWeight(lookXIdx, (-yaw / 24f) * 100f);
                if (lookYIdx >= 0) face.SetBlendShapeWeight(lookYIdx, (pitch / 18f) * 100f);
            }
            else
            {
                if (lookXIdx >= 0) face.SetBlendShapeWeight(lookXIdx, 0f);
                if (lookYIdx >= 0) face.SetBlendShapeWeight(lookYIdx, 0f);
            }
        }
    }
}
#endif
