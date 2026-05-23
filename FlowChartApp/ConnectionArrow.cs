using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FlowChartApp;

/// <summary>
/// Manages a line + filled arrowhead drawn on the canvas between two BlockControls.
/// Recalculates geometry from the rectangle borders (not centers) on every Update() call.
/// </summary>
public sealed class ConnectionArrow
{
    private readonly Canvas _canvas;
    public BlockControl Source { get; }
    public BlockControl Target { get; }

    private readonly Path    _linePath;
    private readonly Polygon _arrowHead;

    private static readonly Brush DefaultBrush   = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));
    private static readonly Brush HighlightBrush = new SolidColorBrush(Colors.Orange);

    public ConnectionArrow(Canvas canvas, BlockControl source, BlockControl target)
    {
        _canvas = canvas;
        Source  = source;
        Target  = target;

        _linePath = new Path
        {
            Stroke          = DefaultBrush,
            StrokeThickness = 2,
        };

        _arrowHead = new Polygon
        {
            Fill = DefaultBrush,
        };

        // Arrows sit below blocks (z-index 2; blocks use 10 / 20)
        Panel.SetZIndex(_linePath,  2);
        Panel.SetZIndex(_arrowHead, 2);

        _canvas.Children.Add(_linePath);
        _canvas.Children.Add(_arrowHead);

        Update();
    }

    public void Update()
    {
        double sx = Canvas.GetLeft(Source) + Source.Width  / 2;
        double sy = Canvas.GetTop(Source)  + Source.Height / 2;
        double tx = Canvas.GetLeft(Target) + Target.Width  / 2;
        double ty = Canvas.GetTop(Target)  + Target.Height / 2;

        var startPt = BorderPoint(Source, tx, ty);
        var endPt   = BorderPoint(Target, sx, sy);

        double dx  = endPt.X - startPt.X;
        double dy  = endPt.Y - startPt.Y;
        double len = Math.Sqrt(dx * dx + dy * dy);

        if (len < 2)
        {
            _linePath.Data     = null;
            _arrowHead.Points  = new PointCollection();
            return;
        }

        // Line geometry
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(startPt, false, false);
            ctx.LineTo(endPt, true, false);
        }
        geo.Freeze();
        _linePath.Data = geo;

        // Arrowhead triangle at the end point
        double nx = dx / len;
        double ny = dy / len;
        const double arrowLen  = 14;
        const double arrowHalf =  7;

        var basePt = new Point(endPt.X - arrowLen * nx, endPt.Y - arrowLen * ny);
        var w1     = new Point(basePt.X - arrowHalf * ny, basePt.Y + arrowHalf * nx);
        var w2     = new Point(basePt.X + arrowHalf * ny, basePt.Y - arrowHalf * nx);

        _arrowHead.Points = new PointCollection { endPt, w1, w2 };
    }

    public void SetHighlight(bool highlight)
    {
        var brush = highlight ? HighlightBrush : DefaultBrush;
        _linePath.Stroke  = brush;
        _arrowHead.Fill   = brush;
    }

    public void Remove()
    {
        _canvas.Children.Remove(_linePath);
        _canvas.Children.Remove(_arrowHead);
    }

    public bool Involves(BlockControl block) => Source == block || Target == block;

    // Returns the point on the block's rectangle border that lies on the line from
    // the block's center toward (toX, toY).
    private static Point BorderPoint(BlockControl block, double toX, double toY)
    {
        double cx = Canvas.GetLeft(block) + block.Width  / 2;
        double cy = Canvas.GetTop(block)  + block.Height / 2;
        double dx = toX - cx;
        double dy = toY - cy;

        if (Math.Abs(dx) < 0.001 && Math.Abs(dy) < 0.001)
            return new Point(cx, cy);

        double hw = block.Width  / 2;
        double hh = block.Height / 2;

        // t is the scalar so that (cx + t*dx, cy + t*dy) touches the border rectangle
        double t = Math.Abs(dx) * hh >= Math.Abs(dy) * hw
            ? hw / Math.Abs(dx)
            : hh / Math.Abs(dy);

        return new Point(cx + t * dx, cy + t * dy);
    }
}
