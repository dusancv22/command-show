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
        private const string PreviewCommand = "ExtrudeSrf";
        private const string PreviewInput = "30";

        private static readonly string[] PositionNames =
        {
            "Top left",
            "Top center",
            "Top right",
            "Bottom left",
            "Bottom center",
            "Bottom right"
        };

        private readonly CommandOverlaySettings _settings;
        private readonly CommandOverlayController _controller;
        private readonly UITimer _fontChangeTimer;
        private readonly CheckBox _enabled;
        private readonly ComboBox _fontName;
        private readonly NumericStepper _fontSize;
        private readonly DropDown _fontTypeface;
        private readonly ColorPicker _textColor;
        private readonly ColorPicker _backgroundColor;
        private readonly Slider _backgroundOpacity;
        private readonly Label _backgroundOpacityValue;
        private readonly CheckBox _showBackground;
        private readonly NumericStepper _horizontalPadding;
        private readonly NumericStepper _verticalPadding;
        private readonly NumericStepper _cornerRadius;
        private readonly NumericStepper _borderWidth;
        private readonly ColorPicker _borderColor;
        private readonly NumericStepper _minWidth;
        private readonly NumericStepper _minHeight;
        private readonly NumericStepper _margin;
        private readonly DropDown _position;
        private readonly NumericStepper _hideDelaySeconds;
        private readonly CheckBox _showTypedInput;
        private readonly NumericStepper _inputSpacing;
        private readonly NumericStepper _inputFontSize;
        private readonly NumericStepper _inputPaddingX;
        private readonly NumericStepper _inputPaddingY;
        private readonly CheckBox _showHeldKeys;
        private readonly CommandPreview _preview;
        private bool _updatingControls;

        public CommandShowPanel()
        {
            _settings = Command_ShowPlugin.Instance?.OverlaySettings ?? new CommandOverlaySettings();
            _controller = Command_ShowPlugin.Instance?.OverlayController;

            _enabled = new CheckBox { Text = "Enable command overlay" };
            _fontName = new ComboBox { AutoComplete = true };
            foreach (var name in GetFontNames())
                _fontName.Items.Add(name);

            _fontChangeTimer = new UITimer { Interval = 0.2 };
            _fontChangeTimer.Elapsed += (_, __) => CommitFontChange();
            UnLoad += (_, __) => _fontChangeTimer.Stop();

            _fontSize = CreateStepper(8, 96, 1);
            _fontTypeface = new DropDown();
            _textColor = new ColorPicker();

            _showBackground = new CheckBox { Text = "Show background" };
            _backgroundColor = new ColorPicker();
            _backgroundOpacity = new Slider { MinValue = 0, MaxValue = 100 };
            _backgroundOpacityValue = new Label { Width = 42, TextAlignment = TextAlignment.Right };
            _horizontalPadding = CreateStepper(0, 120, 1);
            _verticalPadding = CreateStepper(0, 120, 1);
            _cornerRadius = CreateStepper(0, 200, 1);
            _borderWidth = CreateStepper(0, 12, 1);
            _borderColor = new ColorPicker();
            _minWidth = CreateStepper(0, 1200, 10);
            _minHeight = CreateStepper(0, 600, 10);

            _position = new DropDown();
            foreach (var name in PositionNames)
                _position.Items.Add(name);

            _margin = CreateStepper(0, 400, 1);
            _hideDelaySeconds = CreateStepper(0, 30, 0.5, 1);
            _showTypedInput = new CheckBox { Text = "Show typed command input" };
            _inputSpacing = CreateStepper(0, 40, 1);
            _inputFontSize = CreateStepper(8, 96, 1);
            _inputPaddingX = CreateStepper(0, 120, 1);
            _inputPaddingY = CreateStepper(0, 120, 1);
            _showHeldKeys = new CheckBox { Text = "Show held Shift, Ctrl, Alt, and Tab keys" };
            _preview = new CommandPreview(_settings)
            {
                MinimumSize = new Size(300, 160)
            };

            SyncControlsFromSettings();
            Content = BuildLayout();
            HookEvents();
            UpdatePreview();
        }

        private Control BuildLayout()
        {
            var typography = CreateSettingsLayout();
            typography.AddRow("Font family", _fontName);
            typography.AddRow("Typeface", _fontTypeface);
            typography.AddRow("Font size", _fontSize);
            typography.AddRow("Text color", _textColor);

            var background = CreateSettingsLayout();
            background.AddRow(string.Empty, _showBackground);
            background.AddRow("Fill color", _backgroundColor);
            background.AddRow("Opacity", BuildOpacityControl());
            background.AddRow("Padding X", _horizontalPadding);
            background.AddRow("Padding Y", _verticalPadding);
            background.AddRow("Corner radius", _cornerRadius);
            background.AddRow("Border width", _borderWidth);
            background.AddRow("Border color", _borderColor);
            background.AddRow("Minimum width", _minWidth);
            background.AddRow("Minimum height", _minHeight);

            var placement = CreateSettingsLayout();
            placement.AddRow("Position", _position);
            placement.AddRow("Viewport margin", _margin);
            placement.AddRow("Display time (s)", _hideDelaySeconds);
            placement.AddRow(string.Empty, _showHeldKeys);

            var typedInput = CreateSettingsLayout();
            typedInput.AddRow(string.Empty, _showTypedInput);
            typedInput.AddRow("Font size", _inputFontSize);
            typedInput.AddRow("Padding X", _inputPaddingX);
            typedInput.AddRow("Padding Y", _inputPaddingY);
            typedInput.AddRow("Row spacing (px)", _inputSpacing);

            var reset = new Button { Text = "Reset to defaults" };
            reset.Click += (_, __) => ResetSettings();
            var showTest = new Button { Text = "Show test overlay" };
            showTest.Click += (_, __) => _controller?.ShowTestOverlay(PreviewCommand);

            var previewLayout = new DynamicLayout
            {
                Padding = new Padding(4),
                Spacing = new Size(6, 6)
            };
            previewLayout.Add(_preview, true);
            previewLayout.AddSeparateRow(null, showTest);

            var root = new DynamicLayout
            {
                Padding = new Padding(12),
                Spacing = new Size(8, 8)
            };

            root.AddRow(new Label
            {
                Text = "Command overlay",
                Font = SystemFonts.Bold(14)
            });
            root.AddRow(new Label
            {
                Text = "Changes apply immediately and are saved automatically.",
                TextColor = Colors.Gray
            });
            root.AddRow(_enabled);
            root.AddRow(CreateGroup("Preview", previewLayout));
            root.AddRow(CreateGroup("Typography", typography));
            root.AddRow(CreateGroup("Background shape", background));
            root.AddRow(CreateGroup("Typed input row", typedInput));
            // "&&" shows a literal "&"; a single "&" marks a keyboard shortcut and is hidden.
            root.AddRow(CreateGroup("Placement && timing", placement));
            root.AddSeparateRow(null, reset);
            root.AddRow(null);

            return new Scrollable
            {
                Border = BorderType.None,
                ExpandContentWidth = true,
                Content = root
            };
        }

        private Control BuildOpacityControl()
        {
            return new TableLayout
            {
                Spacing = new Size(6, 0),
                Rows =
                {
                    new TableRow(
                        new TableCell(_backgroundOpacity, true),
                        new TableCell(_backgroundOpacityValue))
                }
            };
        }

        private void HookEvents()
        {
            _enabled.CheckedChanged += (_, __) => ApplyChange(() => _settings.Enabled = _enabled.Checked ?? true);
            _fontName.TextChanged += (_, __) => ScheduleFontChange();
            _fontName.SelectedIndexChanged += (_, __) => ScheduleFontChange();
            _fontName.DropDownClosed += (_, __) => CommitFontChange();
            _fontName.LostFocus += (_, __) => CommitFontChange();
            _fontTypeface.SelectedIndexChanged += (_, __) => ApplyTypefaceChange();
            _fontSize.ValueChanged += (_, __) => ApplyChange(() => _settings.FontSize = (int)_fontSize.Value);
            _textColor.ValueChanged += (_, __) => ApplyChange(() => _settings.TextColor = ToSystemColor(_textColor.Value));
            _showBackground.CheckedChanged += (_, __) => ApplyChange(() => _settings.ShowBackground = _showBackground.Checked ?? true);
            _backgroundColor.ValueChanged += (_, __) => ApplyChange(() => _settings.BackgroundColor = ToSystemColor(_backgroundColor.Value));
            _backgroundOpacity.ValueChanged += (_, __) => ApplyChange(() => _settings.BackgroundOpacity = PercentToAlpha(_backgroundOpacity.Value));
            _horizontalPadding.ValueChanged += (_, __) => ApplyChange(() => _settings.HorizontalPadding = (int)_horizontalPadding.Value);
            _verticalPadding.ValueChanged += (_, __) => ApplyChange(() => _settings.VerticalPadding = (int)_verticalPadding.Value);
            _cornerRadius.ValueChanged += (_, __) => ApplyChange(() => _settings.CornerRadius = (int)_cornerRadius.Value);
            _borderWidth.ValueChanged += (_, __) => ApplyChange(() => _settings.BorderWidth = (int)_borderWidth.Value);
            _borderColor.ValueChanged += (_, __) => ApplyChange(() => _settings.BorderColor = ToSystemColor(_borderColor.Value));
            _minWidth.ValueChanged += (_, __) => ApplyChange(() => _settings.MinWidth = (int)_minWidth.Value);
            _minHeight.ValueChanged += (_, __) => ApplyChange(() => _settings.MinHeight = (int)_minHeight.Value);
            _margin.ValueChanged += (_, __) => ApplyChange(() => _settings.Margin = (int)_margin.Value);
            _position.SelectedIndexChanged += (_, __) => ApplyChange(() =>
            {
                if (_position.SelectedIndex >= 0)
                    _settings.Position = (OverlayPosition)_position.SelectedIndex;
            });
            _hideDelaySeconds.ValueChanged += (_, __) => ApplyChange(() =>
                _settings.HideDelayMs = (int)Math.Round(_hideDelaySeconds.Value * 1000.0));
            _showTypedInput.CheckedChanged += (_, __) => ApplyChange(() =>
                _settings.ShowTypedInput = _showTypedInput.Checked ?? true);
            _inputSpacing.ValueChanged += (_, __) => ApplyChange(() =>
                _settings.InputSpacing = (int)_inputSpacing.Value);
            _inputFontSize.ValueChanged += (_, __) => ApplyChange(() =>
                _settings.InputFontSize = (int)_inputFontSize.Value);
            _inputPaddingX.ValueChanged += (_, __) => ApplyChange(() =>
                _settings.InputPaddingX = (int)_inputPaddingX.Value);
            _inputPaddingY.ValueChanged += (_, __) => ApplyChange(() =>
                _settings.InputPaddingY = (int)_inputPaddingY.Value);
            _showHeldKeys.CheckedChanged += (_, __) => ApplyChange(() =>
                _settings.ShowHeldKeys = _showHeldKeys.Checked ?? true);
        }

        private void ApplyChange(Action update)
        {
            if (_updatingControls)
                return;

            update();
            SaveAndRefresh();
        }

        private void ScheduleFontChange()
        {
            if (_updatingControls)
                return;

            _fontChangeTimer.Stop();
            _fontChangeTimer.Start();
        }

        private void CommitFontChange()
        {
            _fontChangeTimer.Stop();
            if (_updatingControls)
                return;

            var fontName = (_fontName.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(fontName))
                return;

            _updatingControls = true;
            try
            {
                _settings.FontName = fontName;
                RefreshTypefaceItems();
                _settings.FontTypeface = GetSelectedTypefaceName();
                _settings.Bold = string.IsNullOrEmpty(_settings.FontTypeface) && _settings.Bold;
            }
            finally
            {
                _updatingControls = false;
            }

            SaveAndRefresh();
        }

        private void ApplyTypefaceChange()
        {
            if (_updatingControls)
                return;

            ApplyChange(() =>
            {
                _settings.FontTypeface = GetSelectedTypefaceName();
                _settings.Bold = false;
            });
        }

        private void ResetSettings()
        {
            _settings.Reset();
            SyncControlsFromSettings();
            SaveAndRefresh();
        }

        private void SaveAndRefresh()
        {
            var plugin = Command_ShowPlugin.Instance;
            if (plugin != null)
            {
                plugin.OverlaySettings?.Save(plugin.Settings);
                plugin.SaveSettings();
            }
            _controller?.ApplySettings();
            UpdatePreview();
        }

        private void SyncControlsFromSettings()
        {
            _updatingControls = true;
            try
            {
                _enabled.Checked = _settings.Enabled;
                _fontName.Text = _settings.FontName;
                RefreshTypefaceItems();
                _fontSize.Value = _settings.FontSize;
                _textColor.Value = ToEtoColor(_settings.TextColor, 255);
                _showBackground.Checked = _settings.ShowBackground;
                _backgroundColor.Value = ToEtoColor(_settings.BackgroundColor, 255);
                _backgroundOpacity.Value = AlphaToPercent(_settings.BackgroundOpacity);
                _horizontalPadding.Value = _settings.HorizontalPadding;
                _verticalPadding.Value = _settings.VerticalPadding;
                _cornerRadius.Value = _settings.CornerRadius;
                _borderWidth.Value = _settings.BorderWidth;
                _borderColor.Value = ToEtoColor(_settings.BorderColor, 255);
                _minWidth.Value = _settings.MinWidth;
                _minHeight.Value = _settings.MinHeight;
                _margin.Value = _settings.Margin;
                _position.SelectedIndex = (int)_settings.Position;
                _hideDelaySeconds.Value = _settings.HideDelayMs / 1000.0;
                _showTypedInput.Checked = _settings.ShowTypedInput;
                _inputSpacing.Value = _settings.InputSpacing;
                _inputFontSize.Value = _settings.InputFontSize;
                _inputPaddingX.Value = _settings.InputPaddingX;
                _inputPaddingY.Value = _settings.InputPaddingY;
                _showHeldKeys.Checked = _settings.ShowHeldKeys;
            }
            finally
            {
                _updatingControls = false;
            }
        }

        private void UpdatePreview()
        {
            var showBackground = _settings.ShowBackground;
            _backgroundColor.Enabled = showBackground;
            _backgroundOpacity.Enabled = showBackground;
            _horizontalPadding.Enabled = showBackground;
            _verticalPadding.Enabled = showBackground;
            _cornerRadius.Enabled = showBackground;
            _borderWidth.Enabled = showBackground;
            _borderColor.Enabled = showBackground && _settings.BorderWidth > 0;
            _minWidth.Enabled = showBackground;
            _minHeight.Enabled = showBackground;
            _inputSpacing.Enabled = _settings.ShowTypedInput;
            _inputFontSize.Enabled = _settings.ShowTypedInput;
            _inputPaddingX.Enabled = _settings.ShowTypedInput;
            _inputPaddingY.Enabled = _settings.ShowTypedInput;
            _backgroundOpacityValue.Text = $"{AlphaToPercent(_settings.BackgroundOpacity)}%";
            _preview.Invalidate();
            if (_preview.Size.Width > 0 && _preview.Size.Height > 0)
                _preview.Update(new Rectangle(0, 0, _preview.Size.Width, _preview.Size.Height));
        }

        private static DynamicLayout CreateSettingsLayout()
        {
            return new DynamicLayout
            {
                Padding = new Padding(8),
                Spacing = new Size(8, 6)
            };
        }

        private static GroupBox CreateGroup(string title, Control content)
        {
            return new GroupBox
            {
                Text = title,
                Content = content
            };
        }

        private static NumericStepper CreateStepper(double min, double max, double increment, int decimals = 0)
        {
            return new NumericStepper
            {
                MinValue = min,
                MaxValue = max,
                Increment = increment,
                DecimalPlaces = decimals
            };
        }

        private static IEnumerable<string> GetFontNames()
        {
            try
            {
                return Fonts.AvailableFontFamilies
                    .Select(font => font.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch
            {
                return new[] { "Arial" };
            }
        }

        private void RefreshTypefaceItems()
        {
            var requested = _settings.FontTypeface;
            _fontTypeface.Items.Clear();

            var family = FindFontFamily(_settings.FontName);
            var typefaces = family?.Typefaces
                .OrderBy(typeface => typeface.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray() ?? Array.Empty<FontTypeface>();

            foreach (var typeface in typefaces)
                _fontTypeface.Items.Add(typeface.Name);

            if (typefaces.Length == 0)
            {
                _fontTypeface.Items.Add("Regular");
                _fontTypeface.SelectedIndex = 0;
                _settings.FontTypeface = string.Empty;
                return;
            }

            var selectedIndex = Array.FindIndex(typefaces, typeface =>
                string.Equals(typeface.Name, requested, StringComparison.OrdinalIgnoreCase));

            if (selectedIndex < 0 && _settings.Bold)
            {
                selectedIndex = Array.FindIndex(typefaces, typeface =>
                    typeface.Bold && !typeface.Italic);
            }

            if (selectedIndex < 0)
            {
                selectedIndex = Array.FindIndex(typefaces, typeface =>
                    !typeface.Bold && !typeface.Italic);
            }

            _fontTypeface.SelectedIndex = Math.Max(0, selectedIndex);
            _settings.FontTypeface = GetSelectedTypefaceName();
            _settings.Bold = false;
        }

        private string GetSelectedTypefaceName()
        {
            var index = _fontTypeface.SelectedIndex;
            return index >= 0 && index < _fontTypeface.Items.Count
                ? _fontTypeface.Items[index].Text
                : string.Empty;
        }

        private static FontFamily FindFontFamily(string familyName)
        {
            try
            {
                return Fonts.AvailableFontFamilies.FirstOrDefault(family =>
                    string.Equals(family.Name, familyName, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return null;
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
            return Color.FromArgb(color.R, color.G, color.B, alpha);
        }

        private static System.Drawing.Color ToSystemColor(Color color)
        {
            var a = (int)Math.Round(color.A * 255);
            var r = (int)Math.Round(color.R * 255);
            var g = (int)Math.Round(color.G * 255);
            var b = (int)Math.Round(color.B * 255);
            return System.Drawing.Color.FromArgb(a, r, g, b);
        }

        private sealed class CommandPreview : Drawable
        {
            private readonly CommandOverlaySettings _settings;

            internal CommandPreview(CommandOverlaySettings settings)
            {
                _settings = settings;
                Paint += OnPaint;
            }

            private void OnPaint(object sender, PaintEventArgs e)
            {
                var width = Math.Max(1, Size.Width);
                var height = Math.Max(1, Size.Height);
                e.Graphics.FillRectangle(Color.FromArgb(55, 58, 62, 255), 0, 0, width, height);

                using (var font = CreatePreviewFont(_settings.FontSize))
                using (var inputFont = CreatePreviewFont(_settings.InputFontSize))
                {
                    var previewCommand = _settings.ShowHeldKeys
                        ? $"{PreviewCommand} + Shift"
                        : PreviewCommand;
                    var measured = e.Graphics.MeasureString(font, previewCommand);
                    var showInput = _settings.ShowTypedInput;
                    var inputMeasured = showInput
                        ? e.Graphics.MeasureString(inputFont, PreviewInput)
                        : SizeF.Empty;
                    var boldExtra = _settings.Bold ? 1 : 0;
                    var textWidth = measured.Width + boldExtra;
                    var inputWidth = showInput ? inputMeasured.Width : 0;
                    var inputPixelHeight = showInput ? _settings.InputFontSize : 0;
                    var boxWidth = Math.Max(_settings.MinWidth, textWidth + (_settings.HorizontalPadding * 2));
                    var boxHeight = Math.Max(_settings.MinHeight, _settings.FontSize + (_settings.VerticalPadding * 2));
                    var inputPaddingX = _settings.InputPaddingX;
                    var inputPaddingY = _settings.InputPaddingY;
                    var inputBoxWidth = showInput ? inputWidth + (inputPaddingX * 2) : 0;
                    var inputBoxHeight = showInput ? inputPixelHeight + (inputPaddingY * 2) : 0;
                    var spacing = showInput ? _settings.InputSpacing : 0;
                    boxWidth = Math.Min(boxWidth, width);
                    boxHeight = Math.Min(boxHeight, height);
                    inputBoxWidth = Math.Min(inputBoxWidth, width);
                    inputBoxHeight = Math.Min(inputBoxHeight, height);
                    var stackWidth = Math.Max(boxWidth, inputBoxWidth);
                    var stackHeight = Math.Min(height, boxHeight + spacing + inputBoxHeight);

                    var stack = GetPreviewRectangle(width, height, stackWidth, stackHeight, _settings.Margin, _settings.Position);
                    var box = new RectangleF(
                        stack.X + ((stackWidth - boxWidth) / 2),
                        stack.Y,
                        boxWidth,
                        boxHeight);

                    if (_settings.ShowBackground)
                        DrawPreviewBackground(e.Graphics, box);

                    var textPoint = new PointF(
                        box.X + ((box.Width - textWidth) / 2),
                        box.Y + ((box.Height - measured.Height) / 2));
                    var textColor = ToEtoColor(_settings.TextColor, 255);
                    e.Graphics.DrawText(font, textColor, textPoint, previewCommand);
                    if (_settings.Bold)
                        e.Graphics.DrawText(font, textColor, new PointF(textPoint.X + 1, textPoint.Y), previewCommand);

                    if (showInput)
                    {
                        var inputBox = new RectangleF(
                            stack.X + ((stackWidth - inputBoxWidth) / 2),
                            box.Bottom + spacing,
                            inputBoxWidth,
                            inputBoxHeight);
                        if (_settings.ShowBackground)
                            DrawPreviewBackground(e.Graphics, inputBox);

                        var inputPoint = new PointF(
                            inputBox.X + ((inputBox.Width - inputWidth) / 2),
                            inputBox.Y + ((inputBox.Height - inputMeasured.Height) / 2));
                        e.Graphics.DrawText(inputFont, textColor, inputPoint, PreviewInput);
                    }
                }
            }

            private void DrawPreviewBackground(Graphics graphics, RectangleF box)
            {
                var radius = Math.Min(_settings.CornerRadius, Math.Min(box.Width, box.Height) / 2);
                using (var path = GraphicsPath.GetRoundRect(box, radius))
                {
                    graphics.FillPath(ToEtoColor(_settings.BackgroundColor, _settings.BackgroundOpacity), path);
                    if (_settings.BorderWidth > 0)
                    {
                        using (var pen = new Pen(ToEtoColor(_settings.BorderColor, 255), _settings.BorderWidth))
                            graphics.DrawPath(pen, path);
                    }
                }
            }

            private Font CreatePreviewFont(int pixelHeight)
            {
                // Eto uses typographic points; Rhino's viewport API uses pixel height.
                var sizeInPoints = Math.Max(1, pixelHeight * 72f / 96f);
                try
                {
                    var family = FindFontFamily(_settings.FontName);
                    var typeface = family?.Typefaces.FirstOrDefault(candidate =>
                        string.Equals(candidate.Name, _settings.FontTypeface, StringComparison.OrdinalIgnoreCase));

                    if (typeface != null)
                        return new Font(typeface, sizeInPoints, FontDecoration.None);

                    return family == null
                        ? new Font(_settings.FontName, sizeInPoints, FontStyle.None)
                        : new Font(family, sizeInPoints, FontStyle.None);
                }
                catch
                {
                    return new Font(FontFamilies.Sans, sizeInPoints, FontStyle.None);
                }
            }

            private static RectangleF GetPreviewRectangle(
                float viewportWidth,
                float viewportHeight,
                float width,
                float height,
                float margin,
                OverlayPosition position)
            {
                var centerX = (viewportWidth - width) / 2;
                var rightX = viewportWidth - margin - width;
                var bottomY = viewportHeight - margin - height;
                float x;
                float y;

                switch (position)
                {
                    case OverlayPosition.TopLeft:
                        x = margin;
                        y = margin;
                        break;
                    case OverlayPosition.TopCenter:
                        x = centerX;
                        y = margin;
                        break;
                    case OverlayPosition.BottomLeft:
                        x = margin;
                        y = bottomY;
                        break;
                    case OverlayPosition.BottomCenter:
                        x = centerX;
                        y = bottomY;
                        break;
                    case OverlayPosition.BottomRight:
                        x = rightX;
                        y = bottomY;
                        break;
                    default:
                        x = rightX;
                        y = margin;
                        break;
                }

                x = Math.Max(0, Math.Min(x, Math.Max(0, viewportWidth - width)));
                y = Math.Max(0, Math.Min(y, Math.Max(0, viewportHeight - height)));
                return new RectangleF(x, y, Math.Max(1, width), Math.Max(1, height));
            }
        }
    }
}
