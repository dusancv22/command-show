using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Rhino.Display;
using Rhino.Geometry;
using RhinoFont = Rhino.DocObjects.Font;

namespace Command_Show
{
    internal sealed class CommandOverlayConduit : DisplayConduit
    {
        private const int MaxCachedStyledTexts = 64;

        private readonly CommandOverlayController _controller;
        private readonly Dictionary<string, RhinoFont> _styledFonts =
            new Dictionary<string, RhinoFont>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, StyledText> _styledTexts =
            new Dictionary<string, StyledText>(StringComparer.Ordinal);

        internal CommandOverlayConduit(CommandOverlayController controller)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        protected override void DrawForeground(DrawEventArgs e)
        {
            if (!IsActiveViewport(e))
                return;

            var snapshot = _controller.GetSnapshot();
            if (!snapshot.IsVisible || string.IsNullOrWhiteSpace(snapshot.CommandName))
                return;

            var settings = snapshot.Settings;
            var text = string.IsNullOrEmpty(snapshot.HeldKeys)
                ? snapshot.CommandName
                : $"{snapshot.CommandName} + {snapshot.HeldKeys}";
            var textHeight = settings.FontSize;
            var hasTypeface = !string.IsNullOrWhiteSpace(settings.FontTypeface);
            var fontName = hasTypeface
                ? $"{settings.FontName} {settings.FontTypeface}"
                : settings.FontName;
            var styledFont = CanDrawStyledText(e) ? FindStyledFont(settings) : null;
            var styledText = GetStyledText(e.Display, text, textHeight, styledFont);
            var measured = styledText?.Bounds ?? MeasureText(e.Display, text, textHeight, ref fontName);
            var syntheticBold = styledText == null && settings.Bold && !hasTypeface;
            var boldExtra = syntheticBold ? 1 : 0;
            var textWidth = Math.Max(1, measured.Width + boldExtra);
            var textHeightPixels = Math.Max(1, measured.Height);
            var input = settings.ShowTypedInput ? snapshot.CommandInput : string.Empty;
            var hasInput = !string.IsNullOrEmpty(input);
            var inputHeight = settings.InputFontSize;
            var styledInput = hasInput ? GetStyledText(e.Display, input, inputHeight, styledFont) : null;
            var inputBounds = hasInput
                ? styledInput?.Bounds ?? MeasureText(e.Display, input, inputHeight, ref fontName)
                : Rectangle.Empty;
            var inputWidth = hasInput ? Math.Max(1, inputBounds.Width) : 0;
            var inputHeightPixels = hasInput ? Math.Max(1, inputBounds.Height) : 0;
            var boxWidth = Math.Max(settings.MinWidth, textWidth + (settings.HorizontalPadding * 2));
            var boxHeight = Math.Max(settings.MinHeight, textHeightPixels + (settings.VerticalPadding * 2));
            var inputPaddingX = settings.InputPaddingX;
            var inputPaddingY = settings.InputPaddingY;
            var inputBoxWidth = hasInput ? inputWidth + (inputPaddingX * 2) : 0;
            var inputBoxHeight = hasInput ? inputHeightPixels + (inputPaddingY * 2) : 0;
            var spacing = hasInput ? settings.InputSpacing : 0;
            var stackWidth = Math.Max(boxWidth, inputBoxWidth);
            var stackHeight = boxHeight + spacing + inputBoxHeight;
            var stack = GetOverlayRectangle(e.Viewport.Size, stackWidth, stackHeight, settings.Margin, settings.Position);
            var box = new Rectangle(
                stack.Left + ((stackWidth - boxWidth) / 2),
                stack.Top,
                boxWidth,
                boxHeight);

            if (settings.ShowBackground)
            {
                DrawBackground(e.Display, box, settings);
            }

            var textLeft = box.Left + ((box.Width - textWidth) / 2.0);
            var textTop = box.Top + ((box.Height - textHeightPixels) / 2.0);
            var origin = new Point2d(textLeft - measured.Left, textTop - measured.Top);
            if (styledText != null)
                DrawStyledText(e, styledText, settings.TextColor, origin);
            else
                DrawTextWithWeight(e.Display, text, settings.TextColor, origin, textHeight, fontName, syntheticBold);

            if (hasInput)
            {
                var inputBox = new Rectangle(
                    stack.Left + ((stackWidth - inputBoxWidth) / 2),
                    box.Bottom + spacing,
                    inputBoxWidth,
                    inputBoxHeight);
                if (settings.ShowBackground)
                {
                    DrawBackground(e.Display, inputBox, settings);
                }

                var inputLeft = inputBox.Left + ((inputBox.Width - inputWidth) / 2.0);
                var inputTop = inputBox.Top + ((inputBox.Height - inputHeightPixels) / 2.0);
                var inputOrigin = new Point2d(inputLeft - inputBounds.Left, inputTop - inputBounds.Top);
                if (styledInput != null)
                    DrawStyledText(e, styledInput, settings.TextColor, inputOrigin);
                else
                    DrawTextWithWeight(e.Display, input, settings.TextColor, inputOrigin, inputHeight, fontName, false);
            }
        }

