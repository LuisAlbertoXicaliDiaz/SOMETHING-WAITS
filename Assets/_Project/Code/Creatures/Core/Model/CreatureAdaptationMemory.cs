using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Memoria de adaptación local de una criatura durante la partida actual (C# puro y determinista).
    /// Consume únicamente <see cref="Percepts"/> reales: nunca lee estado global, interfaz, pings ni voz.
    /// Tolera interrupciones breves de visión por obstáculos (como una mesa) sin inventar posiciones ocultas,
    /// y calcula puntos de corte reales sobre muestras caminables observadas para forzar un cambio de lado en NavMesh.
    /// Se crea vacía con cada cerebro y puede reiniciarse con <see cref="Reset"/> (D-10: cero persistencia entre partidas).
    /// </summary>
    public sealed class CreatureAdaptationMemory
    {
        private readonly struct TraceSample
        {
            public readonly Vector3 Position;
            public readonly float Time;

            public TraceSample(Vector3 position, float time)
            {
                Position = position;
                Time = time;
            }
        }

        private struct HideoutRecord
        {
            public float Suspicion;
            public float LastEvidenceTime;
            public float CooldownUntil;
        }

        private readonly AdaptationSettings settings;
        private readonly IReadOnlyList<Vector3> hideouts;
        private readonly List<TraceSample> observedTrace = new();
        private readonly List<Vector3> loopWalkablePoints = new();
        private readonly HideoutRecord[] hideoutRecords;

        private float clock;
        private bool wasSeeingPrey;
        private float unseenGapSeconds;
        private bool hasLastKnown;
        private Vector3 lastKnownPosition;
        private Vector3 observedVelocity;
        private float lastSeenClock = float.NegativeInfinity;

        private Vector3 loopCenter;
        private float loopRadius;
        private float loopWinding; // +1 CCW, -1 CW en plano XZ
        private float loopConfidence;
        private int observedLoopCount;
        private float lastLoopDetectedAt = float.NegativeInfinity;

        private float interceptActiveUntil = float.NegativeInfinity;
        private float interceptCooldownUntil = float.NegativeInfinity;
        private Vector3 activeInterceptGoal;
        private float reverseMotionSeconds;

        private bool navAcceptedIntercept;
        private int interceptActivations;
        private int interceptNavRejections;
        private string lastEvent = "inicio";

        private bool hasRecentClue;
        private Vector3 recentCluePosition;
        private float recentClueTime = float.NegativeInfinity;

        public CreatureAdaptationMemory(AdaptationSettings settings, CreatureHabitat habitat)
        {
            this.settings = Sanitize(settings);
            hideouts = habitat != null ? habitat.Hideouts : Array.Empty<Vector3>();
            hideoutRecords = new HideoutRecord[hideouts.Count];
            Reset();
        }

        public AdaptationSettings Settings => settings;
        public float Clock => clock;
        public float LoopConfidence => loopConfidence;
        public int ObservedLoopCount => observedLoopCount;
        public Vector3 LoopCenter => loopCenter;
        public float LoopRadius => loopRadius;
        public float LoopWinding => loopWinding;
        public bool IsIntercepting => clock < interceptActiveUntil;
        public Vector3 ActiveInterceptGoal => activeInterceptGoal;
        public bool NavAcceptedIntercept => navAcceptedIntercept;
        public int InterceptActivations => interceptActivations;
        public int InterceptNavRejections => interceptNavRejections;
        public string LastEvent => lastEvent;

        public bool HasLastKnown => hasLastKnown && (clock - lastSeenClock) <= settings.LastKnownMemorySeconds;
        public Vector3 LastKnownPosition => lastKnownPosition;
        public Vector3 ObservedVelocity => HasLastKnown ? observedVelocity : Vector3.zero;
        public bool HasRecentClue => hasRecentClue && (clock - recentClueTime) <= settings.LastKnownMemorySeconds;
        public Vector3 RecentCluePosition => recentCluePosition;

        public AdaptationTelemetry GetTelemetry() => new(
            observedLoopCount,
            loopConfidence,
            IsIntercepting,
            activeInterceptGoal,
            navAcceptedIntercept,
            interceptActivations,
            interceptNavRejections,
            lastEvent);

        /// <summary>Borra por completo la memoria aprendida (inicio de nueva partida, D-10).</summary>
        public void Reset()
        {
            clock = 0f;
            wasSeeingPrey = false;
            unseenGapSeconds = 0f;
            hasLastKnown = false;
            lastKnownPosition = default;
            observedVelocity = Vector3.zero;
            lastSeenClock = float.NegativeInfinity;

            observedTrace.Clear();
            loopWalkablePoints.Clear();
            loopCenter = default;
            loopRadius = 0f;
            loopWinding = 0f;
            loopConfidence = 0f;
            observedLoopCount = 0;
            lastLoopDetectedAt = float.NegativeInfinity;

            interceptActiveUntil = float.NegativeInfinity;
            interceptCooldownUntil = float.NegativeInfinity;
            activeInterceptGoal = default;
            reverseMotionSeconds = 0f;

            navAcceptedIntercept = false;
            interceptActivations = 0;
            interceptNavRejections = 0;
            lastEvent = "reinicio";

            hasRecentClue = false;
            recentCluePosition = default;
            recentClueTime = float.NegativeInfinity;

            for (int i = 0; i < hideoutRecords.Length; i++)
            {
                hideoutRecords[i] = new HideoutRecord
                {
                    Suspicion = 0f,
                    LastEvidenceTime = float.NegativeInfinity,
                    CooldownUntil = float.NegativeInfinity,
                };
            }
        }

        /// <summary>Actualiza evidencia, circuitos observados y decaimiento únicamente a partir de percepciones reales.</summary>
        public void Observe(float dt, in Percepts p)
        {
            if (dt <= 0f) return;
            clock += dt;

            if (!settings.Enabled) return;

            DecayMemory(dt);

            if (p.SeesPrey)
            {
                ObserveSeenPrey(dt, p.PreyPosition);
                wasSeeingPrey = true;
                unseenGapSeconds = 0f;
            }
            else
            {
                unseenGapSeconds += dt;
                if (wasSeeingPrey && hasLastKnown)
                    AddHideoutSuspicionNear(lastKnownPosition, settings.HideoutLostSightWeight);

                // Tolera interrupciones breves (p. ej. una mesa), pero limpia la traza si el hueco supera el margen.
                if (unseenGapSeconds > settings.BriefOcclusionGraceSeconds && observedTrace.Count > 0)
                    observedTrace.Clear();

                wasSeeingPrey = false;
                reverseMotionSeconds = 0f;
            }

            if (p.Heard)
            {
                RecordClue(p.NoisePosition);
                float loudnessFactor = Mathf.Clamp01(0.6f + p.NoiseLoudness * 0.04f);
                AddHideoutSuspicionNear(p.NoisePosition, settings.HideoutNoiseWeight * loudnessFactor);
            }

            if (p.SmellsTrail)
            {
                RecordClue(p.TrailPosition);
                AddHideoutSuspicionNear(p.TrailPosition, settings.HideoutTrailWeight);
            }

            if (p.HiddenShowsLight)
            {
                Vector3 lightAnchor = p.SmellsHidden ? p.Self : (hasLastKnown ? lastKnownPosition : p.Self);
                AddHideoutSuspicionNear(lightAnchor, settings.HideoutLightWeight);
            }
        }

        /// <summary>
        /// Evalúa si activar o mantener un corte de circuito cuando la presa está a la vista.
        /// Usa muestras reales del circuito en sentido opuesto (-loopWinding) desde la posición de la criatura
        /// para que NavMesh gire realmente hacia el otro lado del obstáculo.
        /// </summary>
        public bool TryGetInterceptGoal(Vector3 self, Vector3 preyPos, out Vector3 interceptGoal)
        {
            interceptGoal = preyPos;
            if (!settings.Enabled || loopRadius < 0.5f || loopWalkablePoints.Count == 0) return false;

            float distToPrey = FlatDistance(self, preyPos);
            if (distToPrey <= settings.LoopInterceptMinDistance)
            {
                if (IsIntercepting) EndIntercept("presa al alcance");
                return false;
            }

            float preyFromCenter = FlatDistance(preyPos, loopCenter);
            if (preyFromCenter > loopRadius + 4.5f)
            {
                if (IsIntercepting)
                {
                    loopConfidence = Mathf.Max(0f, loopConfidence * 0.6f);
                    EndIntercept("presa abandonó el circuito");
                }
                return false;
            }

            // Si la presa cambió de dirección de forma sostenida, pierde la predicción para premiar el engaño.
            if (IsIntercepting && reverseMotionSeconds >= 0.45f)
            {
                loopConfidence = Mathf.Max(0f, loopConfidence * 0.45f);
                EndIntercept("presa invirtió sentido");
                return false;
            }

            if (IsIntercepting)
            {
                // Si la criatura llegó al punto de flanqueo inverso, completa la maniobra y entra en enfriamiento.
                if (FlatDistance(self, activeInterceptGoal) <= 1.25f)
                {
                    EndIntercept("flanqueo completado");
                    return false;
                }
                interceptGoal = activeInterceptGoal;
                return true;
            }

            if (loopConfidence < settings.LoopInterceptThreshold || clock < interceptCooldownUntil)
                return false;

            activeInterceptGoal = PickReverseFlankPoint(self, preyPos);
            interceptActiveUntil = clock + settings.LoopInterceptDuration;
            interceptCooldownUntil = interceptActiveUntil + settings.LoopInterceptCooldown;
            navAcceptedIntercept = false;
            interceptActivations++;
            reverseMotionSeconds = 0f;
            lastEvent = $"corte iniciado (vueltas={observedLoopCount}, conf={loopConfidence:0.00})";
            interceptGoal = activeInterceptGoal;
            return true;
        }

        /// <summary>
        /// Mantiene el destino de corte durante la ventana acotada incluso si girar hacia el otro lado de la mesa
        /// provoca perder de vista a la presa durante 1–2 segundos. Nunca lee ni adivina la posición oculta.
        /// </summary>
        public bool TryContinueIntercept(Vector3 self, out Vector3 interceptGoal)
        {
            interceptGoal = activeInterceptGoal;
            if (!settings.Enabled || !IsIntercepting) return false;

            if (FlatDistance(self, activeInterceptGoal) <= 1.25f)
            {
                EndIntercept("flanqueo alcanzado sin vista");
                return false;
            }
            return true;
        }

        /// <summary>El agente de navegación informa si NavMesh encontró camino completo hasta el destino de corte.</summary>
        public void ReportInterceptNavigation(Vector3 resolvedDestination, bool accepted)
        {
            if (!IsIntercepting) return;
            navAcceptedIntercept = accepted;
            if (accepted)
            {
                activeInterceptGoal = resolvedDestination;
                lastEvent = $"corte aceptado por NavMesh ({resolvedDestination.x:0.0},{resolvedDestination.z:0.0})";
            }
            else
            {
                interceptNavRejections++;
                EndIntercept("corte rechazado por NavMesh");
            }
        }

        /// <summary>Devuelve la sospecha actual acumulada (0–1) sobre un escondite concreto.</summary>
        public float GetHideoutSuspicion(Vector3 hideoutPos)
        {
            int idx = FindHideoutIndex(hideoutPos);
            return idx >= 0 ? hideoutRecords[idx].Suspicion : 0f;
        }

        /// <summary>Indica si existe evidencia acumulada suficiente (y sin enfriamiento) para sospechar de este escondite.</summary>
        public bool HasHideoutEvidence(Vector3 hideoutPos)
        {
            int idx = FindHideoutIndex(hideoutPos);
            if (idx < 0) return false;
            return hideoutRecords[idx].Suspicion >= settings.HideoutInspectThreshold && clock >= hideoutRecords[idx].CooldownUntil;
        }

        /// <summary>Indica si este escondite fue inspeccionado recientemente y sigue en enfriamiento.</summary>
        public bool IsHideoutOnCooldown(Vector3 hideoutPos)
        {
            int idx = FindHideoutIndex(hideoutPos);
            return idx >= 0 && clock < hideoutRecords[idx].CooldownUntil;
        }

        /// <summary>Marca un escondite como revisado: limpia su sospecha y aplica enfriamiento.</summary>
        public void MarkHideoutInspected(Vector3 hideoutPos)
        {
            int idx = FindHideoutIndex(hideoutPos);
            if (idx < 0) return;
            hideoutRecords[idx].Suspicion = 0f;
            hideoutRecords[idx].CooldownUntil = clock + settings.HideoutInspectCooldown;
        }

        /// <summary>
        /// Rellena los escondites con sospecha justificada por encima del umbral dentro del radio,
        /// respetando el mismo piso, los enfriamientos y el límite máximo por búsqueda.
        /// </summary>
        public void GetSuspiciousHideouts(Vector3 around, float maxRadius, List<Vector3> results, int maxCount)
        {
            results.Clear();
            if (!settings.Enabled || hideouts.Count == 0 || maxCount <= 0) return;

            int cap = Mathf.Min(maxCount, settings.MaxHideoutsPerSearch);
            var scored = new List<(int index, float score)>();

            for (int i = 0; i < hideouts.Count; i++)
            {
                var h = hideouts[i];
                if (Mathf.Abs(h.y - around.y) > 1.5f) continue;
                if (clock < hideoutRecords[i].CooldownUntil) continue;
                if (hideoutRecords[i].Suspicion < settings.HideoutInspectThreshold) continue;
                float dist = FlatDistance(h, around);
                if (dist > maxRadius) continue;

                float score = hideoutRecords[i].Suspicion - dist * 0.02f;
                scored.Add((i, score));
            }

            scored.Sort((a, b) => b.score.CompareTo(a.score));
            for (int i = 0; i < scored.Count && results.Count < cap; i++)
                results.Add(hideouts[scored[i].index]);
        }

        private void EndIntercept(string reason)
        {
            interceptActiveUntil = float.NegativeInfinity;
            reverseMotionSeconds = 0f;
            lastEvent = reason;
        }

        private void DecayMemory(float dt)
        {
            if (loopConfidence > 0f && !IsIntercepting)
                loopConfidence = Mathf.Max(0f, loopConfidence - settings.LoopConfidenceDecayPerSecond * dt);

            for (int i = 0; i < hideoutRecords.Length; i++)
            {
                if (hideoutRecords[i].Suspicion > 0f)
                    hideoutRecords[i].Suspicion = Mathf.Max(0f, hideoutRecords[i].Suspicion - settings.HideoutSuspicionDecayPerSecond * dt);
            }

            while (observedTrace.Count > 0 && clock - observedTrace[0].Time > settings.LoopMaxAgeSeconds)
                observedTrace.RemoveAt(0);
        }

        private void ObserveSeenPrey(float dt, Vector3 preyPos)
        {
            // Tras una interrupción breve, verifica que la nueva posición encaje razonablemente con la traza observada.
            if (unseenGapSeconds > 0f && observedTrace.Count > 0)
            {
                float jump = FlatDistance(observedTrace[observedTrace.Count - 1].Position, preyPos);
                if (unseenGapSeconds > settings.BriefOcclusionGraceSeconds || jump > settings.MaxOcclusionJumpDistance)
                {
                    observedTrace.Clear();
                    loopConfidence = Mathf.Max(0f, loopConfidence * 0.7f);
                }
            }

            if (wasSeeingPrey && hasLastKnown)
            {
                Vector3 delta = preyPos - lastKnownPosition;
                if (delta.sqrMagnitude < 9f)
                {
                    Vector3 instantVel = delta / Mathf.Max(dt, 0.01f);
                    observedVelocity = Vector3.Lerp(observedVelocity, Vector3.ClampMagnitude(instantVel, 7f), 0.35f);
                }
            }
            else
            {
                observedVelocity = Vector3.zero;
            }

            // Detecta si la presa invirtió claramente su giro durante un corte activo.
            if (IsIntercepting && loopRadius >= 0.5f && observedVelocity.sqrMagnitude > 1.0f)
            {
                Vector3 radial = preyPos - loopCenter;
                radial.y = 0f;
                if (radial.sqrMagnitude > 0.25f)
                {
                    Vector3 expectedTangent = new(-radial.z * loopWinding, 0f, radial.x * loopWinding);
                    expectedTangent.Normalize();
                    float alignment = Vector3.Dot(observedVelocity.normalized, expectedTangent);
                    reverseMotionSeconds = alignment < -0.35f ? reverseMotionSeconds + dt : Mathf.Max(0f, reverseMotionSeconds - dt * 2f);
                }
            }

            hasLastKnown = true;
            lastKnownPosition = preyPos;
            lastSeenClock = clock;

            if (observedTrace.Count == 0 || FlatDistance(observedTrace[observedTrace.Count - 1].Position, preyPos) >= settings.SampleSpacing)
            {
                observedTrace.Add(new TraceSample(preyPos, clock));
                while (observedTrace.Count > settings.MaxTraceSamples)
                    observedTrace.RemoveAt(0);
                TryDetectObservedLoop();
            }
        }

        private void TryDetectObservedLoop()
        {
            if (observedTrace.Count < 5 || clock - lastLoopDetectedAt < 1.2f) return;

            var latest = observedTrace[observedTrace.Count - 1];
            float accumulatedPerimeter = 0f;

            for (int i = observedTrace.Count - 2; i >= 0; i--)
            {
                accumulatedPerimeter += FlatDistance(observedTrace[i].Position, observedTrace[i + 1].Position);
                if (observedTrace.Count - 1 - i < 4) continue;
                if (accumulatedPerimeter < settings.LoopMinPerimeter) continue;

                float returnDist = FlatDistance(latest.Position, observedTrace[i].Position);
                if (returnDist > settings.LoopReturnRadius) continue;

                int start = i;
                int end = observedTrace.Count - 1;
                int count = end - start + 1;
                Vector3 center = Vector3.zero;
                for (int k = start; k <= end; k++) center += observedTrace[k].Position;
                center /= count;

                float avgRadius = 0f;
                float signedArea = 0f;
                for (int k = start; k < end; k++)
                {
                    Vector3 a = observedTrace[k].Position - center;
                    Vector3 b = observedTrace[k + 1].Position - center;
                    avgRadius += new Vector2(a.x, a.z).magnitude;
                    signedArea += a.x * b.z - a.z * b.x;
                }
                avgRadius /= Math.Max(1, count - 1);
                if (avgRadius < 0.7f || Mathf.Abs(signedArea) < 0.5f) continue;

                float newWinding = signedArea >= 0f ? 1f : -1f;
                // Si el nuevo bucle tiene sentido opuesto al anterior, reinicia parcialmente la confianza anterior.
                if (observedLoopCount > 0 && Mathf.Sign(newWinding) != Mathf.Sign(loopWinding))
                    loopConfidence = Mathf.Min(loopConfidence, settings.LoopConfidencePerCycle * 0.5f);

                loopCenter = center;
                loopRadius = avgRadius;
                loopWinding = newWinding;
                observedLoopCount++;
                loopConfidence = Mathf.Clamp01(loopConfidence + settings.LoopConfidencePerCycle);
                lastLoopDetectedAt = clock;
                lastEvent = $"circuito #{observedLoopCount} detectado (conf={loopConfidence:0.00}, radio={loopRadius:0.0}m)";

                // Guarda las posiciones reales caminables observadas del circuito para calcular cortes alcanzables.
                loopWalkablePoints.Clear();
                for (int k = start; k <= end; k++)
                    loopWalkablePoints.Add(observedTrace[k].Position);

                observedTrace.Clear();
                observedTrace.Add(latest);
                return;
            }
        }

        /// <summary>
        /// Elige una muestra real observada del circuito situada en sentido INVERSO (-loopWinding) respecto a la
        /// criatura (~105° hacia atrás en el bucle), de modo que el camino más corto en NavMesh rodee el obstáculo
        /// por el lado contrario y salga al encuentro de la presa.
        /// </summary>
        private Vector3 PickReverseFlankPoint(Vector3 self, Vector3 preyPos)
        {
            Vector3 selfRadial = self - loopCenter;
            selfRadial.y = 0f;
            if (selfRadial.sqrMagnitude < 0.1f)
            {
                selfRadial = preyPos - loopCenter;
                selfRadial.y = 0f;
            }

            float selfAngle = Mathf.Atan2(selfRadial.z, selfRadial.x);
            float reverseOffsetRad = -loopWinding * settings.LoopInterceptReverseDegrees * Mathf.Deg2Rad;
            float desiredAngle = selfAngle + reverseOffsetRad;

            Vector3 best = loopWalkablePoints[0];
            float bestScore = float.PositiveInfinity;

            for (int i = 0; i < loopWalkablePoints.Count; i++)
            {
                Vector3 candidate = loopWalkablePoints[i];
                // Evita elegir un punto pegado a la posición actual de la presa o a los pies de la criatura.
                float distToPrey = FlatDistance(candidate, preyPos);
                float distToSelf = FlatDistance(candidate, self);
                if (distToSelf < 1.5f) continue;

                Vector3 cr = candidate - loopCenter;
                float candAngle = Mathf.Atan2(cr.z, cr.x);
                float angleError = Mathf.Abs(Mathf.DeltaAngle(candAngle * Mathf.Rad2Deg, desiredAngle * Mathf.Rad2Deg));

                // Penaliza puntos demasiado cerca de la posición inmediata de la presa para forzar un cambio real de rumbo.
                float preyPenalty = distToPrey < 1.8f ? 90f : 0f;
                float score = angleError + preyPenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            best.y = preyPos.y;
            return best;
        }

        private void AddHideoutSuspicionNear(Vector3 stimulusPos, float weight)
        {
            if (weight <= 0f || hideouts.Count == 0) return;
            float radius = settings.HideoutEvidenceRadius;
            for (int i = 0; i < hideouts.Count; i++)
            {
                var h = hideouts[i];
                if (Mathf.Abs(h.y - stimulusPos.y) > 1.5f) continue;
                float dist = FlatDistance(h, stimulusPos);
                if (dist > radius) continue;

                float proximity = 1f - 0.4f * (dist / Mathf.Max(0.01f, radius));
                float added = weight * proximity;
                hideoutRecords[i].Suspicion = Mathf.Clamp01(hideoutRecords[i].Suspicion + added);
                hideoutRecords[i].LastEvidenceTime = clock;
                // Una señal nueva y directa junto al escondite (ruido cercano o luz filtrada) anula el enfriamiento de vacío.
                if (added >= settings.HideoutInspectThreshold && hideoutRecords[i].Suspicion >= settings.HideoutInspectThreshold)
                    hideoutRecords[i].CooldownUntil = float.NegativeInfinity;
            }
        }

        private void RecordClue(Vector3 at)
        {
            hasRecentClue = true;
            recentCluePosition = at;
            recentClueTime = clock;
        }

        private int FindHideoutIndex(Vector3 pos)
        {
            for (int i = 0; i < hideouts.Count; i++)
                if ((hideouts[i] - pos).sqrMagnitude < 0.25f) return i;
            return -1;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static AdaptationSettings Sanitize(AdaptationSettings s)
        {
            if (s.SampleSpacing <= 0f) return AdaptationSettings.Default;
            s.SampleSpacing = Mathf.Max(0.2f, s.SampleSpacing);
            s.LoopReturnRadius = Mathf.Max(0.5f, s.LoopReturnRadius);
            s.LoopMinPerimeter = Mathf.Max(2f, s.LoopMinPerimeter);
            s.LoopMaxAgeSeconds = Mathf.Max(2f, s.LoopMaxAgeSeconds);
            s.BriefOcclusionGraceSeconds = Mathf.Max(0f, s.BriefOcclusionGraceSeconds);
            s.MaxOcclusionJumpDistance = Mathf.Max(1f, s.MaxOcclusionJumpDistance);
            s.LoopInterceptThreshold = Mathf.Clamp(s.LoopInterceptThreshold, 0.1f, 1f);
            s.LoopInterceptDuration = Mathf.Max(0.5f, s.LoopInterceptDuration);
            s.LoopInterceptCooldown = Mathf.Max(0.5f, s.LoopInterceptCooldown);
            s.LoopInterceptMinDistance = Mathf.Max(0.5f, s.LoopInterceptMinDistance);
            s.LoopInterceptReverseDegrees = Mathf.Clamp(s.LoopInterceptReverseDegrees, 60f, 150f);
            s.HideoutEvidenceRadius = Mathf.Max(0.5f, s.HideoutEvidenceRadius);
            s.HideoutInspectThreshold = Mathf.Clamp(s.HideoutInspectThreshold, 0.05f, 1f);
            s.HideoutInspectCooldown = Mathf.Max(1f, s.HideoutInspectCooldown);
            s.MaxHideoutsPerSearch = Mathf.Max(1, s.MaxHideoutsPerSearch);
            s.LastKnownMemorySeconds = Mathf.Max(1f, s.LastKnownMemorySeconds);
            s.MaxTraceSamples = Mathf.Max(8, s.MaxTraceSamples);
            return s;
        }
    }
}
