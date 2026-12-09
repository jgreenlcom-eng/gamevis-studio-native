using System.Windows;
using System.Windows.Media;

namespace GameVis;

/// <summary>Draws the arena, the players and the information panel.</summary>
public sealed class SceneRenderer
{
    private readonly List<(Player player, Point chest, double depth)> _hitList = new();
    private readonly Typeface _typeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    public IReadOnlyList<(Player player, Point chest, double depth)> HitList => _hitList;

    public void Render(DrawingContext dc, double w, double h, SceneState sc)
    {
        var s = sc.Settings;
        var cam = sc.Camera;

        DrawSky(dc, w, h);
        DrawGround(dc, w, h, cam, s, sc.Arena);
        DrawObstacles(dc, w, h, cam, s, sc);
        DrawPlayers(dc, w, h, cam, s, sc);
        if (s.InfoPanel && sc.Selected is not null) DrawInfoPanel(dc, w, h, sc);
    }

    private static void DrawSky(DrawingContext dc, double w, double h)
    {
        var sky = new LinearGradientBrush(
            Color.FromRgb(0x0A, 0x0F, 0x1C), Color.FromRgb(0x10, 0x18, 0x27), 90);
        dc.DrawRectangle(sky, null, new Rect(0, 0, w, h));
    }

    private static void DrawGround(DrawingContext dc, double w, double h, Camera cam, AppSettings s, double arena)
    {
        double f = (h / 2.0) / Math.Tan(s.Fov * Math.PI / 180.0 / 2.0);
        double horizon = h / 2.0 + Math.Tan(cam.Pitch) * f;

        var g = new LinearGradientBrush(
            Color.FromRgb(0x0D, 0x14, 0x20), Color.FromRgb(0x13, 0x1C, 0x2B), 90);
        dc.DrawRectangle(g, null, new Rect(0, Math.Max(0, horizon), w, h - Math.Max(0, horizon)));

        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(0x1A, 0x00, 0xA2, 0xFF)), 1);
        gridPen.Freeze();

        for (double gx = -arena; gx <= arena; gx += 5)
        {
            var a = cam.Project(gx, 0, -arena, w, h, s.Fov);
            var b = cam.Project(gx, 0, arena, w, h, s.Fov);
            if (Camera.Valid(a) && Camera.Valid(b)) dc.DrawLine(gridPen, a, b);
        }
        for (double gz = -arena; gz <= arena; gz += 5)
        {
            var a = cam.Project(-arena, 0, gz, w, h, s.Fov);
            var b = cam.Project(arena, 0, gz, w, h, s.Fov);
            if (Camera.Valid(a) && Camera.Valid(b)) dc.DrawLine(gridPen, a, b);
        }

        var borderPen = new Pen(new SolidColorBrush(Color.FromArgb(0x40, 0x00, 0xC8, 0x53)), 2);
        borderPen.Freeze();
        var c1 = cam.Project(-arena, 0, -arena, w, h, s.Fov);
        var c2 = cam.Project(arena, 0, -arena, w, h, s.Fov);
        var c3 = cam.Project(arena, 0, arena, w, h, s.Fov);
        var c4 = cam.Project(-arena, 0, arena, w, h, s.Fov);
        if (Camera.Valid(c1) && Camera.Valid(c2) && Camera.Valid(c3) && Camera.Valid(c4))
        {
            var geo = new StreamGeometry();
            using (var c = geo.Open())
            {
                c.BeginFigure(c1, false, true);
                c.LineTo(c2, true, false);
                c.LineTo(c3, true, false);
                c.LineTo(c4, true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(null, borderPen, geo);
        }
    }

    private sealed record Face(double Depth, Point A, Point B, Point C, Point D, string Color);

    private static void DrawObstacles(DrawingContext dc, double w, double h, Camera cam, AppSettings s, SceneState sc)
    {
        var faces = new List<Face>(sc.Obstacles.Count * 5);

        foreach (var o in sc.Obstacles)
        {
            double hw = o.W / 2, hd = o.D / 2;
            var corners = new[]
            {
                new Point(o.X - hw, o.Z - hd),
                new Point(o.X + hw, o.Z - hd),
                new Point(o.X + hw, o.Z + hd),
                new Point(o.X - hw, o.Z + hd)
            };

            var sides = new[] { (0, 1), (1, 2), (2, 3), (3, 0) };
            foreach (var (i, j) in sides)
            {
                var pA = corners[i];
                var pB = corners[j];
                double mx = (pA.X + pB.X) / 2 - cam.X;
                double mz = (pA.Y + pB.Y) / 2 - cam.Z;
                double nx = pB.Y - pA.Y, nz = -(pB.X - pA.X);
                if (nx * mx + nz * mz >= 0) continue;

                var tA = cam.Project(pA.X, o.H, pA.Y, w, h, s.Fov);
                var tB = cam.Project(pB.X, o.H, pB.Y, w, h, s.Fov);
                var bB = cam.Project(pB.X, 0, pB.Y, w, h, s.Fov);
                var bA = cam.Project(pA.X, 0, pA.Y, w, h, s.Fov);
                if (!Camera.Valid(tA) || !Camera.Valid(tB) || !Camera.Valid(bB) || !Camera.Valid(bA)) continue;

                faces.Add(new Face(
                    (cam.Depth(pA.X, pA.Y) + cam.Depth(pB.X, pB.Y)) / 2,
                    tA, tB, bB, bA, o.Color));
            }

            var q0 = cam.Project(corners[0].X, o.H, corners[0].Y, w, h, s.Fov);
            var q1 = cam.Project(corners[1].X, o.H, corners[1].Y, w, h, s.Fov);
            var q2 = cam.Project(corners[2].X, o.H, corners[2].Y, w, h, s.Fov);
            var q3 = cam.Project(corners[3].X, o.H, corners[3].Y, w, h, s.Fov);
            if (Camera.Valid(q0) && Camera.Valid(q1) && Camera.Valid(q2) && Camera.Valid(q3))
            {
                faces.Add(new Face(
                    (cam.Depth(corners[0].X, corners[0].Y) + cam.Depth(corners[2].X, corners[2].Y)) / 2,
                    q0, q1, q2, q3, "#33405C"));
            }
        }

        faces.Sort((a, b) => b.Depth.CompareTo(a.Depth));

        foreach (var f in faces)
        {
            var geo = new StreamGeometry();
            using (var c = geo.Open())
            {
                c.BeginFigure(f.A, true, true);
                c.LineTo(f.B, true, false);
                c.LineTo(f.C, true, false);
                c.LineTo(f.D, true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(Draw.Brush(f.Color), null, geo);
        }
    }

    private void DrawPlayers(DrawingContext dc, double w, double h, Camera cam, AppSettings s, SceneState sc)
    {
        _hitList.Clear();

        foreach (var p in sc.Players)
        {
            var feet = cam.Project(p.X, 0.02, p.Z, w, h, s.Fov);
            var head = cam.Project(p.X, 1.85, p.Z, w, h, s.Fov);
            if (!Camera.Valid(feet) || !Camera.Valid(head)) continue;

            var chest = new Point((feet.X + head.X) / 2, (feet.Y + head.Y) / 2);
            _hitList.Add((p, chest, cam.Depth(p.X, p.Z)));
        }

        _hitList.Sort((a, b) => b.depth.CompareTo(a.depth));

        double dpi = VisualTreeHelper.GetDpi(new DrawingVisual()).PixelsPerDip;

        foreach (var (p, chest, _) in _hitList)
        {
            var feet = cam.Project(p.X, 0.02, p.Z, w, h, s.Fov);
            var head = cam.Project(p.X, 1.85, p.Z, w, h, s.Fov);
            if (!Camera.Valid(feet) || !Camera.Valid(head)) continue;

            double bh = feet.Y - head.Y;
            if (bh < 3) continue;

            double bw = bh * 0.30;
            var col = Draw.PlayerColor(p, s);
            var colBrush = Draw.Brush(col);
            bool isSel = sc.Selected is not null && ReferenceEquals(sc.Selected, p);

            if (s.SnapLines)
            {
                var snapBrush = Draw.Brush((byte)0x8C, ToHex(col));
                var snapPen = new Pen(snapBrush, 1.5);
                snapPen.Freeze();
                dc.DrawLine(snapPen, new Point(w / 2, h), feet);
            }

            var shadow = new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0));
            shadow.Freeze();
            dc.DrawEllipse(shadow, null, feet, bw * 0.5, Math.Max(2, bh * 0.035));

            double bob = Math.Sin(p.Bob) * bh * 0.02;
            double legTop = feet.Y - bh * 0.42;
            double shoulder = feet.Y - bh * 0.72;

            dc.DrawRoundedRectangle(
                Draw.Brush(p.Team == "Alpha" ? "#28405E" : "#5E3030"), null,
                new Rect(chest.X - bw * 0.42, legTop, bw * 0.84, feet.Y - legTop), bw * 0.2, bw * 0.2);

            dc.DrawRoundedRectangle(
                Draw.Brush(p.Team == "Alpha" ? "#31547C" : "#7C3A3A"), null,
                new Rect(chest.X - bw * 0.5, shoulder + bob, bw, legTop - shoulder), bw * 0.22, bw * 0.22);

            double hr = Math.Max(2, bh * 0.10);
            dc.DrawEllipse(Draw.Brush("#E8C9A0"), null,
                new Point(chest.X, head.Y + hr * 0.9 + bob), hr, hr);

            if (s.Outlines)
            {
                var pen = new Pen(colBrush, isSel ? 2.0 : 1.2);
                pen.Freeze();
                dc.DrawRoundedRectangle(null, pen,
                    new Rect(chest.X - bw * 0.5, shoulder + bob, bw, feet.Y - shoulder - hr * 0.1), bw * 0.22, bw * 0.22);
                dc.DrawEllipse(null, pen, new Point(chest.X, head.Y + hr * 0.9 + bob), hr + 1, hr + 1);
            }

            double boxTop = head.Y - bh * 0.06;
            var box = new Rect(chest.X - bw * 0.95, boxTop, bw * 1.9, feet.Y - boxTop + bh * 0.05);

            if (s.Boxes)
            {
                var pen = new Pen(colBrush, isSel ? 2.4 : 1.6);
                pen.Freeze();
                if (s.CornerBox) Draw.CornerBox(dc, pen, box, Math.Max(7, box.Width * 0.28));
                else dc.DrawRectangle(null, pen, box);

                if (isSel)
                {
                    byte a = (byte)(64 + 51 * (0.5 + 0.5 * Math.Sin(sc.Time / 220.0)));
                    var pulse = new Pen(Draw.Brush(a, "#FFFFFF"), 1);
                    pulse.Freeze();
                    dc.DrawRectangle(null, pulse, new Rect(box.X - 4, box.Y - 4, box.Width + 8, box.Height + 8));
                }
            }

            if (s.Health)
            {
                dc.DrawRectangle(Draw.Brush(0xBF, "#0A0E16"), null, new Rect(box.X - 7, box.Y, 4, box.Height));
                double hpf = Math.Max(0, Math.Min(1, p.Hp / 100.0));
                string hpCol = hpf > 0.5 ? "#00C853" : hpf > 0.25 ? "#FFB300" : "#FF3D3D";
                dc.DrawRectangle(Draw.Brush(hpCol), null,
                    new Rect(box.X - 7, box.Y + box.Height * (1 - hpf), 4, Math.Max(1, box.Height * hpf)));
            }

            if (s.Names)
            {
                var ft = new FormattedText(p.Name, System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, _typeface, 12,
                    Draw.Brush(isSel ? "#FFFFFF" : s.NameColor), dpi);
                dc.DrawText(ft, new Point(chest.X - ft.Width / 2, box.Y - 7 - ft.Height));
            }

            if (s.Distance)
            {
                double dist = Math.Sqrt(Math.Pow(p.X - cam.X, 2) + Math.Pow(p.Z - cam.Z, 2));
                var ft = new FormattedText(Math.Round(dist) + " m", System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, _typeface, 11, colBrush, dpi);
                dc.DrawText(ft, new Point(chest.X - ft.Width / 2, box.Bottom + 2));
            }
        }
    }

    private static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private static void DrawInfoPanel(DrawingContext dc, double w, double h, SceneState sc)
    {
        var p = sc.Selected!;
        var s = sc.Settings;
        const double pw = 260, margin = 16;
        const double ph = 176;
        var rect = new Rect(w - pw - margin, 16, pw, ph);

        dc.DrawRoundedRectangle(Draw.Brush(0xE8, "#10141D"), Draw.Pen("#1E2636", 1), rect, 12, 12);

        var titleFace = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var bodyFace = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        double dpi = VisualTreeHelper.GetDpi(new DrawingVisual()).PixelsPerDip;

        var col = Draw.PlayerColor(p, s);
        double y = rect.Y + 12;

        void Line(string label, string value, Brush valueBrush)
        {
            var l = new FormattedText(label, System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, bodyFace, 12, Draw.Brush("#8B94A7"), dpi);
            var v = new FormattedText(value, System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, bodyFace, 12, valueBrush, dpi);
            dc.DrawText(l, new Point(rect.X + 14, y));
            dc.DrawText(v, new Point(rect.Right - 14 - v.Width, y));
            y += 20;
        }

        var name = new FormattedText(p.Name, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, titleFace, 14, Draw.Brush("#E8ECF4"), dpi);
        dc.DrawText(name, new Point(rect.X + 14, y));
        var team = new FormattedText(p.Team, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, titleFace, 11, Draw.Brush(col), dpi);
        dc.DrawText(team, new Point(rect.Right - 14 - team.Width, y + 2));
        y += 26;

        double hpf = Math.Max(0, Math.Min(1, p.Hp / 100.0));
        dc.DrawRectangle(Draw.Brush("#141926"), null, new Rect(rect.X + 14, y, pw - 28, 8));
        string hpCol = hpf > 0.5 ? "#00C853" : hpf > 0.25 ? "#FFB300" : "#FF3D3D";
        dc.DrawRectangle(Draw.Brush(hpCol), null, new Rect(rect.X + 14, y, (pw - 28) * hpf, 8));
        y += 16;

        double dist = Math.Sqrt(Math.Pow(p.X - sc.Camera.X, 2) + Math.Pow(p.Z - sc.Camera.Z, 2));
        Line("Health", Math.Round(p.Hp) + " / 100", Draw.Brush(hpCol));
        Line("Distance", Math.Round(dist) + " m", Draw.Brush("#E8ECF4"));
        Line("Loadout", p.Weapon, Draw.Brush("#E8ECF4"));
        Line("Status", p.State, Draw.Brush("#E8ECF4"));
        Line("Grid ref", Math.Round(p.X) + " , " + Math.Round(p.Z), Draw.Brush("#E8ECF4"));
    }
}
