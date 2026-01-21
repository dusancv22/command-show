using System.Drawing;
using Rhino;

namespace Command_Show
{
    internal sealed class CommandOverlaySettings
    {
        private const string SettingsSection = "CommandOverlay";
        private const string FontNameKey = "FontName";
        private const string FontSizeKey = "FontSize";
        private const string BoldKey = "Bold";
        private const string TextColorKey = "TextColor";
        private const string BackgroundColorKey = "BackgroundColor";
        private const string BackgroundOpacityKey = "BackgroundOpacity";
        private const string ShowBackgroundKey = "ShowBackground";
        private const string PaddingKey = "Padding";
        private const string MinWidthKey = "MinWidth";
        private const string MinHeightKey = "MinHeight";
        private const string MarginKey = "Margin";
        private const string HideDelayMsKey = "HideDelayMs";

        public string FontName { get; set; } = "Arial";
        public int FontSize { get; set; } = 24;
        public bool Bold { get; set; } = true;
        public Color TextColor { get; set; } = Color.White;
        public Color BackgroundColor { get; set; } = Color.Black;
        public int BackgroundOpacity { get; set; } = 160;
        public bool ShowBackground { get; set; } = true;
        public int Padding { get; set; } = 10;
        public int MinWidth { get; set; } = 0;
        public int MinHeight { get; set; } = 0;
        public int Margin { get; set; } = 20;
        public int HideDelayMs { get; set; } = 3000;

        public static CommandOverlaySettings Load(PersistentSettings settings)
        {
            var result = new CommandOverlaySettings();
            if (settings == null)
                return result;

            try
            {
                var child = settings.GetChild(SettingsSection);
                result.FontName = child.GetString(FontNameKey, result.FontName);
                result.FontSize = child.GetInteger(FontSizeKey, result.FontSize);
                result.Bold = child.GetBool(BoldKey, result.Bold);
                result.Padding = child.GetInteger(PaddingKey, result.Padding);
                result.MinWidth = child.GetInteger(MinWidthKey, result.MinWidth);
                result.MinHeight = child.GetInteger(MinHeightKey, result.MinHeight);
                result.Margin = child.GetInteger(MarginKey, result.Margin);
                result.BackgroundOpacity = child.GetInteger(BackgroundOpacityKey, result.BackgroundOpacity);
                result.ShowBackground = child.GetBool(ShowBackgroundKey, result.ShowBackground);
                result.HideDelayMs = child.GetInteger(HideDelayMsKey, result.HideDelayMs);

                if (child.TryGetColor(TextColorKey, out System.Drawing.Color textColor))
                    result.TextColor = textColor;

                if (child.TryGetColor(BackgroundColorKey, out System.Drawing.Color backgroundColor))
                    result.BackgroundColor = backgroundColor;
            }
            catch
            {
                return result;
            }

            return result;
        }

        public void Save(PersistentSettings settings)
        {
            if (settings == null)
                return;

            try
            {
                var child = settings.GetChild(SettingsSection);
                child.SetString(FontNameKey, FontName ?? string.Empty);
                child.SetInteger(FontSizeKey, FontSize);
                child.SetBool(BoldKey, Bold);
                child.SetColor(TextColorKey, TextColor);
                child.SetColor(BackgroundColorKey, BackgroundColor);
                child.SetInteger(BackgroundOpacityKey, BackgroundOpacity);
                child.SetBool(ShowBackgroundKey, ShowBackground);
                child.SetInteger(PaddingKey, Padding);
                child.SetInteger(MinWidthKey, MinWidth);
                child.SetInteger(MinHeightKey, MinHeight);
                child.SetInteger(MarginKey, Margin);
                child.SetInteger(HideDelayMsKey, HideDelayMs);
            }
            catch
            {
                // Ignore settings failures to avoid blocking plugin load.
            }
        }
    }
}
