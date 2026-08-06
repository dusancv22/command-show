using System;
using System.Drawing;
using Rhino.Display;
using Rhino.Geometry;

namespace Command_Show
{
    internal sealed class CommandOverlayConduit : DisplayConduit
    {
        private readonly CommandOverlayController _controller;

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
            var measured = MeasureText(e.Display, text, textHeight, ref fontName);
            var syntheticBold = settings.Bold && !hasTypeface;
            var boldExtra = syntheticBold ? 1 : 0;
            var textWidth = Math.Max(1, measured.Width + boldExtra);
            var textHeightPixels = Math.Max(1, measured.Height);
            var input = settings.ShowTypedInput ? snapshot.CommandInput : string.Empty;
            var hasInput = !string.IsNullOrEmpty(input);
            var inputHeight = settings.InputFontSize;
            var inputBounds = hasInput
                ? MeasureText(e.Display, input, inputHeight, ref fontName)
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
                DrawTextWithWeight(e.Display, input, settings.TextColor, inputOrigin, inputHeight, fontName, false);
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

    }
}
