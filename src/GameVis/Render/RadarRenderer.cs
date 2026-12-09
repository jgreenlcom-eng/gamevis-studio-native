using System.Windows;
using System.Windows.Media;

namespace GameVis;

/// <summary>Top-down 2D radar, drawn in the top-right corner.</summary>
public static class RadarRenderer
{
    private static double _sweep;

    public static void Render(DrawingContext dc, double w, double h, SceneState sc, double dt)
    {
        var s = sc.Settings;
        if (!s.Radar) return;

        _sweep = (_sweep + dt * 1.6) % (Math.PI * 2);

        const double R = 100;
        double cx = w - R - 22;
        double cy = R + 22;

        dc.DrawEllipse(Draw.Brush(0xD1, "#0A0E16"), Draw.Pen("#00A2FF", 1.6), new Point(cx, cy), R, R);

        dc.PushClip(new EllipseGeometry(new Point(cx, cy), R - 2, R - 2));

        var ringPen = new Pen(new SolidColorBrush(Color.FromArgb(0x24, 0x00, 0xA2, 0xFF)), 1);
        ringPen.Freeze();
        for (int i = 1; i <= 3; i++)
        {
            double rr = (R - 4) * i / 3.0;
            dc.DrawEllipse(null, ringPen, new Point(cx, cy), rr, rr);
        }
        dc.DrawLine(ringPen, new Point(cx - R, cy), new Point(cx + R, cy));
        dc.DrawLine(ringPen, new Point(cx, cy - R), new Point(cx, cy + R));

        double scale = (R - 8) / Math.Max(10, s.RadarRange);
        double cos = Math.Cos(-sc.Camera.Yaw), sin = Math.Sin(-sc.Camera.Yaw);

        var obsBrush = new SolidColorBrush(Color.FromArgb(0x59, 0x78, 0x87, 0xAA));
        obsBrush.Freeze();
        foreach (var o in sc.Obstacles)
        {
            double rx = o.X - sc.Camera.X, rz = o.Z - sc.Camera.Z;
            if (Math.Sqrt(rx * rx + rz * rz) > s.RadarRange) continue;
            double mx = rx * cos - rz * sin, mz = rx * sin + rz * cos;
            dc.DrawRectangle(obsBrush, null, new Rect(cx + mx * scale - 2, cy + mz * scale - 2, 4, 4));
        }

        if (s.RadarDots)
        {
            foreach (var p in sc.Players)
            {
                double rx = p.X - sc.Camera.X, rz = p.Z - sc.Camera.Z;
                if (Math.Sqrt(rx * rx + rz * rz) > s.RadarRange) continue;
                double mx = rx * cos - rz * sin, mz = rx * sin + rz * cos;
                var pt = new Point(cx + mx * scale, cy + mz * scale);
                var col = Draw.PlayerColor(p, s);
                bool sel = sc.Selected is not null && ReferenceEquals(sc.Selected, p);
                dc.DrawEllipse(Draw.Brush(col), null, pt, sel ? 4.5 : 3, sel ? 4.5 : 3);
                if (sel) dc.DrawEllipse(null, Draw.Pen("#FFFFFF", 1.2), pt, 6.5, 6.5);
            }
        }

        if (s.RadarSweep)
        {
            double a = _sweep;
            var geo = new StreamGeometry();
            using (var c = geo.Open())
            {
                c.BeginFigure(new Point(cx, cy), true, true);
                var p1 = new Point(cx + Math.Cos(a - 0.45) * (R - 4), cy + Math.Sin(a - 0.45) * (R - 4));
                var p2 = new Point(cx + Math.Cos(a) * (R - 4), cy + Math.Sin(a) * (R - 4));
                c.LineTo(p1, true, false);
                c.ArcTo(p2, new Size(R - 4, R - 4), 0, false, SweepDirection.Clockwise, true, false);
            }
            geo.Freeze();
            var g = new RadialGradientBrush(
                Color.FromArgb(0x33, 0x00, 0xA2, 0xFF), Color.FromArgb(0x00, 0x00, 0xA2, 0xFF));
            g.Freeze();
            dc.DrawGeometry(g, null, geo);
        }

        dc.Pop();

        var marker = new StreamGeometry();
        using (var c = marker.Open())
        {
            c.BeginFigure(new Point(cx, cy - 7), true, true);
            c.LineTo(new Point(cx + 5, cy + 5), true, false);
            c.LineTo(new Point(cx - 5, cy + 5), true, false);
        }
        marker.Freeze();
        dc.DrawGeometry(Draw.Brush("#FFFFFF"), null, marker);

        var ft = new FormattedText("RADAR \u00B7 " + Math.Round(s.RadarRange) + " m",
            System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 10, Draw.Brush("#8B94A7"),
            VisualTreeHelper.GetDpi(new DrawingVisual()).PixelsPerDip);
        dc.DrawText(ft, new Point(cx - ft.Width / 2, cy + R + 4));
    }
}
