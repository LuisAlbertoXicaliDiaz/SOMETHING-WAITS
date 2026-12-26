using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>Lo que se puede contar en cifras de una habilidad.</summary>
    public enum AbilityFact : byte { Reach = 0, Lasts = 1, Wait = 2, Uses = 3 }

    /// <summary>Textos de cada rol. Las cifras salen de <see cref="RoleSettings"/>: si cambian allí, cambian aquí.</summary>
    public static class RoleText
    {
        private static readonly string[] Abilities =
        {
            "Cortocircuito defensivo", "Primeros auxilios", "Detector de señal", "Impulso de huida", "Llamada de posición", "Suministros tácticos", "Cepo", "Ojo de venado",
        };

        public static string Ability(PlayerLook look) => Abilities[Mathf.Clamp((int)look, 0, Abilities.Length - 1)];

        /// <summary>Qué hace la habilidad, dicho a quien la tiene. Las cifras van aparte, en <see cref="Facts"/>.</summary>
        public static string Yours(PlayerLook look, RoleSettings s) => look switch
        {
            PlayerLook.Tecnico => $"Suelta un chispazo eléctrico que aturde {s.ShockStunSeconds:0} s a cualquier criatura cercana.",
            PlayerLook.Medico => $"Cura en área ({s.HealRadius:0} m) a todos los heridos cercanos y les da {s.HealBoostSeconds:0} s de adrenalina. Si hay un caído cerca, frena su desangrado sin gastar vendajes y con espera corta.",
            PlayerLook.Investigador => "Emite un pulso que detecta objetos clave y muestras del 07 cercanos, e ilumina huellas recientes para identificar a la criatura.",
            PlayerLook.Explorador => $"Corres un {(s.BoostSpeed - 1f) * 100f:0} % más rápido sin gastar estamina y tus pasos casi no se oyen.",
            PlayerLook.Comunicador => "Todo el equipo ve la silueta de cada compañero a través de las paredes.",
            PlayerLook.Guardabosques => $"Colocas un cepo metálico en el suelo (sin límite de usos): si una criatura lo pisa, queda retenida {s.TrapStunSeconds:0} s y avisa al equipo.",
            PlayerLook.Vigia => "Das un chiflido y se levanta una luz roja sobre todo lo que se mueve: el equipo entero la ve a través de paredes y niebla, y la sigue mientras dura. No se distingue qué es.",
            _ => "Colocas una caja táctica en el suelo con una bengala, cuña, jeringa, mono de cuerda o, rara vez, un lanzadardos.",
        };

        public static string YourPassive(PlayerLook look, RoleSettings s) => look switch
        {
            PlayerLook.Tecnico => "tus generadores arrancan antes y hacen menos ruido.",
            PlayerLook.Medico => $"ves quién está herido y reanimas un {(1f - s.Of(look).Traits.ReviveTime) * 100f:0} % más rápido.",
            PlayerLook.Investigador => "notas si algo acaba de pasar por donde pisas.",
            PlayerLook.Explorador => "recuperas el aliento mucho antes.",
            PlayerLook.Comunicador => $"sabes dónde están los compañeros a menos de {s.SenseTeamRadius:0} m.",
            PlayerLook.Guardabosques => "pisas con cuidado: tus pasos se oyen menos.",
            PlayerLook.Vigia => "estás acostumbrada a subir montes: correr te cansa menos.",
            _ => $"llevas una mochila táctica con {Inventory.InventoryModel.DefaultCapacity + s.ExtraSlots} huecos de inventario.",
        };

        public static string YourLimit(PlayerLook look) => look switch
        {
            PlayerLook.Tecnico => "tus pasos suenan un poco más.",
            PlayerLook.Medico => "correr te cansa antes.",
            PlayerLook.Investigador => "tu aparato hace ruido al analizar.",
            PlayerLook.Explorador => "bajas sin batería de repuesto.",
            PlayerLook.Comunicador => "la radio gasta batería de tu linterna.",
            PlayerLook.Guardabosques => "los años pesan: correr te cansa antes.",
            PlayerLook.Vigia => "las máquinas no son lo tuyo: los generadores te llevan más tiempo.",
            _ => "con todos los huecos llenos vas más despacio.",
        };

        /// <summary>Alcance, duración, espera y usos: solo los que tiene esa habilidad.</summary>
        public static (AbilityFact Fact, string Value)[] Facts(PlayerLook look, RoleSettings s)
        {
            var list = new System.Collections.Generic.List<(AbilityFact, string)>(4);
            float reach = look switch { PlayerLook.Tecnico => s.ShockRadius, PlayerLook.Medico => s.HealRadius, PlayerLook.Investigador => s.SignalRadius, PlayerLook.Vigia => s.LookoutRadius, _ => 0f };
            float lasts = look switch { PlayerLook.Tecnico => s.ShockStunSeconds, PlayerLook.Explorador => s.QuietSeconds, PlayerLook.Comunicador => s.CallSeconds, PlayerLook.Investigador => s.SignalSeconds, PlayerLook.Guardabosques => s.TrapStunSeconds, PlayerLook.Vigia => s.LookoutSeconds, _ => 0f };
            var role = s.Of(look);
            if (reach > 0f) list.Add((AbilityFact.Reach, $"{reach:0} m"));
            if (lasts > 0f) list.Add((AbilityFact.Lasts, $"{lasts:0} s"));
            if (role.Cooldown > 0f) list.Add((AbilityFact.Wait, $"{role.Cooldown:0} s"));
            if (role.Uses > 0) list.Add((AbilityFact.Uses, $"{role.Uses}"));
            return list.ToArray();
        }

        public static string Name(AbilityFact fact) => fact switch
        {
            AbilityFact.Reach => "alcance",
            AbilityFact.Lasts => "duración",
            AbilityFact.Wait => "espera",
            _ => "por partida",
        };

        public static string Active(PlayerLook look, RoleSettings s) => look switch
        {
            PlayerLook.Tecnico => $"Suelta un chispazo eléctrico en {s.ShockRadius:0} m que aturde {s.ShockStunSeconds:0} s a cualquier criatura cercana.",
            PlayerLook.Medico => $"Cura una herida a todos los heridos en {s.HealRadius:0} m y da {s.HealBoostSeconds:0} s de adrenalina ({s.Of(look).Uses} por partida). Si hay un caído a menos de {s.StabiliseRadius:0} m, evita que se desangre {s.StabiliseSeconds:0} s con espera corta.",
            PlayerLook.Investigador => $"Emite un pulso que detecta objetos clave y muestras del 07 a menos de {s.SignalRadius:0} m, además de iluminar huellas recientes para identificar la criatura.",
            PlayerLook.Explorador => $"Durante {s.QuietSeconds:0} s corre un {(s.BoostSpeed - 1f) * 100f:0} % más rápido sin gastar estamina y casi sin ruido.",
            PlayerLook.Comunicador => $"Durante {s.CallSeconds:0} s todo el equipo ve la silueta de cada compañero a través de las paredes.",
            PlayerLook.Guardabosques => $"Coloca un cepo metálico en el suelo (usos ilimitados) que retiene {s.TrapStunSeconds:0} s a la criatura que lo pise y avisa al equipo.",
            PlayerLook.Vigia => $"Da un chiflido y, durante {s.LookoutSeconds:0} s, todo el equipo ve una luz roja sobre lo que se mueve a menos de {s.LookoutRadius:0} m, a través de paredes y niebla. No dice qué es.",
            _ => $"Coloca una caja táctica con una bengala, cuña, jeringa, mono o, rara vez, un lanzadardos. {s.Of(look).Uses} por partida.",
        };

        public static string Passive(PlayerLook look, RoleSettings s)
        {
            var role = s.Of(look);
            return look switch
            {
                PlayerLook.Tecnico => "Los generadores que enciende arrancan antes y hacen menos ruido.",
                PlayerLook.Medico => $"Ve quién está herido cerca de ella y reanima un {(1f - role.Traits.ReviveTime) * 100f:0} % más rápido.",
                PlayerLook.Investigador => "Nota si algo acaba de pasar por donde pisa.",
                PlayerLook.Explorador => "Recupera el aliento mucho antes.",
                PlayerLook.Comunicador => $"Siempre sabe dónde están los compañeros a menos de {s.SenseTeamRadius:0} m.",
                PlayerLook.Guardabosques => "Pisa con cuidado: sus pasos se oyen menos.",
                PlayerLook.Vigia => "Acostumbrada a subir montes: correr la cansa menos.",
                _ => $"Lleva mochila táctica con {Inventory.InventoryModel.DefaultCapacity + s.ExtraSlots} huecos de inventario.",
            };
        }

        public static string Limit(PlayerLook look, RoleSettings s) => look switch
        {
            PlayerLook.Tecnico => "Con las herramientas al cinto, sus pasos suenan un poco más.",
            PlayerLook.Medico => "El botiquín pesa: correr la cansa antes.",
            PlayerLook.Investigador => "Su aparato hace ruido al analizar.",
            PlayerLook.Explorador => "Viaja ligero: baja sin batería de repuesto.",
            PlayerLook.Comunicador => "La radio gasta batería de su linterna.",
            PlayerLook.Guardabosques => "Los años pesan: correr lo cansa antes.",
            PlayerLook.Vigia => "Las máquinas no son lo suyo: tarda más en encender un generador.",
            _ => "Con todos los huecos llenos va más despacio.",
        };
    }
}
