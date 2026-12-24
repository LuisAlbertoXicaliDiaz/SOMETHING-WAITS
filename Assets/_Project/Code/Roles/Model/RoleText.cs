using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>Textos de cada rol. Las cifras salen de <see cref="RoleSettings"/>: si cambian allí, cambian aquí.</summary>
    public static class RoleText
    {
        private static readonly string[] Abilities =
        {
            "Recarga de emergencia", "Estabilizar", "Analizar rastros", "Pasos callados", "Llamada de posición", "Suministros",
        };

        public static string Ability(PlayerLook look) => Abilities[Mathf.Clamp((int)look, 0, Abilities.Length - 1)];

        public static string Active(PlayerLook look, RoleSettings s) => look switch
        {
            PlayerLook.Tecnico => $"Recarga un {s.RechargeAmount * 100f:0} % la linterna de todos los que estén a menos de {s.RechargeRadius:0} m, él incluido.",
            PlayerLook.Medico => $"Un compañero caído a menos de {s.StabiliseRadius:0} m deja de desangrarse durante {s.StabiliseSeconds:0} s, sin tener que llegar hasta él.",
            PlayerLook.Investigador => "Busca huellas a su alrededor y dice cuánto hace que pasó algo y hacia dónde iba. Con dos pruebas de sitios distintos sabe qué criatura es.",
            PlayerLook.Explorador => $"Durante {s.QuietSeconds:0} s sus pasos casi no se oyen, ni corriendo.",
            PlayerLook.Comunicador => $"Durante {s.CallSeconds:0} s todo el equipo ve dónde está cada uno, a través de las paredes.",
            _ => $"Deja en el suelo una batería para quien la necesite. {s.Of(look).Uses} por partida.",
        };

        public static string Passive(PlayerLook look, RoleSettings s)
        {
            var role = s.Of(look);
            return look switch
            {
                PlayerLook.Tecnico => "Los generadores que enciende arrancan antes y hacen menos ruido.",
                PlayerLook.Medico => $"Reanima un {(1f - role.Traits.ReviveTime) * 100f:0} % más rápido.",
                PlayerLook.Investigador => "Nota si algo acaba de pasar por donde pisa.",
                PlayerLook.Explorador => "Recupera el aliento mucho antes.",
                PlayerLook.Comunicador => $"Siempre sabe dónde están los compañeros a menos de {s.SenseTeamRadius:0} m.",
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
            _ => "Con todos los huecos llenos va más despacio.",
        };
    }
}
