using System.Windows;
using System.Windows.Media;

namespace SchoolDesk.Controls;

public sealed class DocxShapeElement : FrameworkElement
{
    public string Preset { get; }
    public Color FillColor { get; }
    public Color StrokeColor { get; }
    public double StrokeWidth { get; }

    public DocxShapeElement(
        string preset,
        double width = 150,
        double height = 66,
        Color? fillColor = null,
        Color? strokeColor = null,
        double strokeWidth = 2)
    {
        Preset = preset;
        Width = double.IsFinite(width) && width > 0 ? Math.Clamp(width, 24, 560) : 150;
        Height = double.IsFinite(height) && height > 0 ? Math.Clamp(height, 18, 720) : 66;
        FillColor = fillColor ?? Color.FromRgb(62, 53, 89);
        StrokeColor = strokeColor ?? Color.FromRgb(167, 139, 250);
        StrokeWidth = double.IsFinite(strokeWidth) ? Math.Clamp(strokeWidth, .5, 12) : 2;
        ToolTip = preset switch
        {
            "ellipse" => "Ellipse · forme vectorielle",
            "line" => "Ligne · forme vectorielle",
            "rightArrow" => "Flèche · forme vectorielle",
            "roundRect" => "Rectangle arrondi · forme vectorielle",
            _ => "Rectangle · forme vectorielle"
        };
        Focusable = true;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var fill = Preset == "line" ? null : new SolidColorBrush(FillColor);
        fill?.Freeze();
        var pen = new Pen(new SolidColorBrush(StrokeColor), StrokeWidth);
        pen.Brush.Freeze();
        pen.StartLineCap = PenLineCap.Round;
        pen.EndLineCap = PenLineCap.Round;
        pen.LineJoin = PenLineJoin.Round;
        pen.Freeze();

        var bounds = new Rect(StrokeWidth / 2, StrokeWidth / 2,
            Math.Max(1, ActualWidth - StrokeWidth), Math.Max(1, ActualHeight - StrokeWidth));
        switch (Preset)
        {
            case "ellipse":
                drawingContext.DrawEllipse(fill, pen, new Point(bounds.Width / 2 + bounds.X, bounds.Height / 2 + bounds.Y),
                    bounds.Width / 2, bounds.Height / 2);
                break;
            case "line":
                drawingContext.DrawLine(pen, new Point(bounds.Left, bounds.Top + bounds.Height / 2),
                    new Point(bounds.Right, bounds.Top + bounds.Height / 2));
                break;
            case "rightArrow":
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    var y = bounds.Top + bounds.Height / 2;
                    context.BeginFigure(new Point(bounds.Left, y - bounds.Height * .2), true, true);
                    context.LineTo(new Point(bounds.Right - bounds.Height * .48, y - bounds.Height * .2), true, false);
                    context.LineTo(new Point(bounds.Right - bounds.Height * .48, bounds.Top), true, false);
                    context.LineTo(new Point(bounds.Right, y), true, false);
                    context.LineTo(new Point(bounds.Right - bounds.Height * .48, bounds.Bottom), true, false);
                    context.LineTo(new Point(bounds.Right - bounds.Height * .48, y + bounds.Height * .2), true, false);
                    context.LineTo(new Point(bounds.Left, y + bounds.Height * .2), true, false);
                }
                geometry.Freeze();
                drawingContext.DrawGeometry(fill, pen, geometry);
                break;
            case "roundRect":
                drawingContext.DrawRoundedRectangle(fill, pen, bounds, 9, 9);
                break;
            default:
                drawingContext.DrawRectangle(fill, pen, bounds);
                break;
        }
    }
}
