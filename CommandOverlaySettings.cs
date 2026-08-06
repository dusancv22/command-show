using System;
using System.Drawing;
using Rhino;

namespace Command_Show
{
    internal enum OverlayPosition
    {
        TopLeft,
        TopCenter,
        TopRight,
        BottomLeft,
        BottomCenter,
        BottomRight
    }

    internal sealed class CommandOverlaySettings
    {
        private const string SettingsSection = "CommandOverlay";
        private const string EnabledKey = "Enabled";
        private const string FontNameKey = "FontName";
        private const string FontTypefaceKey = "FontTypeface";
        private const string FontSizeKey = "FontSize";
        private const string BoldKey = "Bold";
        private const string ShowTypedInputKey = "ShowTypedInput";
        private const string InputSpacingKey = "InputSpacing";
        private const string InputFontSizeKey = "InputFontSize";
        private const string InputPaddingXKey = "InputPaddingX";
        private const string InputPaddingYKey = "InputPaddingY";
        private const string ShowHeldKeysKey = "ShowHeldKeys";
        private const string TextColorKey = "TextColor";
        private const string BackgroundColorKey = "BackgroundColor";
        private const string BackgroundOpacityKey = "BackgroundOpacity";
        private const string ShowBackgroundKey = "ShowBackground";
        private const string PaddingKey = "Padding";
        private const string HorizontalPaddingKey = "HorizontalPadding";
        private const string VerticalPaddingKey = "VerticalPadding";
        private const string CornerRadiusKey = "CornerRadius";
        private const string BorderColorKey = "BorderColor";
        private const string BorderWidthKey = "BorderWidth";
        private const string MinWidthKey = "MinWidth";
        private const string MinHeightKey = "MinHeight";
        private const string MarginKey = "Margin";
        private const string PositionKey = "Position";
        private const string HideDelayMsKey = "HideDelayMs";

        public bool Enabled { get; set; } = true;
        public string FontName { get; set; } = "Arial";
        public string FontTypeface { get; set; } = string.Empty;
        public int FontSize { get; set; } = 24;
        public bool Bold { get; set; } = true;
        public bool ShowTypedInput { get; set; } = true;
        public int InputSpacing { get; set; } = 8;
        public int InputFontSize { get; set; } = 17;
        public int InputPaddingX { get; set; } = 8;
        public int InputPaddingY { get; set; } = 5;
        public bool ShowHeldKeys { get; set; } = true;
        public Color TextColor { get; set; } = Color.White;
        public Color BackgroundColor { get; set; } = Color.Black;
        public int BackgroundOpacity { get; set; } = 180;
        public bool ShowBackground { get; set; } = true;
        public int HorizontalPadding { get; set; } = 16;
        public int VerticalPadding { get; set; } = 10;
        public int CornerRadius { get; set; } = 8;
        public Color BorderColor { get; set; } = Color.White;
        public int BorderWidth { get; set; } = 0;
        public int MinWidth { get; set; } = 0;
        public int MinHeight { get; set; } = 0;
        public int Margin { get; set; } = 20;
        public OverlayPosition Position { get; set; } = OverlayPosition.TopRight;
        public int HideDelayMs { get; set; } = 3000;

        public static CommandOverlaySettings Load(PersistentSettings settings)
        {
            var result = new CommandOverlaySettings();
            if (settings == null)
                return result;

            try
            {
                if (!settings.TryGetChild(SettingsSection, out var child))
                    return result;

                result.Enabled = child.GetBool(EnabledKey, result.Enabled);
                result.FontName = child.GetString(FontNameKey, result.FontName);
                result.FontTypeface = child.GetString(FontTypefaceKey, result.FontTypeface);
                result.FontSize = child.GetInteger(FontSizeKey, result.FontSize);
                result.Bold = child.GetBool(BoldKey, result.Bold);
                result.ShowTypedInput = child.GetBool(ShowTypedInputKey, result.ShowTypedInput);
                result.InputSpacing = child.GetInteger(InputSpacingKey, result.InputSpacing);
                result.InputFontSize = child.GetInteger(InputFontSizeKey, result.InputFontSize);
                result.InputPaddingX = child.GetInteger(InputPaddingXKey, result.InputPaddingX);
                result.InputPaddingY = child.GetInteger(InputPaddingYKey, result.InputPaddingY);
                result.ShowHeldKeys = child.GetBool(ShowHeldKeysKey, result.ShowHeldKeys);
                result.MinWidth = child.GetInteger(MinWidthKey, result.MinWidth);
                result.MinHeight = child.GetInteger(MinHeightKey, result.MinHeight);
                result.Margin = child.GetInteger(MarginKey, result.Margin);
                result.BackgroundOpacity = child.GetInteger(BackgroundOpacityKey, result.BackgroundOpacity);
                result.ShowBackground = child.GetBool(ShowBackgroundKey, result.ShowBackground);
                result.HideDelayMs = child.GetInteger(HideDelayMsKey, result.HideDelayMs);
                result.CornerRadius = child.GetInteger(CornerRadiusKey, result.CornerRadius);
                result.BorderWidth = child.GetInteger(BorderWidthKey, result.BorderWidth);

                // Preserve the single padding value used by earlier versions.
                var legacyPadding = child.GetInteger(PaddingKey, result.HorizontalPadding);
                result.HorizontalPadding = child.GetInteger(HorizontalPaddingKey, legacyPadding);
                result.VerticalPadding = child.GetInteger(VerticalPaddingKey, legacyPadding);

                var positionName = child.GetString(PositionKey, result.Position.ToString());
                if (Enum.TryParse(positionName, true, out OverlayPosition position))
                    result.Position = position;

                if (child.TryGetColor(TextColorKey, out Color textColor))
                    result.TextColor = textColor;

                if (child.TryGetColor(BackgroundColorKey, out Color backgroundColor))
                    result.BackgroundColor = backgroundColor;

                if (child.TryGetColor(BorderColorKey, out Color borderColor))
                    result.BorderColor = borderColor;

            }
            catch
            {
                return new CommandOverlaySettings();
            }

            result.Normalize();
            return result;
        }

