using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parámetros de balance de las misiones sorpresa (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Misión sorpresa/Ajustes", fileName = "SurpriseSettings")]
    public sealed class SurpriseSettings : ScriptableObject
    {
        [Header("La camioneta no arranca")]
        [Tooltip("Segundos manteniendo pulsado para montar cada pieza en la camioneta.")]
        [Min(0.1f)] public float MountSeconds = 4f;
        [Tooltip("Segundos que tarda el cargador de la garita en cargar la batería.")]
        [Min(0.1f)] public float ChargeSeconds = 25f;
        [Tooltip("Segundos entre pulsos de ruido mientras el cargador está funcionando.")]
        [Min(0.5f)] public float ChargerNoiseInterval = 5f;
        [Tooltip("Escala sobre StimulusType.Machinery mientras el cargador zumba.")]
        [Range(0.05f, 2f)] public float ChargerNoiseScale = 0.35f;
        [Tooltip("Segundos entre pulsos de ruido mientras se monta una pieza.")]
        [Min(0.25f)] public float MountNoiseInterval = 1f;
        [Tooltip("Escala sobre StimulusType.DoorSlow mientras se monta una pieza.")]
        [Range(0.05f, 2f)] public float MountNoiseScale = 0.35f;

        [Header("Reparto de piezas")]
        [Tooltip("Distancia mínima (en metros) entre cada pieza y el sitio donde se usa.")]
        [Min(0f)] public float MinPieceDistance = 20f;
    }
}
