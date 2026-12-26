using System;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>
    /// Los ocho roles: ventajas, límites y habilidad de cada uno (Docs/design/ROLES.md).
    /// Valores de PROTOTIPO, pendientes de que el usuario los pruebe. Ningún rol es necesario para terminar la partida.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Ajustes de roles", fileName = "RoleSettings")]
    public sealed class RoleSettings : ScriptableObject
    {
        [Serializable]
        public struct Role
        {
            public string Name;
            public RoleTraits Traits;
            [Tooltip("Segundos entre dos usos de la habilidad.")]
            [Min(0f)] public float Cooldown;
            [Tooltip("Usos por partida. 0 = sin límite.")]
            [Min(0)] public int Uses;
            [Tooltip("Baterías que lleva de más (o de menos) al bajar.")]
            public int ExtraBatteries;
        }

        [Tooltip("En el orden de PlayerLook.")]
        public Role[] Roles = Defaults();

        [Header("Técnico · cortocircuito defensivo")]
        [Tooltip("Alcance del chispazo eléctrico (m).")]
        [Min(1f)] public float ShockRadius = 6f;
        [Tooltip("Segundos que queda aturdida una criatura alcanzada.")]
        [Min(0.5f)] public float ShockStunSeconds = 3f;
        [Min(0f)] public float RechargeRadius = 6f;
        [Range(0f, 1f)] public float RechargeAmount = 0.30f;

        [Header("Médica · primeros auxilios")]
        [Tooltip("A cuántos metros cura en área a los heridos (tú y compañeros). Gasta un vendaje.")]
        [Min(0f)] public float HealRadius = 6f;
        [Tooltip("Segundos de adrenalina (+velocidad, sin gastar estamina) tras curar.")]
        [Min(0f)] public float HealBoostSeconds = 4f;
        [Tooltip("Multiplicador de velocidad durante la adrenalina de la Médica.")]
        [Range(1f, 1.4f)] public float HealBoostSpeed = 1.15f;
        [Tooltip("A cuántos metros evita que un caído se desangre. No gasta vendajes.")]
        [Min(0f)] public float StabiliseRadius = 16f;
        [Min(0f)] public float StabiliseSeconds = 35f;
        [Tooltip("Espera reducida cuando solo estabiliza a un caído.")]
        [Min(0f)] public float StabiliseCooldown = 25f;

        [Header("Investigador · detector de señal")]
        [Tooltip("A cuántos metros detecta objetos clave y muestras del 07.")]
        [Min(1f)] public float SignalRadius = 15f;
        [Tooltip("Segundos que se ven los destellos de señal en el HUD.")]
        [Min(1f)] public float SignalSeconds = 5f;
        [Tooltip("A cuántos metros de sus pies alcanza el análisis.")]
        [Min(0f)] public float TrackRadius = 6f;
        [Tooltip("Hasta dónde se iluminan las huellas del suelo. Más lejos que el análisis: hay que acercarse para tomar la prueba.")]
        [Min(0f)] public float TrailRadius = 16f;
        [Tooltip("Segundos que se ven las huellas iluminadas.")]
        [Min(3f)] public float TrailSeconds = 14f;
        [Tooltip("Segundos hasta que se borra una huella de la criatura.")]
        [Min(1f)] public float TrackLifetime = 90f;
        [Min(0.5f)] public float TrackSpacing = 2f;
        [Tooltip("Metros entre las dos pruebas para que cuenten como independientes (D-17).")]
        [Min(0f)] public float EvidenceSeparation = 12f;
        [Tooltip("Ruido del aparato, sobre el de un interruptor.")]
        [Min(0f)] public float AnalysisNoise = 1.5f;
        [Tooltip("Sin usar nada, nota huellas más recientes que esto…")]
        [Min(0f)] public float SenseFreshSeconds = 20f;
        [Tooltip("…a esta distancia.")]
        [Min(0f)] public float SenseRadius = 4f;
        [Min(0f)] public float SensePause = 30f;

        [Header("Explorador · impulso de huida")]
        [Min(0f)] public float QuietSeconds = 7f;
        [Range(0f, 1f)] public float QuietNoise = 0.15f;
        [Tooltip("Multiplicador de velocidad durante el impulso (sin gastar estamina).")]
        [Range(1f, 1.5f)] public float BoostSpeed = 1.25f;

        [Header("Comunicadora · llamada de posición")]
        [Min(0f)] public float CallSeconds = 12f;
        [Tooltip("Batería de su linterna que gasta la radio.")]
        [Range(0f, 1f)] public float CallCharge = 0.08f;
        [Tooltip("Sin usar nada, sitúa a los compañeros que tenga a esta distancia.")]
        [Min(0f)] public float SenseTeamRadius = 25f;

        [Header("Logística · mochila táctica")]
        [Tooltip("Suministros tácticos comunes que salen de la caja (bengala, cuña, jeringa, mono).")]
        public ItemDefinition[] TacticalSupplies;
        [Tooltip("Suministro raro que puede salir de la caja (lanzadardos).")]
        public ItemDefinition RareSupply;
        [Tooltip("Probabilidad de sacar el suministro raro (0..1).")]
        [Range(0f, 1f)] public float RareSupplyChance = 0.12f;
        [Tooltip("Respaldo si no hay suministros tácticos asignados.")]
        public ItemDefinition Supply;
        [Tooltip("Huecos adicionales de inventario para Logística.")]
        [Min(0)] public int ExtraSlots = 1;
        [Tooltip("Velocidad con todos los huecos llenos.")]
        [Range(0.5f, 1f)] public float LoadedSpeed = 0.95f;

        [Header("Guardabosques · cepo")]
        [Tooltip("Radio en el que una criatura activa el cepo (m).")]
        [Min(0.4f)] public float TrapRadius = 1.15f;
        [Tooltip("Segundos que queda retenida la criatura al pisarlo.")]
        [Min(0.5f)] public float TrapStunSeconds = 4f;
        [Tooltip("El farol encendido que deja en el suelo (legado).")]
        public GameObject Lantern;

        [Header("Vigía · ojo de venado")]
        [Tooltip("Hasta dónde distingue que algo se mueve.")]
        [Min(0f)] public float LookoutRadius = 15f;
        [Tooltip("La distancia se dice redondeada a tantos metros: es una estimación, no un radar.")]
        [Min(1f)] public float LookoutStep = 5f;
        [Tooltip("Segundos que todo el equipo ve la señal de lo que se mueve y se le abre la niebla.")]
        [Min(0f)] public float LookoutSeconds = 4f;

        public Role Of(PlayerLook look) => Roles != null && (int)look < Roles.Length ? Roles[(int)look] : new Role { Traits = RoleTraits.Neutral };

        private static Role[] Defaults()
        {
            Role Make(string name, float cooldown, int uses = 0, int batteries = 0) =>
                new() { Name = name, Traits = RoleTraits.Neutral, Cooldown = cooldown, Uses = uses, ExtraBatteries = batteries };
            var all = new[]
            {
                Make("Técnico", 80f), Make("Médica", 50f, uses: 3), Make("Investigador", 45f),
                Make("Explorador", 60f, batteries: -1), Make("Comunicadora", 45f), Make("Logística", 50f, uses: 3),
                Make("Guardabosques", 70f, uses: 0), Make("Vigía forestal", 80f),
            };
            all[0].Traits.GeneratorTime = 0.5f;
            all[0].Traits.GeneratorNoise = 0.6f;
            all[0].Traits.StepNoise = 1.15f;
            all[1].Traits.ReviveTime = 0.55f;
            all[1].Traits.StaminaDrain = 1.1f;
            all[3].Traits.StaminaRecovery = 1.6f;
            all[6].Traits.StepNoise = 0.8f;
            all[6].Traits.StaminaDrain = 1.15f;
            all[7].Traits.StaminaDrain = 0.8f;
            all[7].Traits.GeneratorTime = 1.25f;
            return all;
        }
    }
}