        public void Save(PersistentSettings settings)
        {
            if (settings == null)
                return;

            Normalize();
            try
            {
                var child = settings.TryGetChild(SettingsSection, out var existingChild)
                    ? existingChild
                    : settings.AddChild(SettingsSection);
                child.SetBool(EnabledKey, Enabled);
                child.SetString(FontNameKey, FontName);
                child.SetString(FontTypefaceKey, FontTypeface);
                child.SetInteger(FontSizeKey, FontSize);
                child.SetBool(BoldKey, Bold);
                child.SetBool(ShowTypedInputKey, ShowTypedInput);
                child.SetInteger(InputSpacingKey, InputSpacing);
                child.SetInteger(InputFontSizeKey, InputFontSize);
                child.SetInteger(InputPaddingXKey, InputPaddingX);
                child.SetInteger(InputPaddingYKey, InputPaddingY);
                child.SetBool(ShowHeldKeysKey, ShowHeldKeys);
                child.SetColor(TextColorKey, TextColor);
                child.SetColor(BackgroundColorKey, BackgroundColor);
                child.SetInteger(BackgroundOpacityKey, BackgroundOpacity);
                child.SetBool(ShowBackgroundKey, ShowBackground);
                child.SetInteger(HorizontalPaddingKey, HorizontalPadding);
                child.SetInteger(VerticalPaddingKey, VerticalPadding);
                child.SetInteger(CornerRadiusKey, CornerRadius);
                child.SetColor(BorderColorKey, BorderColor);
                child.SetInteger(BorderWidthKey, BorderWidth);
                child.SetInteger(MinWidthKey, MinWidth);
                child.SetInteger(MinHeightKey, MinHeight);
                child.SetInteger(MarginKey, Margin);
                child.SetString(PositionKey, Position.ToString());
                child.SetInteger(HideDelayMsKey, HideDelayMs);
            }
            catch
            {
                // A settings failure should never prevent Rhino from using the plug-in.
            }
        }

        public void Reset()
        {
            CopyFrom(new CommandOverlaySettings());
        }

        public CommandOverlaySettings Clone()
        {
            var clone = new CommandOverlaySettings();
            clone.CopyFrom(this);
            clone.Normalize();
            return clone;
        }

        private void CopyFrom(CommandOverlaySettings source)
        {
            Enabled = source.Enabled;
            FontName = source.FontName;
            FontTypeface = source.FontTypeface;
            FontSize = source.FontSize;
            Bold = source.Bold;
            ShowTypedInput = source.ShowTypedInput;
            InputSpacing = source.InputSpacing;
            InputFontSize = source.InputFontSize;
            InputPaddingX = source.InputPaddingX;
            InputPaddingY = source.InputPaddingY;
            ShowHeldKeys = source.ShowHeldKeys;
            TextColor = source.TextColor;
            BackgroundColor = source.BackgroundColor;
            BackgroundOpacity = source.BackgroundOpacity;
            ShowBackground = source.ShowBackground;
            HorizontalPadding = source.HorizontalPadding;
            VerticalPadding = source.VerticalPadding;
            CornerRadius = source.CornerRadius;
            BorderColor = source.BorderColor;
            BorderWidth = source.BorderWidth;
            MinWidth = source.MinWidth;
            MinHeight = source.MinHeight;
            Margin = source.Margin;
            Position = source.Position;
            HideDelayMs = source.HideDelayMs;
        }

        private void Normalize()
        {
            FontName = string.IsNullOrWhiteSpace(FontName) ? "Arial" : FontName.Trim();
            FontTypeface = (FontTypeface ?? string.Empty).Trim();
            FontSize = Clamp(FontSize, 8, 96);
            InputSpacing = Clamp(InputSpacing, 0, 40);
            InputFontSize = Clamp(InputFontSize, 8, 96);
            InputPaddingX = Clamp(InputPaddingX, 0, 120);
            InputPaddingY = Clamp(InputPaddingY, 0, 120);
            BackgroundOpacity = Clamp(BackgroundOpacity, 0, 255);
            HorizontalPadding = Clamp(HorizontalPadding, 0, 120);
            VerticalPadding = Clamp(VerticalPadding, 0, 120);
            CornerRadius = Clamp(CornerRadius, 0, 200);
            BorderWidth = Clamp(BorderWidth, 0, 12);
            MinWidth = Clamp(MinWidth, 0, 1200);
            MinHeight = Clamp(MinHeight, 0, 600);
            Margin = Clamp(Margin, 0, 400);
            HideDelayMs = Clamp(HideDelayMs, 0, 30000);

            if (!Enum.IsDefined(typeof(OverlayPosition), Position))
                Position = OverlayPosition.TopRight;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }
    }
}
