using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Minimum;

public sealed class FunctionChart : Control
{
    private static readonly IBrush GridColor = Brush.Parse("#2C3B32");
    private static readonly IBrush Axis = Brush.Parse("#52675A");
    private static readonly IBrush Muted = Brush.Parse("#A2B5A9");
    private static readonly IBrush Curve = Brush.Parse("#84DFA4");
    private static readonly IBrush Marker = Brush.Parse("#D3F9A9");
    private static readonly Typeface Font = new("Segoe UI");
    private double[] samples = [];
    private double left, right;
    private MinimumResult? minimum;

    public void Show(double a, double b, double[] values, MinimumResult result)
    {
        (left, right, samples, minimum) = (a, b, values, result);
        InvalidateVisual();
    }

    public void Clear()
    {
        samples = [];
        minimum = null;
        InvalidateVisual();
    }

    private static FormattedText Text(string text, IBrush brush, int size = 12) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, brush);

    private static IEnumerable<double> Ticks(double low, double high, int count)
    {
        double rough = (high - low) / count;
        double unit = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        double multiple = rough / unit;
        double step = (multiple <= 1 ? 1 : multiple <= 2 ? 2 : multiple <= 5 ? 5 : 10) * unit;
        if (!(step > 0) || !double.IsFinite(step)) yield break;
        double tick = Math.Ceiling(low / step) * step;
        for (int i = 0; i < count + 2 && tick <= high; i++)
        {
            if (tick >= low) yield return tick;
            double next = tick + step;
            if (next <= tick) yield break;
            tick = next;
        }
    }

    private static string Label(double value) => value.ToString("G5", CultureInfo.CurrentCulture);

    public override void Render(DrawingContext dc)
    {
        base.Render(dc);
        double width = Bounds.Width, height = Bounds.Height;
        if (minimum is null || samples.Length < 2)
        {
            var hint = Text("Нажмите «Найти минимум»", Muted, 14);
            dc.DrawText(hint, new Point((width - hint.Width) / 2, (height - hint.Height) / 2));
            return;
        }
        double low = Math.Min(samples.Min(), minimum.Y), high = Math.Max(samples.Max(), minimum.Y);
        double magnitude = Math.Max(Math.Abs(low), Math.Abs(high));
        double scale = magnitude > 1e200 || magnitude is > 0 and < 1e-200
            ? Math.ScaleB(1, Math.ILogB(magnitude)) : 1;
        low /= scale; high /= scale;
        double pad = high == low ? Math.Max(1, Math.Abs(high) * .1) : (high - low) * .13;
        low -= pad; high += pad;

        var yticks = Ticks(low, high, Math.Clamp((int)(height / 48), 3, 10))
            .Where(y => double.IsFinite(y * scale)).ToArray();
        double gutter = Math.Max(42, yticks.Select(y => Text(Label(y * scale), Muted).Width + 16).DefaultIfEmpty(42).Max());
        var area = new Rect(gutter, 26, Math.Max(1, width - gutter - 22), Math.Max(1, height - 60));
        double X(double x) => area.Left + (x - left) / (right - left) * area.Width;
        double Y(double scaled) => area.Bottom - (scaled - low) / (high - low) * area.Height;
        var gridPen = new Pen(GridColor, 1);
        var axisPen = new Pen(Axis, 1);
        foreach (double y in yticks)
        {
            var label = Text(Label(y * scale), Muted);
            dc.DrawLine(y == 0 ? axisPen : gridPen, new(area.Left, Y(y)), new(area.Right, Y(y)));
            dc.DrawText(label, new(area.Left - label.Width - 9, Y(y) - label.Height / 2));
        }
        double previousLabelEnd = -1;
        foreach (double x in Ticks(left, right, Math.Clamp((int)(area.Width / 58), 2, 12)))
        {
            dc.DrawLine(x == 0 ? axisPen : gridPen, new(X(x), area.Top), new(X(x), area.Bottom));
            var label = Text(Label(x), Muted);
            double labelX = Math.Clamp(X(x) - label.Width / 2, 0, Math.Max(0, width - label.Width - 4));
            if (labelX > previousLabelEnd)
            {
                dc.DrawText(label, new(labelX, area.Bottom + 6));
                previousLabelEnd = labelX + label.Width + 5;
            }
        }
        dc.DrawText(Text("f(x)", Muted), new(area.Left - 8, 4));
        dc.DrawText(Text("x", Muted), new(width - 13, area.Bottom + 6));
        Point Sample(int index) => new(area.Left + area.Width * index / (samples.Length - 1),
                                      Y(samples[index] / scale));
        var line = new StreamGeometry();
        var fill = new StreamGeometry();
        using (var path = line.Open())
        using (var shade = fill.Open())
        {
            path.BeginFigure(Sample(0), false);
            shade.BeginFigure(new(area.Left, area.Bottom), true);
            shade.LineTo(Sample(0));
            for (int i = 1; i < samples.Length; i++)
            {
                var p = Sample(i);
                path.LineTo(p); shade.LineTo(p);
            }
            path.EndFigure(false);
            shade.LineTo(new(area.Right, area.Bottom));
            shade.EndFigure(true);
        }
        dc.DrawGeometry(Brush.Parse("#1684DFA4"), null, fill);
        dc.DrawGeometry(null, new Pen(Curve, 2.4), line);
        var min = new Point(X(minimum.X), Y(minimum.Y / scale));
        dc.DrawLine(new Pen(Muted, 1, DashStyle.Dash), min, new(min.X, area.Bottom));
        dc.DrawEllipse(Brush.Parse("#304837"), null, min, 9, 9);
        dc.DrawEllipse(Marker, new Pen(Brush.Parse("#14231A"), 1.5), min, 5, 5);
        var tag = Text("min", Marker);
        double tagX = min.X + tag.Width + 23 > area.Right ? min.X - tag.Width - 15 : min.X + 11;
        var tagBox = new Rect(tagX - 4, min.Y - 25, tag.Width + 10, tag.Height + 3);
        dc.DrawRectangle(Brush.Parse("#2B4032"), null, tagBox, 4, 4);
        dc.DrawText(tag, new(tagX + 1, tagBox.Top + 1));
    }
}
