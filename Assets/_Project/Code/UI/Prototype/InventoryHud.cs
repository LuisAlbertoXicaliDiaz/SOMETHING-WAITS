using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Los objetos que llevas, abajo en el centro: un emblema por hueco, como la vida, la linterna y la habilidad. El que tienes en la mano
    /// crece y enciende sus marcas; con una bengala prendida, las marcas son lo que le queda. Los huecos vacíos solo dejan su sitio.
    /// </summary>
    internal static class InventoryHud
    {
        private const int Most = 8;
        private static readonly string[] Numbers = { "1", "2", "3", "4", "5", "6", "7", "8" };
        private static readonly float[] grown = new float[Most];
        private static HudAutoFade fade;
        private static int lastSlot = -1, lastItems = int.MinValue;
        private static float nameSince;

        /// <summary>Emblema del hueco elegido y de los demás, sin escalar.</summary>
        private const float Big = 66f, Small = 50f, Empty = 32f, Pitch = 76f;

        public static void Reset()
        {
            fade.Reset(1f);
            lastSlot = -1;
            lastItems = int.MinValue;
            System.Array.Clear(grown, 0, Most);
            Wake(4.5f);
        }

        public static void Wake(float seconds) => fade.Wake(Time.unscaledTime, seconds);

        /// <summary>Lo que hace el botón de usar con este objeto.</summary>
        internal static string UseLabel(ItemDefinition item, bool flareLit, bool reading) =>
            item.Kind == ItemKind.Shells ? "Recargar"
            : item.CanAim ? "Disparar"
            : item.Kind == ItemKind.Decoy ? "Dar cuerda y lanzar"
            : item.Kind == ItemKind.Flare ? (flareLit ? "Lanzar" : "Encender")
            : item.Kind == ItemKind.Syringe ? "Reanimar compañero"
            : item.Kind == ItemKind.DoorWedge ? "Colocar cuña"
            : item.Kind == ItemKind.VideoTape ? null // en la mano no se usa: se mete en el televisor
            : item.EffectiveRole == MissionItemRole.CodeNote ? (reading ? "Dejar de leer" : "Leer") : "Usar";

        public static void Draw(PlayerInventory inventory, bool playing)
        {
            int n = Mathf.Min(inventory.Capacity, Most), hash = 17, slot = inventory.SelectedSlot;
            for (int i = 0; i < n; i++) hash = hash * 31 + inventory.GetItem(i);
            if (slot != lastSlot || hash != lastItems)
            {
                if (lastSlot < 0 && slot >= 0 && slot < n) grown[slot] = 1f;
                lastSlot = slot;
                lastItems = hash;
                nameSince = Time.unscaledTime;
                Wake(4.5f);
            }
            bool repaint = Event.current.type == EventType.Repaint, lit = inventory.IsHoldingLitFlare;
            float alpha = repaint ? fade.Tick(Time.unscaledTime, Time.unscaledDeltaTime, urgent: lit, restAlpha: HudSkin.CornerRest) : fade.Alpha;
            if (!playing) alpha *= 0.55f;
            if (!repaint || alpha <= 0.001f) return;

            var catalog = inventory.Catalog;
            float row = Screen.height - HudSkin.S(36f), pitch = HudSkin.TS(Pitch), big = HudSkin.TS(Big), middle = row - HudSkin.TS(24f) - big * 0.5f;
            float first = Screen.width * 0.5f - (n - 1) * 0.5f * pitch, wide = n * pitch;
            HudSkin.GlowRect(new Rect(Screen.width * 0.5f - wide * 0.95f, middle - big * 1.15f, wide * 1.9f, big * 2.9f), new Color(0.010f, 0.013f, 0.015f, 0.85f * alpha));

            for (int i = 0; i < n; i++)
            {
                bool held = i == slot;
                var item = catalog != null ? catalog.Get(inventory.GetItem(i)) : null;
                grown[i] = Mathf.MoveTowards(grown[i], held ? 1f : 0f, Time.unscaledDeltaTime / 0.12f);
                float t = Mathf.SmoothStep(0f, 1f, grown[i]), size = Mathf.Lerp(HudSkin.TS(item != null ? Small : Empty), big, t);
                var center = new Vector2(first + i * pitch, middle);
                var r = new Rect(Mathf.Round(center.x - size * 0.5f), Mathf.Round(center.y - size * 0.5f), Mathf.Round(size), Mathf.Round(size));
                Texture2D icon = item == null ? null : ProceduralUiIcons.ForInventory(item.EffectiveRole, item.Kind);
                bool colour = icon != null || item != null && item.Icon != null;
                if (item != null && icon == null) icon = item.Icon != null ? item.Icon : ProceduralUiIcons.ForItemKind(item.Kind);

                if (held)
                {
                    bool burning = lit && i == inventory.LitFlareSlot;
                    float share = burning ? 1f - Mathf.Clamp01(inventory.LitFlareElapsed / Mathf.Max(1f, inventory.FlareConfig.BurnSeconds)) : 1f;
                    var tone = item == null ? HudSkin.TextDim : burning ? HudSkin.Danger : HudSkin.Accent;
                    RoleHud.Dial(r, icon, share, item != null, HudGauge.Of(colour ? Color.white : HudSkin.Text, alpha), alpha, tone, 0.68f, Mathf.Round(big));
                }
                else
                {
                    var old = GUI.color;
                    GUI.color = new Color(0.055f, 0.060f, 0.062f, (item != null ? 0.90f : 0.55f) * alpha);
                    GUI.DrawTexture(r, AbilityIcons.Disc);
                    GUI.color = old;
                    if (icon != null)
                    {
                        float side = size * 0.74f;
                        InputPromptIcons.DrawTexture(new Rect(center.x - side * 0.5f, center.y - side * 0.5f, side, side), icon, HudGauge.Of(colour ? new Color(0.82f, 0.82f, 0.80f) : HudSkin.TextDim, alpha));
                    }
                }

                // El número del hueco: dentro si está vacío; si no, en el borde de arriba del emblema.
                var ink = held ? HudSkin.Accent : item != null ? HudSkin.Text : HudSkin.TextDim;
                float cap = HudSkin.TS(18f);
                var at = item == null ? new Rect(center.x - cap, center.y - cap * 0.5f, cap * 2f, cap) : new Rect(center.x - cap, r.y - cap * 0.92f, cap * 2f, cap);
                HudSkin.Shadowed(at, Numbers[i], HudSkin.Label(13f, HudGauge.Of(ink, alpha), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
            Caption(inventory, catalog != null ? catalog.Get(inventory.GetItem(slot)) : null, row, alpha);
        }

        /// <summary>Qué llevas en la mano y qué puedes hacer con ello.</summary>
        private static void Caption(PlayerInventory inventory, ItemDefinition item, float row, float alpha)
        {
            float key = HudSkin.TS(26f), gap = HudSkin.S(18f);
            Color text = HudGauge.Of(HudSkin.Text, alpha), dim = HudGauge.Of(HudSkin.TextDim, alpha);
            if (item == null)
            {
                const string change = "Cambiar de objeto";
                var style = HudSkin.Label(14f, dim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
                bool pad = ControlInput.IsGamepad;
                float keys = pad ? key * 2f + HudSkin.S(4f) : key, words = HudMeasure.Width(change, style), at = (Screen.width - keys - HudSkin.S(8f) - words) * 0.5f;
                InputPromptIcons.Draw(new Rect(at, row - key * 0.5f, key, key), pad ? "Previous" : "InventoryWheel", dim);
                if (pad) InputPromptIcons.Draw(new Rect(at + key + HudSkin.S(4f), row - key * 0.5f, key, key), "Next", dim);
                HudSkin.Shadowed(new Rect(at + keys + HudSkin.S(8f), row - key * 0.5f, words + 4f, key), change, style);
                return;
            }
            float fresh = Mathf.Clamp01((Time.unscaledTime - nameSince) / 0.18f); // el nombre entra al cambiar de objeto
            var name = HudSkin.Label(17f, HudGauge.Of(Color.Lerp(HudSkin.Accent, HudSkin.Text, fresh), alpha), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold);
            bool gun = item.Kind == ItemKind.Shotgun, empty = gun && inventory.RoundsIn(inventory.SelectedSlot) == 0;
            string called = !gun ? item.DisplayName : item.DisplayName + (empty ? " · vacía" : $" · {inventory.RoundsIn(inventory.SelectedSlot)} de 2");
            string useKey = empty ? "Battery" : "UseSelected", use = empty ? "Recargar" : UseLabel(item, inventory.IsHoldingLitFlare, PlayerInventory.ReadingCodeNote);
            float title = HudMeasure.Width(called, name), aim = item.CanAim ? InputPromptIcons.MeasureHint(key, "Apuntar", 14f) + gap : 0f;
            float x = (Screen.width - title - gap - aim - (use == null ? 0f : InputPromptIcons.MeasureHint(key, use, 14f) + gap) - InputPromptIcons.MeasureHint(key, "Soltar", 14f)) * 0.5f;
            HudSkin.Shadowed(new Rect(x, row - key * 0.5f, title + 4f, key), called, name);
            x += title + gap;
            if (item.CanAim) x += InputPromptIcons.DrawHint(x, row, key, "Aim", "Apuntar", text, dim, 14f) + gap;
            if (use != null) x += InputPromptIcons.DrawHint(x, row, key, useKey, use, text, dim, 14f) + gap;
            InputPromptIcons.DrawHint(x, row, key, "Drop", "Soltar", text, dim, 14f);
        }
    }
}
