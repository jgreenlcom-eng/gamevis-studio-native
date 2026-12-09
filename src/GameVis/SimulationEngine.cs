using System.IO;
using System.Text.Json;

namespace GameVis;

/// <summary>Drives the simulation or the recording playback.</summary>
public sealed class SimulationEngine
{
    private static readonly string[] Names =
        { "Nova", "Blitz", "Raven", "Pixel", "Juno", "Onyx", "Comet", "Zephyr", "Echo", "Frost", "Viper", "Quartz" };

    private static readonly string[] Weapons =
        { "Blaster", "SMG", "Rail", "Launcher", "Sniper", "Bow", "Pistol" };

    private static readonly string[] States =
        { "Moving", "Holding", "Rotating", "Jumping" };

    private readonly Random _rng = new();
    private Recording? _recording;
    private double _recIndex;

    public double Arena { get; } = 45;
    public string SourceLabel { get; private set; } = "Simulated session";
    public bool IsReplay => _recording is not null;
    public int FrameCount => _recording?.Frames.Count ?? 0;
    public double RecordingFps => _recording?.Fps ?? 20;

    public List<Obstacle> Obstacles { get; } = new()
    {
        new Obstacle { X = -22, Z = -14, W = 10,  H = 4.5, D = 2.4, Color = "#2B3448" },
        new Obstacle { X =  18, Z =  12, W = 2.6, H = 5.5, D = 12,  Color = "#2B3448" },
        new Obstacle { X =   2, Z = -26, W = 14,  H = 3.4, D = 2.4, Color = "#253049" },
        new Obstacle { X =  -6, Z =  20, W = 6,   H = 2.6, D = 6,   Color = "#38304A" },
        new Obstacle { X =  26, Z = -20, W = 4,   H = 3.0, D = 4,   Color = "#38304A" },
        new Obstacle { X = -28, Z =  10, W = 2.4, H = 4.0, D = 9,   Color = "#253049" },
        new Obstacle { X =  10, Z =   4, W = 3,   H = 6.0, D = 3,   Color = "#1F2A40" },
        new Obstacle { X = -12, Z =  -4, W = 3,   H = 6.0, D = 3,   Color = "#1F2A40" }
    };

    public List<Player> StartSimulation(int count = 12)
    {
        _recording = null;
        SourceLabel = "Simulated session";
        var pool = new List<string>(Names);
        var list = new List<Player>();

        for (int i = 0; i < count; i++)
        {
            string name;
            if (pool.Count > 0)
            {
                int idx = _rng.Next(pool.Count);
                name = pool[idx];
                pool.RemoveAt(idx);
            }
            else name = "Player" + i;

            var p = new Player
            {
                Name = name,
                Team = i % 2 == 0 ? "Alpha" : "Bravo",
                X = Rand(-Arena + 5, Arena - 5),
                Z = Rand(-Arena + 5, Arena - 5),
                Hp = Math.Round(Rand(35, 100)),
                Weapon = Weapons[_rng.Next(Weapons.Length)],
                State = States[_rng.Next(States.Length)],
                Speed = Rand(3, 7),
                Bob = Rand(0, 6.28)
            };
            NewWaypoint(p);
            list.Add(p);
        }
        return list;
    }

    public void Update(List<Player> players, double dt)
    {
        if (_recording is not null) { UpdateReplay(players, dt); return; }

        foreach (var p in players)
        {
            double dx = p.TargetX - p.X, dz = p.TargetZ - p.Z;
            double d = Math.Sqrt(dx * dx + dz * dz);
            if (d < 1.2) { NewWaypoint(p); p.State = States[_rng.Next(States.Length)]; continue; }

            p.X += dx / d * p.Speed * dt;
            p.Z += dz / d * p.Speed * dt;
            p.Bob += dt * (2 + p.Speed * 0.4);
            p.State = d < 3 ? "Rotating" : "Moving";

            if (_rng.NextDouble() < 0.0015)
                p.Hp = Math.Max(15, Math.Min(100, p.Hp + Math.Round(Rand(-20, 15))));
        }
    }

