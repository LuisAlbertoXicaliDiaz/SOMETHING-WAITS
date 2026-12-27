using SomethingWaits.World;

namespace SomethingWaits.Missions
{
    /// <summary>Etapas de la misión del laboratorio. Conserva 0–9 para compatibilidad y añade 10–13 para el flujo variable.</summary>
    public enum MissionStage : byte
    {
        Briefing = 0,
        FindFuse = 1,
        DeliverFuse = 2,
        StartGenerator = 3,
        /// <summary>Poner en marcha los sistemas repartidos por las alas del laboratorio (flujo clásico Lab_01).</summary>
        RestoreSystems = 4,
        ActivateExtraction = 5,
        WaitForElevator = 6,
        Gather = 7,
        Completed = 8,
        Failed = 9,
        /// <summary>Flujo variable: buscar la tarjeta roja de seguridad.</summary>
        FindRedKeycard = 10,
        /// <summary>Flujo variable: buscar herramientas, tarjeta negra y credencial.</summary>
        FindCredentials = 11,
        /// <summary>Flujo variable: activar los 3 generadores elegidos para restaurar la luz.</summary>
        ActivateGenerators = 12,
        /// <summary>Error visible del host: distribución imposible, la partida no puede comenzar.</summary>
        LayoutError = 13,
        /// <summary>D-20: con la luz devuelta, hay que meter el vial en el escáner de Dirección antes de llamar al ascensor.</summary>
        ScanSample = 14,
        /// <summary>Bosque: juntar las seis muestras del 07.</summary>
        CollectSpecimens = 15,
    }

    /// <summary>Hechos del mundo que el host observa; de ellos se deduce la etapa.</summary>
    public struct MissionFacts
    {
        public bool Started;
        public bool FuseCarried;
        public bool FuseInstalled;
        public bool Powered;
        public bool SystemsRestored;
        public bool ExtractionActivated;
        public bool ElevatorOpen;
        public bool Escaped;
        public bool EveryoneDowned;

        // Extensión para el flujo variable del laboratorio (por defecto false/0 para mantener compatibilidad total).
        public bool UseVariableFlow;
        public bool LayoutFailed;
        public bool RedKeycardAcquired;
        public bool BlackKeycardAcquired;
        public bool CredentialAcquired;
        public int ActiveGeneratorsRunning;
        public int RequiredGenerators;
        /// <summary>D-20: el laboratorio tiene escáner de muestras y aún no se ha analizado el vial.</summary>
        public bool SampleMissing;
        /// <summary>Bosque: muestras del 07 que hay que juntar (0 = este mapa no va de eso) y las que ya tiene el equipo.</summary>
        public int SpecimensRequired;
        public int SpecimensFound;
    }

    /// <summary>
    /// Reglas puras de la misión. La etapa se deduce de los hechos (no se "avanza" a mano), así que
    /// soltar un objeto devuelve la misión al paso correcto sin estados incoherentes.
    /// </summary>
    public static class MissionModel
    {
        public static MissionStage Evaluate(in MissionFacts f)
        {
            if (f.LayoutFailed) return MissionStage.LayoutError;
            if (!f.Started) return MissionStage.Briefing;
            if (f.SpecimensRequired > 0) return EvaluateSpecimens(f);
            if (f.UseVariableFlow) return EvaluateVariable(f);

            if (f.Escaped) return MissionStage.Completed;
            if (f.EveryoneDowned) return MissionStage.Failed;
            if (f.ExtractionActivated) return f.ElevatorOpen ? MissionStage.Gather : MissionStage.WaitForElevator;
            if (f.Powered) return f.SystemsRestored ? MissionStage.ActivateExtraction : MissionStage.RestoreSystems;
            if (f.FuseInstalled) return MissionStage.StartGenerator;
            return f.FuseCarried ? MissionStage.DeliverFuse : MissionStage.FindFuse;
        }

        private static MissionStage EvaluateSpecimens(in MissionFacts f)
        {
            bool all = f.SpecimensFound >= f.SpecimensRequired;
            bool power = f.ActiveGeneratorsRunning >= f.RequiredGenerators; // sin generadores que encender (0), ya la hay
            if (f.Escaped && all && power && f.ExtractionActivated) return MissionStage.Completed;
            if (f.EveryoneDowned) return MissionStage.Failed;
            if (!all) return MissionStage.CollectSpecimens;
            if (!power) return MissionStage.ActivateGenerators;
            if (!f.ExtractionActivated) return MissionStage.ActivateExtraction;
            return f.ElevatorOpen ? MissionStage.Gather : MissionStage.WaitForElevator;
        }

