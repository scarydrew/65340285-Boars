using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ScarydrewLauncher
{
    public class GameEntry
    {
        public string id { get; set; }
        public string title { get; set; }
        public string subtitle { get; set; }
        public string description { get; set; }
        public string version { get; set; }
        public string engine { get; set; }
        public string executablePath { get; set; }
        public string coverImagePath { get; set; }
        public string projectFolder { get; set; }
        public string saveFolder { get; set; }
        public string launchArgs { get; set; }
        public int launchCount { get; set; }
        public string lastPlayed { get; set; }
    }

    public class LibraryData
    {
        public string studioName { get; set; }
        public List<GameEntry> games { get; set; }
    }

    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.Run(new LauncherWindow());
        }
    }

    public sealed class LauncherWindow : Window
    {
        private readonly string _baseDir;
        private readonly string _manifestPath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };

        private LibraryData _library;
        private GameEntry _selected;
        private readonly Dictionary<string, Process> _runningProcesses = new Dictionary<string, Process>();

        // Palette
        private static readonly Brush BgDeep       = Freeze(Color.FromRgb(14, 15, 20));
        private static readonly Brush BgSidebar    = Freeze(Color.FromRgb(20, 21, 28));
        private static readonly Brush BgCard       = Freeze(Color.FromRgb(26, 28, 36));
        private static readonly Brush BgCardHover  = Freeze(Color.FromRgb(38, 41, 54));
        private static readonly Brush BgSelected   = Freeze(Color.FromRgb(48, 38, 24));
        private static readonly Brush BorderSubtle = Freeze(Color.FromRgb(50, 54, 68));
        private static readonly Brush AccentGold   = Freeze(Color.FromRgb(240, 194, 82));
        private static readonly Brush AccentAmber  = Freeze(Color.FromRgb(212, 128, 36));
        private static readonly Brush AccentGreen  = Freeze(Color.FromRgb(76, 204, 118));
        private static readonly Brush AccentRed    = Freeze(Color.FromRgb(210, 74, 66));
        private static readonly Brush TextPrimary  = Freeze(Color.FromRgb(245, 242, 234));
        private static readonly Brush TextMuted    = Freeze(Color.FromRgb(166, 170, 184));

        // UI References
        private StackPanel _sidebarList;
        private Image _heroCover;
        private Border _heroFallback;
        private TextBlock _heroTitle;
        private TextBlock _heroSubtitle;
        private TextBlock _heroDesc;
        private TextBlock _heroVersion;
        private TextBlock _heroEngine;
        private TextBlock _heroStats;
        private TextBlock _heroPathInfo;
        private Button _btnPlay;
        private CheckBox _chkWindowed;
        private TextBox _txtExtraArgs;
        private Border _emptyState;
        private Grid _detailGrid;

        public LauncherWindow()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _manifestPath = System.IO.Path.Combine(_baseDir, "games.json");

            Title = "Game Launcher";
            Width = 1140;
            Height = 700;
            MinWidth = 920;
            MinHeight = 580;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgDeep;
            Foreground = TextPrimary;
            FontFamily = new FontFamily("Segoe UI");

            TryLoadWindowIcon();
            BuildLayout();
            LoadLibrary();
            RefreshSidebar();

            if (_library.games.Count > 0)
                SelectGame(_library.games[0]);
            else
                ShowEmptyState();
        }

        private static SolidColorBrush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private void TryLoadWindowIcon()
        {
            string icoPath = System.IO.Path.Combine(_baseDir, "launcher.ico");
            if (File.Exists(icoPath))
            {
                try { Icon = new BitmapImage(new Uri(icoPath, UriKind.Absolute)); }
                catch { }
            }
        }

        private void BuildLayout()
        {
            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT SIDEBAR
            var sidebarBorder = new Border
            {
                Background = BgSidebar,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(0, 0, 1, 0)
            };
            var sidebarGrid = new Grid { Margin = new Thickness(16) };
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerStack = new StackPanel { Margin = new Thickness(4, 6, 4, 18) };
            headerStack.Children.Add(new TextBlock
            {
                Text = "GAME LAUNCHER",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = AccentGold
            });
            headerStack.Children.Add(new TextBlock
            {
                Text = "Personal Indie Studio Library",
                FontSize = 12,
                Foreground = TextMuted,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetRow(headerStack, 0);
            sidebarGrid.Children.Add(headerStack);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _sidebarList = new StackPanel();
            scroll.Content = _sidebarList;
            Grid.SetRow(scroll, 1);
            sidebarGrid.Children.Add(scroll);

            var btnAdd = CreateStyledButton("+ ADD GAME", BgCard, AccentGold, AccentGold, 42);
            btnAdd.Margin = new Thickness(0, 14, 0, 2);
            btnAdd.Click += (s, e) => OpenAddOrEditDialog(null);
            Grid.SetRow(btnAdd, 2);
            sidebarGrid.Children.Add(btnAdd);

            sidebarBorder.Child = sidebarGrid;
            Grid.SetColumn(sidebarBorder, 0);
            root.Children.Add(sidebarBorder);

            // RIGHT HERO DETAIL AREA
            var rightHost = new Grid();
            Grid.SetColumn(rightHost, 1);

            _detailGrid = new Grid();
            _detailGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(365) });
            _detailGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Hero Cover Banner
            var bannerGrid = new Grid { ClipToBounds = true };
            _heroFallback = new Border
            {
                Background = new LinearGradientBrush(
                    Color.FromRgb(42, 30, 18),
                    Color.FromRgb(16, 18, 26),
                    new Point(0, 0), new Point(1, 1))
            };
            bannerGrid.Children.Add(_heroFallback);

            _heroCover = new Image
            {
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            bannerGrid.Children.Add(_heroCover);

            var gradientOverlay = new Border
            {
                Background = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(20, 14, 15, 20), 0.0),
                        new GradientStop(Color.FromArgb(140, 14, 15, 20), 0.62),
                        new GradientStop(Color.FromArgb(255, 14, 15, 20), 1.0)
                    },
                    new Point(0, 0), new Point(0, 1))
            };
            bannerGrid.Children.Add(gradientOverlay);

            var heroTextStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(34, 0, 34, 20)
            };

            var badgeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            _heroVersion = new TextBlock { FontSize = 12, FontWeight = FontWeights.Bold, Foreground = BgDeep };
            badgeRow.Children.Add(new Border
            {
                Background = AccentGold,
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 8, 0),
                Child = _heroVersion
            });
            _heroEngine = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = TextPrimary };
            badgeRow.Children.Add(new Border
            {
                Background = Freeze(Color.FromArgb(200, 30, 34, 46)),
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(9, 3, 9, 3),
                Child = _heroEngine
            });
            heroTextStack.Children.Add(badgeRow);

            _heroTitle = new TextBlock
            {
                FontSize = 38,
                FontWeight = FontWeights.Bold,
                Foreground = TextPrimary,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 2, Opacity = 0.8 }
            };
            heroTextStack.Children.Add(_heroTitle);

            _heroSubtitle = new TextBlock
            {
                FontSize = 15,
                Foreground = AccentGold,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 2, 0, 0)
            };
            heroTextStack.Children.Add(_heroSubtitle);

            bannerGrid.Children.Add(heroTextStack);
            Grid.SetRow(bannerGrid, 0);
            _detailGrid.Children.Add(bannerGrid);

            // Lower Action & Info Panel
            var lowerStack = new StackPanel { Margin = new Thickness(34, 12, 34, 24) };

            // Play + Utility Button Bar
            var actionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
            _btnPlay = CreateStyledButton("PLAY", AccentAmber, AccentGold, Colors.White, 50);
            _btnPlay.Width = 200;
            _btnPlay.FontSize = 18;
            _btnPlay.Margin = new Thickness(0, 0, 12, 0);
            _btnPlay.Click += (s, e) => LaunchSelectedGame();
            actionRow.Children.Add(_btnPlay);

            var btnEdit = CreateStyledButton("Edit", BgCard, BorderSubtle, TextPrimary, 42);
            btnEdit.Padding = new Thickness(16, 0, 16, 0);
            btnEdit.Margin = new Thickness(0, 0, 8, 0);
            btnEdit.Click += (s, e) => { if (_selected != null) OpenAddOrEditDialog(_selected); };
            actionRow.Children.Add(btnEdit);

            var btnGameDir = CreateStyledButton("Game Folder", BgCard, BorderSubtle, TextPrimary, 42);
            btnGameDir.Padding = new Thickness(14, 0, 14, 0);
            btnGameDir.Margin = new Thickness(0, 0, 8, 0);
            btnGameDir.Click += (s, e) => OpenFolderForSelected(FolderKind.Game);
            actionRow.Children.Add(btnGameDir);

            var btnProjDir = CreateStyledButton("Project", BgCard, BorderSubtle, TextPrimary, 42);
            btnProjDir.Padding = new Thickness(14, 0, 14, 0);
            btnProjDir.Margin = new Thickness(0, 0, 8, 0);
            btnProjDir.Click += (s, e) => OpenFolderForSelected(FolderKind.Project);
            actionRow.Children.Add(btnProjDir);

            var btnSavesDir = CreateStyledButton("Saves", BgCard, BorderSubtle, TextPrimary, 42);
            btnSavesDir.Padding = new Thickness(14, 0, 14, 0);
            btnSavesDir.Margin = new Thickness(0, 0, 8, 0);
            btnSavesDir.Click += (s, e) => OpenFolderForSelected(FolderKind.Saves);
            actionRow.Children.Add(btnSavesDir);

            var btnRemove = CreateStyledButton("Remove", Freeze(Color.FromRgb(56, 24, 24)), AccentRed, TextPrimary, 42);
            btnRemove.Padding = new Thickness(14, 0, 14, 0);
            btnRemove.Click += (s, e) => RemoveSelectedGame();
            actionRow.Children.Add(btnRemove);

            lowerStack.Children.Add(actionRow);

            // Description + Stats Card
            var infoCard = new Border
            {
                Background = BgCard,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var infoStack = new StackPanel();
            _heroDesc = new TextBlock
            {
                FontSize = 14,
                Foreground = TextPrimary,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20
            };
            infoStack.Children.Add(_heroDesc);

            _heroStats = new TextBlock
            {
                FontSize = 12,
                Foreground = AccentGold,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 0)
            };
            infoStack.Children.Add(_heroStats);

            _heroPathInfo = new TextBlock
            {
                FontSize = 11,
                Foreground = TextMuted,
                Margin = new Thickness(0, 4, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            infoStack.Children.Add(_heroPathInfo);

            infoCard.Child = infoStack;
            lowerStack.Children.Add(infoCard);

            // Quick Launch Options Row
            var optsRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _chkWindowed = new CheckBox
            {
                Content = "Launch Windowed (1920x1080)",
                Foreground = TextMuted,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 22, 0)
            };
            optsRow.Children.Add(_chkWindowed);

            optsRow.Children.Add(new TextBlock
            {
                Text = "Extra Launch Args:",
                Foreground = TextMuted,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });

            _txtExtraArgs = new TextBox
            {
                Width = 280,
                Height = 28,
                Background = BgCard,
                Foreground = TextPrimary,
                BorderBrush = BorderSubtle,
                Padding = new Thickness(6, 3, 6, 3),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _txtExtraArgs.LostFocus += (s, e) =>
            {
                if (_selected != null)
                {
                    _selected.launchArgs = _txtExtraArgs.Text.Trim();
                    SaveLibrary();
                }
            };
            optsRow.Children.Add(_txtExtraArgs);
            lowerStack.Children.Add(optsRow);

            Grid.SetRow(lowerStack, 1);
            _detailGrid.Children.Add(lowerStack);
            rightHost.Children.Add(_detailGrid);

            _emptyState = new Border
            {
                Visibility = Visibility.Collapsed,
                Child = new TextBlock
                {
                    Text = "No games in your library yet.\nClick '+ ADD GAME' on the left to add any project.",
                    FontSize = 18,
                    Foreground = TextMuted,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            rightHost.Children.Add(_emptyState);

            root.Children.Add(rightHost);
            Content = root;
        }

        private Button CreateStyledButton(string text, Brush bg, Brush border, Color fgColor, double height)
        {
            return CreateStyledButton(text, bg, border, Freeze(fgColor), height);
        }

        private Button CreateStyledButton(string text, Brush bg, Brush border, Brush fg, double height)
        {
            var btn = new Button
            {
                Content = text,
                Height = height,
                Background = bg,
                Foreground = fg,
                BorderBrush = border,
                BorderThickness = new Thickness(1.5),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };

            var tpl = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "bd";
            borderFactory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            borderFactory.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            borderFactory.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            borderFactory.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));

            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cp);

            tpl.VisualTree = borderFactory;
            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.90));
            tpl.Triggers.Add(hoverTrigger);
            var disTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.48));
            tpl.Triggers.Add(disTrigger);

            btn.Template = tpl;
            return btn;
        }

        private void LoadLibrary()
        {
            if (File.Exists(_manifestPath))
            {
                try
                {
                    string raw = File.ReadAllText(_manifestPath);
                    _library = _json.Deserialize<LibraryData>(raw);
                }
                catch { }
            }

            if (_library == null)
                _library = new LibraryData { studioName = "Scarydrew Studio", games = new List<GameEntry>() };
            if (_library.games == null)
                _library.games = new List<GameEntry>();
        }

        private void SaveLibrary()
        {
            try
            {
                string raw = _json.Serialize(_library);
                File.WriteAllText(_manifestPath, raw);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save games.json: " + ex.Message, "Save Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private string ResolvePath(string p)
        {
            if (string.IsNullOrWhiteSpace(p)) return string.Empty;
            string expanded = Environment.ExpandEnvironmentVariables(p.Trim());
            if (System.IO.Path.IsPathRooted(expanded)) return expanded;
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(_baseDir, expanded));
        }

        private bool IsGameRunning(GameEntry g)
        {
            if (g == null || string.IsNullOrEmpty(g.id)) return false;
            Process proc;
            if (_runningProcesses.TryGetValue(g.id, out proc))
            {
                try
                {
                    if (proc != null && !proc.HasExited) return true;
                }
                catch { }
                _runningProcesses.Remove(g.id);
            }
            return false;
        }

        private void RefreshSidebar()
        {
            _sidebarList.Children.Clear();
            foreach (var game in _library.games)
            {
                var captured = game;
                bool isSel = _selected == game;
                bool running = IsGameRunning(game);
                string exeFull = ResolvePath(game.executablePath);
                bool exists = !string.IsNullOrEmpty(exeFull) && File.Exists(exeFull);

                var card = new Border
                {
                    Background = isSel ? BgSelected : BgCard,
                    BorderBrush = isSel ? AccentGold : BorderSubtle,
                    BorderThickness = new Thickness(isSel ? 2 : 1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 0, 10),
                    Cursor = Cursors.Hand
                };

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var dot = new Ellipse
                {
                    Width = 9,
                    Height = 9,
                    Fill = running ? AccentGold : (exists ? AccentGreen : AccentRed),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                Grid.SetColumn(dot, 0);
                row.Children.Add(dot);

                var textCol = new StackPanel();
                textCol.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(game.title) ? "Untitled Game" : game.title,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = TextPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                string statusLabel = running ? "Running" : (exists ? (game.version ?? "Ready") : "Build Missing");
                textCol.Children.Add(new TextBlock
                {
                    Text = statusLabel + (string.IsNullOrWhiteSpace(game.engine) ? "" : "  ·  " + game.engine),
                    FontSize = 11,
                    Foreground = running ? AccentGold : TextMuted,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                Grid.SetColumn(textCol, 1);
                row.Children.Add(textCol);

                card.Child = row;
                card.MouseLeftButtonUp += (s, e) => SelectGame(captured);
                card.MouseEnter += (s, e) => { if (_selected != captured) card.Background = BgCardHover; };
                card.MouseLeave += (s, e) => { if (_selected != captured) card.Background = BgCard; };
                _sidebarList.Children.Add(card);
            }
        }

        private void ShowEmptyState()
        {
            _selected = null;
            _detailGrid.Visibility = Visibility.Collapsed;
            _emptyState.Visibility = Visibility.Visible;
        }

        private void SelectGame(GameEntry game)
        {
            _selected = game;
            _detailGrid.Visibility = Visibility.Visible;
            _emptyState.Visibility = Visibility.Collapsed;

            _heroTitle.Text = game.title ?? "Untitled Game";
            _heroSubtitle.Text = game.subtitle ?? "";
            _heroDesc.Text = string.IsNullOrWhiteSpace(game.description) ? "No description set." : game.description;
            _heroVersion.Text = string.IsNullOrWhiteSpace(game.version) ? "v0.1.0" : game.version;
            _heroEngine.Text = string.IsNullOrWhiteSpace(game.engine) ? "Standalone PC" : game.engine;

            string last = string.IsNullOrWhiteSpace(game.lastPlayed) ? "Never" : game.lastPlayed;
            _heroStats.Text = string.Format("Launches: {0}   ·   Last Played: {1}", game.launchCount, last);

            string exeFull = ResolvePath(game.executablePath);
            bool exists = !string.IsNullOrEmpty(exeFull) && File.Exists(exeFull);
            _heroPathInfo.Text = "Executable: " + (string.IsNullOrEmpty(exeFull) ? "(not configured)" : exeFull);
            _txtExtraArgs.Text = game.launchArgs ?? "";

            bool running = IsGameRunning(game);
            _btnPlay.IsEnabled = exists && !running;
            _btnPlay.Content = running ? "RUNNING..." : (exists ? "PLAY" : "BUILD NOT FOUND");
            _btnPlay.Background = running ? BgCard : (exists ? AccentAmber : Freeze(Color.FromRgb(64, 34, 34)));

            // Cover Image
            string coverFull = ResolvePath(game.coverImagePath);
            if (!string.IsNullOrEmpty(coverFull) && File.Exists(coverFull))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(coverFull, UriKind.Absolute);
                    bmp.EndInit();
                    _heroCover.Source = bmp;
                    _heroCover.Visibility = Visibility.Visible;
                }
                catch { _heroCover.Visibility = Visibility.Collapsed; }
            }
            else
            {
                _heroCover.Source = null;
                _heroCover.Visibility = Visibility.Collapsed;
            }

            RefreshSidebar();
        }

        private void LaunchSelectedGame()
        {
            if (_selected == null) return;
            string exeFull = ResolvePath(_selected.executablePath);
            if (string.IsNullOrEmpty(exeFull) || !File.Exists(exeFull))
            {
                MessageBox.Show("Executable not found:\n" + exeFull, "Missing Build", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string args = (_txtExtraArgs.Text ?? "").Trim();
                if (_chkWindowed.IsChecked == true)
                    args = ("-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 " + args).Trim();

                var psi = new ProcessStartInfo
                {
                    FileName = exeFull,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(exeFull),
                    Arguments = args,
                    UseShellExecute = true
                };

                var proc = Process.Start(psi);
                var launched = _selected;
                launched.launchCount++;
                launched.lastPlayed = DateTime.Now.ToString("MMM d, yyyy  h:mm tt");
                launched.launchArgs = (_txtExtraArgs.Text ?? "").Trim();
                SaveLibrary();

                if (proc != null)
                {
                    _runningProcesses[launched.id] = proc;
                    proc.EnableRaisingEvents = true;
                    proc.Exited += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _runningProcesses.Remove(launched.id);
                        if (_selected == launched) SelectGame(launched);
                        else RefreshSidebar();
                    }));
                }

                SelectGame(launched);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to launch game:\n" + ex.Message, "Launch Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private enum FolderKind { Game, Project, Saves }

        private void OpenFolderForSelected(FolderKind kind)
        {
            if (_selected == null) return;
            string path = string.Empty;
            if (kind == FolderKind.Game)
            {
                string exe = ResolvePath(_selected.executablePath);
                path = !string.IsNullOrEmpty(exe) ? System.IO.Path.GetDirectoryName(exe) : string.Empty;
            }
            else if (kind == FolderKind.Project)
            {
                path = ResolvePath(_selected.projectFolder);
            }
            else
            {
                path = ResolvePath(_selected.saveFolder);
            }

            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
            {
                MessageBox.Show("Folder does not exist yet:\n" + (string.IsNullOrEmpty(path) ? "(not set)" : path),
                    "Folder Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "\"" + path + "\"", UseShellExecute = true });
        }

        private void RemoveSelectedGame()
        {
            if (_selected == null) return;
            var res = MessageBox.Show(
                "Remove '" + _selected.title + "' from the Launcher library?\n\n(Your game files and saves will NOT be deleted.)",
                "Remove From Library", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            _library.games.Remove(_selected);
            SaveLibrary();
            RefreshSidebar();
            if (_library.games.Count > 0) SelectGame(_library.games[0]);
            else ShowEmptyState();
        }

        private void OpenAddOrEditDialog(GameEntry existing)
        {
            var dlg = new Window
            {
                Title = existing == null ? "Add Game to Library" : "Edit Game",
                Width = 540,
                Height = 560,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = BgSidebar,
                Foreground = TextPrimary,
                ResizeMode = ResizeMode.NoResize,
                FontFamily = new FontFamily("Segoe UI")
            };

            var stack = new StackPanel { Margin = new Thickness(24) };
            var txtTitle = AddField(stack, "Game Title", existing != null ? existing.title : "");
            var txtSub   = AddField(stack, "Tagline / Subtitle", existing != null ? existing.subtitle : "");
            var txtVer   = AddField(stack, "Version", existing != null ? existing.version : "v0.1.0");
            var txtEng   = AddField(stack, "Engine / Tag", existing != null ? existing.engine : "Unity 6");
            var txtDesc  = AddField(stack, "Description", existing != null ? existing.description : "");
            var txtExe   = AddBrowseField(stack, "Executable (.exe)", existing != null ? existing.executablePath : "", "Executable (*.exe)|*.exe|All Files (*.*)|*.*");
            var txtCover = AddBrowseField(stack, "Cover Image (.png / .jpg)", existing != null ? existing.coverImagePath : "", "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|All Files (*.*)|*.*");
            var txtProj  = AddField(stack, "Project Folder (optional)", existing != null ? existing.projectFolder : "");
            var txtSave  = AddField(stack, "Save Folder (optional)", existing != null ? existing.saveFolder : "");

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };
            var btnCancel = CreateStyledButton("Cancel", BgCard, BorderSubtle, TextPrimary, 36);
            btnCancel.Width = 96;
            btnCancel.Margin = new Thickness(0, 0, 10, 0);
            btnCancel.Click += (s, e) => dlg.DialogResult = false;
            btnRow.Children.Add(btnCancel);

            var btnSave = CreateStyledButton(existing == null ? "Add Game" : "Save Changes", AccentAmber, AccentGold, Colors.White, 36);
            btnSave.Width = 130;
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtTitle.Text))
                {
                    MessageBox.Show("Please enter a Game Title.", "Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var entry = existing ?? new GameEntry { id = Guid.NewGuid().ToString("N") };
                entry.title = txtTitle.Text.Trim();
                entry.subtitle = txtSub.Text.Trim();
                entry.version = txtVer.Text.Trim();
                entry.engine = txtEng.Text.Trim();
                entry.description = txtDesc.Text.Trim();
                entry.executablePath = txtExe.Text.Trim();
                entry.coverImagePath = txtCover.Text.Trim();
                entry.projectFolder = txtProj.Text.Trim();
                entry.saveFolder = txtSave.Text.Trim();

                if (existing == null) _library.games.Add(entry);
                SaveLibrary();
                SelectGame(entry);
                dlg.DialogResult = true;
            };
            btnRow.Children.Add(btnSave);
            stack.Children.Add(btnRow);

            dlg.Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack };
            dlg.ShowDialog();
        }

        private TextBox AddField(StackPanel parent, string label, string value)
        {
            parent.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = TextMuted, Margin = new Thickness(0, 6, 0, 3) });
            var tb = new TextBox
            {
                Text = value ?? "",
                Height = 30,
                Background = BgCard,
                Foreground = TextPrimary,
                BorderBrush = BorderSubtle,
                Padding = new Thickness(6, 3, 6, 3),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            parent.Children.Add(tb);
            return tb;
        }

        private TextBox AddBrowseField(StackPanel parent, string label, string value, string filter)
        {
            parent.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = TextMuted, Margin = new Thickness(0, 6, 0, 3) });
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tb = new TextBox
            {
                Text = value ?? "",
                Height = 30,
                Background = BgCard,
                Foreground = TextPrimary,
                BorderBrush = BorderSubtle,
                Padding = new Thickness(6, 3, 6, 3),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(tb, 0);
            grid.Children.Add(tb);

            var browse = CreateStyledButton("Browse...", BgCard, BorderSubtle, AccentGold, 30);
            browse.Padding = new Thickness(12, 0, 12, 0);
            browse.Margin = new Thickness(8, 0, 0, 0);
            browse.Click += (s, e) =>
            {
                var ofd = new OpenFileDialog { Filter = filter };
                if (ofd.ShowDialog() == true)
                    tb.Text = ofd.FileName;
            };
            Grid.SetColumn(browse, 1);
            grid.Children.Add(browse);

            parent.Children.Add(grid);
            return tb;
        }
    }
}
