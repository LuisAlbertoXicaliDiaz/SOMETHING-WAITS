using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Escena de la prueba técnica de escalada (ADR-0008), separada del juego: una sala con suelo, paredes, techo
    /// y un conducto alto. Usa el cuerpo del Rastreador solo como maniquí; el Trepador no es de esta fase.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string ClimbScenePath = SceneFolder + "/Prueba_Escalada.unity";

        [MenuItem("SOMETHING WAITS/Abrir prueba de escalada", priority = 1)]
        private static void OpenClimb()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ClimbScenePath);
        }

        private static void BuildClimbScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            labMeshes = MeshContainer("Assets/_Project/Art/Models/ClimbRoom.asset");
            SetupLabAtmosphere();
            labStatic = new GameObject("Sala").transform;

            // Sala x -5…5, z -4…4, altura 3.2. Conducto alto en la pared norte: x 1.4…2.6, y 2.0…3.2, hasta z 8.
            var m = new PropMesh();
            Slab(m, -5f, 5f, -4f, 4f, M.FloorConcrete, M.WallConcrete);
            Wall(m, true, -4f, -5f, 5f, M.WallConcrete, M.WallConcrete);
            Wall(m, false, -5f, -4f, 4f, M.WallConcrete, M.WallConcrete);
            Wall(m, false, 5f, -4f, 4f, M.WallConcrete, M.WallConcrete);
            m.Solid(M.WallConcrete, new Vector3(-1.8f, 1.6f, 4f), new Vector3(6.4f, 3.2f, 0.3f), 0f);
            m.Solid(M.WallConcrete, new Vector3(3.8f, 1.6f, 4f), new Vector3(2.4f, 3.2f, 0.3f), 0f);
            m.Solid(M.WallConcrete, new Vector3(2.0f, 0.85f, 4f), new Vector3(1.2f, 1.7f, 0.3f), 0f);
            m.Solid(M.MetalBare, new Vector3(2.0f, 1.64f, 6.1f), new Vector3(1.4f, 0.12f, 4.1f), 0.01f);
            m.Solid(M.MetalBare, new Vector3(2.0f, 3.26f, 6.1f), new Vector3(1.4f, 0.12f, 4.1f), 0.01f);
            m.Solid(M.MetalBare, new Vector3(1.34f, 2.45f, 6.1f), new Vector3(0.12f, 1.6f, 4.1f), 0.01f);
            m.Solid(M.MetalBare, new Vector3(2.66f, 2.45f, 6.1f), new Vector3(0.12f, 1.6f, 4.1f), 0.01f);
            m.Solid(M.MetalBare, new Vector3(2.0f, 2.45f, 8.1f), new Vector3(1.4f, 1.6f, 0.12f), 0.01f);
            P.Crate(m.At(new Vector3(-3.9f, 0f, -3.0f), 12f), 1.0f);
            m.At(Vector3.zero);
            m.Build("Sala", labStatic, labMeshes);
            var cold = new Color(0.85f, 0.93f, 1f);
            CeilingLamp("Luz_1", new Vector3(-2.6f, WallHeight, 1.8f), 90f, null, cold, 8f, shadows: true);
            CeilingLamp("Luz_2", new Vector3(2.8f, WallHeight, -2.6f), 90f, null, cold, 8f, shadows: true);
            PointGlow("Brillo_Conducto", new Vector3(2f, 2.7f, 7.4f), new Color(1f, 0.5f, 0.3f), 1.4f, 4f);

            // Sala técnica: luz pareja para ver bien techo y paredes.
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = new Color(0.20f, 0.22f, 0.25f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.25f, 0.27f);
            foreach (float x in new[] { -2.6f, 0.6f, 3.4f }) PointLight(labStatic, new Vector3(x, 1.3f, -1.2f), cold, 1.6f, 7f);

            // Red de Escalada: nodo, normal y si ancla al suelo.
            var up = Vector3.up;
            var points = new (Vector3 p, Vector3 n, bool anchor)[]
            {
                (new(-3.4f, 0f, 1.4f), up, true), (new(0f, 0f, 0f), up, true), (new(3.6f, 0f, 1.0f), up, true),           // 0-2 suelo
                (new(-4.85f, 0.9f, 1.4f), Vector3.right, false), (new(-4.85f, 2.4f, 1.0f), Vector3.right, false),          // 3-4 pared oeste
                (new(-4.0f, 3.2f, 1.0f), Vector3.down, false), (new(-1.2f, 3.2f, 0.2f), Vector3.down, false), (new(1.9f, 3.2f, 0.2f), Vector3.down, false), (new(4.0f, 3.2f, -0.8f), Vector3.down, false), // 5-8 techo
                (new(4.85f, 2.4f, -0.8f), Vector3.left, false), (new(4.85f, 0.9f, 0.4f), Vector3.left, false),             // 9-10 pared este
                (new(2.0f, 3.2f, 3.0f), Vector3.down, false), (new(2.0f, 3.2f, 5.0f), Vector3.down, false), (new(2.0f, 3.2f, 7.0f), Vector3.down, false), // 11-13 techo y conducto
                (new(-1.8f, 2.3f, 3.85f), Vector3.back, false), (new(-1.8f, 0.9f, 3.85f), Vector3.back, false), (new(-1.8f, 0f, 2.8f), up, true), (new(-1.6f, 3.2f, 2.8f), Vector3.down, false), // 14-17 pared norte
            };
            var links = new (int, int)[] { (0, 1), (1, 2), (0, 16), (1, 16), (0, 3), (3, 4), (4, 5), (5, 6), (6, 7), (7, 8), (8, 9), (9, 10), (10, 2), (7, 11), (11, 12), (12, 13), (16, 15), (15, 14), (14, 17), (17, 6), (17, 11) };
            var net = new GameObject("RedDeEscalada").AddComponent<ClimbNetwork>();
            var nodes = new Transform[points.Length];
            var anchors = new bool[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                nodes[i] = new GameObject($"Nodo_{i:00}").transform;
                nodes[i].SetParent(net.transform, false);
                nodes[i].SetPositionAndRotation(points[i].p, Quaternion.FromToRotation(up, points[i].n));
                anchors[i] = points[i].anchor;
            }
            net.Configure(nodes, anchors, System.Array.ConvertAll(links, l => new ClimbNetwork.Edge { A = l.Item1, B = l.Item2 }));
            foreach (string problem in net.Graph.Validate()) Debug.LogError($"[PrototypeAssetBuilder] Red de Escalada: {problem}");
            EditorUtility.SetDirty(net);

            var body = new GameObject("Maniqui_Escalador");
            body.AddComponent<NetworkObject>();
            var agent = body.AddComponent<ClimbAgent>();
            SetRef(agent, "network", net);
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>(TrackerPrefabPath).transform.Find("Model");
            var model = Object.Instantiate(visual.gameObject, body.transform, false);
            model.name = "Model";
            var bones = new List<Object>();
            foreach (TrackerBone b in System.Enum.GetValues(typeof(TrackerBone)))
                foreach (var t in model.GetComponentsInChildren<Transform>()) if (t.name == b.ToString()) bones.Add(t);
            var animator = body.AddComponent<TrackerAnimator>();
            SetRef(animator, "root", body.transform);
            SetArray(animator, "bones", bones.ToArray());

            BuildLabSession(playerPrefab);
            GameObject.Find("SpawnPoints").transform.position = new Vector3(0f, 0f, 27.2f); // deja a los jugadores al sur de la sala
            GameObject.Find("OverviewCamera").transform.SetPositionAndRotation(new Vector3(4.4f, 1.7f, -3.4f), Quaternion.Euler(-8f, -50f, 0f));

            EditorSceneManager.SaveScene(scene, ClimbScenePath);
            AssignInSceneNetworkIds(scene);
            EditorSceneManager.SaveScene(scene, ClimbScenePath);
            AddSceneToBuildSettings(ClimbScenePath, first: false);
        }
    }
}
