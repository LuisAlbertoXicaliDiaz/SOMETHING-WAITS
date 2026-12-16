using System;
using System.Collections.Generic;
using SomethingWaits.Players;
using UnityEditor;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Personaje jugador: técnico con traje de protección, casco, respirador y mochila de aire.
    /// Se esculpe por código en pose de reposo, mirando a +Z, con los pies en el origen y 1.80 m de alto.
    /// </summary>
    internal static class CharacterFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Character.asset";

        /// <summary>Posición de cada hueso en reposo del técnico (orden de <see cref="CharacterBone"/>).</summary>
        private static readonly Vector3[] MaleRest =
        {
            new(0f, 0.97f, 0f), new(0f, 1.10f, 0f), new(0f, 1.28f, 0f), new(0f, 1.50f, -0.01f), new(0f, 1.57f, 0f),
            // Brazos separados del cuerpo: si cuelgan, la manga y el costado se esculpen en una sola pieza.
            new(-0.205f, 1.435f, -0.01f), new(-0.389f, 1.231f, -0.01f), new(-0.535f, 1.030f, 0.01f),
            new(0.205f, 1.435f, -0.01f), new(0.389f, 1.231f, -0.01f), new(0.535f, 1.030f, 0.01f),
            new(-0.095f, 0.93f, 0f), new(-0.105f, 0.50f, 0.012f), new(-0.11f, 0.10f, -0.02f),
            new(0.095f, 0.93f, 0f), new(0.105f, 0.50f, 0.012f), new(0.11f, 0.10f, -0.02f),
        };

        /// <summary>
        /// La técnica, antes de reducirla a <see cref="FemaleScale"/>: hombros y brazos más cerca del cuerpo y caderas algo más abiertas.
        /// Mismo esqueleto y mismas animaciones; solo cambian las medidas.
        /// </summary>
        private static readonly Vector3[] FemaleShape =
        {
            new(0f, 0.97f, 0f), new(0f, 1.10f, 0f), new(0f, 1.28f, 0f), new(0f, 1.50f, -0.01f), new(0f, 1.57f, 0f),
            new(-0.188f, 1.435f, -0.01f), new(-0.368f, 1.235f, -0.01f), new(-0.508f, 1.040f, 0.01f),
            new(0.188f, 1.435f, -0.01f), new(0.368f, 1.235f, -0.01f), new(0.508f, 1.040f, 0.01f),
            // Pies algo más abiertos que la cadera: con los muslos llenos, más cerrados se veían cruzados de espaldas.
            new(-0.100f, 0.93f, 0f), new(-0.104f, 0.50f, 0.012f), new(-0.112f, 0.10f, -0.02f),
            new(0.100f, 0.93f, 0f), new(0.104f, 0.50f, 0.012f), new(0.112f, 0.10f, -0.02f),
        };

        /// <summary>La técnica mide 1,70 m frente a 1,80 m.</summary>
        public const float FemaleScale = 0.945f;

        // Medidas con las que se esculpe ahora mismo (el técnico salvo dentro de BuildFemale).
        private static Vector3[] Rest = MaleRest;
        private static float Scale = 1f;
        private static bool Female;

        /// <summary>Pose de reposo de cada hueso respecto a la raíz del jugador.</summary>
        public static Vector3[] RestPose(bool female)
        {
            var pose = (Vector3[])(female ? FemaleShape : MaleRest).Clone();
            if (female) for (int i = 0; i < pose.Length; i++) pose[i] *= FemaleScale;
            return pose;
        }

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        /// <summary>Final de cada hueso, para repartir los pesos.</summary>
        private static Vector3 End(int bone) => Shaped(bone) * Scale;

        private static Vector3 Shaped(int bone) => (CharacterBone)bone switch
        {
            CharacterBone.Hips => Rest[(int)CharacterBone.Spine],
            CharacterBone.Spine => Rest[(int)CharacterBone.Chest],
            CharacterBone.Chest => Rest[(int)CharacterBone.Neck],
            CharacterBone.Neck => Rest[(int)CharacterBone.Head],
            CharacterBone.Head => new Vector3(0f, 1.78f, 0f),
            CharacterBone.LeftUpperArm => Rest[(int)CharacterBone.LeftLowerArm],
            CharacterBone.LeftLowerArm => Rest[(int)CharacterBone.LeftHand],
            CharacterBone.LeftHand => Rest[bone] + new Vector3(-0.085f, -0.118f, 0.01f),
            CharacterBone.RightUpperArm => Rest[(int)CharacterBone.RightLowerArm],
            CharacterBone.RightLowerArm => Rest[(int)CharacterBone.RightHand],
            CharacterBone.RightHand => Rest[bone] + new Vector3(0.085f, -0.118f, 0.01f),
            CharacterBone.LeftUpperLeg => Rest[(int)CharacterBone.LeftLowerLeg],
            CharacterBone.LeftLowerLeg => Rest[(int)CharacterBone.LeftFoot],
            CharacterBone.RightUpperLeg => Rest[(int)CharacterBone.RightLowerLeg],
            CharacterBone.RightLowerLeg => Rest[(int)CharacterBone.RightFoot],
            _ => Rest[bone] + new Vector3(0f, -0.05f, 0.14f),
        };

        /// <summary>Crea el modelo bajo <paramref name="parent"/> y devuelve la raíz con sus huesos y mallas.</summary>
        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer body, out SkinnedMeshRenderer accent, string meshPath = MeshPath)
        {
            var container = PrototypeAssetBuilder.MeshContainer(meshPath);
            var root = new GameObject("Character");
            root.transform.SetParent(parent, false);

            bones = new Transform[Rest.Length];
            for (int i = 0; i < Rest.Length; i++)
            {
                bones[i] = new GameObject(((CharacterBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.position + Rest[i];
            }

            var male = new GameObject("Tecnico");
            male.transform.SetParent(root.transform, false);
            var main = new SculptedSkin(Rest, End);
            var color = new SculptedSkin(Rest, End);
            Sculpt(main, color);
            body = main.CreateRenderer(male, "Body", bones, container);
            accent = color.CreateRenderer(male, "Accent", bones, container);
            return root;
        }

        /// <summary>
        /// La técnica: mismo traje, casco y mochila, con figura de mujer, 1,70 m y una coleta rubia que asoma por detrás del casco.
        /// Usa los huesos del técnico; <c>PlayerAppearance</c> los coloca en <see cref="RestPose"/> al elegirla. Empieza oculta.
        /// </summary>
        public static GameObject BuildFemale(GameObject character, Transform[] bones, out SkinnedMeshRenderer body, out SkinnedMeshRenderer accent, string meshPath = MeshPath)
        {
            var container = AssetDatabase.LoadMainAssetAtPath(meshPath);
            var group = new GameObject("Tecnica");
            group.transform.SetParent(character.transform, false);
            Rest = FemaleShape;
            Scale = FemaleScale;
            Female = true;
            try
            {
                var main = new SculptedSkin(RestPose(true), End);
                var color = new SculptedSkin(RestPose(true), End);
                Sculpt(main, color);
                body = main.CreateRenderer(group, "BodyFemale", bones, container);
                accent = color.CreateRenderer(group, "AccentFemale", bones, container);
            }
            finally
            {
                Rest = MaleRest;
                Scale = 1f;
                Female = false;
            }
            group.SetActive(false);
            return group;
        }

        /// <summary>Lleva una forma esculpida a la talla actual.</summary>
        private static Func<Vector3, float> Sc(Func<Vector3, float> f)
        {
            float s = Scale;
            return Mathf.Approximately(s, 1f) ? f : p => f(p / s) * s;
        }

        private static void Put(SculptedSkin skin, Material material, Func<Vector3, float> shape, Bounds bounds, float cell, params int[] bones) =>
            skin.Add(material, Sc(shape), new Bounds(bounds.center * Scale, bounds.size * Scale), cell * Scale, bones);

        private static void Sculpt(SculptedSkin main, SculptedSkin color)
        {
            var all = new List<int>();
            for (int i = 0; i < Rest.Length; i++) all.Add(i);
            var everything = all.ToArray();

            // ---- Traje ----
            // La técnica: cintura estrecha y alta, caderas y glúteos marcados, busto más definido y cuello fino.
            // Uniones más suaves en la cintura para que el traje se ciña en vez de caer recto.
            var torso = Female ? Union(0.06f,
                Ellipsoid(new(0f, 1.31f, 0.0f), new(0.160f, 0.19f, 0.118f)),
                Ellipsoid(new(-0.058f, 1.268f, 0.078f), new(0.070f, 0.066f, 0.066f)),
                Ellipsoid(new(0.058f, 1.268f, 0.078f), new(0.070f, 0.066f, 0.066f)),
                Ellipsoid(new(0f, 1.11f, -0.005f), new(0.112f, 0.13f, 0.096f)),
                Ellipsoid(new(0f, 0.95f, -0.012f), new(0.200f, 0.13f, 0.136f)),
                Ellipsoid(new(-0.075f, 0.93f, -0.075f), new(0.088f, 0.095f, 0.080f)),
                Ellipsoid(new(0.075f, 0.93f, -0.075f), new(0.088f, 0.095f, 0.080f)),
                Limb(new(-0.150f, 1.43f, -0.01f), new(0.150f, 1.43f, -0.01f), 0.058f, 0.058f),
                Limb(new(0f, 1.46f, -0.01f), new(0f, 1.54f, 0f), 0.064f, 0.058f))
              : Union(0.07f,
                Ellipsoid(new(0f, 1.30f, 0.005f), new(0.190f, 0.22f, 0.135f)),
                Ellipsoid(new(0f, 1.10f, 0.005f), new(0.165f, 0.19f, 0.125f)),
                Ellipsoid(new(0f, 0.96f, -0.005f), new(0.170f, 0.12f, 0.130f)),
                Limb(new(-0.175f, 1.43f, -0.01f), new(0.175f, 1.43f, -0.01f), 0.074f, 0.074f),
                Limb(new(0f, 1.46f, -0.01f), new(0f, 1.54f, 0f), 0.085f, 0.075f));
            var legs = Union(0.012f, Leg(-1), Leg(1));
            var arms = Union(0f, Arm(-1), Arm(1));
            var suit = Union(0.05f, torso, legs, arms);
            var wrinkled = Wrinkled(suit, 0.0042f, p =>
            {
                float w = 0.25f;
                foreach (int b in new[] { 6, 9, 12, 15, 13, 16, 5, 8, 1 }) w = Mathf.Max(w, 1f - Mathf.Abs(p.y - Rest[b].y) / 0.15f);
                return Mathf.Clamp01(w);
            });
            float k = Scale;
            main.Influence = (q, bone) =>
            {
                Vector3 p = q / k;
                if (bone >= (int)CharacterBone.LeftUpperLeg || bone == (int)CharacterBone.Head) return 1f;
                // Cada punto es del brazo o del tronco según de qué superficie esté más cerca; solo se mezclan en el hombro.
                float arm = Mathf.SmoothStep(0f, 1f, 0.5f + (torso(p) - arms(p)) / 0.09f);
                return Mathf.Max(0.0001f, bone >= (int)CharacterBone.LeftUpperArm ? arm : 1f - arm);
            };
            Put(main, LabMaterials.Suit, wrinkled, new Bounds(new(0f, 0.83f, 0f), new(1.30f, 1.50f, 0.42f)), 0.0125f, everything);
            main.Influence = null;

            // ---- Botas ----
            float foot = Female ? -0.009f : 0f; // la técnica pisa algo más cerrada
            Func<Vector3, float> Boot(int s) => p => Mathf.Max(Union(0.03f,
                Limb(new(s * (0.109f + foot), 0.27f, -0.015f), new(s * (0.11f + foot), 0.08f, -0.022f), 0.086f, 0.070f),
                Limb(new(s * (0.112f + foot), 0.058f, -0.045f), new(s * (0.119f + foot), 0.048f, 0.125f), 0.058f, 0.050f))(p), -p.y);
            var boots = Union(0f, Boot(-1), Boot(1));
            Put(main, LabMaterials.SuitDark, boots, new Bounds(new(0f, 0.17f, 0.02f), new(0.42f, 0.38f, 0.42f)), 0.010f, 12, 13, 15, 16);
            Func<Vector3, float> Sole(int s) => Union(0.02f,
                RoundBox(new(s * (0.112f + foot), 0.014f, -0.035f), new(0.118f, 0.030f, 0.135f), 0.012f),
                RoundBox(new(s * (0.118f + foot), 0.014f, 0.085f), new(0.112f, 0.030f, 0.180f), 0.014f));
            Put(main, LabMaterials.Rubber, Union(0f, Sole(-1), Sole(1)), new Bounds(new(0f, 0.02f, 0.03f), new(0.42f, 0.08f, 0.34f)), 0.008f, 13, 16);

            // ---- Guantes ----
            // La caña del guante sigue al antebrazo y el puño entero a la mano: repartido entre los dos por cercanía,
            // al girar la muñeca sobre la linterna el guante se partía en dos.
            Put(main, LabMaterials.Glove, Union(0f, FistCuff(-1), FistCuff(1)), new Bounds(new(0f, 1.0f, 0.01f), new(1.25f, 0.30f, 0.22f)), 0.007f, 6, 9);
            Put(main, LabMaterials.Glove, Fist(-1), new Bounds(new(-0.565f, 0.98f, 0.01f), new(0.30f, 0.32f, 0.22f)), 0.007f, 7);
            Put(main, LabMaterials.Glove, Fist(1), new Bounds(new(0.565f, 0.98f, 0.01f), new(0.30f, 0.32f, 0.22f)), 0.007f, 10);

            // ---- Correajes, rodilleras y coderas ----
            Func<Vector3, float> above = p => 1.02f - p.y; // solo por encima de la cintura
            var straps = Union(0.01f,
                Band(suit, new(0f, 1.005f, 0f), Vector3.up, 0.026f, 0.010f),
                Intersect(Band(torso, new(-0.105f, 1.2f, 0f), new(1f, 0.12f, 0f), 0.022f, 0.009f), above),
                Intersect(Band(torso, new(0.105f, 1.2f, 0f), new(1f, -0.12f, 0f), 0.022f, 0.009f), above),
                Intersect(Band(torso, new(0f, 1.29f, 0f), Vector3.up, 0.016f, 0.012f), p => Mathf.Abs(p.x) - 0.12f),
                RoundBox(new(-0.15f, 0.985f, 0.09f), new(0.085f, 0.10f, 0.055f), 0.014f),
                RoundBox(new(0.165f, 0.985f, 0.06f), new(0.06f, 0.12f, 0.07f), 0.014f),
                RoundBox(new(0f, 1.005f, 0.135f), new(0.06f, 0.05f, 0.02f), 0.006f));
            Put(main, LabMaterials.SuitDark, straps, new Bounds(new(0f, 1.24f, 0f), new(0.56f, 0.66f, 0.42f)), 0.0095f, 0, 1, 2);
            var pads = Union(0f,
                Ellipsoid(new(Rest[12].x - 0.001f, 0.505f, 0.066f), new(0.056f, 0.075f, 0.032f)), Ellipsoid(new(Rest[15].x + 0.001f, 0.505f, 0.066f), new(0.056f, 0.075f, 0.032f)));
            Put(main, LabMaterials.Rubber, pads, new Bounds(new(0f, 0.505f, 0.07f), new(0.36f, 0.20f, 0.12f)), 0.009f, 11, 12, 14, 15);

            // ---- Mochila de aire ----
            var pack = Union(0.015f,
                RoundBox(new(0f, 1.27f, -0.185f), new(0.29f, 0.38f, 0.12f), 0.035f),
                RoundBox(new(0f, 1.06f, -0.185f), new(0.22f, 0.10f, 0.13f), 0.03f));
            Put(main, LabMaterials.MetalDark, pack, new Bounds(new(0f, 1.23f, -0.19f), new(0.36f, 0.50f, 0.20f)), 0.011f, 2);
            var tanks = Union(0f, Limb(new(-0.072f, 1.15f, -0.272f), new(-0.072f, 1.39f, -0.272f), 0.052f, 0.052f), Limb(new(0.072f, 1.15f, -0.272f), new(0.072f, 1.39f, -0.272f), 0.052f, 0.052f));
            Put(main, LabMaterials.MetalYellow, tanks, new Bounds(new(0f, 1.27f, -0.27f), new(0.28f, 0.38f, 0.13f)), 0.010f, 2);

            // ---- Casco, visor y respirador ----
            var shell = Union(0.03f,
                Ellipsoid(new(0f, 1.668f, -0.005f), new(0.124f, 0.132f, 0.142f)),
                Limb(new(0f, 1.60f, -0.01f), new(0f, 1.555f, -0.01f), 0.105f, 0.108f));
            var window = Ellipsoid(new(0f, 1.655f, 0.115f), new(0.100f, 0.062f, 0.095f));
            Put(main, LabMaterials.Helmet, Cut(shell, window, 0.014f), new Bounds(new(0f, 1.63f, 0f), new(0.30f, 0.40f, 0.34f)), 0.0085f, 4);
            var visor = Intersect(Ellipsoid(new(0f, 1.662f, 0.0f), new(0.117f, 0.122f, 0.137f)), p => 0.035f - p.z);
            Put(main, LabMaterials.Visor, visor, new Bounds(new(0f, 1.66f, 0.08f), new(0.28f, 0.28f, 0.16f)), 0.0085f, 4);
            var mask = Union(0.02f,
                Ellipsoid(new(0f, 1.565f, 0.108f), new(0.052f, 0.044f, 0.050f)),
                Limb(new(-0.045f, 1.562f, 0.105f), new(-0.085f, 1.552f, 0.135f), 0.034f, 0.036f),
                Limb(new(0.045f, 1.562f, 0.105f), new(0.085f, 1.552f, 0.135f), 0.034f, 0.036f));
            Put(main, LabMaterials.Rubber, mask, new Bounds(new(0f, 1.56f, 0.11f), new(0.30f, 0.14f, 0.16f)), 0.0075f, 4);
            // Manguera del respirador a la mochila.
            var hose = Union(0.02f,
                Limb(new(-0.085f, 1.545f, 0.12f), new(-0.155f, 1.47f, 0.085f), 0.019f, 0.019f),
                Limb(new(-0.155f, 1.47f, 0.085f), new(-0.175f, 1.50f, -0.05f), 0.019f, 0.019f),
                Limb(new(-0.175f, 1.50f, -0.05f), new(-0.11f, 1.42f, -0.19f), 0.019f, 0.019f));
            Put(main, LabMaterials.Rubber, hose, new Bounds(new(-0.13f, 1.48f, -0.03f), new(0.18f, 0.22f, 0.40f)), 0.0075f, 2, 4);

            // ---- Coleta: rubia, recogida con una goma y saliendo por una junta en la nuca del casco ----
            if (Female)
            {
                // Coleta hecha de mechones que se separan hacia la punta, más dos sueltos que caen por la nuca.
                var strands = new List<Func<Vector3, float>>
                {
                    Limb(new(0f, 1.648f, -0.125f), new(0f, 1.622f, -0.180f), 0.034f, 0.044f),
                    Limb(new(0f, 1.622f, -0.180f), new(0.012f, 1.575f, -0.215f), 0.044f, 0.040f),
                };
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.2566f + 0.3f; // cinco mechones alrededor del eje
                    var spread = new Vector3(Mathf.Cos(a) * 0.016f, 0f, Mathf.Sin(a) * 0.012f);
                    Vector3 from = new Vector3(0.012f, 1.580f, -0.215f) + spread * 0.6f;
                    Vector3 mid = new Vector3(0.024f, 1.530f, -0.240f) + spread * 1.2f;
                    Vector3 tip = new Vector3(0.036f + spread.x * 1.8f, 1.462f - (i % 2) * 0.016f, -0.262f + spread.z * 1.6f);
                    strands.Add(Limb(from, mid, 0.022f, 0.019f));
                    strands.Add(Limb(mid, tip, 0.019f, 0.004f));
                }
                strands.Add(Limb(new(-0.050f, 1.600f, -0.112f), new(-0.062f, 1.540f, -0.118f), 0.008f, 0.002f));
                strands.Add(Limb(new(0.046f, 1.598f, -0.115f), new(0.058f, 1.548f, -0.122f), 0.007f, 0.002f));
                var tail = Wrinkled(Union(0.012f, strands.ToArray()), 0.0035f, _ => 1f);
                Put(main, LabMaterials.Hair, tail, new Bounds(new(0.0f, 1.55f, -0.19f), new(0.22f, 0.30f, 0.26f)), 0.0045f, 4);
                var tie = Union(0.01f,
                    Limb(new(0f, 1.642f, -0.136f), new(0f, 1.630f, -0.152f), 0.036f, 0.036f),
                    Limb(new(0f, 1.616f, -0.172f), new(0f, 1.606f, -0.186f), 0.039f, 0.039f));
                Put(main, LabMaterials.Rubber, tie, new Bounds(new(0f, 1.625f, -0.16f), new(0.12f, 0.12f, 0.10f)), 0.005f, 4);
            }

            // ---- Detalles del traje: cinta reflectante, cremallera, bolsillo y puños ----
            Func<Vector3, float> Tape(Func<Vector3, float> limb, Vector3 a, Vector3 b, float at, float width) => Band(limb, Vector3.Lerp(a, b, at), b - a, width, 0.0055f);
            // Cada cinta sigue solo a su hueso: atada a todos, la del pecho se movía con los brazos.
            Put(main, LabMaterials.Reflective, Union(0f, Tape(Arm(-1), Rest[6], Rest[7], 0.42f, 0.013f), Tape(Arm(1), Rest[9], Rest[10], 0.42f, 0.013f)),
                new Bounds(new(0f, 1.12f, 0f), new(1.20f, 0.30f, 0.25f)), 0.0075f, 6, 7, 9, 10);
            Put(main, LabMaterials.Reflective, Union(0f,
                Tape(Leg(-1), Rest[12], Rest[13], 0.40f, 0.015f), Tape(Leg(1), Rest[15], Rest[16], 0.40f, 0.015f),
                Tape(Leg(-1), Rest[12], Rest[13], 0.62f, 0.015f), Tape(Leg(1), Rest[15], Rest[16], 0.62f, 0.015f)),
                new Bounds(new(0f, 0.27f, 0f), new(0.45f, 0.26f, 0.25f)), 0.0075f, 12, 13, 15, 16);
            Put(main, LabMaterials.Reflective, Intersect(Band(torso, new(0f, 1.155f, 0f), Vector3.up, 0.014f, 0.0055f), p => -p.z + 0.02f),
                new Bounds(new(0f, 1.155f, 0.06f), new(0.45f, 0.06f, 0.20f)), 0.0075f, 1, 2);
            // Cremallera por delante, de la cintura al cuello, y un bolsillo con solapa en el pecho.
            var zipper = Intersect(p => torso(p) - 0.0045f, p => Mathf.Max(Mathf.Abs(p.x) - 0.007f, Mathf.Max(p.y - 1.47f, 1.03f - p.y), -p.z));
            var pocket = Intersect(p => torso(p) - 0.007f, p => Mathf.Max(Mathf.Max(Mathf.Abs(p.x + 0.085f) - 0.045f, Mathf.Abs(p.y - 1.245f) - 0.05f), -p.z));
            var flap = Intersect(p => torso(p) - 0.010f, p => Mathf.Max(Mathf.Max(Mathf.Abs(p.x + 0.085f) - 0.048f, Mathf.Abs(p.y - 1.30f) - 0.014f), -p.z));
            Put(main, LabMaterials.SuitDark, Union(0f, zipper, pocket, flap), new Bounds(new(0f, 1.25f, 0.10f), new(0.30f, 0.50f, 0.16f)), 0.006f, 1, 2);
            // Puños de los guantes por encima de la manga.
            Func<Vector3, float> Cuff(int s) => Band(Arm(s), Vector3.Lerp(Rest[s < 0 ? 6 : 9], Rest[s < 0 ? 7 : 10], 0.86f), Rest[s < 0 ? 7 : 10] - Rest[s < 0 ? 6 : 9], 0.028f, 0.011f);
            Put(main, LabMaterials.Glove, Union(0f, Cuff(-1), Cuff(1)), new Bounds(new(0f, 1.07f, 0f), new(1.20f, 0.20f, 0.20f)), 0.007f, 6, 7, 9, 10);
            // Lámpara frontal en el lado derecho del casco.
            var lamp = Union(0.006f,
                Limb(new(0.122f, 1.69f, 0.010f), new(0.122f, 1.69f, 0.085f), 0.021f, 0.023f),
                RoundBox(new(0.112f, 1.69f, 0.03f), new(0.02f, 0.03f, 0.05f), 0.006f));
            Put(main, LabMaterials.MetalDark, lamp, new Bounds(new(0.12f, 1.69f, 0.05f), new(0.08f, 0.08f, 0.14f)), 0.005f, 4);
            Put(main, LabMaterials.Chrome, Ellipsoid(new(0.122f, 1.69f, 0.088f), new(0.017f, 0.017f, 0.006f)), new Bounds(new(0.122f, 1.69f, 0.088f), new(0.05f, 0.05f, 0.03f)), 0.004f, 4);

            // ---- Color del jugador: brazaletes, casco y pecho ----
            Func<Vector3, float> Armband(int s) => Band(Arm(s), Vector3.Lerp(Rest[s < 0 ? 5 : 8], Rest[s < 0 ? 6 : 9], 0.45f), Rest[s < 0 ? 6 : 9] - Rest[s < 0 ? 5 : 8], 0.032f, 0.006f);
            Put(color, LabMaterials.Accent, Union(0f, Armband(-1), Armband(1)), new Bounds(new(0f, 1.34f, -0.01f), new(0.86f, 0.32f, 0.22f)), 0.009f, 5, 8);
            var crest = Intersect(p => shell(p) - 0.006f, p => Mathf.Max(Mathf.Abs(p.x) - 0.018f, 1.70f - p.y));
            Put(color, LabMaterials.Accent, crest, new Bounds(new(0f, 1.74f, 0f), new(0.08f, 0.16f, 0.34f)), 0.0075f, 4);
            Put(color, LabMaterials.Accent, RoundBox(new(0f, 1.36f, -0.252f), new(0.10f, 0.14f, 0.02f), 0.008f), new Bounds(new(0f, 1.36f, -0.25f), new(0.14f, 0.18f, 0.05f)), 0.007f, 2);
        }

        private static Func<Vector3, float> Intersect(Func<Vector3, float> a, Func<Vector3, float> b) => p => Mathf.Max(a(p), b(p));

        private static Func<Vector3, float> Arm(int s)
        {
            Vector3 a = Rest[s < 0 ? 5 : 8], b = Rest[s < 0 ? 6 : 9], c = Rest[s < 0 ? 7 : 10];
            float r = Female ? 0.82f : 1f;
            return Union(0.035f, Limb(a, b, 0.071f * r, 0.056f * r), Limb(b, c, 0.058f * r, 0.050f * r));
        }

        private static Func<Vector3, float> Leg(int s)
        {
            Vector3 a = Rest[s < 0 ? 11 : 14], b = Rest[s < 0 ? 12 : 15], c = Rest[s < 0 ? 13 : 16];
            return Female
                ? Union(0.045f, Limb(a, b, 0.098f, 0.062f), Limb(b, c + new Vector3(0f, 0.12f, 0f), 0.064f, 0.046f)) // muslo lleno, rodilla y tobillo finos
                : Union(0.04f, Limb(a, b, 0.090f, 0.072f), Limb(b, c + new Vector3(0f, 0.12f, 0f), 0.073f, 0.060f));
        }

        /// <summary>Caña del guante, de la manga a la muñeca.</summary>
        private static Func<Vector3, float> FistCuff(int s)
        {
            Vector3 wrist = Rest[s < 0 ? 7 : 10], elbow = Rest[s < 0 ? 6 : 9];
            Vector3 down = (wrist - elbow).normalized;
            return Limb(wrist - down * 0.055f, wrist + down * 0.005f, 0.058f, 0.046f);
        }

        /// <summary>Guante cerrado en puño alrededor de un mango.</summary>
        private static Func<Vector3, float> Fist(int s)
        {
            Vector3 wrist = Rest[s < 0 ? 7 : 10], elbow = Rest[s < 0 ? 6 : 9];
            Vector3 down = (wrist - elbow).normalized;
            Vector3 side = Vector3.Cross(Vector3.forward, down).normalized * s; // hacia fuera de la palma
            Vector3 front = Vector3.Cross(down, side).normalized * s;
            if (front.z < 0f) front = -front;
            var shapes = new List<Func<Vector3, float>>
            {
                Limb(wrist - down * 0.005f, wrist + down * 0.03f, 0.045f, 0.040f),
                Ellipsoid(wrist + down * 0.065f, new Vector3(0.036f, 0.050f, 0.046f)),
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 knuckle = wrist + down * (0.102f - Mathf.Abs(i - 1.2f) * 0.004f) + front * (0.034f - i * 0.023f) + side * 0.010f;
                Vector3 mid = knuckle + down * 0.016f - side * 0.030f;
                shapes.Add(Limb(knuckle, mid, 0.0135f, 0.0125f));
                shapes.Add(Limb(mid, mid - down * 0.032f - side * 0.010f, 0.0125f, 0.0115f));
            }
            shapes.Add(Limb(wrist + down * 0.035f + front * 0.036f, wrist + down * 0.075f + front * 0.050f - side * 0.018f, 0.016f, 0.013f));
            return Union(0.010f, shapes.ToArray());
        }

        /// <summary>Guante y antebrazo derechos en primera persona, con el mango de la linterna en el origen (+Z = delante).</summary>
        public static GameObject BuildFirstPersonArm(Transform parent)
        {
            var container = AssetDatabase.LoadMainAssetAtPath(MeshPath);
            var skin = new SculptedSkin(Rest, End);
            Vector3 wrist = new(0.030f, -0.052f, -0.085f), elbow = new(0.10f, -0.25f, -0.36f);
            Vector3 fore = (wrist - elbow).normalized;
            var hand = new List<Func<Vector3, float>>
            {
                Limb(wrist - fore * 0.06f, wrist, 0.055f, 0.042f),
                Ellipsoid(new(0.026f, -0.026f, -0.030f), new(0.034f, 0.036f, 0.052f)),
                Limb(new(0.020f, 0.010f, -0.058f), new(-0.010f, 0.034f, -0.012f), 0.017f, 0.0135f), // pulgar
            };
            for (int i = 0; i < 4; i++)
            {
                float z = 0.018f - i * 0.024f;
                hand.Add(Limb(new(0.034f, -0.020f, z), new(0.010f, -0.040f, z + 0.004f), 0.0145f, 0.0135f));
                hand.Add(Limb(new(0.010f, -0.040f, z + 0.004f), new(-0.030f, -0.022f, z + 0.004f), 0.0135f, 0.012f));
                hand.Add(Limb(new(-0.030f, -0.022f, z + 0.004f), new(-0.034f, 0.006f, z + 0.002f), 0.012f, 0.011f));
            }
            skin.Add(LabMaterials.Glove, Union(0.008f, hand.ToArray()), new Bounds(new(0.02f, -0.05f, -0.06f), new(0.20f, 0.24f, 0.26f)), 0.0055f, 0);
            var sleeve = Wrinkled(Limb(elbow, wrist - fore * 0.045f, 0.075f, 0.058f), 0.004f, _ => 1f);
            skin.Add(LabMaterials.Suit, sleeve, new Bounds((wrist + elbow) * 0.5f, new(0.30f, 0.40f, 0.46f)), 0.009f, 0);

            var go = new GameObject("FirstPersonArm");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = skin.ToMesh("FirstPersonArm", container, skinned: false);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = skin.Materials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
