using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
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
        public string githubRepo { get; set; }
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
            // GitHub Releases API requires TLS 1.2 on .NET Framework 4.x
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12; }
            catch { }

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
        private Border _heroUpdateBadge;
        private TextBlock _heroUpdateBadgeText;
        private TextBlock _heroStats;
        private TextBlock _heroPathInfo;
        private Button _btnPlay;
        private Button _btnCheckUpdate;
        private Border _updateBanner;
        private TextBlock _updateBannerTitle;
        private TextBlock _updateBannerSub;
        private Button _btnDownloadUpdate;
        private Button _btnReleaseNotes;
        private ProgressBar _updateProgress;
        private TextBlock _updateStatusText;
        private CheckBox _chkWindowed;
        private TextBox _txtExtraArgs;
        private Border _emptyState;
        private Grid _detailGrid;

        // GitHub Release Update State
        private bool _windowRendered;
        private bool _isCheckingUpdate;
        private bool _pendingLaunchAfterCheck;
        private bool _isDownloadingUpdate;
        private bool _updateRequiredForSelected;
        private readonly HashSet<string> _notifiedStartupUpdates = new HashSet<string>();
        private string _latestTag;
        private string _latestReleaseUrl;
        private string _latestAssetUrl;
        private string _latestAssetName;
        private long _latestAssetSize;
        private bool _latestAssetIsZip;
        private WebClient _activeDownloader;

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

            ContentRendered += (s, e) =>
            {
                if (_windowRendered) return;
                _windowRendered = true;
                if (_selected != null && !string.IsNullOrWhiteSpace(_selected.githubRepo))
                    CheckForUpdatesAsync(userInitiated: false, launchIfUpToDate: false);
            };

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
                Margin = new Thickness(0, 0, 8, 0),
                Child = _heroEngine
            });
            _heroUpdateBadgeText = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AccentGreen, Text = "Checking GitHub..." };
            _heroUpdateBadge = new Border
            {
                Background = Freeze(Color.FromArgb(200, 20, 38, 28)),
                BorderBrush = AccentGreen,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(9, 3, 9, 3),
                Visibility = Visibility.Collapsed,
                Child = _heroUpdateBadgeText
            };
            badgeRow.Children.Add(_heroUpdateBadge);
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

            // Play + Update + Utility Button Bar (WrapPanel prevents any button from ever clipping off-screen!)
            var actionRow = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 14) };
            _btnPlay = CreateStyledButton("PLAY", AccentAmber, AccentGold, Colors.White, 46);
            _btnPlay.Width = 175;
            _btnPlay.FontSize = 17;
            _btnPlay.Margin = new Thickness(0, 0, 10, 8);
            _btnPlay.Click += (s, e) => LaunchSelectedGame();
            actionRow.Children.Add(_btnPlay);

            _btnCheckUpdate = CreateStyledButton("Check Updates", Freeze(Color.FromRgb(26, 44, 34)), AccentGreen, AccentGreen, 46);
            _btnCheckUpdate.Padding = new Thickness(14, 0, 14, 0);
            _btnCheckUpdate.Margin = new Thickness(0, 0, 10, 8);
            _btnCheckUpdate.Click += (s, e) => CheckForUpdatesAsync(userInitiated: true);
            actionRow.Children.Add(_btnCheckUpdate);

            var btnEdit = CreateStyledButton("Edit", BgCard, BorderSubtle, TextPrimary, 40);
            btnEdit.Padding = new Thickness(12, 0, 12, 0);
            btnEdit.Margin = new Thickness(0, 0, 8, 8);
            btnEdit.Click += (s, e) => { if (_selected != null) OpenAddOrEditDialog(_selected); };
            actionRow.Children.Add(btnEdit);

            var btnGameDir = CreateStyledButton("Game Folder", BgCard, BorderSubtle, TextPrimary, 40);
            btnGameDir.Padding = new Thickness(12, 0, 12, 0);
            btnGameDir.Margin = new Thickness(0, 0, 8, 8);
            btnGameDir.Click += (s, e) => OpenFolderForSelected(FolderKind.Game);
            actionRow.Children.Add(btnGameDir);

            var btnProjDir = CreateStyledButton("Project", BgCard, BorderSubtle, TextPrimary, 40);
            btnProjDir.Padding = new Thickness(12, 0, 12, 0);
            btnProjDir.Margin = new Thickness(0, 0, 8, 8);
            btnProjDir.Click += (s, e) => OpenFolderForSelected(FolderKind.Project);
            actionRow.Children.Add(btnProjDir);

            var btnSavesDir = CreateStyledButton("Saves", BgCard, BorderSubtle, TextPrimary, 40);
            btnSavesDir.Padding = new Thickness(12, 0, 12, 0);
            btnSavesDir.Margin = new Thickness(0, 0, 8, 8);
            btnSavesDir.Click += (s, e) => OpenFolderForSelected(FolderKind.Saves);
            actionRow.Children.Add(btnSavesDir);

            var btnRemove = CreateStyledButton("Remove", Freeze(Color.FromRgb(56, 24, 24)), AccentRed, TextPrimary, 40);
            btnRemove.Padding = new Thickness(12, 0, 12, 0);
            btnRemove.Margin = new Thickness(0, 0, 0, 8);
            btnRemove.Click += (s, e) => RemoveSelectedGame();
            actionRow.Children.Add(btnRemove);

            lowerStack.Children.Add(actionRow);

            // GitHub Update Banner (auto-shown when a newer release exists on GitHub!)
            _updateBanner = new Border
            {
                Background = Freeze(Color.FromRgb(22, 42, 32)),
                BorderBrush = AccentGreen,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 0, 12),
                Visibility = Visibility.Collapsed
            };
            var updStack = new StackPanel();
            var updTop = new Grid();
            updTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            updTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var updTextCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _updateBannerTitle = new TextBlock
            {
                Text = "UPDATE AVAILABLE",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = AccentGreen
            };
            _updateBannerSub = new TextBlock
            {
                Text = "",
                FontSize = 12,
                Foreground = TextPrimary,
                Margin = new Thickness(0, 2, 0, 0)
            };
            updTextCol.Children.Add(_updateBannerTitle);
            updTextCol.Children.Add(_updateBannerSub);
            Grid.SetColumn(updTextCol, 0);
            updTop.Children.Add(updTextCol);

            var updBtnCol = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _btnReleaseNotes = CreateStyledButton("Release Notes", BgCard, BorderSubtle, TextPrimary, 34);
            _btnReleaseNotes.Padding = new Thickness(12, 0, 12, 0);
            _btnReleaseNotes.Margin = new Thickness(0, 0, 8, 0);
            _btnReleaseNotes.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(_latestReleaseUrl))
                    Process.Start(new ProcessStartInfo { FileName = _latestReleaseUrl, UseShellExecute = true });
            };
            updBtnCol.Children.Add(_btnReleaseNotes);

            _btnDownloadUpdate = CreateStyledButton("DOWNLOAD & INSTALL", AccentGreen, AccentGold, BgDeep, 34);
            _btnDownloadUpdate.Padding = new Thickness(16, 0, 16, 0);
            _btnDownloadUpdate.Click += (s, e) => DownloadAndInstallLatestUpdate();
            updBtnCol.Children.Add(_btnDownloadUpdate);

            Grid.SetColumn(updBtnCol, 1);
            updTop.Children.Add(updBtnCol);
            updStack.Children.Add(updTop);

            _updateProgress = new ProgressBar
            {
                Height = 8,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Margin = new Thickness(0, 8, 0, 0),
                Foreground = AccentGreen,
                Background = BgDeep,
                BorderBrush = BorderSubtle,
                Visibility = Visibility.Collapsed
            };
            updStack.Children.Add(_updateProgress);

            _updateStatusText = new TextBlock
            {
                FontSize = 11,
                Foreground = AccentGold,
                Margin = new Thickness(0, 4, 0, 0),
                Visibility = Visibility.Collapsed
            };
            updStack.Children.Add(_updateStatusText);

            _updateBanner.Child = updStack;
            lowerStack.Children.Add(_updateBanner);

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

            // Auto-migrate legacy 65340285-boars manifest entries that predate githubRepo
            if (string.IsNullOrWhiteSpace(game.githubRepo) && game.id == "65340285-boars")
            {
                game.githubRepo = "scarydrew/65340285-Boars";
                SaveLibrary();
            }

            // Reset & auto-check GitHub Releases when selecting a game configured with a GitHub repo
            if (!_isDownloadingUpdate)
            {
                _updateRequiredForSelected = false;
                _updateBanner.Visibility = Visibility.Collapsed;
                _updateProgress.Visibility = Visibility.Collapsed;
                _updateStatusText.Visibility = Visibility.Collapsed;
                bool hasRepo = !string.IsNullOrWhiteSpace(game.githubRepo);
                _btnCheckUpdate.Visibility = hasRepo ? Visibility.Visible : Visibility.Collapsed;
                _heroUpdateBadge.Visibility = hasRepo ? Visibility.Visible : Visibility.Collapsed;
                if (hasRepo && _windowRendered)
                    CheckForUpdatesAsync(userInitiated: false, launchIfUpToDate: false);
            }
        }

        private bool FetchLatestReleaseFromGitHub(
            string repo,
            out string remoteTag,
            out string releaseUrl,
            out string assetUrl,
            out string assetName,
            out long assetSize,
            out bool assetIsZip,
            out string error)
        {
            remoteTag = null;
            releaseUrl = null;
            assetUrl = null;
            assetName = null;
            assetSize = 0;
            assetIsZip = false;
            error = null;

            try
            {
                string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
                var req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "ScarydrewGameLauncher/2.0";
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 6000;

                string body;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var stream = resp.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    body = reader.ReadToEnd();
                }

                var obj = _json.Deserialize<Dictionary<string, object>>(body);
                if (obj != null)
                {
                    if (obj.ContainsKey("tag_name") && obj["tag_name"] != null)
                        remoteTag = obj["tag_name"].ToString().Trim();
                    if (obj.ContainsKey("html_url") && obj["html_url"] != null)
                        releaseUrl = obj["html_url"].ToString().Trim();

                    if (obj.ContainsKey("assets") && obj["assets"] is System.Collections.ArrayList)
                    {
                        string exeName = null, exeUrl = null;
                        long exeSize = 0;
                        var assets = (System.Collections.ArrayList)obj["assets"];
                        foreach (var item in assets)
                        {
                            var a = item as Dictionary<string, object>;
                            if (a == null) continue;
                            string name = a.ContainsKey("name") && a["name"] != null ? a["name"].ToString() : "";
                            string dl = a.ContainsKey("browser_download_url") && a["browser_download_url"] != null ? a["browser_download_url"].ToString() : "";
                            long sz = a.ContainsKey("size") && a["size"] != null ? Convert.ToInt64(a["size"]) : 0;
                            if (string.IsNullOrEmpty(dl)) continue;

                            // Prefer in-launcher .zip update package over full .exe setup wizard!
                            if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                            {
                                assetName = name;
                                assetUrl = dl;
                                assetSize = sz;
                                assetIsZip = true;
                                break;
                            }
                            if (exeUrl == null && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                exeName = name;
                                exeUrl = dl;
                                exeSize = sz;
                            }
                        }

                        if (string.IsNullOrEmpty(assetUrl) && !string.IsNullOrEmpty(exeUrl))
                        {
                            assetName = exeName;
                            assetUrl = exeUrl;
                            assetSize = exeSize;
                            assetIsZip = false;
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void CheckForUpdatesAsync(bool userInitiated, bool launchIfUpToDate = false)
        {
            if (_selected == null || string.IsNullOrWhiteSpace(_selected.githubRepo) || _isCheckingUpdate || _isDownloadingUpdate)
                return;

            var targetGame = _selected;
            string repo = targetGame.githubRepo.Trim();
            string localVer = targetGame.version ?? "v0.0.0";
            _isCheckingUpdate = true;
            if (launchIfUpToDate) _pendingLaunchAfterCheck = true;
            _btnCheckUpdate.IsEnabled = false;
            _btnCheckUpdate.Content = "Checking...";
            if (_pendingLaunchAfterCheck)
            {
                _btnPlay.IsEnabled = false;
                _btnPlay.Content = "CHECKING UPDATE...";
            }
            _heroUpdateBadge.Visibility = Visibility.Visible;
            _heroUpdateBadge.BorderBrush = AccentGold;
            _heroUpdateBadgeText.Foreground = AccentGold;
            _heroUpdateBadgeText.Text = "Checking GitHub...";

            ThreadPool.QueueUserWorkItem(_ =>
            {
                string err, remoteTag, releaseUrl, assetUrl, assetName;
                long assetSize;
                bool assetIsZip;
                FetchLatestReleaseFromGitHub(repo, out remoteTag, out releaseUrl, out assetUrl, out assetName, out assetSize, out assetIsZip, out err);

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    bool shouldAttemptLaunch = _pendingLaunchAfterCheck || launchIfUpToDate;
                    _pendingLaunchAfterCheck = false;
                    _isCheckingUpdate = false;
                    _btnCheckUpdate.IsEnabled = true;
                    _btnCheckUpdate.Content = "Check Updates";

                    if (_selected != targetGame) return;

                    string exeFull = ResolvePath(targetGame.executablePath);
                    bool exeExists = !string.IsNullOrEmpty(exeFull) && File.Exists(exeFull);
                    bool running = IsGameRunning(targetGame);

                    if (err != null)
                    {
                        _heroUpdateBadge.BorderBrush = BorderSubtle;
                        _heroUpdateBadgeText.Foreground = TextMuted;
                        _heroUpdateBadgeText.Text = "Offline / Check Failed";

                        if (shouldAttemptLaunch)
                        {
                            _btnPlay.IsEnabled = exeExists && !running;
                            _btnPlay.Content = running ? "RUNNING..." : (exeExists ? "PLAY" : "BUILD NOT FOUND");
                            if (_updateRequiredForSelected)
                            {
                                PromptUpdateRequiredAndOptionallyInstall(targetGame, localVer);
                            }
                            else
                            {
                                LaunchSelectedGameProcess();
                            }
                        }
                        else if (userInitiated)
                        {
                            MessageBox.Show(this, "Could not check GitHub for updates:\n" + err, "Update Check", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        return;
                    }

                    if (!string.IsNullOrEmpty(remoteTag) && CompareSemVer(remoteTag, localVer) > 0)
                    {
                        _updateRequiredForSelected = true;
                        _latestTag = remoteTag;
                        _latestReleaseUrl = releaseUrl;
                        _latestAssetUrl = assetUrl;
                        _latestAssetName = assetName;
                        _latestAssetSize = assetSize;
                        _latestAssetIsZip = assetIsZip;

                        _heroUpdateBadge.BorderBrush = AccentGold;
                        _heroUpdateBadgeText.Foreground = AccentGold;
                        _heroUpdateBadgeText.Text = "Update Required: " + remoteTag;

                        _updateBannerTitle.Text = string.Format("UPDATE AVAILABLE: {0}  (Installed: {1})", remoteTag, localVer);
                        string kindLabel = assetIsZip ? "In-Launcher Update" : "Silent Update";
                        string sizeTxt = assetSize > 0 ? string.Format("{0:0.0} MB {1}", assetSize / (1024.0 * 1024.0), kindLabel) : "Available on GitHub Releases";
                        _updateBannerSub.Text = !string.IsNullOrEmpty(assetUrl)
                            ? string.Format("{0}  ·  {1}  ·  Updates files directly with zero setup wizard!", assetName, sizeTxt)
                            : "Update asset not attached yet — click Release Notes to open GitHub.";
                        _btnDownloadUpdate.IsEnabled = !string.IsNullOrEmpty(assetUrl);
                        _btnDownloadUpdate.Content = "UPDATE NOW";
                        _updateBanner.Visibility = Visibility.Visible;

                        _btnPlay.IsEnabled = exeExists && !running;
                        _btnPlay.Content = "UPDATE REQUIRED";
                        _btnPlay.Background = Freeze(Color.FromRgb(26, 62, 42));

                        if (shouldAttemptLaunch)
                        {
                            // Gate PLAY: do NOT launch the outdated build — show the Update Required popup!
                            PromptUpdateRequiredAndOptionallyInstall(targetGame, localVer);
                        }
                        else
                        {
                            // Show the same Update Required popup on startup (once per session per game+tag) or when manually checking
                            string notifyKey = (targetGame.id ?? targetGame.title ?? "") + "|" + remoteTag;
                            if (userInitiated || _notifiedStartupUpdates.Add(notifyKey))
                            {
                                PromptUpdateRequiredAndOptionallyInstall(targetGame, localVer);
                            }
                        }
                    }
                    else
                    {
                        _updateRequiredForSelected = false;
                        _updateBanner.Visibility = Visibility.Collapsed;
                        _heroUpdateBadge.BorderBrush = AccentGreen;
                        _heroUpdateBadgeText.Foreground = AccentGreen;
                        _heroUpdateBadgeText.Text = "Up to date (" + (remoteTag ?? localVer) + ")";

                        _btnPlay.IsEnabled = exeExists && !running;
                        _btnPlay.Content = running ? "RUNNING..." : (exeExists ? "PLAY" : "BUILD NOT FOUND");
                        _btnPlay.Background = running ? BgCard : (exeExists ? AccentAmber : Freeze(Color.FromRgb(64, 34, 34)));

                        if (shouldAttemptLaunch)
                        {
                            LaunchSelectedGameProcess();
                        }
                        else if (userInitiated)
                        {
                            MessageBox.Show(this,
                                string.Format("{0} is already up to date! (Installed: {1}, Latest on GitHub: {2})",
                                    targetGame.title, localVer, remoteTag ?? localVer),
                                "Up to Date", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }));
            });
        }

        private void PromptUpdateRequiredAndOptionallyInstall(GameEntry game, string localVer)
        {
            var ans = MessageBox.Show(this,
                string.Format("An update is required before playing {0}.\n\nInstalled Version: {1}\nLatest Version on GitHub: {2}\n\nClick YES to download and install the update now (your save files are kept safely intact).",
                    game.title, localVer, _latestTag ?? "Latest"),
                "Update Required",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (ans == MessageBoxResult.Yes)
            {
                if (!string.IsNullOrEmpty(_latestAssetUrl))
                    DownloadAndInstallLatestUpdate();
                else if (!string.IsNullOrEmpty(_latestReleaseUrl))
                    Process.Start(new ProcessStartInfo { FileName = _latestReleaseUrl, UseShellExecute = true });
            }
        }

        private void DownloadAndInstallLatestUpdate()
        {
            if (_selected == null || _isDownloadingUpdate || string.IsNullOrEmpty(_latestAssetUrl)) return;

            if (IsGameRunning(_selected))
            {
                MessageBox.Show("Please close " + _selected.title + " before installing the update.",
                    "Game Running", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _isDownloadingUpdate = true;
            _btnDownloadUpdate.IsEnabled = false;
            _btnDownloadUpdate.Content = "Downloading...";
            _btnCheckUpdate.IsEnabled = false;
            _btnPlay.IsEnabled = false;
            _updateProgress.Value = 0;
            _updateProgress.Visibility = Visibility.Visible;
            _updateStatusText.Visibility = Visibility.Visible;
            _updateStatusText.Text = "Starting download from GitHub Releases...";

            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ScarydrewLauncherUpdates");
            Directory.CreateDirectory(tempDir);
            bool isZip = _latestAssetIsZip || (!string.IsNullOrEmpty(_latestAssetName) && _latestAssetName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
            string fileName = string.IsNullOrWhiteSpace(_latestAssetName) ? ((isZip ? "Update_" : "Setup_") + _latestTag + (isZip ? ".zip" : ".exe")) : _latestAssetName;
            string destPath = System.IO.Path.Combine(tempDir, fileName);
            var targetGame = _selected;
            string targetTag = _latestTag;

            try
            {
                if (File.Exists(destPath)) File.Delete(destPath);
            }
            catch { }

            _activeDownloader = new WebClient();
            _activeDownloader.Headers.Add("User-Agent", "ScarydrewGameLauncher/2.0");

            _activeDownloader.DownloadProgressChanged += (s, e) =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Reserve 0-70% for download and 70-100% for in-launcher file extraction when updating via zip
                    _updateProgress.Value = isZip ? (e.ProgressPercentage * 0.70) : e.ProgressPercentage;
                    double rxMb = e.BytesReceived / (1024.0 * 1024.0);
                    double totMb = (e.TotalBytesToReceive > 0 ? e.TotalBytesToReceive : _latestAssetSize) / (1024.0 * 1024.0);
                    _updateStatusText.Text = totMb > 0
                        ? string.Format("Downloading {0}...  {1}%  ({2:0.1} / {3:0.1} MB)", targetTag, e.ProgressPercentage, rxMb, totMb)
                        : string.Format("Downloading {0}...  {1:0.1} MB", targetTag, rxMb);
                }));
            };

            _activeDownloader.DownloadFileCompleted += (s, e) =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (e.Error != null)
                    {
                        _isDownloadingUpdate = false;
                        _btnCheckUpdate.IsEnabled = true;
                        _btnDownloadUpdate.IsEnabled = true;
                        _btnDownloadUpdate.Content = "RETRY UPDATE";
                        _btnPlay.IsEnabled = true;
                        _updateStatusText.Text = "Download failed: " + e.Error.Message;
                        return;
                    }

                    if (isZip)
                    {
                        ApplyInLauncherZipUpdateAsync(destPath, targetGame, targetTag);
                        return;
                    }

                    // Fallback for legacy .exe-only releases: run Inno Setup silently in-place
                    _isDownloadingUpdate = false;
                    _btnCheckUpdate.IsEnabled = true;
                    _updateProgress.Value = 100;
                    _updateStatusText.Text = "Download complete! Installing silently...";

                    try
                    {
                        string installRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(_baseDir, ".."));
                        var psi = new ProcessStartInfo
                        {
                            FileName = destPath,
                            Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /SP- /DIR=\"" + installRoot.TrimEnd('\\') + "\"",
                            UseShellExecute = true
                        };
                        Process.Start(psi);
                        Application.Current.Shutdown();
                    }
                    catch (Exception launchEx)
                    {
                        _btnDownloadUpdate.IsEnabled = true;
                        _btnDownloadUpdate.Content = "INSTALL UPDATE";
                        _btnPlay.IsEnabled = true;
                        MessageBox.Show("Downloaded update to:\n" + destPath + "\n\nCould not launch automatically: " + launchEx.Message,
                            "Update Ready", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }));
            };

            _activeDownloader.DownloadFileAsync(new Uri(_latestAssetUrl), destPath);
        }

        private void ApplyInLauncherZipUpdateAsync(string zipPath, GameEntry targetGame, string targetTag)
        {
            _btnDownloadUpdate.Content = "Updating Files...";
            _updateStatusText.Text = "Preparing staged update...";

            string installRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(_baseDir, ".."));
            string stageDir = System.IO.Path.Combine(installRoot, "_update_stage");
            string gameExePath = ResolvePath(targetGame.executablePath);
            string gameBuildDir = !string.IsNullOrEmpty(gameExePath)
                ? System.IO.Path.GetDirectoryName(gameExePath)
                : System.IO.Path.Combine(installRoot, "Builds", "65340285Boars");

            ThreadPool.QueueUserWorkItem(_ =>
            {
                bool launcherSelfUpdateNeeded = false;
                string pendingLauncherNewExe = null;
                string errorMsg = null;

                try
                {
                    if (Directory.Exists(stageDir))
                        Directory.Delete(stageDir, true);
                    Directory.CreateDirectory(stageDir);

                    string stageRootPrefix = System.IO.Path.GetFullPath(stageDir);
                    if (!stageRootPrefix.EndsWith(System.IO.Path.DirectorySeparatorChar.ToString()))
                        stageRootPrefix += System.IO.Path.DirectorySeparatorChar;

                    // 1. Extract zip safely into staging folder with live progress (70% -> 92%)
                    using (var archive = ZipFile.OpenRead(zipPath))
                    {
                        int total = Math.Max(1, archive.Entries.Count);
                        int done = 0;
                        foreach (var entry in archive.Entries)
                        {
                            done++;
                            string rel = entry.FullName.Replace('/', System.IO.Path.DirectorySeparatorChar);
                            string destFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(stageDir, rel));
                            if (!destFile.StartsWith(stageRootPrefix, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("Blocked unsafe path in archive: " + entry.FullName);

                            if (string.IsNullOrEmpty(entry.Name))
                            {
                                Directory.CreateDirectory(destFile);
                            }
                            else
                            {
                                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destFile));
                                entry.ExtractToFile(destFile, true);
                            }

                            if (done % 8 == 0 || done == total)
                            {
                                double pct = 70.0 + (22.0 * done / total);
                                int dSnap = done;
                                Dispatcher.BeginInvoke(new Action(() =>
                                {
                                    _updateProgress.Value = pct;
                                    _updateStatusText.Text = string.Format("Extracting {0}...  ({1} / {2} files)", targetTag, dSnap, total);
                                }));
                            }
                        }
                    }

                    // 2. Locate staged game build directory
                    string stagedBuildDir = System.IO.Path.Combine(stageDir, "Builds", "65340285Boars");
                    if (!Directory.Exists(stagedBuildDir))
                    {
                        string[] foundExes = Directory.GetFiles(stageDir, "65340285Boars.exe", SearchOption.AllDirectories);
                        if (foundExes.Length > 0)
                            stagedBuildDir = System.IO.Path.GetDirectoryName(foundExes[0]);
                    }
                    if (!Directory.Exists(stagedBuildDir))
                        throw new DirectoryNotFoundException("Update archive did not contain the game build folder.");

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _updateProgress.Value = 94;
                        _updateStatusText.Text = "Swapping game files in-place...";
                    }));

                    // 3. Atomically swap game build directory (keeping old copy as rollback backup until swap succeeds)
                    string buildsParent = System.IO.Path.GetDirectoryName(gameBuildDir);
                    Directory.CreateDirectory(buildsParent);
                    string backupDir = System.IO.Path.Combine(buildsParent, "_old_backup_" + DateTime.Now.Ticks);
                    bool swapped = false;
                    try
                    {
                        if (Directory.Exists(gameBuildDir))
                            Directory.Move(gameBuildDir, backupDir);
                        Directory.Move(stagedBuildDir, gameBuildDir);
                        swapped = true;
                        try { if (Directory.Exists(backupDir)) Directory.Delete(backupDir, true); } catch { }
                    }
                    catch
                    {
                        // Rollback if atomic rename failed, then fall back to recursive copy
                        if (!swapped)
                        {
                            try
                            {
                                if (!Directory.Exists(gameBuildDir) && Directory.Exists(backupDir))
                                    Directory.Move(backupDir, gameBuildDir);
                            }
                            catch { }
                            CopyDirectoryOverwrite(stagedBuildDir, gameBuildDir);
                        }
                    }

                    // 4. Update Launcher Covers/Icon (never touching games.json!)
                    string stagedLauncherDir = System.IO.Path.Combine(stageDir, "Launcher");
                    if (Directory.Exists(stagedLauncherDir))
                    {
                        string stagedCovers = System.IO.Path.Combine(stagedLauncherDir, "Covers");
                        if (Directory.Exists(stagedCovers))
                            CopyDirectoryOverwrite(stagedCovers, System.IO.Path.Combine(_baseDir, "Covers"));

                        string stagedIco = System.IO.Path.Combine(stagedLauncherDir, "launcher.ico");
                        if (File.Exists(stagedIco))
                        {
                            try { File.Copy(stagedIco, System.IO.Path.Combine(_baseDir, "launcher.ico"), true); } catch { }
                        }

                        // Check whether GameLauncher.exe itself changed (compare SHA-256)
                        string stagedExe = System.IO.Path.Combine(stagedLauncherDir, "GameLauncher.exe");
                        string currentExe = System.IO.Path.Combine(_baseDir, "GameLauncher.exe");
                        if (File.Exists(stagedExe) && File.Exists(currentExe))
                        {
                            if (!string.Equals(ComputeFileSha256(stagedExe), ComputeFileSha256(currentExe), StringComparison.OrdinalIgnoreCase))
                            {
                                pendingLauncherNewExe = currentExe + ".new";
                                File.Copy(stagedExe, pendingLauncherNewExe, true);
                                launcherSelfUpdateNeeded = true;
                            }
                        }
                    }

                    // 5. Clean up staging & downloaded zip
                    try { if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true); } catch { }
                    try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { }
                }
                catch (Exception ex)
                {
                    errorMsg = ex.Message;
                    try { if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true); } catch { }
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _isDownloadingUpdate = false;
                    _btnCheckUpdate.IsEnabled = true;

                    if (errorMsg != null)
                    {
                        _btnDownloadUpdate.IsEnabled = true;
                        _btnDownloadUpdate.Content = "RETRY UPDATE";
                        _btnPlay.IsEnabled = true;
                        _updateStatusText.Text = "Update failed: " + errorMsg;
                        MessageBox.Show(this, "In-launcher update failed:\n" + errorMsg, "Update Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // Update installed version in games.json while keeping play stats & launch args intact
                    targetGame.version = targetTag;
                    SaveLibrary();

                    _updateRequiredForSelected = false;
                    _updateProgress.Value = 100;

                    if (launcherSelfUpdateNeeded && !string.IsNullOrEmpty(pendingLauncherNewExe))
                    {
                        _updateStatusText.Text = "Updated to " + targetTag + "! Refreshing Launcher...";
                        LaunchSelfSwapAndRestart(pendingLauncherNewExe);
                        return;
                    }

                    _updateBanner.Visibility = Visibility.Collapsed;
                    _updateProgress.Visibility = Visibility.Collapsed;
                    _updateStatusText.Visibility = Visibility.Collapsed;
                    _heroVersion.Text = targetTag;
                    _heroUpdateBadge.BorderBrush = AccentGreen;
                    _heroUpdateBadgeText.Foreground = AccentGreen;
                    _heroUpdateBadgeText.Text = "Up to date (" + targetTag + ")";

                    _btnPlay.IsEnabled = true;
                    _btnPlay.Content = "PLAY";
                    _btnPlay.Background = AccentAmber;
                    RefreshSidebar();
                }));
            });
        }

        private static void CopyDirectoryOverwrite(string srcDir, string dstDir)
        {
            Directory.CreateDirectory(dstDir);
            foreach (string file in Directory.GetFiles(srcDir))
            {
                string dest = System.IO.Path.Combine(dstDir, System.IO.Path.GetFileName(file));
                File.Copy(file, dest, true);
            }
            foreach (string sub in Directory.GetDirectories(srcDir))
            {
                string destSub = System.IO.Path.Combine(dstDir, System.IO.Path.GetFileName(sub));
                CopyDirectoryOverwrite(sub, destSub);
            }
        }

        private static string ComputeFileSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        private void LaunchSelfSwapAndRestart(string newExePath)
        {
            try
            {
                string currentExe = System.IO.Path.Combine(_baseDir, "GameLauncher.exe");
                string batPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "scarydrew_launcher_swap.cmd");
                int pid = Process.GetCurrentProcess().Id;
                string script =
                    "@echo off\r\n" +
                    ":waitloop\r\n" +
                    "tasklist /FI \"PID eq " + pid + "\" 2>NUL | find /I \"" + pid + "\" >NUL\r\n" +
                    "if not errorlevel 1 (timeout /t 1 /nobreak >NUL & goto waitloop)\r\n" +
                    "move /Y \"" + newExePath + "\" \"" + currentExe + "\" >NUL\r\n" +
                    "start \"\" \"" + currentExe + "\"\r\n" +
                    "del \"%~f0\" >NUL 2>&1\r\n";
                File.WriteAllText(batPath, script);

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"" + batPath + "\"",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                Application.Current.Shutdown();
            }
            catch
            {
                _updateBanner.Visibility = Visibility.Collapsed;
                _btnPlay.IsEnabled = true;
                _btnPlay.Content = "PLAY";
                _btnPlay.Background = AccentAmber;
            }
        }

        private static int CompareSemVer(string a, string b)
        {
            int[] va = ParseSemVer(a);
            int[] vb = ParseSemVer(b);
            for (int i = 0; i < 3; i++)
            {
                if (va[i] != vb[i]) return va[i].CompareTo(vb[i]);
            }
            return 0;
        }

        private static int[] ParseSemVer(string raw)
        {
            int[] res = new int[3];
            if (string.IsNullOrWhiteSpace(raw)) return res;
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash >= 0) s = s.Substring(0, dash);
            string[] parts = s.Split('.');
            for (int i = 0; i < Math.Min(3, parts.Length); i++)
            {
                int val;
                if (int.TryParse(parts[i], out val)) res[i] = val;
            }
            return res;
        }

        private void LaunchSelectedGame()
        {
            if (_selected == null || _isDownloadingUpdate) return;
            string exeFull = ResolvePath(_selected.executablePath);
            if (string.IsNullOrEmpty(exeFull) || !File.Exists(exeFull))
            {
                MessageBox.Show("Executable not found:\n" + exeFull, "Missing Build", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Always enforce required GitHub updates BEFORE launching!
            if (!string.IsNullOrWhiteSpace(_selected.githubRepo))
            {
                if (_updateRequiredForSelected)
                {
                    PromptUpdateRequiredAndOptionallyInstall(_selected, _selected.version ?? "v0.0.0");
                    return;
                }
                if (_isCheckingUpdate)
                {
                    _pendingLaunchAfterCheck = true;
                    _btnPlay.IsEnabled = false;
                    _btnPlay.Content = "CHECKING UPDATE...";
                    return;
                }
                CheckForUpdatesAsync(userInitiated: false, launchIfUpToDate: true);
                return;
            }

            LaunchSelectedGameProcess();
        }

        private void LaunchSelectedGameProcess()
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
                {
                    // Pick the largest clean 16:9 windowed size that fits inside ~85% of the user's usable desktop
                    var wa = SystemParameters.WorkArea;
                    int maxW = (int)Math.Floor(wa.Width * 0.88);
                    int maxH = (int)Math.Floor(wa.Height * 0.88);
                    int winW = 1280, winH = 720;
                    int[,] presets = { { 1920, 1080 }, { 1600, 900 }, { 1366, 768 }, { 1280, 720 } };
                    for (int i = 0; i < presets.GetLength(0); i++)
                    {
                        if (presets[i, 0] <= maxW && presets[i, 1] <= maxH)
                        {
                            winW = presets[i, 0];
                            winH = presets[i, 1];
                            break;
                        }
                    }
                    args = (string.Format("-screen-fullscreen 0 -screen-width {0} -screen-height {1} ", winW, winH) + args).Trim();
                }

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
            var txtRepo  = AddField(stack, "GitHub Repo for Auto-Updates (owner/repo)", existing != null ? existing.githubRepo : "");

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
                entry.githubRepo = txtRepo.Text.Trim();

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
