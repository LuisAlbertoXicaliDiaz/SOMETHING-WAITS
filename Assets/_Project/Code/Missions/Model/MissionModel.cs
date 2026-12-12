namespace SomethingWaits.Missions
{
    /// <summary>Etapas de la misión del laboratorio (handoff 003 §1.7). El orden es el de juego.</summary>
    public enum MissionStage : byte
    {
        Briefing = 0,
        FindFuse = 1,
        DeliverFuse = 2,
        StartGenerator = 3,
        ActivateExtraction = 4,
        WaitForElevator = 5,
        Gather = 6,
        Completed = 7,
        Failed = 8,
    }

    /// <summary>Hechos del mundo que el host observa; de ellos se deduce la etapa.</summary>
    public struct MissionFacts
    {
        public bool Started;
        public bool FuseCarried;
        public bool FuseInstalled;
        public bool Powered;
        public bool ExtractionActivated;
        public bool ElevatorOpen;
        public bool Escaped;
        public bool EveryoneDowned;
    }

    /// <summary>
    /// Reglas puras de la misión. La etapa se deduce de los hechos (no se "avanza" a mano), así que
    /// soltar el fusible devuelve la misión a "buscar" sin estados incoherentes.
    /// </summary>
    public static class MissionModel
    {
        public static MissionStage Evaluate(in MissionFacts f)
        {
            if (!f.Started) return MissionStage.Briefing;
            if (f.Escaped) return MissionStage.Completed;
            if (f.EveryoneDowned) return MissionStage.Failed;
            if (f.ExtractionActivated) return f.ElevatorOpen ? MissionStage.Gather : MissionStage.WaitForElevator;
            if (f.Powered) return MissionStage.ActivateExtraction;
            if (f.FuseInstalled) return MissionStage.StartGenerator;
            return f.FuseCarried ? MissionStage.DeliverFuse : MissionStage.FindFuse;
        }

        /// <summary>Condición de extracción: todos los conectados dentro, y al menos uno.</summary>
        public static bool EveryoneInside(int inside, int connected) => connected > 0 && inside >= connected;

        public static bool IsOver(MissionStage stage) => stage is MissionStage.Completed or MissionStage.Failed;

        public static string Describe(MissionStage stage, int inside, int connected) => stage switch
        {
            MissionStage.Briefing => "Autoriza la entrada en la consola de seguridad",
            MissionStage.FindFuse => "Encuentra el fusible en el laboratorio principal",
            MissionStage.DeliverFuse => "Lleva el fusible a la sala del generador",
            MissionStage.StartGenerator => "Arranca el generador",
            MissionStage.ActivateExtraction => "Cruza contención y activa la extracción",
            MissionStage.WaitForElevator => "El ascensor está llegando",
            MissionStage.Gather => $"Reuníos en el ascensor ({inside}/{connected})",
            MissionStage.Completed => "Extracción completada",
            MissionStage.Failed => "Nadie ha salido",
            _ => string.Empty,
        };
    }
}
