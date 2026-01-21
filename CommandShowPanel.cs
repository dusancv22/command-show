using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Eto.Drawing;
using Eto.Forms;

namespace Command_Show
{
    [Guid("5f7b8d13-3ef0-4f4e-a4d0-7fe59fcb9856")]
    public sealed class CommandShowPanel : Panel
    {
        private readonly CommandOverlaySettings _settings;
        private readonly CommandOverlayController _controller;
        private readonly ComboBox _fontName;
        private readonly NumericStepper _fontSize;
        private readonly CheckBox _bold;
        private readonly ColorPicker _textColor;
        private readonly ColorPicker _backgroundColor;
        private readonly Slider _backgroundOpacity;
        private readonly CheckBox _showBackground;
        private readonly NumericStepper _padding;
        private readonly NumericStepper _minWidth;
        private readonly NumericStepper _minHeight;
        private readonly NumericStepper _hideDelaySeconds;
        private readonly Panel _overlayPreview;
        private readonly Panel _previewSurface;
        private readonly Label _commandLabel;

        public CommandShowPanel()
        {
            _settings = Command_ShowPlugin.Instance?.OverlaySettings ?? new CommandOverlaySettings();
            _controller = Command_ShowPlugin.Instance?.OverlayController;

            _fontName = new ComboBox { Text = _settings.FontName };
            foreach (var name in GetFontNames())
                _fontName.Items.Add(name);

            _fontSize = new NumericStepper
            {
                MinValue = 8,
                MaxValue = 96,
                Increment = 1,
                Value = _settings.FontSize
            };

            _bold = new CheckBox { Text = "Bold", Checked = _settings.Bold };
            _textColor = new ColorPicker { Value = ToEtoColor(_settings.TextColor, 255) };
            _backgroundColor = new ColorPicker { Value = ToEtoColor(_settings.BackgroundColor, 255) };
            _backgroundOpacity = new Slider { MinValue = 0, MaxValue = 100, Value = AlphaToPercent(_settings.BackgroundOpacity) };
            _showBackground = new CheckBox { Text = "Show Background", Checked = _settings.ShowBackground };
            _padding = new NumericStepper { MinValue = 0, MaxValue = 80, Increment = 1, Value = _settings.Padding };
            _minWidth = new NumericStepper { MinValue = 0, MaxValue = 800, Increment = 10, Value = _settings.MinWidth };
            _minHeight = new NumericStepper { MinValue = 0, MaxValue = 400, Increment = 10, Value = _settings.MinHeight };
            _hideDelaySeconds = new NumericStepper
            {
                MinValue = 0,
                MaxValue = 30,
                Increment = 0.5,
                DecimalPlaces = 1,
                Value = _settings.HideDelayMs / 1000.0
            };

            _commandLabel = new Label { Text = "ExtrudeSrf", TextAlignment = TextAlignment.Right };
            _overlayPreview = new Panel { Content = _commandLabel };
            _previewSurface = new Panel
            {
                BackgroundColor = Color.FromArgb(255, 230, 230, 230),
                MinimumSize = new Size(280, 140)
            };

            var previewLayout = new TableLayout { Padding = new Padding(6), Spacing = new Size(0, 0) };
            var topRow = new TableRow();
            topRow.Cells.Add(new TableCell { ScaleWidth = true });
            topRow.Cells.Add(_overlayPreview);
            previewLayout.Rows.Add(topRow);
            previewLayout.Rows.Add(new TableRow { ScaleHeight = true });
            _previewSurface.Content = previewLayout;

            Content = BuildLayout();
            HookEvents();
            UpdatePreview();
        }

