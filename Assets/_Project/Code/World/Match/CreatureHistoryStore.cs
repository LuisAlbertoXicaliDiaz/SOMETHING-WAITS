using System.IO;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Persistencia local del historial de criaturas en el equipo del anfitrión.
    /// Separada de la lógica pura (<see cref="CreatureMatchHistory"/>). Nunca se replica a clientes ni se muestra (D-07).
    /// </summary>
    public static class CreatureHistoryStore
    {
        public const string FileName = "creature_match_history.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        public static CreatureMatchHistory Load(string path = null, int maxEntries = 32)
        {
            string target = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                if (!File.Exists(target)) return new CreatureMatchHistory();
                string json = File.ReadAllText(target);
                return CreatureMatchHistory.FromJson(json, maxEntries);
            }
            catch
            {
                return new CreatureMatchHistory();
            }
        }

        public static bool Save(CreatureMatchHistory history, string path = null)
        {
            if (history == null) return false;
            string target = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(target, history.ToJson());
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
