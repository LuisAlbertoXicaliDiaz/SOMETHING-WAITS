using System;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Parámetros de adaptación durante la partida (viven en el ScriptableObject de cada criatura, nunca en constantes dispersas).
    /// Todo aprendizaje nace solo de lo percibido y se reinicia al comenzar una partida nueva (D-10).
    /// </summary>
    [Serializable]
    public struct AdaptationSettings
    {
        [Tooltip("Activa la adaptación a circuitos observados y sospecha gradual en escondites.")]
        public bool Enabled;

        [Header("Circuitos y bucles observados")]
        [Tooltip("Distancia mínima de movimiento observado para registrar un nuevo punto del recorrido.")]
        [Min(0.2f)] public float SampleSpacing;
        [Tooltip("Distancia máxima respecto a un punto anterior observado para considerar que el jugador cerró un circuito.")]
        [Min(0.5f)] public float LoopReturnRadius;
        [Tooltip("Perímetro mínimo recorrido (m) para contar un bucle alrededor de una mesa u obstáculo.")]
        [Min(2f)] public float LoopMinPerimeter;
        [Tooltip("Tiempo máximo (s) que sobreviven los puntos del recorrido observado.")]
        [Min(2f)] public float LoopMaxAgeSeconds;
        [Tooltip("Tolerancia (s) ante interrupciones breves de visión causadas por una mesa o esquina, sin inventar posiciones ocultas.")]
        [Min(0f)] public float BriefOcclusionGraceSeconds;
        [Tooltip("Distancia máxima razonable (m) entre la última posición vista y la siguiente tras una interrupción breve.")]
        [Min(1f)] public float MaxOcclusionJumpDistance;
        [Tooltip("Confianza ganada por cada vuelta observada (< umbral para que una sola vuelta ambigua no dispare la adaptación).")]
        [Range(0.05f, 1f)] public float LoopConfidencePerCycle;
        [Tooltip("Decaimiento de confianza por segundo cuando la presa deja de repetir el circuito.")]
        [Min(0f)] public float LoopConfidenceDecayPerSecond;
        [Tooltip("Confianza mínima acumulada para intentar cortar el paso o invertir la aproximación.")]
        [Range(0.1f, 1f)] public float LoopInterceptThreshold;
        [Tooltip("Duración máxima (s) de una maniobra de corte: mantiene oportunidades de engaño para el jugador.")]
        [Min(0.5f)] public float LoopInterceptDuration;
        [Tooltip("Enfriamiento (s) entre maniobras de corte de circuito.")]
        [Min(0.5f)] public float LoopInterceptCooldown;
        [Tooltip("Distancia mínima a la presa para cortar el paso (más cerca ataca directamente).")]
        [Min(0.5f)] public float LoopInterceptMinDistance;
        [Tooltip("Ángulo objetivo (grados) en sentido inverso desde la posición de la criatura para forzar el cambio de lado en NavMesh.")]
        [Range(60f, 150f)] public float LoopInterceptReverseDegrees;

        [Header("Sospecha en escondites y enfriamientos")]
        [Tooltip("Radio máximo (m) desde un escondite para asociar un ruido, rastro o pérdida de vista percibida.")]
        [Min(0.5f)] public float HideoutEvidenceRadius;
        [Tooltip("Sospecha añadida por un ruido percibido junto al escondite.")]
        [Range(0f, 1f)] public float HideoutNoiseWeight;
        [Tooltip("Sospecha añadida por un rastro olido cerca del escondite.")]
        [Range(0f, 1f)] public float HideoutTrailWeight;
        [Tooltip("Sospecha añadida al perder de vista a una presa justo junto al escondite.")]
        [Range(0f, 1f)] public float HideoutLostSightWeight;
        [Tooltip("Sospecha añadida por luz filtrada desde un escondite.")]
        [Range(0f, 1f)] public float HideoutLightWeight;
        [Tooltip("Decaimiento de sospecha por segundo cuando no llegan nuevas señales.")]
        [Min(0f)] public float HideoutSuspicionDecayPerSecond;
        [Tooltip("Sospecha mínima acumulada para justificar registrar un escondite.")]
        [Range(0.05f, 1f)] public float HideoutInspectThreshold;
        [Tooltip("Enfriamiento (s) tras revisar un escondite para evitar obsesionarse o barrerlos todos.")]
        [Min(1f)] public float HideoutInspectCooldown;
        [Tooltip("Límite máximo de escondites que se pueden añadir a una misma búsqueda.")]
        [Min(1)] public int MaxHideoutsPerSearch;

        [Header("Memoria a corto plazo")]
        [Tooltip("Tiempo (s) que se conserva la última posición vista y dirección observada tras perder de vista.")]
        [Min(1f)] public float LastKnownMemorySeconds;
        [Tooltip("Límite máximo de muestras guardadas en la traza observada.")]
        [Min(8)] public int MaxTraceSamples;

        public static AdaptationSettings Default => new()
        {
            Enabled = true,
            SampleSpacing = 1.0f,
            LoopReturnRadius = 2.6f,
            LoopMinPerimeter = 7.5f,
            LoopMaxAgeSeconds = 24.0f,
            BriefOcclusionGraceSeconds = 2.6f,
            MaxOcclusionJumpDistance = 7.5f,
            LoopConfidencePerCycle = 0.48f,
            LoopConfidenceDecayPerSecond = 0.025f,
            LoopInterceptThreshold = 0.75f,
            LoopInterceptDuration = 3.2f,
            LoopInterceptCooldown = 8.0f,
            LoopInterceptMinDistance = 2.2f,
            LoopInterceptReverseDegrees = 105f,
            HideoutEvidenceRadius = 3.2f,
            HideoutNoiseWeight = 0.75f,
            HideoutTrailWeight = 0.50f,
            HideoutLostSightWeight = 0.55f,
            HideoutLightWeight = 1.0f,
            HideoutSuspicionDecayPerSecond = 0.02f,
            HideoutInspectThreshold = 0.45f,
            HideoutInspectCooldown = 25.0f,
            MaxHideoutsPerSearch = 2,
            LastKnownMemorySeconds = 18.0f,
            MaxTraceSamples = 40,
        };
    }

    /// <summary>
    /// Instantánea de solo lectura para pruebas y depuración controlada (sin registros por frame en builds normales).
    /// </summary>
    public readonly struct AdaptationTelemetry
    {
        public readonly int ObservedLoops;
        public readonly float LoopConfidence;
        public readonly bool IsIntercepting;
        public readonly Vector3 InterceptGoal;
        public readonly bool NavAcceptedIntercept;
        public readonly int InterceptActivations;
        public readonly int InterceptNavRejections;
        public readonly string LastEvent;

        public AdaptationTelemetry(
            int observedLoops,
            float loopConfidence,
            bool isIntercepting,
            Vector3 interceptGoal,
            bool navAcceptedIntercept,
            int interceptActivations,
            int interceptNavRejections,
            string lastEvent)
        {
            ObservedLoops = observedLoops;
            LoopConfidence = loopConfidence;
            IsIntercepting = isIntercepting;
            InterceptGoal = interceptGoal;
            NavAcceptedIntercept = navAcceptedIntercept;
            InterceptActivations = interceptActivations;
            InterceptNavRejections = interceptNavRejections;
            LastEvent = lastEvent ?? string.Empty;
        }
    }
}