        /// <summary>
        /// Bold and italic faces are drawn as 3D text, which doesn't line up with the overlay in layout
        /// details. Use 2D text there, and when printing.
        /// </summary>
        private static bool CanDrawStyledText(DrawEventArgs e)
        {
            return !e.Display.IsPrinting && !(Rhino.RhinoDoc.ActiveDoc?.Views?.ActiveView is RhinoPageView);
        }

        /// <summary>
        /// Finds the installed bold or italic face for the current settings, or null if 2D text can be used.
        /// Draw2dText only takes a font name, and draws names such as "Arial Bold" as the regular face.
        /// </summary>
        private RhinoFont FindStyledFont(CommandOverlaySettings settings)
        {
            // Before a typeface is saved, Bold means the family's Bold face, as in the panel preview.
            var typeface = !string.IsNullOrWhiteSpace(settings.FontTypeface)
                ? settings.FontTypeface
                : settings.Bold ? "Bold" : string.Empty;
            if (typeface.Length == 0)
                return null;

            var key = $"{settings.FontName}|{typeface}";
            if (_styledFonts.TryGetValue(key, out var font))
                return font;

            try
            {
                // The panel stores English face names, while FaceName follows the Windows region setting.
                font = RhinoFont.InstalledFonts(settings.FontName)?.FirstOrDefault(candidate =>
                    candidate != null &&
                    (candidate.Bold || candidate.Italic) &&
                    (string.Equals(candidate.EnglishFaceName, typeface, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(candidate.FaceName, typeface, StringComparison.OrdinalIgnoreCase)));
            }
            catch
            {
                font = null;
            }

            _styledFonts[key] = font;
            return font;
        }

        /// <summary>
        /// Measures text in a bold or italic face, in pixels relative to its baseline.
        /// Returns null if there is no such face or the text can't be measured, so 2D text is used instead.
        /// </summary>
        private StyledText GetStyledText(DisplayPipeline pipeline, string text, int height, RhinoFont font)
        {
            if (font == null)
                return null;

            var key = $"{font.QuartetName}|{font.Bold}|{font.Italic}|{height}|{text}";
            if (_styledTexts.TryGetValue(key, out var styledText))
                return styledText;

            try
            {
                styledText = MeasureStyledText(pipeline, text, height, font);
            }
            catch
            {
                styledText = null;
            }

            if (_styledTexts.Count >= MaxCachedStyledTexts)
                _styledTexts.Clear();
            _styledTexts[key] = styledText;
            return styledText;
        }

        private static StyledText MeasureStyledText(DisplayPipeline pipeline, string text, int height, RhinoFont font)
        {
            // Rhino sizes 3D text by capital height. Measure at 10x to keep sub-pixel precision.
            // A failed measurement returns an empty rectangle, so use 2D text instead.
            var capital = pipeline.Measure2dText("H", new Point2d(0, 0), false, 0, height * 10, font.QuartetName);
            if (capital.Height == 0)
                return null;
            var capHeight = Math.Abs(capital.Height) / 10.0;

            // Text3d.BoundingBox ignores the extra width of bold faces, so measure the glyph outlines.
            var style = (font.Bold ? 1 : 0) | (font.Italic ? 2 : 0);
            var outlines = Curve.CreateTextOutlines(
                text, font.QuartetName, capHeight, style, true, Plane.WorldXY, 1.0, 0.01);
            var box = BoundingBox.Empty;
            foreach (var outline in outlines)
            {
                box.Union(outline.GetBoundingBox(true));
                outline.Dispose();
            }

            if (!box.IsValid)
                return null;

            // Outlines have Y pointing up, but viewport pixels have Y pointing down.
            var bounds = Rectangle.FromLTRB(
                (int)Math.Floor(box.Min.X),
                (int)Math.Floor(-box.Max.Y),
                (int)Math.Ceiling(box.Max.X),
                (int)Math.Ceiling(-box.Min.Y));
            return new StyledText(text, font, capHeight, bounds);
        }

        private static void DrawStyledText(DrawEventArgs e, StyledText styledText, Color color, Point2d baseline)
        {
            // 3D text ignores 2D projections, so draw it on a plane facing the camera. Halfway between
            // the near and far planes, it can't be cut off by either one.
            const double sampleWidth = 100.0;
            var start = e.Viewport.ClientToWorld(baseline).PointAt(0.5);
            var end = e.Viewport.ClientToWorld(new Point2d(baseline.X + sampleWidth, baseline.Y)).PointAt(0.5);
            var unitsPerPixel = start.DistanceTo(end) / sampleWidth;
            var plane = new Plane(start, e.Viewport.CameraX, e.Viewport.CameraY);

            e.Display.PushDepthTesting(false);
            try
            {
                e.Display.Draw3dText(
                    styledText.Text,
                    color,
                    plane,
                    styledText.CapHeight * unitsPerPixel,
                    styledText.Font.QuartetName,
                    styledText.Font.Bold,
                    styledText.Font.Italic);
            }
            finally
            {
                e.Display.PopDepthTesting();
            }
        }

        private static Rectangle MeasureText(DisplayPipeline pipeline, string text, int height, ref string fontName)
        {
            try
            {
                return NormalizeTextBounds(
                    pipeline.Measure2dText(text, new Point2d(0, 0), false, 0, height, fontName));
            }
            catch
            {
                fontName = "Arial";
                return NormalizeTextBounds(
                    pipeline.Measure2dText(text, new Point2d(0, 0), false, 0, height, fontName));
            }
        }

        internal static Rectangle NormalizeTextBounds(Rectangle bounds)
        {
            var left = Math.Min(bounds.Left, bounds.Right);
            var top = Math.Min(bounds.Top, bounds.Bottom);
            var width = Math.Max(1, Math.Abs(bounds.Width));
            var height = Math.Max(1, Math.Abs(bounds.Height));
            return new Rectangle(left, top, width, height);
        }

        private static Rectangle GetOverlayRectangle(Size viewport, int width, int height, int margin, OverlayPosition position)
        {
            var centeredX = (viewport.Width - width) / 2;
            var rightX = viewport.Width - margin - width;
            var bottomY = viewport.Height - margin - height;

            int x;
            int y;
            switch (position)
            {
                case OverlayPosition.TopLeft:
                    x = margin;
                    y = margin;
                    break;
                case OverlayPosition.TopCenter:
                    x = centeredX;
                    y = margin;
                    break;
                case OverlayPosition.BottomLeft:
                    x = margin;
                    y = bottomY;
                    break;
                case OverlayPosition.BottomCenter:
                    x = centeredX;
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

            x = Math.Max(0, Math.Min(x, Math.Max(0, viewport.Width - width)));
            y = Math.Max(0, Math.Min(y, Math.Max(0, viewport.Height - height)));
            return new Rectangle(x, y, Math.Max(1, width), Math.Max(1, height));
        }

        private static void DrawBackground(DisplayPipeline pipeline, Rectangle box, CommandOverlaySettings settings)
        {
            var fill = Color.FromArgb(settings.BackgroundOpacity, settings.BackgroundColor);
            var stroke = settings.BorderWidth > 0 ? settings.BorderColor : Color.Transparent;
            var radius = Math.Min(settings.CornerRadius, Math.Min(box.Width, box.Height) / 2);

            if (radius > 0)
            {
                var center = new PointF(box.Left + (box.Width / 2f), box.Top + (box.Height / 2f));
                pipeline.DrawRoundedRectangle(
                    center,
                    box.Width,
                    box.Height,
                    radius,
                    stroke,
                    settings.BorderWidth,
                    fill);
                return;
            }

            pipeline.Draw2dRectangle(box, stroke, settings.BorderWidth, fill);
        }

        private static void DrawTextWithWeight(
            DisplayPipeline pipeline,
            string text,
            Color color,
            Point2d point,
            int height,
            string fontName,
            bool bold)
        {
            pipeline.Draw2dText(text, color, point, false, height, fontName);
            if (bold)
                pipeline.Draw2dText(text, color, new Point2d(point.X + 1, point.Y), false, height, fontName);
        }

        private static bool IsActiveViewport(DrawEventArgs e)
        {
            var activeView = Rhino.RhinoDoc.ActiveDoc?.Views?.ActiveView;
            if (activeView == null)
                return false;

            var activeViewport = activeView.ActiveViewport;
            return activeViewport != null && activeViewport.Id == e.Viewport.Id;
        }

        private sealed class StyledText
        {
            internal StyledText(string text, RhinoFont font, double capHeight, Rectangle bounds)
            {
                Text = text;
                Font = font;
                CapHeight = capHeight;
                Bounds = bounds;
            }

            internal string Text { get; }
            internal RhinoFont Font { get; }
            internal double CapHeight { get; }
            internal Rectangle Bounds { get; }
        }
    }
}
