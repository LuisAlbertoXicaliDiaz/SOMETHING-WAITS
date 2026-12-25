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
            "Recarga de emergencia", "Primeros auxilios", "Analizar rastros", "Pasos callados", "Llamada de posición", "Suministros", "Farol de sendero", "Ojo de venado",
        };

        public static string Ability(PlayerLook look) => Abilities[Mathf.Clamp((int)look, 0, Abilities.Length - 1)];

        /// <summary>Qué hace la habilidad, dicho a quien la tiene. Las cifras van aparte, en <see cref="Facts"/>.</summary>
        public static string Yours(PlayerLook look, RoleSettings s) => look switch
        {
            PlayerLook.Tecnico => $"Recarga un {s.RechargeAmount * 100f:0} % tu linterna y las de quienes tengas cerca.",
            PlayerLook.Medico => "Cura una herida, tuya o de quien tengas al lado. Si hay un compañero caído cerca, evita que se desangre, y eso no gasta usos.",
            PlayerLook.Investigador => "Ilumina en el suelo las huellas recientes y ves hacia dónde fue. Con dos pruebas de sitios distintos sabes qué criatura es.",
            PlayerLook.Explorador => "Tus pasos casi no se oyen, ni corriendo.",
            PlayerLook.Comunicador => "Todo el equipo ve la silueta de cada compañero a través de las paredes.",
            PlayerLook.Guardabosques => "Dejas en el suelo un farol encendido. Alumbra toda la partida y el equipo lo distingue desde lejos.",
            PlayerLook.Vigia => "Das un chiflido y se levanta una luz roja sobre todo lo que se mueve: el equipo entero la ve a través de paredes y niebla, y la sigue mientras dura. No se distingue qué es.",
            _ => "Dejas en el suelo una batería para quien la necesite.",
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
            _ => "bajas con una batería de más.",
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
            float reach = look switch { PlayerLook.Tecnico => s.RechargeRadius, PlayerLook.Medico => s.HealRadius, PlayerLook.Investigador => s.TrailRadius, PlayerLook.Vigia => s.LookoutRadius, _ => 0f };
            float lasts = look switch { PlayerLook.Explorador => s.QuietSeconds, PlayerLook.Comunicador => s.CallSeconds, PlayerLook.Investigador => s.TrailSeconds, PlayerLook.Vigia => s.LookoutSeconds, _ => 0f };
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
            PlayerLook.Tecnico => $"Recarga un {s.RechargeAmount * 100f:0} % la linterna de todos los que estén a menos de {s.RechargeRadius:0} m, él incluido.",
            PlayerLook.Medico => $"Cura una herida suya o de alguien a menos de {s.HealRadius:0} m: aguanta una caída más. {s.Of(look).Uses} por partida. Si hay un caído a menos de {s.StabiliseRadius:0} m, evita que se desangre durante {s.StabiliseSeconds:0} s.",
            PlayerLook.Investigador => "Ilumina en el suelo las huellas recientes: se ve por dónde pasó algo y hacia dónde iba. Con dos pruebas de sitios distintos sabe qué criatura es.",
            PlayerLook.Explorador => $"Durante {s.QuietSeconds:0} s sus pasos casi no se oyen, ni corriendo.",
            PlayerLook.Comunicador => $"Durante {s.CallSeconds:0} s todo el equipo ve la silueta de cada compañero a través de las paredes.",
            PlayerLook.Guardabosques => $"Deja en el suelo un farol encendido que alumbra toda la partida y que el equipo distingue desde lejos. {s.Of(look).Uses} por partida.",
            PlayerLook.Vigia => $"Da un chiflido y, durante {s.LookoutSeconds:0} s, todo el equipo ve una luz roja sobre lo que se mueve a menos de {s.LookoutRadius:0} m, a través de paredes y niebla. No dice qué es.",
            _ => $"Deja en el suelo una batería para quien la necesite. {s.Of(look).Uses} por partida.",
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
                _ => "Baja con una batería de más.",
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
