using System.Windows;
using System.Windows.Media;

namespace GameVis;

/// <summary>Camera + 3D-to-2D projection for the perspective arena view.</summary>
public sealed class Camera
{
    public double X { get; set; }
    public double Y { get; set; } = 1.7;
    public double Z { get; set; } = -34;
    public double Yaw { get; set; }
    public double Pitch { get; set; } = -0.06;

    public Point Project(double x, double y, double z, double w, double h, double fovDeg)
    {
        double dx = x - X, dy = y - Y, dz = z - Z;

        double cy = Math.Cos(-Yaw), sy = Math.Sin(-Yaw);
        double x1 = dx * cy - dz * sy;
        double z1 = dx * sy + dz * cy;

        double cp = Math.Cos(-Pitch), sp = Math.Sin(-Pitch);
        double y1 = dy * cp - z1 * sp;
        double z2 = dy * sp + z1 * cp;

        if (z2 <= 0.08) return new Point(double.NaN, double.NaN);

        double f = (h / 2.0) / Math.Tan(fovDeg * Math.PI / 180.0 / 2.0);
        return new Point(w / 2.0 + x1 * f / z2, h / 2.0 - y1 * f / z2);
    }

    public double Depth(double x, double z)
    {
        double dx = x - X, dz = z - Z;
        double cy = Math.Cos(-Yaw), sy = Math.Sin(-Yaw);
        return dx * sy + dz * cy;
    }

    public static bool Valid(Point p) => !double.IsNaN(p.X) && !double.IsNaN(p.Y);
}

/// <summary>Everything the renderer needs for one frame.</summary>
public sealed class SceneState
{
    public List<Player> Players { get; } = new();
    public List<Obstacle> Obstacles { get; } = new();
    public Camera Camera { get; } = new();
    public AppSettings Settings { get; set; } = new();
    public Player? Selected { get; set; }
    public double Time { get; set; }
    public double Arena { get; set; } = 45;
    public string SourceLabel { get; set; } = "Simulated session";
}

/// <summary>Shared drawing helpers.</summary>
public static class Draw
{
    public static SolidColorBrush Brush(string hex)
    {
        var b = new SolidColorBrush(AppSettings.ParseColor(hex));
        b.Freeze();
        return b;
    }

    public static SolidColorBrush Brush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    public static SolidColorBrush Brush(byte a, string hex)
    {
        var c = AppSettings.ParseColor(hex);
        var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
        b.Freeze();
        return b;
    }

    public static Pen Pen(string hex, double thickness)
    {
        var p = new Pen(Brush(hex), thickness);
        p.Freeze();
        return p;
    }

    public static Color PlayerColor(Player p, AppSettings s)
    {
        if (!s.TeamColors) return AppSettings.ParseColor(s.BoxColor);
        return p.Team == "Alpha" ? AppSettings.ParseColor(s.TeamColor) : AppSettings.ParseColor(s.EnemyColor);
    }

    public static void CornerBox(DrawingContext dc, Pen pen, Rect r, double len)
    {
        len = Math.Min(len, Math.Min(r.Width, r.Height) / 2);
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(r.Left, r.Top + len), false, false);
            c.LineTo(new Point(r.Left, r.Top), true, false);
            c.LineTo(new Point(r.Left + len, r.Top), true, false);

            c.BeginFigure(new Point(r.Right - len, r.Top), false, false);
            c.LineTo(new Point(r.Right, r.Top), true, false);
            c.LineTo(new Point(r.Right, r.Top + len), true, false);

            c.BeginFigure(new Point(r.Right, r.Bottom - len), false, false);
            c.LineTo(new Point(r.Right, r.Bottom), true, false);
            c.LineTo(new Point(r.Right - len, r.Bottom), true, false);

            c.BeginFigure(new Point(r.Left + len, r.Bottom), false, false);
            c.LineTo(new Point(r.Left, r.Bottom), true, false);
            c.LineTo(new Point(r.Left, r.Bottom - len), true, false);
        }
        g.Freeze();
        dc.DrawGeometry(null, pen, g);
    }
}
