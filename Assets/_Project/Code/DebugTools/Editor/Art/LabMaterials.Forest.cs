using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Materiales del mapa del bosque (texturas de Tools/generate-forest-textures.py).</summary>
    internal static partial class LabMaterials
    {
        public static Material ForestGround, NightSky, Bark, BarkDead, Logs, Boards, BoardsDark, Shingle, Pine, PineYoung, ForestFern, FogBank, RainDrops, Grass, ChainLink, Lake, Rock, MossRoof, Canvas, WindowGlow, Ember, Charred, Flame, CampSmoke, CampSpark, Silhouette, EyeShine, OldBone, DryMeat, PigLeather;

        public static Material FogSea, SignalSmoke;
        public static readonly Color ForestFog = new(0.285f, 0.314f, 0.338f);
        /// <summary>Hacia dónde está la luna: la luz direccional y el disco del cielo usan la misma.</summary>
        public static readonly Vector3 MoonDirection = new Vector3(-0.42f, 0.60f, 0.50f).normalized;

        public static void BuildForest()
        {
            ForestGround = Asset("ForestGround", "SOMETHING WAITS/Forest Ground");
            foreach (var (slot, set) in new[] { ("_Litter", "f_litter"), ("_Moss", "f_moss"), ("_Path", "f_path") })
            {
                ForestGround.SetTexture(slot, Texture(set + "_color"));
                ForestGround.SetTexture(slot + "N", Texture(set + "_normal"));
            }
            EditorUtility.SetDirty(ForestGround);

            NightSky = Asset("NightSky", "SOMETHING WAITS/Night Sky");
            NightSky.SetColor("_Horizon", ForestFog);
            NightSky.SetColor("_Zenith", new Color(0.024f, 0.036f, 0.062f));
            NightSky.SetFloat("_Haze", 0.90f); // la niebla también tapa el cielo
            NightSky.SetColor("_Moon", new Color(0.72f, 0.82f, 1f));
            NightSky.SetVector("_MoonDir", MoonDirection);
            EditorUtility.SetDirty(NightSky);

            Bark = Lit("Bark", "f_bark", Color.white, 1.2f);
            BarkDead = Lit("BarkDead", "f_bark", new Color(1.18f, 1.18f, 1.20f), 1.2f);
            Logs = Lit("Logs", "logs", new Color(1.15f, 1.12f, 1.08f), 1.3f);
            Boards = Lit("Boards", "boards", Color.white, 1.5f);
            BoardsDark = Lit("BoardsDark", "boards", new Color(0.58f, 0.56f, 0.54f), 1.5f);
            Shingle = Lit("Shingle", "shingle", Color.white, 1.8f);
            Rock = Lit("Rock", "f_rock", new Color(0.82f, 0.84f, 0.84f), 1.4f);
            MossRoof = Lit("MossRoof", "forest_moss", Color.white, 2.2f);
            Canvas = Lit("Canvas", "fabric", new Color(0.36f, 0.38f, 0.27f), 0.8f);

            Pine = Foliage("Pine", "f_pine_color", "f_pine_normal", "f_pine_mask", Color.white, 0.9f, sway: 0.17f, rows: 2);
            PineYoung = Foliage("PineYoung", "f_pine_color", "f_pine_normal", "f_pine_mask", new Color(1.12f, 1.14f, 1.06f), 0.9f, sway: 0.10f, rows: 2);
            ForestFern = Foliage("ForestFern", "f_fern_color", "f_fern_normal", "f_fern_mask", Color.white, 0.8f, sway: 0.07f);
            Grass = Foliage("GrassTuft", "f_grass_color", "f_grass_normal", "f_grass_mask", new Color(0.80f, 0.80f, 0.78f), 0.8f, sway: 0.08f);
            ChainLink = Foliage("ChainLink", "fence_chain_color", "fence_chain_normal", "fence_chain_mask", Color.white, 1f);
            ChainLink.SetTextureScale("_BaseMap", Vector2.one / 0.8f);
            ChainLink.SetFloat("_Cutoff", 0.3f);
            Lake = Transparent("LakeWater", new Color(0.012f, 0.024f, 0.028f, 0.90f));
            WindowGlow = Glow("WindowGlow", new Color(0.95f, 0.62f, 0.26f));
            Ember = Glow("Ember", new Color(2.6f, 0.42f, 0.05f));
            Charred = Lit("Charred", "f_bark", new Color(0.10f, 0.09f, 0.085f), 1.2f);
            Silhouette = Plain("Silueta", new Color(0.022f, 0.023f, 0.026f), 0.10f); // negro: se recorta contra la niebla
            OldBone = Plain("HuesoViejo", new Color(0.245f, 0.205f, 0.140f), 0.18f);
            DryMeat = Plain("CarneSeca", new Color(0.105f, 0.022f, 0.018f), 0.46f);
            PigLeather = Plain("CueroCerdo", new Color(0.215f, 0.098f, 0.066f), 0.34f);
            EyeShine = Glow("OjosNoche", new Color(1.25f, 1.12f, 0.62f));
            Flame = Asset("Flame", "SomethingWaits/Campfire");
            CampSmoke = Asset("CampSmoke", "SomethingWaits/CampSmoke");
            FogBank = Asset("FogBank", "SomethingWaits/FogBank");
            FogSea = Asset("MarDeNiebla", "SomethingWaits/FogSea");
            SignalSmoke = Asset("HumoSenal", "SomethingWaits/SignalSmoke");
            RainDrops = Asset("LluviaBosque", "SomethingWaits/ForestRain");
            CampSpark = Asset("CampSpark", "SomethingWaits/CampSmoke");
            CampSpark.SetFloat("_Spark", 1f);
            CampSpark.SetFloat("_Strength", 3.2f);
            EditorUtility.SetDirty(CampSpark);
        }
    }
}
