using System.Windows;
using System.Windows.Media;
using AnchorFeeds.Services;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace AnchorFeeds.Controls;

/// <summary>
/// Lightweight mitered window frame: four independent trapezoid strips, each with a
/// perpendicular darker-outside to lighter-inside gradient. Decorative only.
/// </summary>
public sealed class WindowBevelMiter : FrameworkElement
{
    private double _bevelWidth;
    private double _cornerRadius;
    private Color _outerEdge = Colors.Transparent;
    private Color _innerEdge = Colors.Transparent;
    private Color _innerLip = Colors.Transparent;

    public WindowBevelMiter()
    {
        IsHitTestVisible = false;
        Focusable = false;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
    }

    public double BevelWidth
    {
        get => _bevelWidth;
        set
        {
            if (Math.Abs(_bevelWidth - value) < 0.01)
            {
                return;
            }

            _bevelWidth = value;
            InvalidateVisual();
        }
    }

    public double CornerRadius
    {
        get => _cornerRadius;
        set
        {
            if (Math.Abs(_cornerRadius - value) < 0.01)
            {
                return;
            }

            _cornerRadius = value;
            InvalidateVisual();
        }
    }

    public Color OuterEdge
    {
        get => _outerEdge;
        set
        {
            if (_outerEdge == value)
            {
                return;
            }

            _outerEdge = value;
            InvalidateVisual();
        }
    }

    public Color InnerEdge
    {
        get => _innerEdge;
        set
        {
            if (_innerEdge == value)
            {
                return;
            }

            _innerEdge = value;
            InvalidateVisual();
        }
    }

    public Color InnerLip
    {
        get => _innerLip;
        set
        {
            if (_innerLip == value)
            {
                return;
            }

            _innerLip = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        var bevel = WindowBevelComposition.ClampBevelWidth(width, height, _bevelWidth);
        if (bevel <= 0)
        {
            return;
        }

        var clip = CreateOuterClip(width, height, _cornerRadius);
        drawingContext.PushClip(clip);

        foreach (var side in WindowBevelComposition.CreateMiteredFrame(width, height, bevel))
        {
            drawingContext.DrawGeometry(CreateSideBrush(side), null, CreateSideGeometry(side));
        }

        DrawInnerLip(drawingContext, width, height, bevel);
        drawingContext.Pop();
    }

    private Brush CreateSideBrush(WindowBevelSideGeometry side)
    {
        var brush = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = ToPoint(side.GradientOuter),
            EndPoint = ToPoint(side.GradientInner)
        };
        brush.GradientStops.Add(new GradientStop(_outerEdge, 0));
        brush.GradientStops.Add(new GradientStop(_innerEdge, 1));
        brush.Freeze();
        return brush;
    }

    private static Geometry CreateSideGeometry(WindowBevelSideGeometry side)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(ToPoint(side.Corners[0]), true, true);
            for (var i = 1; i < side.Corners.Count; i++)
            {
                context.LineTo(ToPoint(side.Corners[i]), true, false);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private void DrawInnerLip(DrawingContext drawingContext, double width, double height, double bevel)
    {
        var lipWidth = Math.Max(0, width - (bevel * 2));
        var lipHeight = Math.Max(0, height - (bevel * 2));
        if (lipWidth < 1 || lipHeight < 1 || _innerLip.A == 0)
        {
            return;
        }

        var penBrush = new SolidColorBrush(_innerLip);
        penBrush.Freeze();
        var pen = new Pen(penBrush, 1);
        pen.Freeze();

        var lip = new Rect(bevel + 0.5, bevel + 0.5, Math.Max(0, lipWidth - 1), Math.Max(0, lipHeight - 1));
        var radius = Math.Max(0, _cornerRadius - 2);
        if (radius > 0)
        {
            drawingContext.DrawRoundedRectangle(null, pen, lip, radius, radius);
        }
        else
        {
            drawingContext.DrawRectangle(null, pen, lip);
        }
    }

    private static Geometry CreateOuterClip(double width, double height, double radius)
    {
        var clip = radius > 0
            ? new RectangleGeometry(new Rect(0, 0, width, height), radius, radius)
            : new RectangleGeometry(new Rect(0, 0, width, height));
        clip.Freeze();
        return clip;
    }

    private static Point ToPoint(WindowBevelPoint point) => new(point.X, point.Y);
}
