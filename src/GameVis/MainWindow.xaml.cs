using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace GameVis;

/// <summary>The main window: hosts the drawing surface, drives the frame loop and owns input.</summary>
public partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly SimulationEngine _engine = new();
    private readonly SceneRenderer _scene = new();
    private readonly DispatcherTimer _timer;
    private readonly SettingsMenuWindow _menu;
    private readonly Dictionary<Key, bool> _keys = new();
    private readonly List<Player> _players;

    private DateTime _last = DateTime.UtcNow;
    private double _time;
    private Point _lastMouse;
    private bool _dragging;
    private bool _didDrag;

    public Camera Camera { get; } = new();
    public Player? SelectedPlayer { get; set; }
    public IReadOnlyList<Player> Players => _players;
    public AppSettings Settings => _settings;

    public MainWindow()
    {
        InitializeComponent();

        _players = _engine.StartSimulation(12);
        _menu = new SettingsMenuWindow(_settings, _engine, _players, this);

        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;

        Loaded += (_, _) =>
        {
            SimulationEngine.WriteSampleIfMissing();
            _timer.Start();
            _menu.Show();
            _menu.UpdateSource(_engine.SourceLabel);
        };
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        double dt = Math.Min(0.05, (now - _last).TotalSeconds);
        _last = now;
        _time += dt * 1000;

        UpdateCamera(dt);
        _engine.Update(_players, dt);

        if (SelectedPlayer is not null && !_players.Contains(SelectedPlayer)) SelectedPlayer = null;

        Surface.InvalidateVisual();
        _menu.Tick(_players);
    }

    private void UpdateCamera(double dt)
    {
        double speed = 14 * dt;
        double f = 0, r = 0;
        if (IsDown(Key.W)) f += 1;
        if (IsDown(Key.S)) f -= 1;
        if (IsDown(Key.A)) r -= 1;
        if (IsDown(Key.D)) r += 1;
        if (f == 0 && r == 0) return;

        double len = Math.Sqrt(f * f + r * r);
        f /= len; r /= len;

        Camera.X += (Math.Sin(Camera.Yaw) * f + Math.Cos(Camera.Yaw) * r) * speed;
        Camera.Z += (Math.Cos(Camera.Yaw) * f - Math.Sin(Camera.Yaw) * r) * speed;
        Camera.X = Math.Max(-_engine.Arena - 6, Math.Min(_engine.Arena + 6, Camera.X));
        Camera.Z = Math.Max(-_engine.Arena - 6, Math.Min(_engine.Arena + 6, Camera.Z));
    }

    private bool IsDown(Key k) => _keys.TryGetValue(k, out var v) && v;

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        _dragging = true;
        _didDrag = false;
        _lastMouse = e.GetPosition(this);
        CaptureMouse();
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragging && !_didDrag && e.ChangedButton == MouseButton.Left) SelectAt(e.GetPosition(this));
        _dragging = false;
        _didDrag = false;
        ReleaseMouseCapture();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        var p = e.GetPosition(this);
        double dx = p.X - _lastMouse.X, dy = p.Y - _lastMouse.Y;
        if (Math.Abs(dx) + Math.Abs(dy) > 2) _didDrag = true;

        Camera.Yaw += dx * 0.0042;
        Camera.Pitch = Math.Max(-1.2, Math.Min(0.6, Camera.Pitch + dy * 0.0032));
        _lastMouse = p;
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        _settings.RadarRange = Math.Max(25, Math.Min(150, _settings.RadarRange + (e.Delta > 0 ? 5 : -5)));
        _settings.Save();
        _menu.RefreshValues();
    }

    private void SelectAt(Point p)
    {
        Player? best = null;
        double bestD = 80;
        foreach (var (player, chest, _) in _scene.HitList)
        {
            double d = Math.Sqrt(Math.Pow(chest.X - p.X, 2) + Math.Pow(chest.Y - p.Y, 2));
            if (d < bestD) { bestD = d; best = player; }
        }
        SelectedPlayer = best;
        _menu.HighlightSelection(best);
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (_menu.TryCaptureHotkey(e.Key)) { e.Handled = true; return; }

        _keys[e.Key] = true;

        string k = e.Key.ToString();
        if (k == _settings.MenuKey) { _menu.Toggle(); e.Handled = true; return; }
        if (k == _settings.RadarKey) { _settings.Radar = !_settings.Radar; _settings.Save(); _menu.RefreshValues(); e.Handled = true; return; }
        if (k == _settings.BoxesKey) { _settings.Boxes = !_settings.Boxes; _settings.Save(); _menu.RefreshValues(); e.Handled = true; return; }
        if (k == _settings.PanelKey) { _settings.InfoPanel = !_settings.InfoPanel; _settings.Save(); _menu.RefreshValues(); e.Handled = true; return; }
    }

    private void OnKeyUp(object sender, KeyEventArgs e) => _keys[e.Key] = false;

    /// <summary>Handles the DrawingSurface.Render event.</summary>
    private void OnRender(object sender, DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 1 || h <= 1) return;

        var state = new SceneState
        {
            Settings = _settings,
            Selected = SelectedPlayer,
            Time = _time,
            Arena = _engine.Arena,
            SourceLabel = _engine.SourceLabel
        };
        state.Players.AddRange(_players);
        state.Obstacles.AddRange(_engine.Obstacles);
        var cam = state.Camera;
        cam.X = Camera.X; cam.Y = Camera.Y; cam.Z = Camera.Z; cam.Yaw = Camera.Yaw; cam.Pitch = Camera.Pitch;

        _scene.Render(dc, w, h, state);
        RadarRenderer.Render(dc, w, h, state, 1.0 / 60.0);
        DrawHint(dc, h);
    }

    private void DrawHint(DrawingContext dc, double h)
    {
        var face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var ft = new FormattedText(
            "WASD move  \u00B7  drag look  \u00B7  click to select  \u00B7  " + _settings.MenuKey + " menu",
            System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 12,
            Draw.Brush("#8B94A7"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var r = new Rect(14, h - 44, ft.Width + 28, 30);
        dc.DrawRoundedRectangle(Draw.Brush(0xE8, "#10141D"), Draw.Pen("#1E2636", 1), r, 10, 10);
        dc.DrawText(ft, new Point(r.X + 14, r.Y + (r.Height - ft.Height) / 2));
    }

    internal void ReplacePlayers(List<Player> players)
    {
        _players.Clear();
        _players.AddRange(players);
        SelectedPlayer = null;
    }

    internal void CaptureHotkey(string action)
    {
        Keyboard.Focus(this);
    }
}
