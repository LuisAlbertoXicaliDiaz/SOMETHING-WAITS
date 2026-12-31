using System.Collections.Generic;

namespace SomethingWaits.World
{
    /// <summary>
    /// Los sonidos grabados (Resources/Audio) que un mapa puede pedir en partida, para traerlos antes. Resources no deja
    /// enumerar sin cargar, así que van escritos: uno nuevo que falte aquí solo se carga, como antes, al pedirlo.
    /// </summary>
    public static class WarmupSounds
    {
        // «nombre*N» son nombre_1 … nombre_N. Sin «sello_golpe»: es del menú.
        private const string Common =
            "achique_arranque achique_marcha achique_parada ambiente_fondo ambiente_tension ascensor_campana ascensor_llega ascensor_puertas ascensor_sube aturdido_quejido*2 aturdido_respiracion barrera_timbre " +
            "bosque_hoguera bosque_hoguera_plano bosque_lluvia bosque_paso*6 bosque_rama*3 bosque_viento " +
            "cabrio_aviso cabrio_aviso_grabado cabrio_balido cabrio_balido*8 cabrio_captura_golpe cabrio_captura_grito cabrio_embestida*2 cabrio_golpe_puerta cabrio_resoplido*2 " +
            "camioneta_derrape camioneta_golpe camioneta_huida camioneta_intento camioneta_marcha camioneta_ralenti " +
            "comedero_comer comedero_sirena compuerta_suelta dardo_disparo dardo_impacto dardo_pared escaner_arranque escaner_centrifuga escaner_chirrido escaner_fin " +
            "escopeta_abre escopeta_carga escopeta_cierra escopeta_disparo escopeta_pitido escopeta_vacia escopeta_vaina " +
            "generador_arranque generador_marcha golpe_caza golpe_mirada " +
            "huesped_alarido huesped_captura_golpe huesped_captura_grito huesped_golpe huesped_grito huesped_llamada huesped_murmullo huesped_nana inquietud_cerca*6 inquietud_fondo lata*4 lejos*8 " +
            "mono_cuerda mono_engranaje mono_platillos*2 " +
            "observador_abre observador_captura_golpe observador_captura_grito observador_golpe observador_grito observador_huida " +
            "pisada_agua*4 pisada_cristal*3 " +
            "rastreador_aviso rastreador_captura_golpe rastreador_captura_grito rastreador_golpe rastreador_grito rastreador_rugido " +
            "residente_aviso residente_captura_golpe residente_captura_grito trepador_captura_golpe trepador_captura_grito trepador_huida tubo_grito";

        /// <summary>El Carnicero solo vive en el bosque.</summary>
        private const string Forest =
            "cerdo_aviso cerdo_cadena*3 cerdo_captura_golpe cerdo_captura_grito cerdo_chillido*6 cerdo_golpe cerdo_grunido*10 cerdo_hozar cerdo_lejos*5 " +
            "cerdo_olfateo cerdo_paso*3 cerdo_resoplido*5 cerdo_resuello";

        /// <summary>Dogdi solo vive en el laboratorio.</summary>
        private const string Lab =
            "perro_ataque*4 perro_aullido*4 perro_captura_golpe perro_captura_grito perro_dentellada*3 perro_grunido*5 perro_jadeo perro_ladrido*6 " +
            "perro_lejos*4 perro_mordisco*3 perro_paso*5 perro_quejido*3 perro_rugido*6 perro_unas*5";

        public static List<string> For(MatchMap map)
        {
            var names = new List<string>();
            foreach (var entry in (Common + " " + (map == MatchMap.Bosque ? Forest : Lab)).Split(' '))
            {
                int star = entry.IndexOf('*');
                if (star < 0) { names.Add(entry); continue; }
                string prefix = entry.Substring(0, star);
                int count = int.Parse(entry.Substring(star + 1));
                for (int i = 1; i <= count; i++) names.Add(prefix + "_" + i);
            }
            return names;
        }
    }
}