        private static MissionStage EvaluateVariable(in MissionFacts f)
        {
            bool allGeneratorsRunning = f.FuseInstalled && f.RequiredGenerators > 0 && f.ActiveGeneratorsRunning >= f.RequiredGenerators;
            if (f.Escaped && allGeneratorsRunning && f.ExtractionActivated) return MissionStage.Completed;
            if (f.EveryoneDowned) return MissionStage.Failed;
            if (allGeneratorsRunning && f.ExtractionActivated) return f.ElevatorOpen ? MissionStage.Gather : MissionStage.WaitForElevator;
            if (allGeneratorsRunning) return f.SampleMissing ? MissionStage.ScanSample : MissionStage.ActivateExtraction;
            if (f.FuseInstalled) return MissionStage.ActivateGenerators;
            if (f.FuseCarried) return MissionStage.DeliverFuse;
            if (f.BlackKeycardAcquired && f.CredentialAcquired) return MissionStage.FindFuse;
            if (f.RedKeycardAcquired) return MissionStage.FindCredentials;
            return MissionStage.FindRedKeycard;
        }

        /// <summary>Condición de extracción: todos los conectados dentro, y al menos uno.</summary>
        public static bool EveryoneInside(int inside, int connected) => connected > 0 && inside >= connected;

        public static bool IsOver(MissionStage stage) => stage is MissionStage.Completed or MissionStage.Failed or MissionStage.LayoutError;

        /// <summary>Objetivo de los sistemas con lo que falta: "Restablece los sistemas (1/3): bombas, criogenia".</summary>
        public static string DescribeSystems(int done, int total, string pending) =>
            $"Restablece los sistemas ({done}/{total}): {pending}";

        /// <summary>Bosque: "Enciende los generadores (1/3) · faltan el del garaje y el del lago".</summary>
        public static string DescribeOutdoorGenerators(int running, int required, System.Collections.Generic.IReadOnlyList<string> pending)
        {
            string text = $"Enciende los generadores ({running}/{required})";
            if (pending == null || pending.Count == 0) return text;
            string list = pending[0];
            for (int i = 1; i < pending.Count; i++) list += (i == pending.Count - 1 ? " y " : ", ") + pending[i];
            return $"{text} · {(pending.Count == 1 ? "falta" : "faltan")} {list}. Hacen ruido";
        }

        /// <summary>Objetivo de los generadores variables activos: "Activa los generadores (1/3)".</summary>
        public static string DescribeGenerators(int running, int required) =>
            $"Activa los generadores ({running}/{required}) para devolver la luz";

        /// <summary>Bit 1: la tarjeta negra ya está. Bit 2: la credencial.</summary>
        public static string DescribeCredentials(byte mask, bool forest) => mask switch
        {
            1 when !forest => "La credencial está en la celda del Bioterio: busca su llave en las salas de al lado (tarjeta negra obtenida)",
            1 => "Encuentra la credencial para abrir Dirección (tarjeta negra obtenida)",
            2 => "Encuentra la tarjeta negra para abrir Dirección (credencial obtenida)",
            _ => forest ? "Busca la tarjeta negra y la credencial en las zonas de seguridad" : "Busca la tarjeta negra, y la credencial en la celda del Bioterio",
        };

        public static string Describe(MissionStage stage, int inside, int connected) => stage switch
        {
            MissionStage.Briefing => "Autoriza la entrada en la consola de seguridad",
            MissionStage.FindRedKeycard => "Encuentra la tarjeta roja de seguridad",
            MissionStage.FindCredentials => DescribeCredentials(0, MatchMaps.InForest),
            MissionStage.FindFuse => "Encuentra el fusible en la zona final",
            MissionStage.DeliverFuse => "Coloca el fusible para habilitar los generadores",
            MissionStage.StartGenerator => "Arranca el generador",
            MissionStage.ActivateGenerators => "Activa los generadores para devolver la luz",
            MissionStage.RestoreSystems => MatchMaps.InForest ? "Restablece los sistemas de la estación" : "Restablece los sistemas del laboratorio",
            MissionStage.CollectSpecimens => "Reúne las muestras del 07",
            MissionStage.ScanSample => "Analiza el vial de muestra en el escáner de Dirección",
            MissionStage.ActivateExtraction => MatchMaps.InForest ? "Abre la barrera de la carretera desde la garita" : "Llama al ascensor de extracción",
            MissionStage.WaitForElevator => MatchMaps.InForest ? "Sobrevive mientras se levanta la barrera" : "Sobrevive mientras llega el ascensor",
            MissionStage.Gather => $"{(MatchMaps.InForest ? "Volved a la camioneta" : "Reuníos en el ascensor")} ({inside}/{connected})",
            MissionStage.Completed => "Extracción completada",
            MissionStage.Failed => "Nadie ha salido",
            MissionStage.LayoutError => "Error de distribución en el host: reinicia la partida",
            _ => string.Empty,
        };
    }
}
