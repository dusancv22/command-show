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
            var line = snapshot.CommandName;
            if (string.IsNullOrWhiteSpace(line))
                return;

            var fontName = string.IsNullOrWhiteSpace(settings.FontName) ? "Arial" : settings.FontName;
            var textHeight = Math.Max(10, settings.FontSize);
            var rect = e.Display.Measure2dText(line, new Point2d(0, 0), false, 0, textHeight, fontName);
            rect.Width = Math.Max(1, rect.Width);
            rect.Height = Math.Max(1, rect.Height);

            var boldOffset = settings.Bold ? 1 : 0;
            var textRect = rect;
            if (boldOffset > 0)
            {
                textRect.X -= boldOffset;
                textRect.Width += boldOffset;
            }

            var viewport = e.Viewport;
            var size = viewport.Size;
            var anchorX = size.Width - settings.Margin;
            var anchorY = settings.Margin;

            textRect.Offset(
                anchorX - settings.Padding - textRect.Right,
                anchorY + settings.Padding - textRect.Top);

            var boxLeft = textRect.Left - settings.Padding;
            var boxTop = textRect.Top - settings.Padding;
            var boxRight = textRect.Right + settings.Padding;
            var boxBottom = textRect.Bottom + settings.Padding;

            var boxWidth = boxRight - boxLeft;
            var boxHeight = boxBottom - boxTop;

            if (boxWidth < settings.MinWidth)
            {
                boxLeft = boxRight - settings.MinWidth;
                boxWidth = settings.MinWidth;
            }

            if (boxHeight < settings.MinHeight)
            {
                boxBottom = boxTop + settings.MinHeight;
                boxHeight = settings.MinHeight;
            }

            var boxRect = new Rectangle(
                Math.Max(0, boxLeft),
                Math.Max(0, boxTop),
                Math.Max(1, boxWidth),
                Math.Max(1, boxHeight));

            if (settings.ShowBackground)
            {
                var backgroundColor = Color.FromArgb(
                    ClampAlpha(settings.BackgroundOpacity),
                    settings.BackgroundColor);

                e.Display.Draw2dRectangle(boxRect, Color.Transparent, 0, backgroundColor);
            }

            var textColor = settings.TextColor;
            var point = new Point2d(
                textRect.Left - rect.Left + boldOffset,
                textRect.Top - rect.Top);
            DrawTextWithWeight(e.Display, line, textColor, point, textHeight, fontName, settings.Bold);
        }

        private static void DrawTextWithWeight(DisplayPipeline pipeline, string text, Color color, Point2d point, int height, string fontName, bool bold)
        {
            pipeline.Draw2dText(text, color, point, false, height, fontName);
            if (!bold)
                return;

            var offset = new Point2d(point.X - 1, point.Y);
            pipeline.Draw2dText(text, color, offset, false, height, fontName);
        }

        private static int ClampAlpha(int alpha)
        {
            if (alpha < 0)
                return 0;
            if (alpha > 255)
                return 255;
            return alpha;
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