    private void NewWaypoint(Player p)
    {
        p.TargetX = Rand(-Arena + 3, Arena - 3);
        p.TargetZ = Rand(-Arena + 3, Arena - 3);
    }

    private double Rand(double a, double b) => a + _rng.NextDouble() * (b - a);

    public bool LoadRecording(string path, out string error, out List<Player> firstFrame)
    {
        var rec = RecordingLoader.Load(path, out error);
        firstFrame = new List<Player>();
        if (rec is null) return false;

        _recording = rec;
        _recIndex = 0;
        SourceLabel = "Recording \u00B7 " + Path.GetFileName(path);
        firstFrame = FramePlayers(0);
        return true;
    }

    public void LoadRecording(Recording rec, string label)
    {
        _recording = rec;
        _recIndex = 0;
        SourceLabel = "Recording \u00B7 " + label;
    }

    private void UpdateReplay(List<Player> players, double dt)
    {
        if (_recording is null) return;
        _recIndex += dt * _recording.Fps;
        if (_recIndex >= _recording.Frames.Count) _recIndex = 0;

        var frame = FramePlayers((int)_recIndex);
        players.Clear();
        players.AddRange(frame);
    }

    private List<Player> FramePlayers(int index)
    {
        var list = new List<Player>();
        if (_recording is null || _recording.Frames.Count == 0) return list;

        var f = _recording.Frames[Math.Abs(index) % _recording.Frames.Count];
        foreach (var rp in f.Players)
        {
            list.Add(new Player
            {
                Name = string.IsNullOrWhiteSpace(rp.Name) ? "Player" : rp.Name,
                Team = rp.Team == "Bravo" ? "Bravo" : "Alpha",
                X = rp.X,
                Z = rp.Z,
                Hp = Math.Max(0, Math.Min(100, rp.Hp)),
                Weapon = string.IsNullOrWhiteSpace(rp.Weapon) ? "Recorded" : rp.Weapon!,
                State = string.IsNullOrWhiteSpace(rp.State) ? "Replay" : rp.State!,
                Bob = rp.X + rp.Z,
                Speed = 4
            });
        }
        return list;
    }

    /// <summary>Writes a sample recording next to the program so the Data tab always has something to load.</summary>
    public static string WriteSampleIfMissing()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "assets");
        string file = Path.Combine(dir, "sample-session.json");
        if (File.Exists(file)) return file;

        try
        {
            Directory.CreateDirectory(dir);
            var rng = new Random(42);
            var frames = new List<object>();
            var movers = Names.Select((n, i) => new
            {
                name = n,
                team = i % 2 == 0 ? "Alpha" : "Bravo",
                weapon = Weapons[i % Weapons.Length],
                hx = (rng.NextDouble() - 0.5) * 60,
                hz = (rng.NextDouble() - 0.5) * 60,
                ph = rng.NextDouble() * 6.28,
                spd = 4
            }).ToList();

            for (int f = 0; f < 600; f++)
            {
                double t = f / 20.0;
                var players = movers.Select(m => new
                {
                    name = m.name,
                    team = m.team,
                    weapon = m.weapon,
                    x = Math.Round(Math.Max(-42, Math.Min(42, m.hx + Math.Sin(t * 0.21 * m.spd / 4 + m.ph) * 26)), 2),
                    z = Math.Round(Math.Max(-42, Math.Min(42, m.hz + Math.Cos(t * 0.17 * m.spd / 4 + m.ph * 1.3) * 26)), 2),
                    hp = Math.Round(60 + 35 * Math.Sin(t * 0.4 + m.ph))
                }).ToList();
                frames.Add(new { t = Math.Round(t, 2), players });
            }

            File.WriteAllText(file, JsonSerializer.Serialize(new { fps = 20, source = "sample", frames }));
            return file;
        }
        catch
        {
            return file;
        }
    }
}
