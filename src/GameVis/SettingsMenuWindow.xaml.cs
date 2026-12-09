using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace GameVis;

public partial class SettingsMenuWindow : Window
{
    private readonly AppSettings _s;
    private readonly SimulationEngine _engine;
    private readonly List<Player> _players;
    private readonly MainWindow _owner;
    private bool _loading = true;
    private string _capture = "";
    private Player? _selected;
    private double _listRefresh;

    private static readonly Color[] Palette =
    {
        Colors.White, Colors.Black, Colors.Red, Colors.Orange, Colors.Yellow, Colors.Lime,
        Colors.Green, Colors.Cyan, Colors.DodgerBlue, Colors.Blue, Colors.Magenta, Colors.Purple
    };

    public SettingsMenuWindow(AppSettings settings, SimulationEngine engine, List<Player> players, MainWindow owner)
    {
        InitializeComponent();
        _s = settings; _engine = engine; _players = players; _owner = owner;

        SlFov.Value = _s.Fov;
        SlRange.Value = _s.RadarRange;
        LblFov.Text = Math.Round(_s.Fov) + "\u00B0";
        LblRange.Text = Math.Round(_s.RadarRange) + " m";

        Loaded += (_, _) => { RefreshValues(); _loading = false; };
    }

    // ---------------------------------------------------------------- tabs

    private void OnTab(object sender, RoutedEventArgs e)
    {
        var b = (Button)sender;
        PageVisuals.Visibility = b == TabVisuals ? Visibility.Visible : Visibility.Collapsed;
        PageRadar.Visibility = b == TabRadar ? Visibility.Visible : Visibility.Collapsed;
        PageHotkeys.Visibility = b == TabHotkeys ? Visibility.Visible : Visibility.Collapsed;
        PagePlayers.Visibility = b == TabPlayers ? Visibility.Visible : Visibility.Collapsed;
        PageData.Visibility = b == TabData ? Visibility.Visible : Visibility.Collapsed;

        foreach (var tab in new[] { TabVisuals, TabRadar, TabHotkeys, TabPlayers, TabData })
        {
            bool on = tab == b;
            tab.Background = new SolidColorBrush(on ? Color.FromArgb(0x33, 0x00, 0xA2, 0xFF) : Color.FromArgb(0xFF, 0x15, 0x1B, 0x29));
            tab.Foreground = new SolidColorBrush(on ? Color.FromRgb(0x00, 0xA2, 0xFF) : Color.FromRgb(0xE8, 0xEC, 0xF4));
        }
    }

    private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Toggle();

    public void Toggle()
    {
        if (IsVisible) Hide();
        else { Show(); _owner.Activate(); }
    }

    private void OnSetting(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.Boxes = CbBoxes.IsChecked == true;
        _s.Outlines = CbOutlines.IsChecked == true;
        _s.CornerBox = CbCorner.IsChecked == true;
        _s.TeamColors = CbTeamColors.IsChecked == true;
        _s.Names = CbNames.IsChecked == true;
        _s.Health = CbHealth.IsChecked == true;
        _s.Distance = CbDistance.IsChecked == true;
        _s.SnapLines = CbSnaplines.IsChecked == true;
        _s.InfoPanel = CbInfoPanel.IsChecked == true;
        _s.Radar = CbRadar.IsChecked == true;
        _s.RadarDots = CbRadarDots.IsChecked == true;
        _s.RadarSweep = CbRadarSweep.IsChecked == true;
        _s.Save();
    }

    private void OnFov(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        _s.Fov = e.NewValue;
        LblFov.Text = Math.Round(e.NewValue) + "\u00B0";
        _s.Save();
    }

    private void OnRange(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        _s.RadarRange = e.NewValue;
        LblRange.Text = Math.Round(e.NewValue) + " m";
        _s.Save();
    }

    private void OnColor(object sender, RoutedEventArgs e)
    {
        var b = (Button)sender;
        string current = b == BtnTeamColor ? _s.TeamColor
                       : b == BtnEnemyColor ? _s.EnemyColor
                       : b == BtnBoxColor ? _s.BoxColor : _s.NameColor;

        int idx = Array.FindIndex(Palette, c => $"#{c.R:X2}{c.G:X2}{c.B:X2}" == current.ToUpperInvariant());
        var next = Palette[(idx + 1 + Palette.Length) % Palette.Length];
        string hex = $"#{next.R:X2}{next.G:X2}{next.B:X2}";

        if (b == BtnTeamColor) _s.TeamColor = hex;
        else if (b == BtnEnemyColor) _s.EnemyColor = hex;
        else if (b == BtnBoxColor) _s.BoxColor = hex;
        else _s.NameColor = hex;

        _s.Save();
        RefreshValues();
    }

    private void OnBind(object sender, RoutedEventArgs e)
    {
        var b = (Button)sender;
        _capture = b == BtnHkMenu ? "Menu" : b == BtnHkRadar ? "Radar" : b == BtnHkBoxes ? "Boxes" : "Panel";
        _owner.Focus();
    }

    /// <summary>Called by the main window while a binding is being captured.</summary>
    public bool TryCaptureHotkey(Key key)
    {
        if (_capture == "") return false;

        if (key != Key.Escape)
        {
            string name = key.ToString();
            if (_capture == "Menu") _s.MenuKey = name;
            else if (_capture == "Radar") _s.RadarKey = name;
            else if (_capture == "Boxes") _s.BoxesKey = name;
            else _s.PanelKey = name;
            _s.Save();
        }

        _capture = "";
        RefreshValues();
        return true;
    }

