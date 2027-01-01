using System;
using System.IO;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Guarda en local cuál fue la última misión sorpresa de cada mapa en el equipo del anfitrión.
    /// Si el archivo falta o está roto devuelve None y nunca rompe la partida.
    /// </summary>
    public static class SurpriseHistoryStore
    {
        public const string FileName = "surprise_history.json";

        [Serializable]
        private sealed class HistoryData
        {
            public int laboratorio;
            public int bosque;
        }

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        public static SurpriseKind Last(MatchMap map, string path = null)
        {
            var data = Read(path);
            int raw = map == MatchMap.Bosque ? data.bosque : data.laboratorio;
            return raw is >= 0 and <= 255 && Enum.IsDefined(typeof(SurpriseKind), (byte)raw)
                ? (SurpriseKind)(byte)raw
                : SurpriseKind.None;
        }

        public static void Record(MatchMap map, SurpriseKind kind, string path = null)
        {
            string target = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                var data = Read(target);
                if (map == MatchMap.Bosque) data.bosque = (int)kind;
                else data.laboratorio = (int)kind;

                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(target, JsonUtility.ToJson(data, prettyPrint: true));
            }
            catch
            {
                // Un fallo de disco no debe impedir jugar.
            }
        }

        private static HistoryData Read(string path)
        {
            string target = string.IsNullOrEmpty(path) ? DefaultPath : path;
            try
            {
                if (!File.Exists(target)) return new HistoryData();
                string json = File.ReadAllText(target);
                if (string.IsNullOrWhiteSpace(json)) return new HistoryData();
                return JsonUtility.FromJson<HistoryData>(json) ?? new HistoryData();
            }
            catch
            {
                return new HistoryData();
            }
        }
    }
}
