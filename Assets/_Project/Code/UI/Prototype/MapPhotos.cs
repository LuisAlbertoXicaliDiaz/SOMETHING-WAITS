using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>La foto de cada mapa (Resources/UI/Mapas), sacada del propio juego con ForestScreenTests y LabCaptureTests.</summary>
    internal static class MapPhotos
    {
        private static readonly Texture2D[] photos = new Texture2D[MatchMaps.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => System.Array.Clear(photos, 0, photos.Length);

        public static Texture2D Of(MatchMap map)
        {
            int i = (int)map;
            if (photos[i] == null) photos[i] = Resources.Load<Texture2D>(map == MatchMap.Bosque ? "UI/Mapas/mapa_bosque" : "UI/Mapas/mapa_laboratorio");
            return photos[i];
        }

        /// <summary>Llena el hueco recortando lo que sobra. <paramref name="zoom"/> ≥ 1 acerca; <paramref name="slide"/> desliza la imagen dentro del hueco (-1…1).</summary>
        public static void Fill(Rect r, Texture2D tex, float zoom, float slide, Color tint)
        {
            if (tex == null || Event.current.type != EventType.Repaint || r.width <= 0f || r.height <= 0f) return;
            float shape = r.width / r.height, own = (float)tex.width / tex.height;
            float u = (shape > own ? 1f : shape / own) / zoom, v = (shape > own ? own / shape : 1f) / zoom;
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, tex, new Rect((1f - u) * 0.5f * (1f + slide), (1f - v) * 0.5f, u, v), true);
            GUI.color = old;
        }
    }
}
