using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Materiales del laboratorio a partir de las texturas de Tools/generate-textures.py.</summary>
    internal static partial class LabMaterials
    {
        public const string TextureFolder = "Assets/_Project/Art/Textures/Lab";
        private const string Folder = "Assets/_Project/Art/Materials/Lab";

        public static Material FloorTile, FloorConcrete, WallLab, WallConcrete, Ceiling, Grate, Hazard;
        public static Material MetalDark, MetalGrey, MetalTeal, MetalYellow, MetalRed, MetalWhite, MetalBare, MetalBlue, MetalGreen;
        public static Material MetalCorrugatedTeal, MetalRust, WoodWorn, CratePanel, TileWet;
        public static Material SafeEnamel, SafeFelt, SafeKey, SafeBone;
        public static Material ToolBlue, ToolYellow, Chrome, ToolTipDark;
        public static Material Rubber, Plastic, Cardboard, Paper, Glass, GlassGreen, Copper, Ceramic;
        public static Material Suit, SuitDark, Glove, Helmet, Visor, Accent, Hair, Reflective;
        public static Material ToyFur, ToyFace, ToyVest, ToyRed, ToyWhite, ToyBrass, ToyEye, ToyPupil, ToyTooth, ToyShoe;
        public static Material ToyIris, ToyVein, ToyGum, ToyLip, ToyThroat, ToyBald, ToyStitch;
        public static Material TubeOn, TubeOff, GlowRed, GlowGreen, GlowAmber, GlowCyan, GlowMoon, GlowBlue;

        public static Material CreatureSkin, CreatureMouth, CreatureClaw, CreatureEye, Water, Rain, WetGround;
        public static Material CreatureTooth, CorpseSkin, Flesh, Sheet, BodyBag;
        public static Material ObserverSkin, ObserverFlesh, ObserverEye, ObserverTooth, ObserverNail;
        public static Material GuestSkin, GuestGown, GuestHair, GuestEye, GuestPupil, GuestTooth, GuestLip, GuestBruise, GuestThroat, GuestFace, GuestRobe, GuestHand, GuestNail, GuestStrand;
        public static Material ClimberEye, ClimberTooth, ClimberClaw, ClimberDrool, ResidentIron, ResidentCopper, GoatFur, GoatMane, GoatBlood;
        public static Material TankSkinA, TankSkinB, TankEye, TankIris, TankLid, TankThread, TankBlood, TankFlesh, TankHair;
        public static Material DecalPool, DecalSmear, DecalSplat, DecalHands, DecalClaws, DecalTally, DecalNoSleep, DecalInside, Dust, Spark;
        public static Material Leaf, LeafDry, Fern, FernDry, Stem, StemDry, Soil, SoilDry, GlowViolet;

        private static readonly Dictionary<string, Material> Images = new();

        public static void Build()
        {
            PrototypeAssetBuilder.EnsureFolder(Folder);
            BotanicalTextures.EnsureGenerated();
            ConfigureTextures();
            Images.Clear();

            FloorTile = Lit("FloorTile", "floor_tile", Color.white, 2f);
            FloorConcrete = Lit("FloorConcrete", "concrete_floor", Color.white, 3f);
            WallLab = Lit("WallLab", "wall_lab", Color.white, 3.2f);
            WallConcrete = Lit("WallConcrete", "concrete_wall", Color.white, 3.2f);
            Ceiling = Lit("Ceiling", "ceiling", Color.white, 1.2f);
            Grate = Lit("Grate", "metal_grate", Color.white, 0.6f);
            Hazard = Lit("Hazard", "hazard", Color.white, 1f);

            MetalDark = Lit("MetalDark", "metal_painted", new Color(0.17f, 0.18f, 0.19f), 1.1f);
            MetalGrey = Lit("MetalGrey", "metal_painted", new Color(0.46f, 0.48f, 0.48f), 1.1f);
            MetalTeal = Lit("MetalTeal", "metal_painted", new Color(0.20f, 0.33f, 0.33f), 1.1f);
            MetalYellow = Lit("MetalYellow", "metal_painted", new Color(0.74f, 0.50f, 0.12f), 1.1f);
            MetalRed = Lit("MetalRed", "metal_painted", new Color(0.50f, 0.12f, 0.09f), 1.1f);
            MetalWhite = Lit("MetalWhite", "metal_painted", new Color(0.80f, 0.81f, 0.78f), 1.1f);
            MetalBare = Lit("MetalBare", "metal_bare", new Color(0.62f, 0.63f, 0.64f), 0.9f);
            // D-20: tarjetas y lectores de color.
            MetalBlue = Lit("MetalBlue", "metal_painted", new Color(0.10f, 0.20f, 0.52f), 1.1f);
            MetalGreen = Lit("MetalGreen", "metal_painted", new Color(0.12f, 0.40f, 0.18f), 1.1f);
            MetalCorrugatedTeal = Lit("MetalCorrugatedTeal", "metal_corrugated", new Color(0.24f, 0.36f, 0.35f), 1.4f);
            MetalRust = Lit("MetalRust", "metal_painted", new Color(0.38f, 0.21f, 0.12f), 0.9f);
            WoodWorn = Lit("WoodWorn", "wood_worn", new Color(0.56f, 0.44f, 0.31f), 1.3f);
            CratePanel = Lit("CratePanel", "crate_wood", new Color(0.68f, 0.58f, 0.44f), 0.95f);
            TileWet = Lit("TileWet", "tile_wet", Color.white, 1.8f);
            ToolBlue = Plain("ToolBlue", new Color(0.12f, 0.15f, 0.58f), 0.36f);
            ToolYellow = Plain("ToolYellow", new Color(0.84f, 0.82f, 0.12f), 0.44f);
            Chrome = Metallic("Chrome", new Color(0.86f, 0.88f, 0.91f), 0.92f, 0.92f);
            ToolTipDark = Metallic("ToolTipDark", new Color(0.06f, 0.065f, 0.075f), 0.78f, 0.58f);

            Rubber = Plain("Rubber", new Color(0.045f, 0.045f, 0.05f), 0.35f);
            Plastic = Plain("Plastic", new Color(0.12f, 0.13f, 0.14f), 0.5f);
            Cardboard = Lit("Cardboard", "cardboard", Color.white, 0.8f);
            Paper = Plain("Paper", new Color(0.72f, 0.70f, 0.62f), 0.15f);
            Copper = Plain("Copper", new Color(0.58f, 0.33f, 0.17f), 0.62f);
            Ceramic = Plain("Ceramic", new Color(0.70f, 0.72f, 0.70f), 0.75f);
            Glass = Transparent("Glass", new Color(0.55f, 0.70f, 0.72f, 0.16f));
            GlassGreen = Transparent("GlassGreen", new Color(0.25f, 0.75f, 0.48f, 0.34f));

            Leaf = Foliage("Leaf", "plant_leaf_color", "plant_leaf_normal", "plant_leaf_mask", Color.white, 0.92f);
            LeafDry = Foliage("LeafDry", "plant_leaf_dry_color", "plant_leaf_normal", "plant_leaf_mask", Color.white, 0.35f);
            Fern = Foliage("Fern", "plant_fern_color", "plant_fern_normal", "plant_fern_mask", Color.white, 0.85f);
            FernDry = Foliage("FernDry", "plant_fern_dry_color", "plant_fern_normal", "plant_fern_mask", Color.white, 0.30f);
            Stem = StemMat("Stem", new Color(0.95f, 1.0f, 0.92f), 0.28f);
            StemDry = StemMat("StemDry", new Color(0.68f, 0.56f, 0.34f), 0.14f);
            Soil = Lit("Soil", "soil", Color.white, 0.75f);
            SoilDry = Lit("SoilDry", "soil", new Color(1.18f, 1.08f, 0.92f), 0.75f);
            SoilDry.SetFloat("_Smoothness", 0.30f);
            GlowViolet = Glow("GlowViolet", new Color(2.2f, 0.7f, 3.4f));
            Suit = Lit("Suit", "fabric", new Color(0.56f, 0.47f, 0.28f), 0.5f);
            SuitDark = Lit("SuitDark", "fabric", new Color(0.13f, 0.14f, 0.15f), 0.4f);
            Glove = Lit("Glove", "fabric", new Color(0.09f, 0.09f, 0.10f), 0.2f);
            // Coleta de la técnica: rubia, con los mechones del relieve de pelo (su color base es casi negro).
            // Con color liso y brillo alto reflejaba la luz fría del laboratorio y se veía azulada: textura de mechones y tono cálido.
            Hair = Plain("Hair", new Color(0.95f, 0.74f, 0.40f), 0.12f);
            Hair.SetFloat("_EnvironmentReflections", 0f);  // sin reflejos del ambiente, que la teñían de azul
            Hair.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            Hair.SetFloat("_SpecularHighlights", 0f);
            Hair.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            foreach (var map in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) Hair.SetTexture(map, null);
            foreach (var key in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) Hair.DisableKeyword(key);
            // Cinta reflectante: gris claro y muy pulida, salta a la vista en cuanto la toca una linterna.
            Reflective = Plain("Reflective", new Color(0.78f, 0.80f, 0.78f), 0.88f);
            // Mono de cuerda (2026-12-15): pelo y fieltro mates, pintura de lata algo brillante, platillos de latón.
            // Viejo y sucio: pelo apelmazado, fieltro desteñido, latón sin brillo, ojos amarillentos.
            ToyFur = Plain("ToyFur", new Color(0.15f, 0.090f, 0.050f), 0.05f);
            ToyFace = Plain("ToyFace", new Color(0.40f, 0.30f, 0.21f), 0.18f);
            ToyVest = Plain("ToyVest", new Color(0.58f, 0.43f, 0.08f), 0.15f);
            ToyRed = Plain("ToyRed", new Color(0.40f, 0.045f, 0.035f), 0.30f);
            ToyWhite = Plain("ToyWhite", new Color(0.66f, 0.60f, 0.48f), 0.25f);
            // Caja fuerte: esmalte verde de caja antigua, forro de fieltro y baquelita.
            SafeEnamel = Lit("SafeEnamel", "metal_painted", new Color(0.055f, 0.170f, 0.130f), 1.1f);
            SafeFelt = Plain("SafeFelt", new Color(0.17f, 0.035f, 0.040f), 0.04f);
            SafeKey = Plain("SafeKey", new Color(0.035f, 0.032f, 0.030f), 0.62f);
            SafeBone = Plain("SafeBone", new Color(0.78f, 0.73f, 0.60f), 0.35f);
            // Sujetos de los tubos: piel horneada en Blender y piezas lisas (hilos, ojos, pelo mojado).
            TankSkinA = Baked("TuboPiel_A", "tubo_A", 0.46f);
            TankSkinB = Baked("TuboPiel_B", "tubo_B", 0.46f);
            TankEye = Plain("TuboOjo", new Color(0.74f, 0.72f, 0.64f), 0.90f);
            TankIris = Plain("TuboIris", new Color(0.40f, 0.47f, 0.48f), 0.92f);
            TankLid = Plain("TuboParpado", new Color(0.36f, 0.27f, 0.29f), 0.45f);
            TankThread = Plain("TuboHilo", new Color(0.05f, 0.04f, 0.04f), 0.20f);
            TankBlood = Plain("TuboSangre", new Color(0.36f, 0.03f, 0.035f), 0.75f);
            TankFlesh = Plain("TuboCarne", new Color(0.38f, 0.12f, 0.12f), 0.70f);
            TankHair = Plain("TuboPelo", new Color(0.045f, 0.040f, 0.042f), 0.42f);
            ToyBrass = Metallic("ToyBrass", new Color(0.62f, 0.46f, 0.20f), 1f, 0.48f);
            ToyEye = Plain("ToyEye", new Color(0.80f, 0.72f, 0.56f), 0.92f);
            ToyPupil = Plain("ToyPupil", new Color(0.01f, 0.008f, 0.006f), 0.97f);
            ToyTooth = Plain("ToyTooth", new Color(0.72f, 0.62f, 0.38f), 0.55f);
            ToyIris = Plain("ToyIris", new Color(0.36f, 0.22f, 0.03f), 0.95f);
            ToyVein = Plain("ToyVein", new Color(0.55f, 0.04f, 0.03f), 0.6f);
            ToyGum = Plain("ToyGum", new Color(0.30f, 0.05f, 0.05f), 0.8f);
            ToyLip = Plain("ToyLip", new Color(0.16f, 0.035f, 0.03f), 0.6f);
            ToyThroat = Plain("ToyThroat", new Color(0.03f, 0.008f, 0.008f), 0.4f);
            ToyBald = Plain("ToyBald", new Color(0.30f, 0.22f, 0.16f), 0.35f);
            ToyStitch = Plain("ToyStitch", new Color(0.05f, 0.04f, 0.03f), 0.2f);
            ToyShoe = Plain("ToyShoe", new Color(0.07f, 0.04f, 0.028f), 0.35f);
            Hair.SetTexture("_BumpMap", Texture("hair_normal"));
            Hair.SetTextureScale("_BumpMap", Vector2.one / 0.12f);
            Hair.SetFloat("_BumpScale", 1f);
            Hair.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(Hair);
            Helmet = Lit("Helmet", "metal_painted", new Color(0.50f, 0.50f, 0.46f), 0.7f);
            Visor = Plain("Visor", new Color(0.02f, 0.05f, 0.06f), 0.94f);
            Accent = Plain("Accent", Color.white, 0.4f);

            TubeOn = Glow("TubeOn", new Color(2.6f, 3.0f, 2.9f));
            TubeOff = Plain("TubeOff", new Color(0.35f, 0.37f, 0.36f), 0.6f);
            GlowRed = Glow("GlowRed", new Color(4.5f, 0.35f, 0.2f));
            GlowGreen = Glow("GlowGreen", new Color(0.3f, 3.2f, 1.1f));
            GlowAmber = Glow("GlowAmber", new Color(4f, 1.9f, 0.4f));
            GlowBlue = Glow("GlowBlue", new Color(0.35f, 0.9f, 4.2f));
            GlowMoon = Glow("GlowMoon", new Color(0.22f, 0.30f, 0.46f)); // cielo nocturno tras el cristal sucio de una claraboya
            CreatureSkin = Lit("CreatureSkin", "creature_skin", new Color(0.40f, 0.335f, 0.325f), 0.5f);
            CreatureMouth = Plain("CreatureMouth", new Color(0.26f, 0.045f, 0.04f), 0.88f);
            CreatureClaw = Plain("CreatureClaw", new Color(0.19f, 0.165f, 0.12f), 0.65f);
            CreatureEye = Plain("CreatureEye", new Color(0.05f, 0.03f, 0.02f), 0.97f);
            CreatureEye.shader = Shader.Find("Universal Render Pipeline/Lit");
            CreatureEye.EnableKeyword("_EMISSION");
            CreatureEye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            CreatureEye.SetColor("_EmissionColor", new Color(2.6f, 2.1f, 1.3f));
            CreatureTooth = Plain("CreatureTooth", new Color(0.46f, 0.38f, 0.24f), 0.72f);
            CorpseSkin = Lit("CorpseSkin", "creature_skin", new Color(0.62f, 0.64f, 0.60f), 0.6f);
            Flesh = Lit("Flesh", "creature_skin", new Color(0.36f, 0.12f, 0.11f), 0.8f);
            Sheet = Lit("Sheet", "gown", new Color(0.80f, 0.79f, 0.74f), 1.3f);
            BodyBag = Plain("BodyBag", new Color(0.028f, 0.030f, 0.034f), 0.62f);
            GuestSkin = Lit("GuestSkin", "guest_skin", new Color(0.74f, 0.72f, 0.67f), 0.34f);
            GuestGown = Lit("GuestGown", "gown", new Color(0.66f, 0.66f, 0.65f), 0.5f);
            GuestHair = Lit("GuestHair", "hair", new Color(0.75f, 0.72f, 0.72f), 0.22f);
            GuestStrand = Plain("GuestStrand", new Color(0.012f, 0.010f, 0.011f), 0.46f);
            GuestFace = Lit("GuestFace", "guest_face", new Color(0.90f, 0.90f, 0.90f), 1f);
            GuestRobe = Lit("GuestRobe", "guest_robe", new Color(0.70f, 0.70f, 0.69f), 1f);
            GuestHand = Lit("GuestHand", "guest_hand", new Color(0.80f, 0.79f, 0.77f), 1f);
            GuestNail = Plain("GuestNail", new Color(0.030f, 0.020f, 0.016f), 0.80f);
            GuestEye = Lit("GuestEye", "guest_eye", new Color(0.82f, 0.80f, 0.76f), 1f);
            // Apenas: en la oscuridad total se adivinan dos puntos.
            GuestEye.SetTexture("_EmissionMap", Texture("guest_eye_color"));
            GuestEye.SetColor("_EmissionColor", new Color(0.030f, 0.028f, 0.022f));
            GuestEye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            GuestEye.EnableKeyword("_EMISSION");
            ObserverSkin = Lit("ObserverSkin", "creature_skin", new Color(0.115f, 0.108f, 0.112f), 0.42f);
            ObserverFlesh = Lit("ObserverFlesh", "creature_skin", new Color(0.30f, 0.045f, 0.040f), 0.16f);
            ObserverEye = Lit("ObserverEye", "guest_eye", new Color(0.86f, 0.80f, 0.66f), 1f);
            // Devuelven la poca luz que hay, como los de un animal: en la oscuridad se ven antes que el cuerpo.
            ObserverEye.SetTexture("_EmissionMap", Texture("guest_eye_color"));
            ObserverEye.SetColor("_EmissionColor", new Color(0.34f, 0.27f, 0.14f));
            ObserverEye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            ObserverEye.EnableKeyword("_EMISSION");
            ObserverTooth = Plain("ObserverTooth", new Color(0.50f, 0.44f, 0.32f), 0.75f);
            ObserverNail = Plain("ObserverNail", new Color(0.020f, 0.017f, 0.016f), 0.82f);
            GuestPupil = Plain("GuestPupil", new Color(0.01f, 0.01f, 0.01f), 0.97f);
            GuestTooth = Lit("GuestTooth", "guest_tooth", new Color(0.88f, 0.86f, 0.80f), 1f);
            GuestLip = Plain("GuestLip", new Color(0.135f, 0.018f, 0.016f), 0.84f);
            GuestBruise = Plain("GuestBruise", new Color(0.030f, 0.016f, 0.017f), 0.35f);
            GuestThroat = Plain("GuestThroat", new Color(0.045f, 0.010f, 0.010f), 0.75f);
            ClimberEye = Plain("ClimberEye", new Color(0.008f, 0.008f, 0.010f), 0.97f);
            ClimberTooth = Plain("ClimberTooth", new Color(0.56f, 0.49f, 0.36f), 0.80f);
            ClimberClaw = Plain("ClimberClaw", new Color(0.055f, 0.045f, 0.038f), 0.70f);
            ClimberDrool = Transparent("ClimberDrool", new Color(0.80f, 0.78f, 0.72f, 0.45f));
            ResidentIron = Plain("ResidentIron", new Color(0.20f, 0.135f, 0.10f), 0.38f);
            ResidentCopper = Plain("ResidentCopper", new Color(0.27f, 0.175f, 0.115f), 0.58f);
            GoatFur = Plain("GoatFur", new Color(0.16f, 0.14f, 0.115f), 0.12f);
            GoatMane = Plain("GoatMane", new Color(0.46f, 0.43f, 0.38f), 0.12f);
            GoatBlood = Plain("GoatBlood", new Color(0.115f, 0.018f, 0.014f), 0.55f);
            DecalPool = Decal("decal_pool", 0.93f);
            DecalSmear = Decal("decal_smear", 0.70f);
            DecalSplat = Decal("decal_splat", 0.65f);
            DecalHands = Decal("decal_hands", 0.50f);
            DecalClaws = Decal("decal_claws", 0.15f);
            DecalTally = Decal("decal_tally", 0.12f);
            DecalNoSleep = Decal("decal_no_duermas", 0.08f);
            DecalInside = Decal("decal_esta_dentro", 0.08f);
            Dust = Asset("Dust", "Universal Render Pipeline/Particles/Simple Lit");
            Dust.SetTexture("_BaseMap", Texture("decal_dust"));
            Dust.SetFloat("_Surface", 1f);
            Dust.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            Dust.SetFloat("_DstBlend", (float)BlendMode.One);
            Dust.SetFloat("_ZWrite", 0f);
            Dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Dust.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(Dust);
            // Chispas: sin luz propia que recibir, se suman a lo que haya detrás (aditivo) en naranja muy brillante.
            Spark = Asset("Spark", "Universal Render Pipeline/Particles/Unlit");
            Spark.SetTexture("_BaseMap", Texture("decal_dust"));
            Spark.SetColor("_BaseColor", new Color(6f, 3.2f, 1.1f, 1f));
            Spark.SetFloat("_Surface", 1f);
            Spark.SetFloat("_Blend", 2f);
            Spark.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            Spark.SetFloat("_DstBlend", (float)BlendMode.One);
            Spark.SetFloat("_ZWrite", 0f);
            Spark.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Spark.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(Spark);
            // Hormigón empapado: más oscuro y liso, para que las luces se alarguen en el suelo.
            WetGround = Lit("SueloMojado", "concrete_floor", new Color(0.52f, 0.55f, 0.60f), 3f);
            WetGround.SetTexture("_MetallicGlossMap", null);
            WetGround.DisableKeyword("_METALLICSPECGLOSSMAP");
            WetGround.SetFloat("_Smoothness", 0.84f);
            WetGround.SetFloat("_BumpScale", 0.55f);
            Water = Transparent("Water", new Color(0.10f, 0.20f, 0.18f, 0.55f));
            Rain = Transparent("Rain", new Color(0.82f, 0.88f, 0.96f, 0.5f));

            GlowCyan = Glow("GlowCyan", new Color(0.35f, 2.2f, 2.8f));
        }

        /// <summary>Cartel (recibe luz) o pantalla (emite) con una imagen.</summary>
        public static Material Image(string texture, float glow = 0f)
        {
            if (Images.TryGetValue(texture, out var cached)) return cached;
            var tex = Texture(texture);
            var mat = Asset("Image_" + texture, glow > 0f ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", glow > 0f ? Color.white * glow : Color.white);
            if (glow <= 0f) mat.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(mat);
            return Images[texture] = mat;
        }

        /// <summary>Material de los sujetos de los tubos por el nombre que llevan en Blender.</summary>
        public static Material TankSubject(string name) => name switch
        {
            "TuboPiel_A" => TankSkinA, "TuboPiel_B" => TankSkinB, "TuboOjo" => TankEye, "TuboIris" => TankIris, "TuboParpado" => TankLid,
            "TuboHilo" => TankThread, "TuboSangre" => TankBlood, "TuboCarne" => TankFlesh, "GuestHair" => TankHair, "GuestPupil" => GuestPupil,
            "GuestTooth" => ToyTooth, "GuestThroat" => GuestThroat, "Rubber" => Rubber, "MetalBare" => Chrome,
            _ => throw new System.ArgumentException($"[LabMaterials] Material de Blender sin equivalente: {name}"),
        };

        /// <summary>Piel con color y relieve horneados en Blender para una malla concreta.</summary>
        private static Material Baked(string name, string set, float smoothness)
        {
            const string folder = "Assets/_Project/Art/Creatures/Tubos";
            Texture2D Map(string kind)
            {
                string path = $"{folder}/{set}_{kind}.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var type = kind == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != type || importer.anisoLevel != 8)
                {
                    importer.textureType = type;
                    importer.sRGBTexture = kind != "normal";
                    importer.anisoLevel = 8;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var mat = Asset(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.62f)); // la luz del tubo está a un palmo: en blanco se quemaba
            mat.SetTexture("_BaseMap", Map("color"));
            mat.SetTexture("_BumpMap", Map("normal"));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Texture2D Texture(string name)
        {
            // Las que salen de fotos van en JPG: en PNG pesarían cuatro veces más.
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{name}.png") ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{name}.jpg");
            if (tex == null) Debug.LogError($"[LabMaterials] Falta la textura {name}. Ejecuta: python Tools/generate-textures.py");
            return tex;
        }

        internal static Material Asset(string name, string shader)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material Lit(string name, string set, Color tint, float meters)
        {
            var mat = Asset(name, "Universal Render Pipeline/Lit");
            var scale = Vector2.one / meters;
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", Texture(set + "_color"));
            mat.SetTextureScale("_BaseMap", scale);
            mat.SetTexture("_BumpMap", Texture(set + "_normal"));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            var mask = Texture(set + "_mask");
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.SetFloat("_Smoothness", 1f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Material URP Lit de follaje con recorte por alfa y doble cara (venas con mapa normal).</summary>
        private static Material Foliage(string name, string colorTex, string normalTex, string maskTex, Color tint, float smoothness, float sway = 0f, int rows = 1)
        {
            var mat = Asset(name, "Universal Render Pipeline/Lit");
            // Con viento, el mismo Lit con las ramas movidas (ForestWind.hlsl); los dos campos sobrantes de Lit llevan las filas del atlas y el vaivén.
            mat.shader = Shader.Find(sway > 0f ? "SOMETHING WAITS/Forest Foliage" : "Universal Render Pipeline/Lit");
            if (sway > 0f) { mat.SetFloat("_ClearCoatMask", rows); mat.SetFloat("_ClearCoatSmoothness", sway); }
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", Texture(colorTex));
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTexture("_BumpMap", Texture(normalTex));
            mat.SetFloat("_BumpScale", 1.15f);
            mat.EnableKeyword("_NORMALMAP");
            var mask = Texture(maskTex);
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 0.85f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.42f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material StemMat(string name, Color tint, float smoothness)
        {
            var mat = Asset(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", Texture("stem_color"));
            mat.SetTextureScale("_BaseMap", new Vector2(1f, 2.5f));
            mat.SetTexture("_BumpMap", Texture("stem_normal"));
            mat.SetFloat("_BumpScale", 0.9f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Plain(string name, Color color, float smoothness)
        {
            var mat = Asset(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Metallic(string name, Color color, float metallic, float smoothness)
        {
            var mat = Plain(name, color, smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Glow(string name, Color hdr)
        {
            var mat = Asset(name, "Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", hdr);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Transparent(string name, Color color)
        {
            var mat = Plain(name, color, 0.92f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Mancha con transparencia que se pega a un suelo o a una pared.</summary>
        private static Material Decal(string texture, float smoothness)
        {
            var mat = Transparent("Image_" + texture, Color.white);
            mat.SetTexture("_BaseMap", Texture(texture));
            mat.SetFloat("_Smoothness", smoothness);
            // La sangre tiene grosor: un borde seco que coge la luz.
            var relief = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{texture}_normal.png");
            if (relief != null)
            {
                mat.SetTexture("_BumpMap", relief);
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_SpecularHighlights", 1f);
            // Sin esto el brillo sale también donde la mancha es transparente, y con la linterna se ve un rectángulo claro en la pared.
            mat.SetFloat("_BlendModePreserveSpecular", 0f);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.renderQueue = (int)RenderQueue.Transparent - 50;
            return mat;
        }

        private static void ConfigureTextures()
        {
            AssetDatabase.Refresh();
            foreach (var file in Directory.GetFiles(TextureFolder).Where(f => f.EndsWith(".png") || f.EndsWith(".jpg")))
            {
                string path = file.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = name.EndsWith("_normal"), mask = name.EndsWith("_mask");
                bool chain = name.StartsWith("fence_"), foliage = name.StartsWith("plant_") || name.StartsWith("f_pine") || name.StartsWith("f_fern") || name.StartsWith("f_grass") || chain;
                bool tiled = (!foliage || chain) && !name.StartsWith("decal_") && (normal || mask || name.EndsWith("_color"));
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                var wrap = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                bool alphaTrans = name.StartsWith("icon_") || (name.StartsWith("decal_") && !normal) || (foliage && !normal && !mask);
                bool preserveCov = foliage && !normal && !mask;
                if (importer.textureType == type && importer.wrapMode == wrap && importer.sRGBTexture == !(mask || normal)
                    && importer.anisoLevel == 8 && importer.alphaIsTransparency == alphaTrans
                    && importer.mipMapsPreserveCoverage == preserveCov) continue;
                importer.textureType = type;
                importer.sRGBTexture = !(mask || normal);
                importer.wrapMode = wrap;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = alphaTrans;
                importer.mipMapsPreserveCoverage = preserveCov;
                if (preserveCov) importer.alphaTestReferenceValue = 0.42f;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }
    }
}