        private Control BuildLayout()
        {
            var layout = new DynamicLayout
            {
                Padding = new Padding(10),
                Spacing = new Size(6, 6)
            };

            layout.AddRow("Font", _fontName);
            layout.AddRow("Size", _fontSize);
            layout.AddRow(string.Empty, _bold);
            layout.AddRow("Text Color", _textColor);
            layout.AddRow("Background Color", _backgroundColor);
            layout.AddRow("Background Opacity", _backgroundOpacity);
            layout.AddRow(string.Empty, _showBackground);
            layout.AddRow("Padding", _padding);
            layout.AddRow("Min Width", _minWidth);
            layout.AddRow("Min Height", _minHeight);
            layout.AddRow("Hide Delay (s)", _hideDelaySeconds);
            layout.AddRow(new Label { Text = "Preview" });
            layout.Add(_previewSurface, true);

            return layout;
        }

        private void HookEvents()
        {
            _fontName.TextChanged += (_, __) => ApplyChange(() => _settings.FontName = _fontName.Text);
            _fontSize.ValueChanged += (_, __) => ApplyChange(() => _settings.FontSize = (int)_fontSize.Value);
            _bold.CheckedChanged += (_, __) => ApplyChange(() => _settings.Bold = _bold.Checked ?? false);
            _textColor.ValueChanged += (_, __) => ApplyChange(() => _settings.TextColor = ToSystemColor(_textColor.Value));
            _backgroundColor.ValueChanged += (_, __) => ApplyChange(() => _settings.BackgroundColor = ToSystemColor(_backgroundColor.Value));
            _backgroundOpacity.ValueChanged += (_, __) => ApplyChange(() => _settings.BackgroundOpacity = PercentToAlpha(_backgroundOpacity.Value));
            _showBackground.CheckedChanged += (_, __) => ApplyChange(() => _settings.ShowBackground = _showBackground.Checked ?? true);
            _padding.ValueChanged += (_, __) => ApplyChange(() => _settings.Padding = (int)_padding.Value);
            _minWidth.ValueChanged += (_, __) => ApplyChange(() => _settings.MinWidth = (int)_minWidth.Value);
            _minHeight.ValueChanged += (_, __) => ApplyChange(() => _settings.MinHeight = (int)_minHeight.Value);
            _hideDelaySeconds.ValueChanged += (_, __) =>
                ApplyChange(() => _settings.HideDelayMs = (int)Math.Round(_hideDelaySeconds.Value * 1000.0));
        }

        private void ApplyChange(Action update)
        {
            update();
            var plugin = Command_ShowPlugin.Instance;
            if (plugin != null)
                plugin.OverlaySettings?.Save(plugin.Settings);
            _controller?.ApplySettings();
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            var font = new Eto.Drawing.Font(_settings.FontName, _settings.FontSize,
                _settings.Bold ? FontStyle.Bold : FontStyle.None);
            _commandLabel.Font = font;
            _commandLabel.TextColor = ToEtoColor(_settings.TextColor, 255);

            var alpha = _settings.BackgroundOpacity;
            _overlayPreview.BackgroundColor = _settings.ShowBackground
                ? ToEtoColor(_settings.BackgroundColor, alpha)
                : Colors.Transparent;
            _overlayPreview.Padding = new Padding(_settings.Padding);
            _overlayPreview.MinimumSize = new Size(_settings.MinWidth, _settings.MinHeight);
        }

        private static IEnumerable<string> GetFontNames()
        {
            try
            {
                return System.Drawing.FontFamily.Families
                    .Select(f => f.Name)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new[] { "Arial" };
            }
        }

        private static int AlphaToPercent(int alpha)
        {
            return (int)Math.Round(alpha / 255.0 * 100);
        }

        private static int PercentToAlpha(int percent)
        {
            var clamped = Math.Max(0, Math.Min(100, percent));
            return (int)Math.Round(clamped / 100.0 * 255);
        }

        private static Color ToEtoColor(System.Drawing.Color color, int alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        private static System.Drawing.Color ToSystemColor(Color color)
        {
            var a = (int)Math.Round(color.A * 255);
            var r = (int)Math.Round(color.R * 255);
            var g = (int)Math.Round(color.G * 255);
            var b = (int)Math.Round(color.B * 255);
            return System.Drawing.Color.FromArgb(a, r, g, b);
        }
    }
}
