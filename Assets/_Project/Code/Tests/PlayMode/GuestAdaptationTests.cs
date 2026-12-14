using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Prueba reproducible en escena real (Lab_01) del Huésped persiguiendo a un jugador que da vueltas
    /// repetidas alrededor de una mesa central del Laboratorio con oclusiones parciales y NavMesh real.
    /// </summary>
    public class GuestAdaptationTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "huesped";

        // Isla central oeste del Laboratorio (Zona C): bancos dobles en (-12.6, 0, -0.4) y (-12.6, 0, 0.36) con monitor/cristalería encima.
        private static readonly Vector3 TableCenter = new(-12.6f, 0f, 0.0f);

        private static readonly Vector3[] RawLoopCorners =
        {
            new(-10.1f, 0f, -2.3f), // sureste
            new(-10.1f, 0f,  2.3f), // noreste
            new(-15.3f, 0f,  2.3f), // noroeste
            new(-15.3f, 0f, -2.3f), // suroeste
        };

        private CreatureAgent SpawnGuest(Vector3 at, float yaw)
        {
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(at, 23);
            agent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return agent;
        }

        private static Vector3 SampleWalkable(Vector3 point) =>
            NavMesh.SamplePosition(point, out var hit, 2f, NavMesh.AllAreas) ? hit.position : point;

        private static Vector3 EvaluatePerimeter(Vector3[] corners, float t01)
        {
            t01 = Mathf.Repeat(t01, 1f);
            float scaled = t01 * corners.Length;
            int idx = Mathf.FloorToInt(scaled) % corners.Length;
            int next = (idx + 1) % corners.Length;
            float frac = scaled - Mathf.Floor(scaled);
            return Vector3.Lerp(corners[idx], corners[next], frac);
        }

        [UnityTest]
        public IEnumerator GuestAdaptsAndReversesAroundRealLabTableWithPartialOcclusion()
        {
            yield return WaitGrounded();
            CreatureAgent.LogAdaptationDebug = true;
            // Mampara temporal sobre la mesa central (solo en la prueba, sin tocar Lab_01) para forzar cortes reales de línea de visión.
            var tableOccluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tableOccluder.name = "Test_TableVisionOccluder";
            tableOccluder.transform.position = TableCenter + new Vector3(0f, 1.15f, 0f);
            tableOccluder.transform.localScale = new Vector3(2.4f, 1.9f, 1.1f);
            try
            {
                var corners = new Vector3[RawLoopCorners.Length];
                for (int i = 0; i < RawLoopCorners.Length; i++)
                    corners[i] = SampleWalkable(RawLoopCorners[i]);

                // Inicia al jugador en la esquina sureste y al Huésped en el pasillo sur mirando hacia la mesa.
                Vector3 startPlayer = corners[0];
                Vector3 startGuest = SampleWalkable(new Vector3(-13.8f, 0f, -2.5f));
                yield return TeleportLocal(startPlayer + Vector3.up * 0.05f);
                var agent = SpawnGuest(startGuest, 85f);
                Assert.IsInstanceOf<GuestDefinition>(agent.Definition);

                // Espera a que el Huésped vea al jugador y entre en persecución real.
                float chaseWaitEnd = Time.time + 8f;
                while (agent.State != CreatureState.Chase && Time.time < chaseWaitEnd)
                    yield return null;
                Assert.AreEqual(CreatureState.Chase, agent.State, $"El Huésped debe entrar en persecución (estado={agent.State}, razón={agent.Brain.Reason})");

                // El jugador da vueltas continuas en sentido antihorario (+1) alrededor de la mesa real durante hasta 28s,
                // manteniéndose siempre ligeramente por delante para evitar morir antes de probar la adaptación.
                float progress = 0f;
                const float lapsPerSecond = 0.24f; // ~4.2s por vuelta (~19m de perímetro -> ~4.5 m/s)
                float runEnd = Time.time + 28f;

                int loopsWhenInterceptStarted = -1;
                bool interceptTriggered = false;
                bool navAccepted = false;
                bool distinctGoalObserved = false;
                bool angularReversalObserved = false;
                int partialOcclusionFrames = 0;
                float interceptStartTime = -1f;
                float guestAngleAtInterceptStart = 0f;
                float maxReverseAngularDelta = 0f;

                var cc = player.GetComponent<CharacterController>();
                while (Time.time < runEnd)
                {
                    float dt = Time.deltaTime;
                    progress += lapsPerSecond * dt;

                    Vector3 desiredPos = EvaluatePerimeter(corners, progress);
                    Vector3 agentFlat = new(agent.transform.position.x, 0f, agent.transform.position.z);
                    Vector3 desiredFlat = new(desiredPos.x, 0f, desiredPos.z);

                    // Si el Huésped casi alcanza al jugador al cortar el paso, deja de moverlo o avánzalo un paso solo si aún no cortó.
                    if (!interceptTriggered && Vector3.Distance(agentFlat, desiredFlat) < 2.2f)
                    {
                        progress += 0.06f;
                        desiredPos = EvaluatePerimeter(corners, progress);
                    }

                    // Mueve físicamente al jugador por el circuito alrededor de la mesa.
                    if (cc != null) cc.enabled = false;
                    player.transform.position = desiredPos + Vector3.up * 0.05f;
                    if (cc != null) cc.enabled = true;

                    if (!agent.LastPercepts.SeesPrey) partialOcclusionFrames++;

                    var status = agent.AdaptationStatus;
                    if (!interceptTriggered && status.InterceptActivations > 0)
                    {
                        interceptTriggered = true;
                        loopsWhenInterceptStarted = status.ObservedLoops;
                        interceptStartTime = Time.time;
                        Vector3 relStart = agent.transform.position - TableCenter;
                        guestAngleAtInterceptStart = Mathf.Atan2(relStart.z, relStart.x) * Mathf.Rad2Deg;
                    }

                    if (interceptTriggered)
                    {
                        if (status.NavAcceptedIntercept) navAccepted = true;
                        if (status.IsIntercepting && Vector3.Distance(status.InterceptGoal, player.transform.position) > 2.0f)
                            distinctGoalObserved = true;

                        // Comprueba si el Huésped realmente se mueve en sentido inverso (horario / negativo) alrededor de la mesa.
                        Vector3 relNow = agent.transform.position - TableCenter;
                        float angleNow = Mathf.Atan2(relNow.z, relNow.x) * Mathf.Rad2Deg;
                        float signedDelta = Mathf.DeltaAngle(guestAngleAtInterceptStart, angleNow);
                        if (signedDelta < maxReverseAngularDelta)
                            maxReverseAngularDelta = signedDelta;
                        if (maxReverseAngularDelta <= -20f)
                            angularReversalObserved = true;

                        if (navAccepted && distinctGoalObserved && angularReversalObserved && Time.time - interceptStartTime >= 1.2f)
                            break;
                    }

                    yield return null;
                }

                var finalStatus = agent.AdaptationStatus;
                Debug.Log($"[GuestAdaptationPlayMode] VueltasAlCortar={loopsWhenInterceptStarted} TotalVueltas={finalStatus.ObservedLoops} Conf={finalStatus.LoopConfidence:0.00} NavAceptado={navAccepted} DestinoDistinto={distinctGoalObserved} GiroInverso={maxReverseAngularDelta:0.0}° Oclusiones={partialOcclusionFrames} UltimoEvento={finalStatus.LastEvent}");

                Assert.IsTrue(interceptTriggered, $"El Huésped debe activar un corte alrededor de la mesa (vueltas={finalStatus.ObservedLoops}, conf={finalStatus.LoopConfidence:0.00}, estado={agent.State})");
                Assert.Greater(partialOcclusionFrames, 5, $"La mesa debe cortar parcialmente la línea de visión durante la persecución (oclusiones={partialOcclusionFrames})");
                Assert.GreaterOrEqual(loopsWhenInterceptStarted, 2, "No debe adaptarse con una sola vuelta ambigua");
                Assert.IsTrue(navAccepted, "NavMesh debe aceptar el destino de corte con PathComplete");
                Assert.IsTrue(distinctGoalObserved, "El destino de navegación debe ser distinto de la posición inmediata del jugador");
                Assert.IsTrue(angularReversalObserved, $"El Huésped debe invertir realmente su giro alrededor de la mesa (delta={maxReverseAngularDelta:0.0}°)");
            }
            finally
            {
                if (tableOccluder != null) Object.Destroy(tableOccluder);
                CreatureAgent.LogAdaptationDebug = false;
            }
        }

        [UnityTest]
        public IEnumerator GuestDoesNotLearnUnseenLoopAndResetsBetweenSpawns()
        {
            yield return WaitGrounded();
            var corners = new Vector3[RawLoopCorners.Length];
            for (int i = 0; i < RawLoopCorners.Length; i++)
                corners[i] = SampleWalkable(RawLoopCorners[i]);

            // El Huésped está lejos en Seguridad sin ver el Laboratorio.
            var agent = SpawnGuest(SampleWalkable(new Vector3(0f, 0f, -18f)), 180f);
            var cc = player.GetComponent<CharacterController>();

            float end = Time.time + 5f;
            float progress = 0f;
            while (Time.time < end)
            {
                progress += 0.45f * Time.deltaTime;
                Vector3 pos = EvaluatePerimeter(corners, progress);
                if (cc != null) cc.enabled = false;
                player.transform.position = pos + Vector3.up * 0.05f;
                if (cc != null) cc.enabled = true;
                yield return null;
            }

            Assert.Zero(agent.AdaptationStatus.ObservedLoops, "Un circuito no visto nunca debe contar como aprendizaje");
            Assert.Zero(agent.AdaptationStatus.LoopConfidence);

            // Nuevo spawn (nueva partida) empieza siempre sin memoria previa.
            var freshAgent = SpawnGuest(SampleWalkable(new Vector3(0f, 0f, -17f)), 0f);
            yield return Frames(3);
            Assert.Zero(freshAgent.AdaptationStatus.ObservedLoops);
            Assert.Zero(freshAgent.AdaptationStatus.LoopConfidence);
        }
    }
}
