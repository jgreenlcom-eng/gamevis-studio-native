using System.Globalization;
using System.IO;
using System.Windows.Media;

namespace GameVis;

/// <summary>One simulated / recorded player.</summary>
public sealed class Player
{
    public string Name { get; set; } = "Player";
    public string Team { get; set; } = "Alpha";
    public double X { get; set; }
    public double Z { get; set; }
    public double Hp { get; set; } = 100;
    public string Weapon { get; set; } = "Blaster";
    public string State { get; set; } = "Moving";

    public double TargetX { get; set; }
    public double TargetZ { get; set; }
    public double Speed { get; set; } = 5;
    public double Bob { get; set; }
}

/// <summary>Axis-aligned arena obstacle (box).</summary>
public sealed class Obstacle
{
    public double X { get; init; }
    public double Z { get; init; }
    public double W { get; init; }
    public double H { get; init; }
    public double D { get; init; }
    public string Color { get; init; } = "#2B3448";
}

public sealed class AppSettings
{
    public bool Boxes { get; set; } = true;
    public bool Outlines { get; set; } = true;
    public bool Names { get; set; } = true;
    public bool Health { get; set; } = true;
    public bool Distance { get; set; } = true;
    public bool SnapLines { get; set; }
    public bool TeamColors { get; set; } = true;
    public bool CornerBox { get; set; } = true;
    public bool InfoPanel { get; set; } = true;
    public bool Radar { get; set; } = true;
    public bool RadarDots { get; set; } = true;
    public bool RadarSweep { get; set; } = true;
    public double RadarRange { get; set; } = 70;
    public double Fov { get; set; } = 75;

    public string TeamColor { get; set; } = "#00A2FF";
    public string EnemyColor { get; set; } = "#FF3D3D";
    public string BoxColor { get; set; } = "#00C853";
    public string NameColor { get; set; } = "#FFFFFF";

    public string MenuKey { get; set; } = "Insert";
    public string RadarKey { get; set; } = "F2";
    public string BoxesKey { get; set; } = "F3";
    public string PanelKey { get; set; } = "F4";

    private static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameVis");

    private static string FilePath => Path.Combine(Dir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var cfg = FromJson(File.ReadAllText(FilePath));
                if (cfg is not null) return cfg;
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, ToJson());
        }
        catch { }
    }

    public string ToJson()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append('{');
        var props = GetType().GetProperties();
        for (int i = 0; i < props.Length; i++)
        {
            var p = props[i];
            var v = p.GetValue(this);
            sb.Append('"').Append(p.Name).Append("\":");
            if (v is bool b) sb.Append(b ? "true" : "false");
            else if (v is double d) sb.Append(d.ToString(CultureInfo.InvariantCulture));
            else sb.Append(System.Text.Json.JsonSerializer.Serialize(v?.ToString() ?? ""));
            if (i < props.Length - 1) sb.Append(',');
        }
        sb.Append('}');
        return sb.ToString();
    }

    public static AppSettings? FromJson(string json)
    {
        var cfg = new AppSettings();
        var props = typeof(AppSettings).GetProperties();
        int i = 0;
        while ((i = json.IndexOf('"', i)) >= 0)
        {
            int keyEnd = json.IndexOf('"', i + 1);
            if (keyEnd < 0) break;
            string key = json.Substring(i + 1, keyEnd - i - 1);
            int colon = json.IndexOf(':', keyEnd);
            if (colon < 0) break;
            int vStart = colon + 1;
            while (vStart < json.Length && char.IsWhiteSpace(json[vStart])) vStart++;
            string raw;
            if (vStart < json.Length && json[vStart] == '"')
            {
                int vEnd = json.IndexOf('"', vStart + 1);
                if (vEnd < 0) break;
                raw = json.Substring(vStart + 1, vEnd - vStart - 1);
                i = vEnd + 1;
            }
            else
            {
                int vEnd = json.IndexOfAny(new[] { ',', '}' }, vStart);
                if (vEnd < 0) vEnd = json.Length;
                raw = json.Substring(vStart, vEnd - vStart).Trim();
                i = vEnd;
            }
            foreach (var p in props)
            {
                if (!string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    if (p.PropertyType == typeof(bool)) p.SetValue(cfg, raw.Equals("true", StringComparison.OrdinalIgnoreCase));
                    else if (p.PropertyType == typeof(double)) p.SetValue(cfg, double.Parse(raw, CultureInfo.InvariantCulture));
                    else p.SetValue(cfg, raw);
                }
                catch { }
                break;
            }
        }
        return cfg;
    }

    public static Color ParseColor(string hex)
    {
        try { return (Color)ColorConverter.ConvertFromString(hex); }
        catch { return Colors.White; }
    }
}