    private void OnSimulate(object sender, RoutedEventArgs e)
    {
        _owner.ReplacePlayers(_engine.StartSimulation(12));
        UpdateSource(_engine.SourceLabel);
        BuildPlayerList();
    }

    private void OnLoadRecording(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Open a recording",
            Filter = "Recording (*.json)|*.json|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog() != true) return;

        if (_engine.LoadRecording(dlg.FileName, out string error, out var first))
        {
            _owner.ReplacePlayers(first);
            UpdateSource(_engine.SourceLabel);
            BuildPlayerList();
            MessageBox.Show(this, $"Loaded {_engine.FrameCount} frames at {_engine.RecordingFps:0.#} fps.",
                "GameVis Studio", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(this, error, "GameVis Studio", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        var d = new AppSettings();
        foreach (var p in typeof(AppSettings).GetProperties())
            if (p.CanWrite) p.SetValue(_s, p.GetValue(d));
        _s.Save();
        RefreshValues();
    }

    public void UpdateSource(string label) => LblSource.Text = "Current source: " + label;

    public void Tick(List<Player> players)
    {
        _listRefresh += 1.0 / 60.0;
        if (PagePlayers.Visibility == Visibility.Visible && _listRefresh > 1.0)
        {
            _listRefresh = 0;
            BuildPlayerList();
        }
    }

    public void HighlightSelection(Player? p)
    {
        _selected = p;
        BuildPlayerList();
    }

    private void BuildPlayerList()
    {
        PlayerList.Children.Clear();
        var sorted = _players.OrderByDescending(p => p.Hp).ToList();

        foreach (var p in sorted)
        {
            var col = Draw.PlayerColor(p, _s);
            byte cardAlpha = ReferenceEquals(p, _selected) ? (byte)0x22 : (byte)0x0A;

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(cardAlpha, 0xFF, 0xFF, 0xFF)),
                BorderBrush = new SolidColorBrush(ReferenceEquals(p, _selected) ? col : Color.FromRgb(0x1E, 0x26, 0x36)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var dot = new Ellipse
            {
                Width = 9, Height = 9,
                Fill = new SolidColorBrush(col),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(dot, 0);

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(new TextBlock
            {
                Text = p.Name,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE8, 0xEC, 0xF4)),
                FontWeight = FontWeights.SemiBold,
                FontSize = 13
            });
            var bar = new ProgressBar
            {
                Value = p.Hp,
                Maximum = 100,
                Height = 4,
                Width = 120,
                Margin = new Thickness(0, 4, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(0x14, 0x19, 0x26)),
                Foreground = new SolidColorBrush(p.Hp > 50 ? Color.FromRgb(0x00, 0xC8, 0x53)
                    : p.Hp > 25 ? Color.FromRgb(0xFF, 0xB3, 0x00) : Color.FromRgb(0xFF, 0x3D, 0x3D))
            };
            stack.Children.Add(bar);
            Grid.SetColumn(stack, 1);

            var meta = new TextBlock
            {
                Text = $"{p.Team} \u00B7 {Math.Round(p.Hp)} hp \u00B7 {p.Weapon}",
                Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0xA7)),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(meta, 2);

            grid.Children.Add(dot);
            grid.Children.Add(stack);
            grid.Children.Add(meta);
            card.Child = grid;

            var captured = p;
            card.MouseLeftButtonDown += (_, _) =>
            {
                _selected = captured;
                _owner.SelectedPlayer = captured;
                BuildPlayerList();
            };

            PlayerList.Children.Add(card);
        }
    }

    public void RefreshValues()
    {
        _loading = true;
        CbBoxes.IsChecked = _s.Boxes;
        CbOutlines.IsChecked = _s.Outlines;
        CbCorner.IsChecked = _s.CornerBox;
        CbTeamColors.IsChecked = _s.TeamColors;
        CbNames.IsChecked = _s.Names;
        CbHealth.IsChecked = _s.Health;
        CbDistance.IsChecked = _s.Distance;
        CbSnaplines.IsChecked = _s.SnapLines;
        CbInfoPanel.IsChecked = _s.InfoPanel;
        CbRadar.IsChecked = _s.Radar;
        CbRadarDots.IsChecked = _s.RadarDots;
        CbRadarSweep.IsChecked = _s.RadarSweep;

        SlFov.Value = _s.Fov;
        SlRange.Value = _s.RadarRange;
        LblFov.Text = Math.Round(_s.Fov) + "\u00B0";
        LblRange.Text = Math.Round(_s.RadarRange) + " m";

        BtnTeamColor.Content = _s.TeamColor;
        BtnTeamColor.Background = Draw.Brush(_s.TeamColor);
        BtnEnemyColor.Content = _s.EnemyColor;
        BtnEnemyColor.Background = Draw.Brush(_s.EnemyColor);
        BtnBoxColor.Content = _s.BoxColor;
        BtnBoxColor.Background = Draw.Brush(_s.BoxColor);
        BtnNameColor.Content = _s.NameColor;
        BtnNameColor.Background = Draw.Brush(_s.NameColor);

        BtnHkMenu.Content = _s.MenuKey;
        BtnHkRadar.Content = _s.RadarKey;
        BtnHkBoxes.Content = _s.BoxesKey;
        BtnHkPanel.Content = _s.PanelKey;

        _loading = false;
    }
}
