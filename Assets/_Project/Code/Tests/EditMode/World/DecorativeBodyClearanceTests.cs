using System.Linq;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public sealed class DecorativeBodyClearanceTests
    {
        private const string LabScenePath = "Assets/_Project/Scenes/Lab_01.unity";
        private const string BodyZonesPath = "Assets/_Project/Data/World/LabBodyZones.asset";

        [Test]
        public void ReservedFootprint_DetectsOverlapAndRespectsFloors()
        {
            var body = new ReservedFootprint(new Vector3(28.6f, 4f, 9.26f), new Vector2(0.44f, 0.62f), 0f, "Seated");
            Assert.IsTrue(body.Overlaps(new Vector3(28.3f, 4f, 9.5f), new Vector2(0.43f, 0.26f), 180f),
                "Debe detectar solape entre el escáner antiguo y el cadáver sentado.");
            Assert.IsFalse(body.Overlaps(new Vector3(28.3f, 0f, 9.5f), new Vector2(0.43f, 0.26f), 180f),
                "Cuerpos en otra planta no deben bloquear muebles.");
            Assert.IsFalse(body.Overlaps(new Vector3(26.5f, 4f, 9.5f), new Vector2(0.43f, 0.26f), 180f),
                "Un mueble separado >1 m no debe solapar.");
        }

        [Test]
        public void ReservedFootprint_HandlesRotatedBodies()
        {
            // Cadáver contra pared este (yaw 90): centro (29.26, 4, 7.75), X en [28.64, 29.88], Z en [7.31, 8.19]
            var body = new ReservedFootprint(new Vector3(29.26f, 4f, 7.75f), new Vector2(0.44f, 0.62f), 90f, "Seated");
            Assert.IsTrue(body.Overlaps(new Vector3(29.0f, 4f, 7.8f), new Vector2(0.3f, 0.3f), 0f));
            Assert.IsFalse(body.Overlaps(new Vector3(28.35f, 4f, 9.58f), new Vector2(0.43f, 0.26f), 180f));
            float dist = ReservedFootprint.EdgeDistance2D(
                new Vector2(29.26f, 7.75f), new Vector2(0.44f, 0.62f), 90f,
                new Vector2(28.35f, 9.58f), new Vector2(0.43f, 0.26f), 180f);
            Assert.GreaterOrEqual(dist, 1.0f, $"Separación esperada >= 1 m, actual: {dist:0.00} m");
        }

        [Test]
        public void LabScene_NoFurnitureOrScannerInvadesDecorativeBodies()
        {
            var zones = AssetDatabase.LoadAssetAtPath<DecorativeBodyZones>(BodyZonesPath);
            Assert.IsNotNull(zones, $"Falta {BodyZonesPath}: regenera con BuildLabOnly.");
            Assert.GreaterOrEqual(zones.Bodies.Count, 12, "Deben estar registrados todos los cuerpos H.Seated y H.Sprawled.");

            var scene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "No se pudo abrir Lab_01.unity");

            var containers = Object.FindObjectsByType<NetworkContainer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(containers.Length, 35, "Se esperaban los contenedores del laboratorio.");
            foreach (var c in containers)
            {
                var half = BoxHalfXZ(c.gameObject, new Vector2(0.45f, 0.35f));
                float yaw = c.transform.eulerAngles.y;
                Vector3 pos = c.transform.position;
                Assert.IsFalse(
                    ReservedFootprint.OverlapsAny(zones.Bodies, pos, half, yaw, margin: 0.05f),
                    $"El contenedor {c.name} en {pos} invade un cuerpo del decorado.");
            }

            var scanner = Object.FindFirstObjectByType<NetworkScanner>(FindObjectsInactive.Include);
            Assert.IsNotNull(scanner, "Falta el escáner de muestras en Lab_01.");
            var scannerHalf = new Vector2(0.43f, 0.26f);
            float scannerYaw = scanner.transform.eulerAngles.y;
            Vector3 scannerPos = scanner.transform.position;

            Assert.IsFalse(
                ReservedFootprint.OverlapsAny(zones.Bodies, scannerPos, scannerHalf, scannerYaw, margin: 0.2f),
                $"El escáner {scanner.name} en {scannerPos} invade un cuerpo del decorado.");

            // Espacio de pie delante del escáner
            Vector3 front = scannerPos + scanner.transform.forward * (scannerHalf.y + 0.5f);
            Assert.IsFalse(
                ReservedFootprint.OverlapsAny(zones.Bodies, front, new Vector2(scannerHalf.x + 0.05f, 0.45f), scannerYaw, margin: 0.02f),
                "El hueco para usar el escáner de pie invade un cuerpo del decorado.");

            // El cadáver de Dirección debe estar en la sala (x 22..30, z 3..10, y ~4) y separado >= 1 m del escáner
            var directorBodies = zones.Bodies
                .Where(b => Mathf.Abs(b.Center.y - 4f) < 0.5f && b.Center.x >= 22f && b.Center.x <= 30f && b.Center.z >= 3f && b.Center.z <= 10f)
                .ToList();
            Assert.AreEqual(1, directorBodies.Count, "Debe haber exactamente un cuerpo del decorado en Dirección.");
            float edgeDist = ReservedFootprint.EdgeDistance2D(
                new Vector2(directorBodies[0].Center.x, directorBodies[0].Center.z), directorBodies[0].HalfSize, directorBodies[0].Yaw,
                new Vector2(scannerPos.x, scannerPos.z), scannerHalf, scannerYaw);
            Assert.GreaterOrEqual(edgeDist, 1.0f,
                $"Cadáver y escáner en Dirección deben estar separados al menos 1 m (actual {edgeDist:0.00} m).");
        }

        private static Vector2 BoxHalfXZ(GameObject go, Vector2 fallback)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return fallback;
            var inv = go.transform.worldToLocalMatrix;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (var r in renderers)
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? b.min.x : b.max.x,
                        (i & 2) == 0 ? b.min.y : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z);
                    var lp = inv.MultiplyPoint3x4(corner);
                    min = Vector3.Min(min, lp);
                    max = Vector3.Max(max, lp);
                }
            }
            var ext = (max - min) * 0.5f;
            return new Vector2(Mathf.Max(0.15f, ext.x), Mathf.Max(0.15f, ext.z));
        }
    }
}
