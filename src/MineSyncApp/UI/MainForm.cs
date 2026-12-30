using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MineSyncApp.Core;

namespace MineSyncApp.UI
{
    public class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SwRestore = 9;
        private const string ProtectedCommandSaltB64 = "ej/JFILlS5HQZy74U6YctA==";
        private const string ProtectedCommandHashB64 = "haewzb0ceh8tyLuz7JUT/IfDUrS0DdA5GxNFUcJ5O3o=";
        private const int ProtectedCommandIterations = 50000;

        private readonly ServerConfig _config;
        private readonly PlayerAndBackupService _playerBackupService;
        private readonly WorkflowEngine _engine;

        private readonly System.Windows.Forms.Timer _pollTimer;
        private EventWaitHandle _activateEvent;
        private volatile bool _stopActivateListener;
        private readonly List<string> _rconHistory = new List<string>();
        private int _rconHistoryIdx = -1;
        private bool _soundEnabled = true;
        private bool _alreadyPlayedReadySound;
        private bool _isRefreshingStatus;
        private bool _allowExit;
        private bool _shownTrayBalloon;
        private string _activeTab = "dashboard";
        private string _currentPlayitAddress = ServerConfig.DefaultPlayitAddress;

        private DockerStatusInfo _lastDocker = new DockerStatusInfo();
        private CloudStatusInfo _lastCloud = new CloudStatusInfo();
        private List<PlayerInfo> _cachedPlayers = new List<PlayerInfo>();
        private List<SessionLogEntry> _cachedHistoryEntries = new List<SessionLogEntry>();
        private bool _isLoadingConfigFields;
        private bool _isRefreshingHistory;

        // System Tray
        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _trayMenuStart;
        private ToolStripMenuItem _trayMenuRestart;
        private ToolStripMenuItem _trayMenuStop;

        // Tooltips (including delayed hover on disabled buttons)
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Dictionary<Control, string> _buttonTooltips = new Dictionary<Control, string>();
        private readonly System.Windows.Forms.Timer _disabledTipTimer = new System.Windows.Forms.Timer();
        private Control _pendingDisabledControl;
        private Control _pendingDisabledHost;
        private Point _pendingDisabledPos;
        private Control _lastDisabledHoverControl;

        // Sidebar & Header Controls
        private Panel _sidebarPanel;
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private Label _lblDockerSide;
        private Label _lblDriveSide;
        private Button _btnChangeVersionSide;
        private Label _lblHeaderStatus;
        private Label _lblHeaderSub;
        private Panel _statusDot;
        private Button _btnPlayitPill;
        private Label _lblResourcesPill;
        private Label _lblLockPill;
        private Button _btnSoundToggle;

        // Content Host & Tabs
        private Panel _contentHost;
        private Panel _tabDashboard;
        private Panel _tabConsole;
        private Panel _tabPlayers;
        private Panel _tabBackups;
        private Panel _tabHistory;
        private Panel _tabConfig;

        // Dashboard Controls
        private Button _btnStart;
        private Button _btnRestart;
        private Button _btnStop;
        private Button _btnEmergency;
        private Button _btnKill;
        private CheckBox _chkShutdownAfterSave;
        private ProgressBar _workflowProgress;
        private Label _lblWorkflowStep;
        private TextBox _txtDashPlayitIp;
        private Button _btnCopyPlayitIp;
        private Label _lblLocalDate;
        private Label _lblCloudDate;
        private Label _lblLockOwner;
        private Label _lblDriveAuth;
        private Label _lblQuotaText;
        private ProgressBar _quotaBar;
        private RichTextBox _rtbDashLog;
        private TextBox _txtDashRcon;

        // Console Tab Controls
        private ComboBox _cbLogSource;
        private TextBox _txtLogFilter;
        private CheckBox _chkAutoScroll;
        private RichTextBox _rtbFullLog;
        private TextBox _txtFullRcon;

        // Players Tab Controls
        private Label _lblPlayersSummary;
        private readonly List<AwardCardPanel> _awardCards = new List<AwardCardPanel>();
        private DataGridView _gridPlayers;
        private ComboBox _cbGamemodeSelect;

        // Backups Tab Controls
        private DataGridView _gridLocalBackups;
        private DataGridView _gridCloudBackups;
        private Button _btnCreateBackup;
        private CheckBox _chkLocalBackupEnabled;
        private Label _lblLocalBackupsDirInfo;

        // History Tab Controls
        private Label _lblHistorySummary;
        private ComboBox _cbHistoryFilter;
        private TextBox _txtHistorySearch;
        private DataGridView _gridHistory;

        // Config Tab Controls
        private TextBox _txtWorkspacePath;
        private TextBox _txtBackupsDirConfig;
        private CheckBox _chkLocalBackupConfig;
        private bool _syncingBackupControls;
        private ComboBox _cbMemory;
        private ComboBox _cbServerType;
        private TextBox _txtServerVersion;
        private string _selectedServerVersion = "latest";
        private string _selectedPaperChannel = "default";
        private ComboBox _cbJavaImage;
        private Label _lblPlatformFolderInfo;
        private Button _btnOpenPlatformFolder;
        private ComboBox _cbOnlineMode;
        private TextBox _txtMotd;
        private ComboBox _cbDifficulty;
        private ComboBox _cbGamemode;
        private NumericUpDown _numMaxPlayers;
        private NumericUpDown _numViewDist;
        private NumericUpDown _numSimDist;
        private NumericUpDown _numSpawnProt;
        private ComboBox _cbAllowFlight;
        private ComboBox _cbWhitelist;
        private ComboBox _cbHardcore;
        private NumericUpDown _numRconPort;
        private Panel _platformSectionHost;
        private Panel _panelPaperOptions;
        private Panel _panelFabricOptions;
        private Panel _panelForgeOptions;
        private Panel _panelVanillaOptions;
        private ComboBox _cbTntDupe;
        private ComboBox _cbBedrockBreak;
        private TextBox _txtFabricLoader;
        private TextBox _txtForgeVersion;
        private Button _btnResetCfg;
        private Button _btnSaveCfg;

        public MainForm()
        {
            _config = new ServerConfig();
            _playerBackupService = new PlayerAndBackupService(_config);
            _engine = new WorkflowEngine(_config, _playerBackupService);

            _engine.OnLog += Engine_OnLog;
            _engine.OnProgress += Engine_OnProgress;

            _toolTip.AutoPopDelay = 12000;
            _toolTip.InitialDelay = 1200;
            _toolTip.ReshowDelay = 900;
            _toolTip.ShowAlways = true;

            _disabledTipTimer.Interval = 1200;
            _disabledTipTimer.Tick += delegate
            {
                _disabledTipTimer.Stop();
                if (_pendingDisabledControl != null && _pendingDisabledHost != null && !_pendingDisabledControl.Enabled)
                {
                    string tip;
                    if (_buttonTooltips.TryGetValue(_pendingDisabledControl, out tip))
                    {
                        _lastDisabledHoverControl = _pendingDisabledControl;
                        _toolTip.Show(tip, _pendingDisabledHost, _pendingDisabledPos.X + 12, _pendingDisabledPos.Y + 18, 10000);
                    }
                }
            };

            InitializeWindow();
            InitializeTray();
            StartSingleInstanceListener();
            BuildLayout();
            LoadConfigFields();
            SwitchTab("dashboard");

            _pollTimer = new System.Windows.Forms.Timer();
            _pollTimer.Interval = 3500;
            _pollTimer.Tick += async delegate { await RefreshAllAsync(false); };
            _pollTimer.Start();

            this.Shown += async delegate
            {
                await RefreshAllAsync(true);
                await RefreshLogsTabAsync();
            };
        }

        private void InitializeWindow()
        {
            this.Text = "MineSync Pro — Gerenciador de Servidor Minecraft";
            this.Size = new Size(1220, 800);
            this.MinimumSize = new Size(1020, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.BgBase;
            this.ForeColor = Theme.TextPrimary;
            this.Font = Theme.FontBase;

            try
            {
                string icoPath = Path.Combine(_config.WorkspaceDir, "server.ico");
                if (!File.Exists(icoPath))
                {
                    icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "server.ico");
                }
                if (File.Exists(icoPath))
                {
                    this.Icon = new Icon(icoPath);
                }
                else
                {
                    this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
            }
            catch
            {
            }

            Theme.ApplyDarkTitleBar(this);
        }

        private void InitializeTray()
        {
            ContextMenuStrip trayMenu = new ContextMenuStrip();

            ToolStripMenuItem openItem = new ToolStripMenuItem("Abrir MineSync Pro");
            openItem.Font = new Font(trayMenu.Font, FontStyle.Bold);
            openItem.Click += delegate { RestoreFromTray(); };

            _trayMenuStart = new ToolStripMenuItem("Iniciar Servidor");
            _trayMenuStart.Click += async delegate
            {
                RestoreFromTray();
                await RunStartWorkflowAsync();
            };

            _trayMenuRestart = new ToolStripMenuItem("Reiniciar Servidor");
            _trayMenuRestart.Enabled = false;
            _trayMenuRestart.Click += async delegate
            {
                RestoreFromTray();
                await RunWorkflowWithHandling(_engine.RestartServerAsync());
            };

            _trayMenuStop = new ToolStripMenuItem("Parar e Salvar");
            _trayMenuStop.Enabled = false;
            _trayMenuStop.Click += async delegate
            {
                RestoreFromTray();
                await RunStopAndSaveWorkflowAsync();
            };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Sair Completamente");
            exitItem.Click += delegate { ExitApplication(); };

            trayMenu.Items.Add(openItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(_trayMenuStart);
            trayMenu.Items.Add(_trayMenuRestart);
            trayMenu.Items.Add(_trayMenuStop);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = this.Icon ?? SystemIcons.Application;
            _trayIcon.Text = "MineSync Pro — Servidor Minecraft";
            _trayIcon.ContextMenuStrip = trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    RestoreFromTray();
                }
            };
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.ShowExistingWindowMessage)
            {
                RestoreFromTray();
                return;
            }
            base.WndProc(ref m);
        }

        private void SetTip(Control control, string tip)
        {
            if (control == null || string.IsNullOrEmpty(tip)) return;
            _toolTip.SetToolTip(control, tip);
            _buttonTooltips[control] = tip;
        }

        private void AttachDisabledTooltipHost(Control container)
        {
            if (container == null) return;
            container.MouseMove += delegate(object s, MouseEventArgs e)
            {
                Control child = container.GetChildAtPoint(e.Location);
                if (child != null && !child.Enabled && _buttonTooltips.ContainsKey(child))
                {
                    if (_lastDisabledHoverControl == child)
                    {
                        return;
                    }
                    if (_pendingDisabledControl != child)
                    {
                        _toolTip.Hide(container);
                        _pendingDisabledControl = child;
                        _pendingDisabledHost = container;
                        _pendingDisabledPos = e.Location;
                        _disabledTipTimer.Stop();
                        _disabledTipTimer.Start();
                    }
                    else
                    {
                        _pendingDisabledPos = e.Location;
                    }
                }
                else
                {
                    _disabledTipTimer.Stop();
                    _pendingDisabledControl = null;
                    if (_lastDisabledHoverControl != null)
                    {
                        _lastDisabledHoverControl = null;
                        _toolTip.Hide(container);
                    }
                }
            };
            container.MouseLeave += delegate
            {
                _disabledTipTimer.Stop();
                _pendingDisabledControl = null;
                if (_lastDisabledHoverControl != null)
                {
                    _lastDisabledHoverControl = null;
                    _toolTip.Hide(container);
                }
            };
        }

        private void StartSingleInstanceListener()
        {
            try
            {
                _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ActivateEventName);
                Thread listenerThread = new Thread(delegate()
                {
                    while (!_stopActivateListener)
                    {
                        try
                        {
                            if (_activateEvent.WaitOne(500) && !_stopActivateListener)
                            {
                                if (this.IsHandleCreated && !this.IsDisposed)
                                {
                                    this.BeginInvoke((MethodInvoker)delegate { RestoreFromTray(); });
                                }
                            }
                        }
                        catch
                        {
                            break;
                        }
                    }
                });
                listenerThread.IsBackground = true;
                listenerThread.Start();
            }
            catch
            {
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.ShowInTaskbar = true;
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            try
            {
                ShowWindow(this.Handle, SwRestore);
                this.TopMost = true;
                this.TopMost = false;
                SetForegroundWindow(this.Handle);
            }
            catch
            {
            }
            this.Activate();
            this.BringToFront();
        }

        private void ExitApplication()
        {
            if (_engine.IsBusy)
            {
                DialogResult res = MessageBox.Show(
                    "Existe uma sincronização ou operação em andamento. Deseja realmente fechar o MineSync Pro?",
                    "Operação em Andamento",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );
                if (res != DialogResult.Yes) return;
            }
            _allowExit = true;
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !_allowExit)
            {
                e.Cancel = true;
                this.Hide();
                this.ShowInTaskbar = false;
                if (!_shownTrayBalloon && _trayIcon != null)
                {
                    _shownTrayBalloon = true;
                    _trayIcon.ShowBalloonTip(
                        3000,
                        "MineSync Pro",
                        "O painel foi minimizado na bandeja do sistema (flechinha ^ perto do relógio).",
                        ToolTipIcon.Info
                    );
                }
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _stopActivateListener = true;
            if (_activateEvent != null)
            {
                try { _activateEvent.Set(); } catch { }
                try { _activateEvent.Dispose(); } catch { }
            }
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer.Dispose();
            }
            if (_disabledTipTimer != null)
            {
                _disabledTipTimer.Stop();
                _disabledTipTimer.Dispose();
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            base.OnFormClosed(e);
        }

        private void BuildLayout()
        {
            // Sidebar (Minecraft Obsidian texture)
            _sidebarPanel = new MinecraftSurfacePanel(MinecraftTextures.ObsidianSidebar, false);
            _sidebarPanel.Dock = DockStyle.Left;
            _sidebarPanel.Width = 220;
            _sidebarPanel.BackColor = Theme.BgSidebar;
            _sidebarPanel.Padding = new Padding(12);
            _sidebarPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen borderPen = new Pen(Color.FromArgb(10, 11, 13), 2))
                {
                    e.Graphics.DrawLine(borderPen, _sidebarPanel.Width - 1, 0, _sidebarPanel.Width - 1, _sidebarPanel.Height);
                }
                using (Pen bevelPen = new Pen(Color.FromArgb(60, 66, 76), 1))
                {
                    e.Graphics.DrawLine(bevelPen, _sidebarPanel.Width - 3, 0, _sidebarPanel.Width - 3, _sidebarPanel.Height);
                }
            };

            ShadowLabel lblBrand = new ShadowLabel();
            lblBrand.Text = "MineSync PRO";
            lblBrand.Font = Theme.FontBrand;
            lblBrand.ForeColor = Theme.Emerald;
            lblBrand.AutoSize = true;
            lblBrand.Location = new Point(14, 15);

            ShadowLabel lblBrandSub = new ShadowLabel();
            lblBrandSub.Text = "Servidor Minecraft";
            lblBrandSub.Font = Theme.FontSmall;
            lblBrandSub.ForeColor = Theme.Gold;
            lblBrandSub.AutoSize = true;
            lblBrandSub.Location = new Point(15, 44);

            _sidebarPanel.Controls.Add(lblBrand);
            _sidebarPanel.Controls.Add(lblBrandSub);

            AddNavButton("dashboard", "Dashboard", 82);
            AddNavButton("console", "Console & RCON", 126);
            AddNavButton("players", "Jogadores & Prêmios", 170);
            AddNavButton("backups", "Backups & Nuvem", 214);
            AddNavButton("history", "Histórico", 258);
            AddNavButton("config", "Configurações", 302);

            // Sidebar footer
            Panel sideFooter = new Panel();
            sideFooter.Dock = DockStyle.Bottom;
            sideFooter.Height = 172;
            sideFooter.BackColor = Color.Transparent;

            _lblDockerSide = Theme.CreateLabel("Docker: Verificando...", Theme.FontSmall, Theme.TextMuted);
            _lblDockerSide.Location = new Point(6, 6);

            _lblDriveSide = Theme.CreateLabel("Google Drive: Verificando...", Theme.FontSmall, Theme.TextMuted);
            _lblDriveSide.Location = new Point(6, 28);

            Label lblAppVer = Theme.CreateLabel("Minecraft Edition v2.1", Theme.FontSmall, Theme.TextDim);
            lblAppVer.Location = new Point(6, 52);

            _btnChangeVersionSide = Theme.CreateButton("Versão: ...", Theme.BgElevated, Theme.Cyan);
            _btnChangeVersionSide.Size = new Size(194, 34);
            _btnChangeVersionSide.Location = new Point(2, 82);
            _btnChangeVersionSide.Font = Theme.FontSmall;
            _btnChangeVersionSide.Click += async delegate { await OpenVersionPickerAsync(); };

            Button btnExitSide = Theme.CreateButton("Sair do App", Theme.BgElevated, Theme.TextMuted);
            btnExitSide.Size = new Size(194, 32);
            btnExitSide.Location = new Point(2, 124);
            btnExitSide.Font = Theme.FontSmall;
            btnExitSide.Click += delegate { ExitApplication(); };

            sideFooter.Controls.Add(_lblDockerSide);
            sideFooter.Controls.Add(_lblDriveSide);
            sideFooter.Controls.Add(lblAppVer);
            sideFooter.Controls.Add(_btnChangeVersionSide);
            sideFooter.Controls.Add(btnExitSide);
            _sidebarPanel.Controls.Add(sideFooter);

            // Top Header (Authentic FezzyCraft Grass + Dirt Minecraft Banner!)
            MinecraftSurfacePanel topBar = new MinecraftSurfacePanel(MinecraftTextures.GrassDirtBanner, true);
            topBar.Dock = DockStyle.Top;
            topBar.Height = 72;
            topBar.Padding = new Padding(14, 14, 14, 12);

            Panel statusPanel = new Panel();
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.BackColor = Color.Transparent;

            Panel statusBox = new Panel();
            statusBox.BackColor = Color.FromArgb(205, 13, 15, 18);
            statusBox.Location = new Point(0, 0);
            statusBox.Size = new Size(340, 44);
            statusBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            statusBox.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen outer = new Pen(Color.FromArgb(8, 9, 11), 1))
                {
                    e.Graphics.DrawRectangle(outer, 0, 0, statusBox.Width - 1, statusBox.Height - 1);
                }
                using (Pen inner = new Pen(Color.FromArgb(78, 84, 96), 1))
                {
                    e.Graphics.DrawRectangle(inner, 1, 1, statusBox.Width - 3, statusBox.Height - 3);
                }
            };

            _statusDot = new Panel();
            _statusDot.Size = new Size(12, 12);
            _statusDot.Location = new Point(12, 16);
            _statusDot.BackColor = Theme.Rose;

            _lblHeaderStatus = new ShadowLabel();
            _lblHeaderStatus.Text = "Checando infraestrutura...";
            _lblHeaderStatus.Font = Theme.FontBold;
            _lblHeaderStatus.ForeColor = Theme.TextPrimary;
            _lblHeaderStatus.AutoSize = true;
            _lblHeaderStatus.Location = new Point(32, 4);

            _lblHeaderSub = Theme.CreateLabel("Aguardando Docker e Google Drive", Theme.FontSmall, Theme.TextMuted);
            _lblHeaderSub.AutoSize = false;
            _lblHeaderSub.AutoEllipsis = true;
            _lblHeaderSub.Location = new Point(32, 23);
            _lblHeaderSub.Size = new Size(300, 18);
            _lblHeaderSub.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            statusBox.Controls.Add(_statusDot);
            statusBox.Controls.Add(_lblHeaderStatus);
            statusBox.Controls.Add(_lblHeaderSub);
            statusPanel.Controls.Add(statusBox);
            statusPanel.Resize += delegate
            {
                statusBox.Width = Math.Max(220, statusPanel.Width - 6);
                _lblHeaderSub.Width = Math.Max(160, statusBox.Width - 40);
            };

            FlowLayoutPanel pillsFlow = new FlowLayoutPanel();
            pillsFlow.Dock = DockStyle.Right;
            pillsFlow.BackColor = Color.Transparent;
            pillsFlow.AutoSize = true;
            pillsFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pillsFlow.FlowDirection = FlowDirection.LeftToRight;
            pillsFlow.WrapContents = false;
            pillsFlow.Margin = new Padding(0);
            pillsFlow.Padding = new Padding(0, 6, 0, 0);

            _btnPlayitPill = Theme.CreateButton("Playit: Offline", Color.FromArgb(34, 38, 45), Theme.Cyan);
            _btnPlayitPill.Size = new Size(156, 32);
            _btnPlayitPill.Font = Theme.FontSmall;
            _btnPlayitPill.Margin = new Padding(4, 0, 4, 0);
            _btnPlayitPill.Click += delegate
            {
                CopyPlayitAddressToClipboard(_btnPlayitPill);
            };

            _lblResourcesPill = CreatePillLabel("CPU/RAM: —", 125);
            _lblLockPill = CreatePillLabel("Trava: —", 120);

            _btnSoundToggle = Theme.CreateButton("Som: ON", Color.FromArgb(34, 38, 45), Theme.Emerald);
            _btnSoundToggle.Size = new Size(74, 32);
            _btnSoundToggle.Font = Theme.FontSmall;
            _btnSoundToggle.Margin = new Padding(4, 0, 4, 0);
            _btnSoundToggle.Click += delegate
            {
                _soundEnabled = !_soundEnabled;
                _btnSoundToggle.Text = _soundEnabled ? "Som: ON" : "Som: OFF";
                _btnSoundToggle.ForeColor = _soundEnabled ? Theme.Emerald : Theme.TextMuted;
            };

            Button btnRefreshTop = Theme.CreateButton("Atualizar", Color.FromArgb(34, 38, 45), Theme.Gold);
            btnRefreshTop.Size = new Size(80, 32);
            btnRefreshTop.Font = Theme.FontSmall;
            btnRefreshTop.Margin = new Padding(4, 0, 0, 0);
            btnRefreshTop.Click += async delegate { await RefreshAllAsync(true); };

            pillsFlow.Controls.Add(_btnPlayitPill);
            pillsFlow.Controls.Add(_lblResourcesPill);
            pillsFlow.Controls.Add(_lblLockPill);
            pillsFlow.Controls.Add(_btnSoundToggle);
            pillsFlow.Controls.Add(btnRefreshTop);

            topBar.Controls.Add(statusPanel);
            topBar.Controls.Add(pillsFlow);

            // Content host (Authentic Minecraft Deepslate Stone Background!)
            _contentHost = new MinecraftSurfacePanel(MinecraftTextures.DeepslateBg, false);
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Theme.BgBase;
            _contentHost.Padding = new Padding(14);

            _tabDashboard = BuildDashboardTab();
            _tabConsole = BuildConsoleTab();
            _tabPlayers = BuildPlayersTab();
            _tabBackups = BuildBackupsTab();
            _tabHistory = BuildHistoryTab();
            _tabConfig = BuildConfigTab();

            ApplyTransparentContainers(_tabDashboard);
            ApplyTransparentContainers(_tabConsole);
            ApplyTransparentContainers(_tabPlayers);
            ApplyTransparentContainers(_tabBackups);
            ApplyTransparentContainers(_tabHistory);
            ApplyTransparentContainers(_tabConfig);

            _contentHost.Controls.Add(_tabDashboard);
            _contentHost.Controls.Add(_tabConsole);
            _contentHost.Controls.Add(_tabPlayers);
            _contentHost.Controls.Add(_tabBackups);
            _contentHost.Controls.Add(_tabHistory);
            _contentHost.Controls.Add(_tabConfig);

            // Correct docking order: Fill added first, then Top/Left added after
            this.Controls.Add(_contentHost);
            this.Controls.Add(topBar);
            this.Controls.Add(_sidebarPanel);
        }

        private void ApplyTransparentContainers(Control root)
        {
            if (root == null) return;
            if (root is TableLayoutPanel || root is FlowLayoutPanel || root is CheckBox)
            {
                root.BackColor = Color.Transparent;
            }
            else if (root.GetType() == typeof(Panel) && root != _statusDot)
            {
                root.BackColor = Color.Transparent;
            }
            foreach (Control child in root.Controls)
            {
                ApplyTransparentContainers(child);
            }
        }

        private void AddNavButton(string key, string label, int top)
        {
            StyledButton btn = new StyledButton(Color.FromArgb(36, 40, 47), Theme.TextMuted);
            btn.Text = label;
            btn.UseMnemonic = false;
            btn.Location = new Point(12, top);
            btn.Size = new Size(194, 38);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = Theme.FontBold;
            btn.Cursor = Cursors.Hand;
            btn.Click += delegate { SwitchTab(key); };
            _sidebarPanel.Controls.Add(btn);
            _navButtons[key] = btn;
        }

        private static Label CreatePillLabel(string text, int width)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.AutoSize = false;
            lbl.Size = new Size(width, 32);
            lbl.Margin = new Padding(4, 0, 4, 0);
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.BackColor = Color.FromArgb(205, 16, 18, 22);
            lbl.ForeColor = Theme.Gold;
            lbl.Font = Theme.FontSmall;
            lbl.BorderStyle = BorderStyle.FixedSingle;
            return lbl;
        }

        private void SwitchTab(string key)
        {
            _activeTab = key;
            foreach (KeyValuePair<string, Button> kv in _navButtons)
            {
                bool active = kv.Key == key;
                StyledButton sb = kv.Value as StyledButton;
                if (sb != null)
                {
                    sb.ActiveBackColor = active ? Theme.EmeraldDark : Color.FromArgb(36, 40, 47);
                    sb.ActiveForeColor = active ? Color.White : Theme.TextMuted;
                    sb.BackColor = sb.ActiveBackColor;
                    sb.ForeColor = sb.ActiveForeColor;
                    sb.Invalidate();
                }
                else
                {
                    kv.Value.BackColor = active ? Theme.EmeraldDark : Color.FromArgb(36, 40, 47);
                    kv.Value.ForeColor = active ? Color.White : Theme.TextMuted;
                }
            }

            _tabDashboard.Visible = (key == "dashboard");
            _tabConsole.Visible = (key == "console");
            _tabPlayers.Visible = (key == "players");
            _tabBackups.Visible = (key == "backups");
            _tabHistory.Visible = (key == "history");
            _tabConfig.Visible = (key == "config");

            if (key == "console") { var _t = RefreshLogsTabAsync(); }
            if (key == "players") { var _t = RefreshPlayersTabAsync(); }
            if (key == "backups") { var _t = RefreshBackupsTabAsync(); }
            if (key == "history") { var _t = RefreshHistoryTabAsync(true); }
            if (key == "config") { LoadConfigFields(); }
        }

        private Panel BuildDashboardTab()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 298f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            TableLayoutPanel topGrid = new TableLayoutPanel();
            topGrid.Dock = DockStyle.Fill;
            topGrid.ColumnCount = 2;
            topGrid.RowCount = 1;
            topGrid.Margin = new Padding(0, 0, 0, 10);
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));

            // Left Card: Controls & Progress
            CardPanel heroCard = new CardPanel();
            heroCard.Dock = DockStyle.Fill;
            heroCard.Margin = new Padding(0, 0, 8, 0);

            TableLayoutPanel heroLayout = new TableLayoutPanel();
            heroLayout.Dock = DockStyle.Fill;
            heroLayout.ColumnCount = 1;
            heroLayout.RowCount = 5;
            heroLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
            heroLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            heroLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            heroLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            heroLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));

            TableLayoutPanel btnContainer = new TableLayoutPanel();
            btnContainer.Dock = DockStyle.Fill;
            btnContainer.Margin = new Padding(0);
            btnContainer.ColumnCount = 1;
            btnContainer.RowCount = 2;
            btnContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            btnContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));
            btnContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));

            // Row 1: Primary Lifecycle (3 equal buttons: Iniciar | Reiniciar | Parar e Salvar)
            TableLayoutPanel primaryRow = new TableLayoutPanel();
            primaryRow.Dock = DockStyle.Fill;
            primaryRow.Margin = new Padding(0, 0, 0, 4);
            primaryRow.ColumnCount = 3;
            primaryRow.RowCount = 1;
            primaryRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            primaryRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            primaryRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            primaryRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _btnStart = Theme.CreateButton("▶ Iniciar", Theme.EmeraldDark, Color.White);
            _btnStart.Dock = DockStyle.Fill;
            _btnStart.Margin = new Padding(0, 0, 4, 0);
            SetTip(_btnStart, "Inicia o servidor: valida o Google Drive, abre o Docker, checa trava/conflitos, sincroniza o mapa e liga o Minecraft + Playit.");
            _btnStart.Click += async delegate { await RunStartWorkflowAsync(); };

            _btnRestart = Theme.CreateButton("↻ Reiniciar", Color.FromArgb(2, 132, 199), Color.White);
            _btnRestart.Dock = DockStyle.Fill;
            _btnRestart.Margin = new Padding(4, 0, 4, 0);
            _btnRestart.Enabled = false;
            SetTip(_btnRestart, "Salva o mundo via RCON e recria os containers Docker mantendo a trava na nuvem. Ideal após alterar RAM, tipo ou server.properties.");
            _btnRestart.Click += async delegate
            {
                DialogResult res = MessageBox.Show(
                    "Deseja salvar o mundo e reiniciar o servidor agora?\n\nJogadores conectados serão desconectados temporariamente enquanto o servidor recarrega.",
                    "Reiniciar Servidor",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );
                if (res == DialogResult.Yes) await RunWorkflowWithHandling(_engine.RestartServerAsync());
            };

            _btnStop = Theme.CreateButton("⏹ Parar e Salvar", Theme.Rose, Color.White);
            _btnStop.Dock = DockStyle.Fill;
            _btnStop.Margin = new Padding(4, 0, 0, 0);
            _btnStop.Enabled = false;
            SetTip(_btnStop, "Salva o mundo, desliga os containers, envia o mapa ao Google Drive, gera backup .zip, libera a trava e fecha o Docker Desktop.");
            _btnStop.Click += async delegate { await RunStopAndSaveWorkflowAsync(); };

            primaryRow.Controls.Add(_btnStart, 0, 0);
            primaryRow.Controls.Add(_btnRestart, 1, 0);
            primaryRow.Controls.Add(_btnStop, 2, 0);
            AttachDisabledTooltipHost(primaryRow);

            // Row 2: Recovery / Danger Actions (2 equal buttons: Salvar Emergência | Fechar Sem Salvar)
            TableLayoutPanel emergencyRow = new TableLayoutPanel();
            emergencyRow.Dock = DockStyle.Fill;
            emergencyRow.Margin = new Padding(0, 4, 0, 0);
            emergencyRow.ColumnCount = 2;
            emergencyRow.RowCount = 1;
            emergencyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            emergencyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            emergencyRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _btnEmergency = Theme.CreateButton("⚠ Salvar Emergência", Theme.Amber, Color.White);
            _btnEmergency.Dock = DockStyle.Fill;
            _btnEmergency.Margin = new Padding(0, 0, 4, 0);
            SetTip(_btnEmergency, "Recuperação: use se o PC crashou ou o servidor travou sem salvar. Encerra o Docker, força upload do mapa local para o Drive, gera .zip e destrava.");
            _btnEmergency.Click += async delegate
            {
                DialogResult res = MessageBox.Show(
                    "Use esta opção apenas se o PC crashou ou o servidor travou antes de salvar.\n\nEle derrubará o Docker, enviará os arquivos locais ao Google Drive e gerará um backup .zip.\n\nDeseja continuar?",
                    "Salvamento de Emergência",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );
                if (res == DialogResult.Yes) await RunEmergencySaveWorkflowAsync();
            };

            _btnKill = Theme.CreateButton("☠ Fechar Sem Salvar", Theme.Crimson, Color.White);
            _btnKill.Dock = DockStyle.Fill;
            _btnKill.Margin = new Padding(4, 0, 0, 0);
            _btnKill.Enabled = false;
            SetTip(_btnKill, "PERIGO: derruba o servidor imediatamente sem enviar nada para o Google Drive (descarta o progresso desta sessão), remove a trava lock.txt e fecha o Docker Desktop.");
            _btnKill.Click += async delegate
            {
                DialogResult res = MessageBox.Show(
                    "PERIGO!\n\nTodo o progresso desta sessão será perdido e apenas a trava lock.txt será removida da nuvem.\n\nDeseja realmente desligar sem salvar?",
                    "Fechar Sem Salvar",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Error
                );
                if (res == DialogResult.Yes) await RunWorkflowWithHandling(_engine.ForceKillAsync());
            };

            emergencyRow.Controls.Add(_btnEmergency, 0, 0);
            emergencyRow.Controls.Add(_btnKill, 1, 0);
            AttachDisabledTooltipHost(emergencyRow);

            btnContainer.Controls.Add(primaryRow, 0, 0);
            btnContainer.Controls.Add(emergencyRow, 0, 1);

            _chkShutdownAfterSave = new CheckBox();
            _chkShutdownAfterSave.Text = "Desligar o PC automaticamente após salvar e fechar";
            _chkShutdownAfterSave.UseMnemonic = false;
            _chkShutdownAfterSave.ForeColor = Theme.TextMuted;
            _chkShutdownAfterSave.Font = Theme.FontSmall;
            _chkShutdownAfterSave.AutoSize = true;
            _chkShutdownAfterSave.Anchor = AnchorStyles.Left;
            _chkShutdownAfterSave.Margin = new Padding(2, 4, 0, 0);
            _chkShutdownAfterSave.CheckedChanged += delegate
            {
                _chkShutdownAfterSave.ForeColor = _chkShutdownAfterSave.Checked
                    ? Color.FromArgb(251, 191, 36)
                    : Theme.TextMuted;
                _chkShutdownAfterSave.Font = _chkShutdownAfterSave.Checked ? Theme.FontBold : Theme.FontSmall;
            };

            _lblWorkflowStep = Theme.CreateLabel("Aguardando comando...", Theme.FontSmall, Theme.TextMuted);
            _lblWorkflowStep.AutoSize = false;
            _lblWorkflowStep.Dock = DockStyle.Fill;
            _lblWorkflowStep.TextAlign = ContentAlignment.BottomLeft;

            _workflowProgress = new ProgressBar();
            _workflowProgress.Dock = DockStyle.Fill;
            _workflowProgress.Maximum = 100;

            heroLayout.Controls.Add(Theme.CreateCardHeader("Controle do Servidor", "Gerencie Docker, Playit.gg e sincronização em um clique", null), 0, 0);
            heroLayout.Controls.Add(btnContainer, 0, 1);
            heroLayout.Controls.Add(_chkShutdownAfterSave, 0, 2);
            heroLayout.Controls.Add(_lblWorkflowStep, 0, 3);
            heroLayout.Controls.Add(_workflowProgress, 0, 4);
            heroCard.Controls.Add(heroLayout);

            // Right Card: Cloud Sync
            CardPanel cloudCard = new CardPanel();
            cloudCard.Dock = DockStyle.Fill;
            cloudCard.Margin = new Padding(8, 0, 0, 0);

            TableLayoutPanel cloudLayout = new TableLayoutPanel();
            cloudLayout.Dock = DockStyle.Fill;
            cloudLayout.ColumnCount = 1;
            cloudLayout.RowCount = 3;
            cloudLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            cloudLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            cloudLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));

            Button btnCheckDrive = Theme.CreateButton("Checar Agora", Theme.BgElevated, Theme.TextPrimary);
            btnCheckDrive.Size = new Size(108, 30);
            btnCheckDrive.Font = Theme.FontSmall;
            btnCheckDrive.Click += async delegate { await RefreshAllAsync(true); };

            TableLayoutPanel infoGrid = new TableLayoutPanel();
            infoGrid.Dock = DockStyle.Fill;
            infoGrid.ColumnCount = 2;
            infoGrid.RowCount = 6;
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145f));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            for (int r = 1; r < 6; r++)
            {
                infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 20f));
            }

            Label lblIpKey = Theme.CreateLabel("IP Playit.gg:", Theme.FontBase, Theme.TextMuted);
            lblIpKey.Anchor = AnchorStyles.Left;

            TableLayoutPanel ipRow = new TableLayoutPanel();
            ipRow.Dock = DockStyle.Fill;
            ipRow.Margin = new Padding(0, 2, 0, 2);
            ipRow.ColumnCount = 2;
            ipRow.RowCount = 1;
            ipRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            ipRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96f));
            ipRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _txtDashPlayitIp = Theme.CreateTextBox(true);
            _txtDashPlayitIp.Text = ServerConfig.DefaultPlayitAddress;
            _txtDashPlayitIp.Font = Theme.FontMono;
            _txtDashPlayitIp.ForeColor = Theme.Gold;
            _txtDashPlayitIp.BackColor = Theme.InputSurface;
            _txtDashPlayitIp.Dock = DockStyle.Fill;
            _txtDashPlayitIp.Margin = new Padding(0, 2, 6, 2);

            _btnCopyPlayitIp = Theme.CreateButton("Copiar IP", Theme.EmeraldDark, Color.White);
            _btnCopyPlayitIp.Dock = DockStyle.Fill;
            _btnCopyPlayitIp.Font = Theme.FontSmall;
            _btnCopyPlayitIp.Margin = new Padding(0);
            _btnCopyPlayitIp.Click += delegate
            {
                CopyPlayitAddressToClipboard(_btnCopyPlayitIp);
            };

            ipRow.Controls.Add(_txtDashPlayitIp, 0, 0);
            ipRow.Controls.Add(_btnCopyPlayitIp, 1, 0);

            infoGrid.Controls.Add(lblIpKey, 0, 0);
            infoGrid.Controls.Add(ipRow, 1, 0);

            _lblLocalDate = AddInfoRow(infoGrid, "Save Local:", "—", 1);
            _lblCloudDate = AddInfoRow(infoGrid, "Save na Nuvem:", "—", 2);
            _lblLockOwner = AddInfoRow(infoGrid, "Trava (lock.txt):", "—", 3);
            _lblDriveAuth = AddInfoRow(infoGrid, "Autenticação Drive:", "—", 4);
            _lblQuotaText = AddInfoRow(infoGrid, "Espaço no Drive:", "—", 5);

            _quotaBar = new ProgressBar();
            _quotaBar.Dock = DockStyle.Fill;
            _quotaBar.Maximum = 100;

            cloudLayout.Controls.Add(Theme.CreateCardHeader("Sincronização & Google Drive", "Comparação Local vs Nuvem (world/level.dat)", btnCheckDrive), 0, 0);
            cloudLayout.Controls.Add(infoGrid, 0, 1);
            cloudLayout.Controls.Add(_quotaBar, 0, 2);
            cloudCard.Controls.Add(cloudLayout);

            topGrid.Controls.Add(heroCard, 0, 0);
            topGrid.Controls.Add(cloudCard, 1, 0);

            // Bottom Card: Live Terminal + Command Bar
            CardPanel logCard = new CardPanel();
            logCard.Dock = DockStyle.Fill;

            TableLayoutPanel logLayout = new TableLayoutPanel();
            logLayout.Dock = DockStyle.Fill;
            logLayout.ColumnCount = 1;
            logLayout.RowCount = 3;
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));

            FlowLayoutPanel logHeaderBtns = new FlowLayoutPanel();
            logHeaderBtns.AutoSize = true;
            logHeaderBtns.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            logHeaderBtns.FlowDirection = FlowDirection.LeftToRight;
            logHeaderBtns.WrapContents = false;
            logHeaderBtns.Margin = new Padding(0);

            Button btnOpenHistory = Theme.CreateButton("Ver Histórico", Theme.BgElevated, Theme.Emerald);
            btnOpenHistory.Size = new Size(124, 30);
            btnOpenHistory.Font = Theme.FontSmall;
            btnOpenHistory.Margin = new Padding(0, 0, 6, 0);
            btnOpenHistory.Click += delegate { SwitchTab("history"); };

            Button btnExpandConsole = Theme.CreateButton("Abrir Console Completo", Theme.BgElevated, Theme.Cyan);
            btnExpandConsole.Size = new Size(164, 30);
            btnExpandConsole.Font = Theme.FontSmall;
            btnExpandConsole.Margin = new Padding(0);
            btnExpandConsole.Click += delegate { SwitchTab("console"); };

            logHeaderBtns.Controls.Add(btnOpenHistory);
            logHeaderBtns.Controls.Add(btnExpandConsole);

            _rtbDashLog = new RichTextBox();
            _rtbDashLog.Dock = DockStyle.Fill;
            _rtbDashLog.BackColor = Theme.BgInput;
            _rtbDashLog.ForeColor = Color.FromArgb(203, 213, 225);
            _rtbDashLog.Font = Theme.FontMono;
            _rtbDashLog.BorderStyle = BorderStyle.FixedSingle;
            _rtbDashLog.ReadOnly = true;

            _txtDashRcon = Theme.CreateTextBox(false);
            Panel dashCmdBar = BuildCommandBar(
                _txtDashRcon,
                "Digite um comando do servidor (ex: /op nick, /gamemode creative nick, /time set day, /say ola)...",
                async delegate
                {
                    string cmd = _txtDashRcon.Text.Trim();
                    _txtDashRcon.Text = "";
                    await ExecuteRconFromUiAsync(cmd);
                }
            );

            logLayout.Controls.Add(Theme.CreateCardHeader("Terminal Ao Vivo & Comandos", "Logs em tempo real e envio de comandos (/op, /tp, /gamemode e /time exigem senha)", logHeaderBtns), 0, 0);
            logLayout.Controls.Add(_rtbDashLog, 0, 1);
            logLayout.Controls.Add(dashCmdBar, 0, 2);
            logCard.Controls.Add(logLayout);

            root.Controls.Add(topGrid, 0, 0);
            root.Controls.Add(logCard, 0, 1);
            return root;
        }

        private Panel BuildCommandBar(TextBox inputBox, string placeholder, Func<Task> onSendAsync)
        {
            TableLayoutPanel bar = new TableLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.ColumnCount = 3;
            bar.RowCount = 1;
            bar.Margin = new Padding(0);
            bar.Padding = new Padding(0, 4, 0, 0);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146f));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            Label lblPrompt = Theme.CreateLabel("Comando /:", Theme.FontBold, Theme.Emerald);
            lblPrompt.Anchor = AnchorStyles.Left;
            lblPrompt.Margin = new Padding(0, 0, 8, 0);

            inputBox.Dock = DockStyle.Fill;
            inputBox.Font = Theme.FontMono;
            inputBox.Margin = new Padding(0, 4, 8, 4);
            Theme.SetPlaceholder(inputBox, placeholder);
            inputBox.KeyDown += async delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await onSendAsync();
                }
                else if (e.KeyCode == Keys.Up && _rconHistoryIdx + 1 < _rconHistory.Count)
                {
                    _rconHistoryIdx++;
                    inputBox.Text = _rconHistory[_rconHistoryIdx];
                    inputBox.SelectionStart = inputBox.Text.Length;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Down)
                {
                    if (_rconHistoryIdx > 0)
                    {
                        _rconHistoryIdx--;
                        inputBox.Text = _rconHistory[_rconHistoryIdx];
                    }
                    else
                    {
                        _rconHistoryIdx = -1;
                        inputBox.Text = "";
                    }
                    e.SuppressKeyPress = true;
                }
            };

            Button btnSend = Theme.CreateButton("Enviar Comando", Theme.EmeraldDark, Color.White);
            btnSend.Dock = DockStyle.Fill;
            btnSend.Margin = new Padding(0);
            btnSend.Height = 32;
            btnSend.Click += async delegate { await onSendAsync(); };

            bar.Controls.Add(lblPrompt, 0, 0);
            bar.Controls.Add(inputBox, 1, 0);
            bar.Controls.Add(btnSend, 2, 0);
            return bar;
        }

        private static Label AddInfoRow(TableLayoutPanel grid, string keyText, string initialVal, int row)
        {
            Label lblKey = Theme.CreateLabel(keyText, Theme.FontBase, Theme.TextMuted);
            lblKey.Anchor = AnchorStyles.Left;

            Label lblVal = Theme.CreateLabel(initialVal, Theme.FontBold, Theme.TextPrimary);
            lblVal.AutoSize = false;
            lblVal.Dock = DockStyle.Fill;
            lblVal.TextAlign = ContentAlignment.MiddleLeft;

            grid.Controls.Add(lblKey, 0, row);
            grid.Controls.Add(lblVal, 1, row);
            return lblVal;
        }

        private Panel BuildConsoleTab()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));

            FlowLayoutPanel filterRow = new FlowLayoutPanel();
            filterRow.Dock = DockStyle.Fill;
            filterRow.Margin = new Padding(0);
            filterRow.WrapContents = false;

            _cbLogSource = Theme.CreateComboBox();
            _cbLogSource.Items.AddRange(new object[]
            {
                "Servidor Minecraft (mc_server)",
                "Túnel Playit.gg (mc_playit)",
                "Histórico de Sessões (Aberto/Fechado)"
            });
            _cbLogSource.SelectedIndex = 0;
            _cbLogSource.Width = 280;
            _cbLogSource.Margin = new Padding(0, 4, 8, 0);
            _cbLogSource.SelectedIndexChanged += async delegate { await RefreshLogsTabAsync(); };

            _txtLogFilter = Theme.CreateTextBox(false);
            _txtLogFilter.Width = 210;
            _txtLogFilter.Margin = new Padding(0, 4, 8, 0);
            Theme.SetPlaceholder(_txtLogFilter, "Filtrar logs...");
            _txtLogFilter.TextChanged += async delegate { await RefreshLogsTabAsync(); };

            _chkAutoScroll = new CheckBox();
            _chkAutoScroll.Text = "Auto-scroll";
            _chkAutoScroll.Checked = true;
            _chkAutoScroll.ForeColor = Theme.TextMuted;
            _chkAutoScroll.AutoSize = true;
            _chkAutoScroll.Margin = new Padding(4, 8, 10, 0);

            Button btnRefreshLogs = Theme.CreateButton("Atualizar Logs", Theme.BgElevated, Theme.TextPrimary);
            btnRefreshLogs.Size = new Size(120, 32);
            btnRefreshLogs.Font = Theme.FontSmall;
            btnRefreshLogs.Margin = new Padding(0, 2, 0, 0);
            btnRefreshLogs.Click += async delegate { await RefreshLogsTabAsync(); };

            filterRow.Controls.Add(_cbLogSource);
            filterRow.Controls.Add(_txtLogFilter);
            filterRow.Controls.Add(_chkAutoScroll);
            filterRow.Controls.Add(btnRefreshLogs);

            _rtbFullLog = new RichTextBox();
            _rtbFullLog.Dock = DockStyle.Fill;
            _rtbFullLog.BackColor = Theme.BgInput;
            _rtbFullLog.ForeColor = Color.FromArgb(203, 213, 225);
            _rtbFullLog.Font = Theme.FontMono;
            _rtbFullLog.BorderStyle = BorderStyle.FixedSingle;
            _rtbFullLog.ReadOnly = true;

            _txtFullRcon = Theme.CreateTextBox(false);
            Panel fullCmdBar = BuildCommandBar(
                _txtFullRcon,
                "Digite qualquer comando (ex: /op nick, /gamemode creative nick, /tp a b, /say ola)...",
                async delegate
                {
                    string cmd = _txtFullRcon.Text.Trim();
                    _txtFullRcon.Text = "";
                    await ExecuteRconFromUiAsync(cmd);
                }
            );

            layout.Controls.Add(Theme.CreateCardHeader("Console Completo & RCON", "Visualize logs do Minecraft ou Playit.gg e envie comandos (com ou sem /)", null), 0, 0);
            layout.Controls.Add(filterRow, 0, 1);
            layout.Controls.Add(_rtbFullLog, 0, 2);
            layout.Controls.Add(fullCmdBar, 0, 3);
            card.Controls.Add(layout);
            return card;
        }

        private Panel BuildPlayersTab()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 272f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            ShadowLabel lblAwardsHeader = new ShadowLabel();
            lblAwardsHeader.Text = "Prêmios do Servidor — Hall da Fama";
            lblAwardsHeader.Font = Theme.FontTitle;
            lblAwardsHeader.ForeColor = Color.White;
            lblAwardsHeader.DrawUnderline = true;
            lblAwardsHeader.Dock = DockStyle.Fill;
            lblAwardsHeader.TextAlign = ContentAlignment.MiddleCenter;

            TableLayoutPanel awardsGrid = new TableLayoutPanel();
            awardsGrid.Dock = DockStyle.Fill;
            awardsGrid.Margin = new Padding(0, 2, 0, 10);
            awardsGrid.ColumnCount = 3;
            awardsGrid.RowCount = 3;
            awardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            awardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            awardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            awardsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            awardsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            awardsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));

            _awardCards.Clear();
            for (int i = 0; i < 9; i++)
            {
                AwardCardPanel aw = new AwardCardPanel();
                aw.Dock = DockStyle.Fill;
                aw.Margin = new Padding(4);
                aw.AwardTitle = "Carregando...";
                _awardCards.Add(aw);
                awardsGrid.Controls.Add(aw, i % 3, i / 3);
            }

            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));

            _lblPlayersSummary = Theme.CreateLabel("Carregando...", Theme.FontBase, Theme.Gold);
            _lblPlayersSummary.Dock = DockStyle.Fill;

            _gridPlayers = new DataGridView();
            Theme.StyleDataGrid(_gridPlayers);
            _gridPlayers.Dock = DockStyle.Fill;
            _gridPlayers.Margin = new Padding(0, 2, 0, 6);
            _gridPlayers.Columns.Add("Name", "Jogador");
            _gridPlayers.Columns.Add("Status", "Status");
            _gridPlayers.Columns.Add("Role", "OP");
            _gridPlayers.Columns.Add("Whitelist", "Whitelist");
            _gridPlayers.Columns.Add("PlayTime", "Tempo Jogado");
            _gridPlayers.Columns.Add("MobKills", "Mobs Mortos");
            _gridPlayers.Columns.Add("Deaths", "Mortes");
            _gridPlayers.Columns.Add("BlocksMined", "Blocos Minerados");
            _gridPlayers.Columns.Add("DistanceKm", "Distância");

            FlowLayoutPanel actionBar = new FlowLayoutPanel();
            actionBar.Dock = DockStyle.Fill;
            actionBar.Margin = new Padding(0);
            actionBar.Padding = new Padding(0, 6, 0, 0);
            actionBar.WrapContents = false;

            Button btnOp = Theme.CreateButton("Alternar OP", Theme.BgElevated, Theme.Emerald);
            btnOp.Size = new Size(118, 34);
            btnOp.Margin = new Padding(0, 0, 6, 0);
            btnOp.Click += async delegate
            {
                PlayerInfo p = GetSelectedPlayer();
                if (p == null) return;
                await RunPlayerActionAsync(p.IsOp ? "deop" : "op", p, null);
            };

            Button btnWl = Theme.CreateButton("Alternar Whitelist", Theme.BgElevated, Theme.Cyan);
            btnWl.Size = new Size(142, 34);
            btnWl.Margin = new Padding(0, 0, 8, 0);
            btnWl.Click += async delegate
            {
                PlayerInfo p = GetSelectedPlayer();
                if (p == null) return;
                await RunPlayerActionAsync(p.Whitelisted ? "whitelist_remove" : "whitelist_add", p, null);
            };

            _cbGamemodeSelect = Theme.CreateComboBox();
            _cbGamemodeSelect.Items.AddRange(new object[] { "survival", "creative", "spectator", "adventure" });
            _cbGamemodeSelect.SelectedIndex = 0;
            _cbGamemodeSelect.Width = 112;
            _cbGamemodeSelect.Margin = new Padding(0, 4, 6, 0);

            Button btnGm = Theme.CreateButton("Aplicar Gamemode", Theme.BgElevated, Theme.TextPrimary);
            btnGm.Size = new Size(138, 34);
            btnGm.Margin = new Padding(0, 0, 6, 0);
            btnGm.Click += async delegate
            {
                PlayerInfo p = GetSelectedPlayer();
                if (p == null) return;
                await RunPlayerActionAsync("gamemode", p, Convert.ToString(_cbGamemodeSelect.SelectedItem));
            };

            Button btnKick = Theme.CreateButton("Expulsar (Kick)", Theme.Rose, Color.White);
            btnKick.Size = new Size(125, 34);
            btnKick.Margin = new Padding(0, 0, 6, 0);
            btnKick.Click += async delegate
            {
                PlayerInfo p = GetSelectedPlayer();
                if (p == null) return;
                await RunPlayerActionAsync("kick", p, "Expulso pelo painel administrativo");
            };

            Button btnRefreshP = Theme.CreateButton("Atualizar", Theme.BgElevated, Theme.Gold);
            btnRefreshP.Size = new Size(96, 34);
            btnRefreshP.Click += async delegate { await RefreshPlayersTabAsync(); };

            actionBar.Controls.Add(btnOp);
            actionBar.Controls.Add(btnWl);
            actionBar.Controls.Add(_cbGamemodeSelect);
            actionBar.Controls.Add(btnGm);
            actionBar.Controls.Add(btnKick);
            actionBar.Controls.Add(btnRefreshP);

            layout.Controls.Add(Theme.CreateCardHeader("Jogadores & Administração", "Dados reais de usercache, ops, whitelist e world/players/stats", null), 0, 0);
            layout.Controls.Add(_lblPlayersSummary, 0, 1);
            layout.Controls.Add(_gridPlayers, 0, 2);
            layout.Controls.Add(actionBar, 0, 3);
            card.Controls.Add(layout);

            root.Controls.Add(lblAwardsHeader, 0, 0);
            root.Controls.Add(awardsGrid, 0, 1);
            root.Controls.Add(card, 0, 2);
            return root;
        }

        private Panel BuildBackupsTab()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 176f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            CardPanel toolsCard = new CardPanel();
            toolsCard.Dock = DockStyle.Fill;
            toolsCard.Margin = new Padding(0, 0, 0, 10);

            TableLayoutPanel toolsLayout = new TableLayoutPanel();
            toolsLayout.Dock = DockStyle.Fill;
            toolsLayout.ColumnCount = 1;
            toolsLayout.RowCount = 3;
            toolsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            toolsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
            toolsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            FlowLayoutPanel toolsFlow = new FlowLayoutPanel();
            toolsFlow.Dock = DockStyle.Fill;
            toolsFlow.Margin = new Padding(0);
            toolsFlow.Padding = new Padding(0, 4, 0, 0);
            toolsFlow.WrapContents = false;

            _btnCreateBackup = Theme.CreateButton("Criar Backup Agora (.zip)", Theme.EmeraldDark, Color.White);
            _btnCreateBackup.Size = new Size(186, 36);
            _btnCreateBackup.Margin = new Padding(0, 0, 8, 0);
            SetTip(_btnCreateBackup, "Gera imediatamente uma cópia compactada (.zip) de dados_mine na pasta de backups locais.");
            _btnCreateBackup.Click += async delegate { await CreateManualBackupAsync(); };

            Button btnReconnect = Theme.CreateButton("Reconectar Google Drive", Theme.BgElevated, Theme.Cyan);
            btnReconnect.Size = new Size(176, 36);
            btnReconnect.Margin = new Padding(0, 0, 8, 0);
            SetTip(btnReconnect, "Abre o assistente do rclone no navegador para renovar o login/token do Google Drive se ele expirar.");
            btnReconnect.Click += delegate { _engine.OpenDriveReconnectWindow(); };

            Button btnUnlock = Theme.CreateButton("Forçar Remoção de Trava", Theme.Amber, Color.White);
            btnUnlock.Size = new Size(186, 36);
            btnUnlock.Margin = new Padding(0, 0, 8, 0);
            SetTip(btnUnlock, "Apaga o arquivo lock.txt no Google Drive. Use apenas se um PC travou e ninguém estiver com o servidor aberto.");
            btnUnlock.Click += async delegate
            {
                DialogResult res = MessageBox.Show(
                    "Remova a trava lock.txt somente se você tiver certeza de que nenhum amigo está com o servidor aberto!\n\nDeseja remover a trava agora?",
                    "Remover Trava na Nuvem",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );
                if (res == DialogResult.Yes)
                {
                    try
                    {
                        await _engine.ForceUnlockCloudAsync();
                        await RefreshAllAsync(true);
                        MessageBox.Show("Trava removida com sucesso!", "MineSync Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            };

            Button btnOpenFolder = Theme.CreateButton("Abrir Pasta Local", Theme.BgElevated, Theme.TextPrimary);
            btnOpenFolder.Size = new Size(140, 36);
            btnOpenFolder.Margin = new Padding(0, 0, 8, 0);
            SetTip(btnOpenFolder, "Abre no Explorador do Windows a pasta atual onde os backups .zip locais são guardados.");
            btnOpenFolder.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(_config.BackupsDir);
                    Process.Start("explorer.exe", _config.BackupsDir);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Não foi possível abrir a pasta: " + ex.Message, "Pasta de Backups", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            Button btnChangeBackupFolder = Theme.CreateButton("Mudar Pasta Local...", Theme.BgElevated, Theme.Emerald);
            btnChangeBackupFolder.Size = new Size(154, 36);
            btnChangeBackupFolder.Margin = new Padding(0);
            SetTip(btnChangeBackupFolder, "Escolhe outro diretório ou HD (ex: E:\\BACKUPS SERVER MINE) para salvar os backups locais.");
            btnChangeBackupFolder.Click += delegate { BrowseAndSetBackupsDir(); };

            toolsFlow.Controls.Add(_btnCreateBackup);
            toolsFlow.Controls.Add(btnReconnect);
            toolsFlow.Controls.Add(btnUnlock);
            toolsFlow.Controls.Add(btnOpenFolder);
            toolsFlow.Controls.Add(btnChangeBackupFolder);

            Panel toggleRow = new Panel();
            toggleRow.Dock = DockStyle.Fill;
            toggleRow.Margin = new Padding(0);

            _chkLocalBackupEnabled = new CheckBox();
            _chkLocalBackupEnabled.Text = "Salvar backup local (.zip) no HD ao parar servidor (o backup no Google Drive continua sempre ativo)";
            _chkLocalBackupEnabled.UseMnemonic = false;
            _chkLocalBackupEnabled.Checked = _config.LocalBackupEnabled;
            _chkLocalBackupEnabled.Font = Theme.FontBold;
            _chkLocalBackupEnabled.ForeColor = _config.LocalBackupEnabled ? Theme.Emerald : Theme.TextMuted;
            _chkLocalBackupEnabled.AutoSize = true;
            _chkLocalBackupEnabled.Location = new Point(2, 8);
            _chkLocalBackupEnabled.CheckedChanged += delegate
            {
                if (_syncingBackupControls) return;
                _config.SetBackupPreferences(_config.BackupsDir, _chkLocalBackupEnabled.Checked);
                SyncBackupControlsFromConfig();
            };
            toggleRow.Controls.Add(_chkLocalBackupEnabled);

            toolsLayout.Controls.Add(Theme.CreateCardHeader("Ferramentas da Nuvem & Snapshots", "Manutenção de trava lock.txt, reconexão do Google Drive e backups .zip", null), 0, 0);
            toolsLayout.Controls.Add(toolsFlow, 0, 1);
            toolsLayout.Controls.Add(toggleRow, 0, 2);
            toolsCard.Controls.Add(toolsLayout);

            TableLayoutPanel split = new TableLayoutPanel();
            split.Dock = DockStyle.Fill;
            split.ColumnCount = 2;
            split.RowCount = 1;
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            // Local backups
            CardPanel localCard = new CardPanel();
            localCard.Dock = DockStyle.Fill;
            localCard.Margin = new Padding(0, 0, 8, 0);

            TableLayoutPanel localLayout = new TableLayoutPanel();
            localLayout.Dock = DockStyle.Fill;
            localLayout.ColumnCount = 1;
            localLayout.RowCount = 3;
            localLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            localLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            localLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));

            _gridLocalBackups = new DataGridView();
            Theme.StyleDataGrid(_gridLocalBackups);
            _gridLocalBackups.Dock = DockStyle.Fill;
            _gridLocalBackups.Margin = new Padding(0, 2, 0, 6);
            _gridLocalBackups.Columns.Add("FileName", "Arquivo");
            _gridLocalBackups.Columns.Add("Size", "Tamanho");
            _gridLocalBackups.Columns.Add("Date", "Data");

            FlowLayoutPanel localBtns = new FlowLayoutPanel();
            localBtns.Dock = DockStyle.Fill;
            localBtns.Margin = new Padding(0);
            localBtns.Padding = new Padding(0, 6, 0, 0);

            Button btnRestore = Theme.CreateButton("Restaurar Selecionado", Theme.Amber, Color.White);
            btnRestore.Size = new Size(162, 34);
            btnRestore.Margin = new Padding(0, 0, 6, 0);
            btnRestore.Click += async delegate { await RestoreSelectedBackupAsync(); };

            Button btnDelBackup = Theme.CreateButton("Excluir", Theme.Rose, Color.White);
            btnDelBackup.Size = new Size(92, 34);
            btnDelBackup.Margin = new Padding(0, 0, 6, 0);
            btnDelBackup.Click += async delegate { await DeleteSelectedBackupAsync(); };

            Button btnRefreshBk = Theme.CreateButton("Atualizar", Theme.BgElevated, Theme.TextPrimary);
            btnRefreshBk.Size = new Size(92, 34);
            btnRefreshBk.Click += async delegate { await RefreshBackupsTabAsync(); };

            localBtns.Controls.Add(btnRestore);
            localBtns.Controls.Add(btnDelBackup);
            localBtns.Controls.Add(btnRefreshBk);

            Panel localHeader = Theme.CreateCardHeader("Backups Locais (HD)", "Pasta: " + _config.BackupsDir, null);
            foreach (Control c in localHeader.Controls)
            {
                Panel stack = c as Panel;
                if (stack != null && stack.Controls.Count > 1)
                {
                    _lblLocalBackupsDirInfo = stack.Controls[1] as Label;
                }
            }

            localLayout.Controls.Add(localHeader, 0, 0);
            localLayout.Controls.Add(_gridLocalBackups, 0, 1);
            localLayout.Controls.Add(localBtns, 0, 2);
            localCard.Controls.Add(localLayout);

            // Cloud backups
            CardPanel cloudCard = new CardPanel();
            cloudCard.Dock = DockStyle.Fill;
            cloudCard.Margin = new Padding(8, 0, 0, 0);

            TableLayoutPanel cloudLayout = new TableLayoutPanel();
            cloudLayout.Dock = DockStyle.Fill;
            cloudLayout.ColumnCount = 1;
            cloudLayout.RowCount = 2;
            cloudLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            cloudLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _gridCloudBackups = new DataGridView();
            Theme.StyleDataGrid(_gridCloudBackups);
            _gridCloudBackups.Dock = DockStyle.Fill;
            _gridCloudBackups.Margin = new Padding(0, 2, 0, 0);
            _gridCloudBackups.Columns.Add("FileName", "Arquivo");
            _gridCloudBackups.Columns.Add("Size", "Tamanho");
            _gridCloudBackups.Columns.Add("Date", "Data");

            cloudLayout.Controls.Add(Theme.CreateCardHeader("Backups na Nuvem (Drive)", "Arquivos em MinecraftSync/Backups", null), 0, 0);
            cloudLayout.Controls.Add(_gridCloudBackups, 0, 1);
            cloudCard.Controls.Add(cloudLayout);

            split.Controls.Add(localCard, 0, 0);
            split.Controls.Add(cloudCard, 1, 0);

            root.Controls.Add(toolsCard, 0, 0);
            root.Controls.Add(split, 0, 1);
            return root;
        }

        private Panel BuildHistoryTab()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            FlowLayoutPanel headerBtns = new FlowLayoutPanel();
            headerBtns.AutoSize = true;
            headerBtns.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerBtns.FlowDirection = FlowDirection.LeftToRight;
            headerBtns.WrapContents = false;
            headerBtns.Margin = new Padding(0);

            Button btnOpenLogFile = Theme.CreateButton("Abrir .log", Theme.BgElevated, Theme.Cyan);
            btnOpenLogFile.Size = new Size(100, 32);
            btnOpenLogFile.Font = Theme.FontSmall;
            btnOpenLogFile.Margin = new Padding(0, 0, 6, 0);
            btnOpenLogFile.Click += delegate
            {
                try
                {
                    if (!File.Exists(_config.SessionHistoryFile))
                    {
                        MessageBox.Show("O arquivo de histórico ainda não foi criado. Ele será gerado automaticamente quando o servidor for aberto ou fechado.", "Histórico", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    Process.Start("notepad.exe", _config.SessionHistoryFile);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Não foi possível abrir o arquivo: " + ex.Message, "Histórico", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            Button btnClearHistory = Theme.CreateButton("Limpar Histórico", Theme.BgElevated, Theme.Rose);
            btnClearHistory.Size = new Size(128, 32);
            btnClearHistory.Font = Theme.FontSmall;
            btnClearHistory.Margin = new Padding(0);
            btnClearHistory.Click += async delegate
            {
                DialogResult res = MessageBox.Show(
                    "Deseja apagar todos os registros do histórico global no Google Drive (todos os usuários)?",
                    "Limpar Histórico Global",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );
                if (res == DialogResult.Yes)
                {
                    await _engine.ClearCloudSessionHistoryAsync();
                    await RefreshHistoryTabAsync(true);
                }
            };

            headerBtns.Controls.Add(btnOpenLogFile);
            headerBtns.Controls.Add(btnClearHistory);

            _lblHistorySummary = Theme.CreateLabel("Nenhum registro de sessão ainda.", Theme.FontBase, Theme.TextMuted);
            _lblHistorySummary.Dock = DockStyle.Fill;

            FlowLayoutPanel filterRow = new FlowLayoutPanel();
            filterRow.Dock = DockStyle.Fill;
            filterRow.Margin = new Padding(0);
            filterRow.Padding = new Padding(0, 2, 0, 0);
            filterRow.WrapContents = false;

            _cbHistoryFilter = Theme.CreateComboBox();
            _cbHistoryFilter.Items.AddRange(new object[]
            {
                "Todos os eventos",
                "Servidor Aberto",
                "Fechado e Salvo",
                "Reiniciado",
                "Emergência / Sem Salvar / Erros",
                "Alterações de Config / Mundo",
                "Comandos Protegidos (/op, /tp, /gm, /time)"
            });
            _cbHistoryFilter.SelectedIndex = 0;
            _cbHistoryFilter.Width = 285;
            _cbHistoryFilter.Margin = new Padding(0, 4, 8, 0);
            _cbHistoryFilter.SelectedIndexChanged += delegate { RenderHistoryGrid(); };

            _txtHistorySearch = Theme.CreateTextBox(false);
            _txtHistorySearch.Width = 240;
            _txtHistorySearch.Margin = new Padding(0, 4, 8, 0);
            Theme.SetPlaceholder(_txtHistorySearch, "Filtrar por data, PC ou usuário...");
            _txtHistorySearch.TextChanged += delegate { RenderHistoryGrid(); };

            Button btnRefreshHist = Theme.CreateButton("Atualizar Drive", Theme.BgElevated, Theme.TextPrimary);
            btnRefreshHist.Size = new Size(118, 30);
            btnRefreshHist.Font = Theme.FontSmall;
            btnRefreshHist.Margin = new Padding(0, 2, 0, 0);
            btnRefreshHist.Click += async delegate { await RefreshHistoryTabAsync(true); };

            filterRow.Controls.Add(_cbHistoryFilter);
            filterRow.Controls.Add(_txtHistorySearch);
            filterRow.Controls.Add(btnRefreshHist);

            _gridHistory = new DataGridView();
            Theme.StyleDataGrid(_gridHistory);
            _gridHistory.Dock = DockStyle.Fill;
            _gridHistory.Margin = new Padding(0, 4, 0, 0);
            _gridHistory.Columns.Add("Timestamp", "Data / Hora");
            _gridHistory.Columns.Add("Action", "Evento");
            _gridHistory.Columns.Add("HostUser", "PC / Usuário");
            _gridHistory.Columns.Add("Details", "Detalhes");
            _gridHistory.Columns[0].FillWeight = 20f;
            _gridHistory.Columns[1].FillWeight = 26f;
            _gridHistory.Columns[2].FillWeight = 22f;
            _gridHistory.Columns[3].FillWeight = 32f;

            layout.Controls.Add(Theme.CreateCardHeader("Histórico Global de Sessões (Google Drive)", "Registro compartilhado de todos os PCs em MinecraftSync/minesync_history.log", headerBtns), 0, 0);
            layout.Controls.Add(_lblHistorySummary, 0, 1);
            layout.Controls.Add(filterRow, 0, 2);
            layout.Controls.Add(_gridHistory, 0, 3);
            card.Controls.Add(layout);
            return card;
        }

        private async Task RefreshHistoryTabAsync(bool syncFromCloud)
        {
            if (_gridHistory == null) return;
            if (syncFromCloud)
            {
                if (_isRefreshingHistory) return;
                _isRefreshingHistory = true;
                try
                {
                    _lblHistorySummary.Text = "Sincronizando histórico global do Google Drive...";
                    string raw = await _engine.FetchCloudSessionHistoryTextAsync();
                    _cachedHistoryEntries = ServerConfig.ParseSessionEntries(raw);
                }
                catch
                {
                    _cachedHistoryEntries = _config.ReadSessionEntries();
                }
                finally
                {
                    _isRefreshingHistory = false;
                }
            }
            else
            {
                _cachedHistoryEntries = _config.ReadSessionEntries();
            }
            RenderHistoryGrid();
        }

        private void RenderHistoryGrid()
        {
            if (_gridHistory == null) return;
            List<SessionLogEntry> all = _cachedHistoryEntries ?? new List<SessionLogEntry>();

            string lastOpen = "—";
            string lastSaved = "—";
            foreach (SessionLogEntry e in all)
            {
                string act = (e.Action ?? "").ToUpperInvariant();
                if (lastOpen == "—" && act.Contains("ABERTO"))
                {
                    lastOpen = e.Timestamp;
                }
                if (lastSaved == "—" && (act.Contains("FECHADO E SALVO") || act.Contains("EMERGÊNCIA")))
                {
                    lastSaved = e.Timestamp;
                }
            }

            _lblHistorySummary.Text = all.Count == 0
                ? "Nenhum registro ainda — os eventos aparecem automaticamente ao iniciar, reiniciar, salvar ou fechar o servidor."
                : string.Format("Total: {0} registros  •  Última abertura: {1}  •  Último salvamento: {2}", all.Count, lastOpen, lastSaved);

            int mode = _cbHistoryFilter != null ? _cbHistoryFilter.SelectedIndex : 0;
            string search = _txtHistorySearch != null ? _txtHistorySearch.Text.Trim() : "";

            _gridHistory.Rows.Clear();
            foreach (SessionLogEntry e in all)
            {
                string actUpper = (e.Action ?? "").ToUpperInvariant();
                if (mode == 1 && !actUpper.Contains("ABERTO")) continue;
                if (mode == 2 && !actUpper.Contains("FECHADO E SALVO")) continue;
                if (mode == 3 && !actUpper.Contains("REINICIADO")) continue;
                if (mode == 4 && !(actUpper.Contains("EMERGÊNCIA") || actUpper.Contains("SEM SALVAR") || actUpper.Contains("ERRO"))) continue;
                if (mode == 5 && !actUpper.Contains("CONFIGURAÇÃO")) continue;
                if (mode == 6 && !actUpper.Contains("COMANDO")) continue;

                if (!string.IsNullOrEmpty(search))
                {
                    string combined = string.Format("{0} {1} {2} {3}", e.Timestamp, e.Action, e.HostUser, e.Details);
                    if (combined.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                }

                int rowIdx = _gridHistory.Rows.Add(e.Timestamp, e.Action, e.HostUser, e.Details);
                DataGridViewCell actionCell = _gridHistory.Rows[rowIdx].Cells[1];
                if (actUpper.Contains("ABERTO"))
                {
                    actionCell.Style.ForeColor = Theme.Emerald;
                }
                else if (actUpper.Contains("FECHADO E SALVO"))
                {
                    actionCell.Style.ForeColor = Theme.Cyan;
                }
                else if (actUpper.Contains("REINICIADO"))
                {
                    actionCell.Style.ForeColor = Color.FromArgb(96, 165, 250);
                }
                else if (actUpper.Contains("EMERGÊNCIA"))
                {
                    actionCell.Style.ForeColor = Color.FromArgb(251, 191, 36);
                }
                else if (actUpper.Contains("CONFIGURAÇÃO"))
                {
                    actionCell.Style.ForeColor = Color.FromArgb(192, 132, 252);
                }
                else if (actUpper.Contains("COMANDO PROTEGIDO"))
                {
                    actionCell.Style.ForeColor = Color.FromArgb(250, 204, 21);
                }
                else if (actUpper.Contains("SEM SALVAR") || actUpper.Contains("ERRO") || actUpper.Contains("BLOQUEADO"))
                {
                    actionCell.Style.ForeColor = Color.FromArgb(251, 113, 133);
                }
            }
        }

        private Panel BuildConfigTab()
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;

            TableLayoutPanel outer = new TableLayoutPanel();
            outer.Dock = DockStyle.Fill;
            outer.ColumnCount = 1;
            outer.RowCount = 2;
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));
            outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            FlowLayoutPanel cfgHeaderBtns = new FlowLayoutPanel();
            cfgHeaderBtns.AutoSize = true;
            cfgHeaderBtns.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            cfgHeaderBtns.FlowDirection = FlowDirection.LeftToRight;
            cfgHeaderBtns.WrapContents = false;
            cfgHeaderBtns.Margin = new Padding(0);

            _btnResetCfg = Theme.CreateButton("Restaurar Padrão", Theme.BgElevated, Color.FromArgb(251, 191, 36));
            _btnResetCfg.Size = new Size(148, 34);
            _btnResetCfg.Margin = new Padding(0, 0, 8, 0);
            _btnResetCfg.Click += async delegate { await ResetConfigToDefaultsAsync(); };

            _btnSaveCfg = Theme.CreateButton("Salvar Configurações", Theme.EmeraldDark, Color.White);
            _btnSaveCfg.Size = new Size(175, 34);
            _btnSaveCfg.Margin = new Padding(0);
            _btnSaveCfg.Click += async delegate { await SaveConfigFieldsAsync(); };

            cfgHeaderBtns.Controls.Add(_btnResetCfg);
            cfgHeaderBtns.Controls.Add(_btnSaveCfg);

            Panel scrollHost = new Panel();
            scrollHost.Dock = DockStyle.Fill;
            scrollHost.AutoScroll = true;

            TableLayoutPanel formGrid = new TableLayoutPanel();
            formGrid.Dock = DockStyle.Top;
            formGrid.AutoSize = true;
            formGrid.ColumnCount = 4;
            formGrid.Padding = new Padding(0, 4, 14, 12);
            formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185f));
            formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185f));
            formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            int row = 0;

            // Workspace row
            _txtWorkspacePath = Theme.CreateTextBox(true);
            _txtWorkspacePath.Dock = DockStyle.Fill;

            Button btnBrowseWs = Theme.CreateButton("Alterar Pasta...", Theme.BgElevated, Theme.TextPrimary);
            btnBrowseWs.Size = new Size(120, 28);
            btnBrowseWs.Font = Theme.FontSmall;
            btnBrowseWs.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _config.WorkspaceDir;
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        if (!ServerConfig.IsValidWorkspace(fbd.SelectedPath))
                        {
                            MessageBox.Show("A pasta selecionada não contém docker-compose.yml ou dados_mine.", "Pasta Inválida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        _config.SetWorkspaceDir(fbd.SelectedPath);
                        LoadConfigFields();
                        var _t = RefreshAllAsync(true);
                    }
                }
            };

            TableLayoutPanel wsPanel = new TableLayoutPanel();
            wsPanel.Dock = DockStyle.Fill;
            wsPanel.Margin = new Padding(0);
            wsPanel.Height = 32;
            wsPanel.ColumnCount = 2;
            wsPanel.RowCount = 1;
            wsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            wsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128f));
            wsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            btnBrowseWs.Dock = DockStyle.Fill;
            btnBrowseWs.Margin = new Padding(6, 0, 0, 0);
            _txtWorkspacePath.Margin = new Padding(0, 2, 0, 2);
            wsPanel.Controls.Add(_txtWorkspacePath, 0, 0);
            wsPanel.Controls.Add(btnBrowseWs, 1, 0);

            AddFullWidthField(formGrid, "Pasta do Servidor:", wsPanel, ref row);

            // Backups Folder row
            _txtBackupsDirConfig = Theme.CreateTextBox(true);
            _txtBackupsDirConfig.Dock = DockStyle.Fill;

            Button btnBrowseBk = Theme.CreateButton("Alterar Pasta...", Theme.BgElevated, Theme.TextPrimary);
            btnBrowseBk.Size = new Size(120, 28);
            btnBrowseBk.Font = Theme.FontSmall;
            btnBrowseBk.Click += delegate { BrowseAndSetBackupsDir(); };

            TableLayoutPanel bkPanel = new TableLayoutPanel();
            bkPanel.Dock = DockStyle.Fill;
            bkPanel.Margin = new Padding(0);
            bkPanel.Height = 32;
            bkPanel.ColumnCount = 2;
            bkPanel.RowCount = 1;
            bkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bkPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128f));
            bkPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            btnBrowseBk.Dock = DockStyle.Fill;
            btnBrowseBk.Margin = new Padding(6, 0, 0, 0);
            _txtBackupsDirConfig.Margin = new Padding(0, 2, 0, 2);
            bkPanel.Controls.Add(_txtBackupsDirConfig, 0, 0);
            bkPanel.Controls.Add(btnBrowseBk, 1, 0);

            AddFullWidthField(formGrid, "Pasta Backups Locais:", bkPanel, ref row);

            _chkLocalBackupConfig = new CheckBox();
            _chkLocalBackupConfig.Text = "Manter cópia .zip no HD local ao desligar (backup no Google Drive continua normal)";
            _chkLocalBackupConfig.UseMnemonic = false;
            _chkLocalBackupConfig.Checked = _config.LocalBackupEnabled;
            _chkLocalBackupConfig.ForeColor = Theme.TextPrimary;
            _chkLocalBackupConfig.AutoSize = true;
            _chkLocalBackupConfig.CheckedChanged += delegate
            {
                if (_syncingBackupControls) return;
                _config.SetBackupPreferences(_config.BackupsDir, _chkLocalBackupConfig.Checked);
                SyncBackupControlsFromConfig();
            };
            AddFullWidthField(formGrid, "Backup Local (.zip):", _chkLocalBackupConfig, ref row);

            // Performance Presets Section
            AddSectionRow(formGrid, "Presets Rápidos de Desempenho (Clique para preencher automaticamente)", ref row);

            TableLayoutPanel presetsGrid = new TableLayoutPanel();
            presetsGrid.Dock = DockStyle.Fill;
            presetsGrid.Margin = new Padding(0, 4, 0, 8);
            presetsGrid.ColumnCount = 3;
            presetsGrid.RowCount = 1;
            presetsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            presetsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            presetsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            presetsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            List<PerformancePreset> presets = ServerConfig.GetPerformancePresets();
            Color[] presetBorders = new Color[] { Theme.Cyan, Theme.Emerald, Color.FromArgb(139, 92, 246) };
            for (int pi = 0; pi < presets.Count; pi++)
            {
                PerformancePreset preset = presets[pi];
                Button pBtn = Theme.CreateButton(
                    string.Format("{0}\n{1}\n{2} RAM • {3} • View {4} / Sim {5}", preset.Name, preset.Recommendation, preset.Memory, preset.ServerType, preset.ViewDistance, preset.SimulationDistance),
                    Theme.BgElevated,
                    Theme.TextPrimary
                );
                pBtn.Font = Theme.FontSmall;
                pBtn.Dock = DockStyle.Fill;
                pBtn.Margin = new Padding(pi == 0 ? 0 : 6, 0, pi == 2 ? 0 : 6, 0);
                pBtn.FlatAppearance.BorderColor = presetBorders[pi % presetBorders.Length];
                pBtn.Click += delegate
                {
                    ApplyPresetToConfigFields(preset);
                };
                presetsGrid.Controls.Add(pBtn, pi, 0);
            }

            formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 82f));
            formGrid.Controls.Add(presetsGrid, 0, row);
            formGrid.SetColumnSpan(presetsGrid, 4);
            row++;

            AddSectionRow(formGrid, "Recursos Docker", ref row);

            _cbMemory = Theme.CreateComboBox();
            _cbMemory.Items.AddRange(new object[] { "2G", "4G", "6G", "8G", "10G", "12G", "16G" });
            _cbServerType = Theme.CreateComboBox();
            _cbServerType.Items.AddRange(new object[] { "VANILLA", "PAPER", "FABRIC", "FORGE" });
            _cbServerType.SelectedIndexChanged += delegate
            {
                if (_isLoadingConfigFields) return;
                string selected = Convert.ToString(_cbServerType.SelectedItem);
                string blockMsg = _config.ValidateServerTypeChange(selected);
                if (!string.IsNullOrEmpty(blockMsg))
                {
                    MessageBox.Show(blockMsg, "Tipo de Servidor Travado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    string locked = _config.DetectLockedWorldServerType();
                    if (!string.IsNullOrEmpty(locked))
                    {
                        _isLoadingConfigFields = true;
                        try { SelectOrAddCombo(_cbServerType, locked); }
                        finally { _isLoadingConfigFields = false; }
                    }
                    return;
                }
                UpdatePlatformSpecificUi(selected);
            };
            AddTwoFields(formGrid, "Memória RAM:", _cbMemory, "Tipo de Servidor:", _cbServerType, ref row);

            _txtServerVersion = Theme.CreateTextBox(true);
            _txtServerVersion.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _txtServerVersion.Margin = new Padding(0, 0, 6, 0);

            Button btnPickVersion = Theme.CreateButton("Mudar...", Theme.BgElevated, Theme.Cyan);
            btnPickVersion.Dock = DockStyle.Fill;
            btnPickVersion.Font = Theme.FontSmall;
            btnPickVersion.Margin = new Padding(0, 4, 0, 4);
            btnPickVersion.Click += async delegate { await OpenVersionPickerAsync(); };

            TableLayoutPanel verPanel = new TableLayoutPanel();
            verPanel.Dock = DockStyle.Fill;
            verPanel.Margin = new Padding(0, 0, 16, 0);
            verPanel.ColumnCount = 2;
            verPanel.RowCount = 1;
            verPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            verPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84f));
            verPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            verPanel.Controls.Add(_txtServerVersion, 0, 0);
            verPanel.Controls.Add(btnPickVersion, 1, 0);

            _cbOnlineMode = Theme.CreateComboBox();
            _cbOnlineMode.Items.AddRange(new object[] { "TRUE", "FALSE" });
            AddTwoFields(formGrid, "Versão do Minecraft:", verPanel, "Online Mode (Original):", _cbOnlineMode, ref row);

            _cbJavaImage = Theme.CreateComboBox();
            _cbJavaImage.Items.AddRange(new object[] { "latest", "java25", "java21", "java17", "java8" });

            _lblPlatformFolderInfo = Theme.CreateLabel("0 plugins (.jar)", Theme.FontSmall, Theme.TextMuted);
            _lblPlatformFolderInfo.Anchor = AnchorStyles.Left;

            _btnOpenPlatformFolder = Theme.CreateButton("Abrir Pasta...", Theme.BgElevated, Theme.Emerald);
            _btnOpenPlatformFolder.Dock = DockStyle.Fill;
            _btnOpenPlatformFolder.Font = Theme.FontSmall;
            _btnOpenPlatformFolder.Margin = new Padding(6, 4, 0, 4);
            _btnOpenPlatformFolder.Click += delegate { OpenCurrentPlatformFolder(); };

            TableLayoutPanel extFolderPanel = new TableLayoutPanel();
            extFolderPanel.Dock = DockStyle.Fill;
            extFolderPanel.Margin = new Padding(0);
            extFolderPanel.ColumnCount = 2;
            extFolderPanel.RowCount = 1;
            extFolderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            extFolderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118f));
            extFolderPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            extFolderPanel.Controls.Add(_lblPlatformFolderInfo, 0, 0);
            extFolderPanel.Controls.Add(_btnOpenPlatformFolder, 1, 0);

            AddTwoFields(formGrid, "Imagem Java (Docker):", _cbJavaImage, "Mods / Plugins:", extFolderPanel, ref row);

            AddSectionRow(formGrid, "Propriedades do Mundo (dados_mine/server.properties)", ref row);

            _txtMotd = Theme.CreateTextBox(false);
            AddFullWidthField(formGrid, "MOTD (Descrição):", _txtMotd, ref row);

            _cbDifficulty = Theme.CreateComboBox();
            _cbDifficulty.Items.AddRange(new object[] { "peaceful", "easy", "normal", "hard" });
            _cbGamemode = Theme.CreateComboBox();
            _cbGamemode.Items.AddRange(new object[] { "survival", "creative", "adventure", "spectator" });
            AddTwoFields(formGrid, "Dificuldade:", _cbDifficulty, "Modo de Jogo:", _cbGamemode, ref row);

            _numMaxPlayers = CreateNumeric(1, 200, 2);
            _numViewDist = CreateNumeric(2, 32, 16);
            AddTwoFields(formGrid, "Máximo de Jogadores:", _numMaxPlayers, "View Distance (Chunks):", _numViewDist, ref row);

            _numSimDist = CreateNumeric(2, 32, 10);
            _numSpawnProt = CreateNumeric(0, 128, 16);
            AddTwoFields(formGrid, "Simulation Distance:", _numSimDist, "Proteção do Spawn:", _numSpawnProt, ref row);

            _cbAllowFlight = Theme.CreateComboBox();
            _cbAllowFlight.Items.AddRange(new object[] { "false", "true" });
            _cbWhitelist = Theme.CreateComboBox();
            _cbWhitelist.Items.AddRange(new object[] { "false", "true" });
            AddTwoFields(formGrid, "Permitir Voo (allow-flight):", _cbAllowFlight, "Whitelist Ativa:", _cbWhitelist, ref row);

            _cbHardcore = Theme.CreateComboBox();
            _cbHardcore.Items.AddRange(new object[] { "false", "true" });
            _numRconPort = CreateNumeric(1024, 65535, 25575);
            AddTwoFields(formGrid, "Modo Hardcore:", _cbHardcore, "Porta RCON:", _numRconPort, ref row);

            // Dynamic Platform-Specific Section (Paper / Fabric / Forge / Vanilla)
            _platformSectionHost = new Panel();
            _platformSectionHost.Dock = DockStyle.Fill;
            _platformSectionHost.Margin = new Padding(0, 4, 0, 4);
            _platformSectionHost.Height = 112;

            // 1. PAPER panel
            _panelPaperOptions = BuildPlatformSubGrid();
            TableLayoutPanel paperGrid = (TableLayoutPanel)_panelPaperOptions;
            int pRow = 0;
            AddSectionRow(paperGrid, "Opções Exclusivas do Paper (dados_mine/config/paper-global.yml)", ref pRow);
            _cbTntDupe = Theme.CreateComboBox();
            _cbTntDupe.Items.AddRange(new object[] { "Desativado", "Ativado" });
            _cbBedrockBreak = Theme.CreateComboBox();
            _cbBedrockBreak.Items.AddRange(new object[] { "Desativado", "Ativado" });
            AddTwoFields(paperGrid, "Dupe de TNT / Trilhos:", _cbTntDupe, "Quebrar Bedrock (Pistão):", _cbBedrockBreak, ref pRow);
            AddPlatformNoteRow(paperGrid, "Plugins (.jar) ficam em dados_mine/plugins e rodam só no servidor (os jogadores não precisam instalar nada).", ref pRow);

            // 2. FABRIC panel
            _panelFabricOptions = BuildPlatformSubGrid();
            TableLayoutPanel fabricGrid = (TableLayoutPanel)_panelFabricOptions;
            int fRow = 0;
            AddSectionRow(fabricGrid, "Opções Exclusivas do Fabric (Loader & Mods)", ref fRow);
            _txtFabricLoader = Theme.CreateTextBox(false);
            Theme.SetPlaceholder(_txtFabricLoader, "auto (usa a versão mais recente)");
            Label lblFabHint = Theme.CreateLabel("Coloque mods (.jar) em dados_mine/mods", Theme.FontSmall, Theme.Cyan);
            lblFabHint.Anchor = AnchorStyles.Left;
            AddTwoFields(fabricGrid, "Fabric Loader Version:", _txtFabricLoader, "Pasta de Mods:", lblFabHint, ref fRow);
            AddPlatformNoteRow(fabricGrid, "No Fabric, Dupe de TNT e quebra de Bedrock já funcionam nativamente. Todos os amigos precisam dos mesmos mods no PC.", ref fRow);

            // 3. FORGE panel
            _panelForgeOptions = BuildPlatformSubGrid();
            TableLayoutPanel forgeGrid = (TableLayoutPanel)_panelForgeOptions;
            int fgRow = 0;
            AddSectionRow(forgeGrid, "Opções Exclusivas do Forge (Build & Modpacks)", ref fgRow);
            _txtForgeVersion = Theme.CreateTextBox(false);
            Theme.SetPlaceholder(_txtForgeVersion, "auto (usa a build recomendada)");
            Label lblForgeHint = Theme.CreateLabel("Recomendado 4G–8G+ de RAM para modpacks", Theme.FontSmall, Color.FromArgb(251, 191, 36));
            lblForgeHint.Anchor = AnchorStyles.Left;
            AddTwoFields(forgeGrid, "Build Forge (opcional):", _txtForgeVersion, "Desempenho Forge:", lblForgeHint, ref fgRow);
            AddPlatformNoteRow(forgeGrid, "Mods (.jar) em dados_mine/mods precisam estar instalados também no cliente. Versões 1.18–1.20.4 usam Imagem Java 17.", ref fgRow);

            // 4. VANILLA panel
            _panelVanillaOptions = BuildPlatformSubGrid();
            TableLayoutPanel vanillaGrid = (TableLayoutPanel)_panelVanillaOptions;
            int vRow = 0;
            AddSectionRow(vanillaGrid, "Modo Vanilla Oficial (Mojang)", ref vRow);
            AddPlatformNoteRow(vanillaGrid, "Servidor 100% puro da Mojang: Dupe de TNT, quebra de Bedrock e toda redstone funcionam nativamente sem paper-global.yml.", ref vRow);
            AddPlatformNoteRow(vanillaGrid, "Para personalizar sem mods, adicione datapacks (.zip ou pasta) em dados_mine/world/datapacks.", ref vRow);

            _platformSectionHost.Controls.Add(_panelPaperOptions);
            _platformSectionHost.Controls.Add(_panelFabricOptions);
            _platformSectionHost.Controls.Add(_panelForgeOptions);
            _platformSectionHost.Controls.Add(_panelVanillaOptions);

            formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 118f));
            formGrid.Controls.Add(_platformSectionHost, 0, row);
            formGrid.SetColumnSpan(_platformSectionHost, 4);
            row++;

            scrollHost.Controls.Add(formGrid);
            outer.Controls.Add(Theme.CreateCardHeader("Configurações do Servidor", "Edite pasta do servidor, presets de desempenho, Docker e server.properties", cfgHeaderBtns), 0, 0);
            outer.Controls.Add(scrollHost, 0, 1);
            card.Controls.Add(outer);
            return card;
        }

        private static void AddSectionRow(TableLayoutPanel grid, string title, ref int row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            Label lbl = Theme.CreateLabel(title, Theme.FontBold, Theme.Emerald);
            lbl.Margin = new Padding(0, 10, 0, 4);
            grid.Controls.Add(lbl, 0, row);
            grid.SetColumnSpan(lbl, 4);
            row++;
        }

        private static void AddFullWidthField(TableLayoutPanel grid, string label, Control ctrl, ref int row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            Label lbl = Theme.CreateLabel(label, Theme.FontBase, Theme.TextMuted);
            lbl.Anchor = AnchorStyles.Left;
            if (ctrl is TextBox || ctrl is ComboBox || ctrl is NumericUpDown)
            {
                ctrl.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                ctrl.Margin = new Padding(0);
            }
            else if (ctrl is CheckBox)
            {
                ctrl.Anchor = AnchorStyles.Left;
                ctrl.Margin = new Padding(0);
            }
            else
            {
                ctrl.Dock = DockStyle.Fill;
                ctrl.Margin = new Padding(0, 4, 0, 4);
            }

            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(ctrl, 1, row);
            grid.SetColumnSpan(ctrl, 3);
            row++;
        }

        private static void AddTwoFields(TableLayoutPanel grid, string l1, Control c1, string l2, Control c2, ref int row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            Label lbl1 = Theme.CreateLabel(l1, Theme.FontBase, Theme.TextMuted);
            lbl1.Anchor = AnchorStyles.Left;
            if (c1 is TextBox || c1 is ComboBox || c1 is NumericUpDown)
            {
                c1.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                c1.Margin = new Padding(0, 0, 16, 0);
            }
            else
            {
                c1.Dock = DockStyle.Fill;
                c1.Margin = new Padding(0, 0, 16, 0);
            }

            Label lbl2 = Theme.CreateLabel(l2, Theme.FontBase, Theme.TextMuted);
            lbl2.Anchor = AnchorStyles.Left;
            if (c2 is TextBox || c2 is ComboBox || c2 is NumericUpDown)
            {
                c2.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                c2.Margin = new Padding(0);
            }
            else
            {
                c2.Dock = DockStyle.Fill;
                c2.Margin = new Padding(0);
            }

            grid.Controls.Add(lbl1, 0, row);
            grid.Controls.Add(c1, 1, row);
            grid.Controls.Add(lbl2, 2, row);
            grid.Controls.Add(c2, 3, row);
            row++;
        }

        private static NumericUpDown CreateNumeric(int min, int max, int val)
        {
            return Theme.CreateNumericUpDown(min, max, val);
        }

        private void CopyPlayitAddressToClipboard(Button feedbackButton)
        {
            string addr = !string.IsNullOrEmpty(_currentPlayitAddress)
                ? _currentPlayitAddress
                : ServerConfig.DefaultPlayitAddress;
            try
            {
                Clipboard.SetText(addr);
                AppendDashLog("IP Playit.gg copiado: " + addr, "success");
                if (feedbackButton != null)
                {
                    string originalText = feedbackButton.Text;
                    if (originalText != "✓ Copiado!")
                    {
                        feedbackButton.Text = "✓ Copiado!";
                        System.Windows.Forms.Timer resetTimer = new System.Windows.Forms.Timer();
                        resetTimer.Interval = 1800;
                        resetTimer.Tick += delegate
                        {
                            resetTimer.Stop();
                            resetTimer.Dispose();
                            if (!this.IsDisposed && feedbackButton != null && !feedbackButton.IsDisposed)
                            {
                                if (feedbackButton == _btnCopyPlayitIp)
                                {
                                    feedbackButton.Text = "Copiar IP";
                                }
                                else
                                {
                                    ApplyStatusToUi();
                                }
                            }
                        };
                        resetTimer.Start();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível copiar o IP: " + ex.Message, "Copiar IP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PlaySaveCompletedSound()
        {
            if (!_soundEnabled) return;
            try
            {
                string[] candidates = new string[]
                {
                    @"C:\Windows\Media\tada.wav",
                    @"C:\Windows\Media\notify.wav",
                    @"C:\Windows\Media\Windows Notify System Generic.wav"
                };
                foreach (string wav in candidates)
                {
                    if (File.Exists(wav))
                    {
                        new SoundPlayer(wav).Play();
                        return;
                    }
                }
                SystemSounds.Exclamation.Play();
            }
            catch
            {
            }
        }

        private void TriggerAutoShutdownIfRequested()
        {
            if (_chkShutdownAfterSave == null || !_chkShutdownAfterSave.Checked)
            {
                return;
            }
            _chkShutdownAfterSave.Checked = false;
            RestoreFromTray();
            using (ShutdownCountdownForm dlg = new ShutdownCountdownForm(15))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    AppendDashLog("Desligando o computador automaticamente conforme solicitado...", "warn");
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo("shutdown", "/s /t 0");
                        psi.CreateNoWindow = true;
                        psi.UseShellExecute = false;
                        Process.Start(psi);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao iniciar o desligamento do Windows: " + ex.Message, "Desligamento Automático", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    _allowExit = true;
                    this.Close();
                }
                else
                {
                    AppendDashLog("Desligamento automático do PC cancelado pelo usuário.", "info");
                }
            }
        }

        private async Task RunStopAndSaveWorkflowAsync()
        {
            bool ok = await RunWorkflowWithHandling(_engine.StopAndSaveServerAsync());
            if (ok)
            {
                PlaySaveCompletedSound();
                TriggerAutoShutdownIfRequested();
            }
        }

        private async Task RunEmergencySaveWorkflowAsync()
        {
            bool ok = await RunWorkflowWithHandling(_engine.EmergencySaveAsync());
            if (ok)
            {
                PlaySaveCompletedSound();
                TriggerAutoShutdownIfRequested();
            }
        }

        private void Engine_OnLog(string msg, string level)
        {
            AppendDashLog(msg, level);
        }

        private void Engine_OnProgress(int current, int total, string title)
        {
            Action update = delegate
            {
                _lblWorkflowStep.Text = string.Format("Etapa {0}/{1}: {2}", current, total, title);
                _workflowProgress.Value = Math.Min(100, (int)Math.Round((current * 100.0) / total));
            };
            if (this.InvokeRequired) this.BeginInvoke(update);
            else update();
        }

        private void AppendDashLog(string text, string level)
        {
            Action append = delegate
            {
                Color color = Color.FromArgb(203, 213, 225);
                if (level == "success") color = Theme.Emerald;
                else if (level == "step") color = Theme.Cyan;
                else if (level == "warn") color = Color.FromArgb(251, 191, 36);
                else if (level == "error") color = Color.FromArgb(251, 113, 133);

                _rtbDashLog.SelectionStart = _rtbDashLog.TextLength;
                _rtbDashLog.SelectionLength = 0;
                _rtbDashLog.SelectionColor = color;
                _rtbDashLog.AppendText(string.Format("[{0}] {1}{2}", DateTime.Now.ToString("HH:mm:ss"), text, Environment.NewLine));
                _rtbDashLog.ScrollToCaret();
            };
            if (this.InvokeRequired) this.BeginInvoke(append);
            else append();
        }

        private async Task RunStartWorkflowAsync()
        {
            Func<CloudStatusInfo, MapConflictResolution> prompt = delegate(CloudStatusInfo cloudInfo)
            {
                MapConflictResolution choice = MapConflictResolution.Cancel;
                this.Invoke((MethodInvoker)delegate
                {
                    using (ConflictForm modal = new ConflictForm(cloudInfo))
                    {
                        modal.ShowDialog(this);
                        choice = modal.Resolution;
                    }
                });
                return choice;
            };

            await RunWorkflowWithHandling(_engine.StartServerAsync(prompt, false));
        }

        private async Task<bool> RunWorkflowWithHandling(Task workflowTask)
        {
            bool succeeded = false;
            UpdateButtonsForBusyState(true);
            try
            {
                await workflowTask;
                _workflowProgress.Value = 100;
                succeeded = true;
            }
            catch (Exception ex)
            {
                AppendDashLog("[ERRO FATAL] " + ex.Message, "error");
                MessageBox.Show(ex.Message, "MineSync Pro — Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UpdateButtonsForBusyState(false);
            }
            await RefreshAllAsync(true);
            return succeeded;
        }

        private void UpdateButtonsForBusyState(bool busy)
        {
            _btnStart.Enabled = !busy && !_lastDocker.McRunning;
            _btnRestart.Enabled = !busy && _lastDocker.McRunning;
            _btnStop.Enabled = !busy && _lastDocker.McRunning;
            _btnEmergency.Enabled = !busy;
            _btnKill.Enabled = !busy && (_lastDocker.McRunning || _lastDocker.PlayitRunning);

            if (_trayMenuStart != null) _trayMenuStart.Enabled = _btnStart.Enabled;
            if (_trayMenuRestart != null) _trayMenuRestart.Enabled = _btnRestart.Enabled;
            if (_trayMenuStop != null) _trayMenuStop.Enabled = _btnStop.Enabled;
        }

        private async Task RefreshAllAsync(bool includeCloud)
        {
            if (_isRefreshingStatus) return;
            _isRefreshingStatus = true;

            try
            {
                _lastDocker = await _engine.GetDockerStatusAsync();
                if (includeCloud)
                {
                    _lastCloud = await _engine.GetCloudStatusAsync();
                }

                ApplyStatusToUi();

                if (_activeTab == "console")
                {
                    await RefreshLogsTabAsync();
                }
                if (_activeTab == "history" && includeCloud)
                {
                    await RefreshHistoryTabAsync(true);
                }
            }
            catch
            {
            }
            finally
            {
                _isRefreshingStatus = false;
            }
        }

        private void ApplyStatusToUi()
        {
            if (_engine.IsBusy)
            {
                _statusDot.BackColor = Theme.Cyan;
                _lblHeaderStatus.Text = "Operação em andamento...";
                _lblHeaderSub.Text = _lblWorkflowStep.Text;
            }
            else if (_lastDocker.McRunning && _lastDocker.McReady)
            {
                _statusDot.BackColor = Theme.Emerald;
                _lblHeaderStatus.Text = "SERVIDOR PRONTO PARA JOGAR!";
                _lblHeaderSub.Text = _lastDocker.McStatusText;

                if (!_alreadyPlayedReadySound)
                {
                    _alreadyPlayedReadySound = true;
                    if (_soundEnabled)
                    {
                        try
                        {
                            string wav = @"C:\Windows\Media\chimes.wav";
                            if (File.Exists(wav)) new SoundPlayer(wav).Play();
                            else SystemSounds.Asterisk.Play();
                        }
                        catch { }
                    }
                }
            }
            else if (_lastDocker.McRunning)
            {
                _statusDot.BackColor = Theme.Amber;
                _lblHeaderStatus.Text = "GERANDO MUNDO E CARREGANDO...";
                _lblHeaderSub.Text = _lastDocker.McStatusText;
                _alreadyPlayedReadySound = false;
            }
            else if (!_lastDocker.DockerRunning)
            {
                _statusDot.BackColor = Theme.Amber;
                _lblHeaderStatus.Text = "DOCKER FECHADO — Pronto para iniciar";
                _lblHeaderSub.Text = "O Docker Desktop será aberto automaticamente ao iniciar";
                _alreadyPlayedReadySound = false;
            }
            else
            {
                _statusDot.BackColor = Theme.Rose;
                _lblHeaderStatus.Text = "SERVIDOR OFFLINE";
                _lblHeaderSub.Text = "Containers encerrados com segurança";
                _alreadyPlayedReadySound = false;
            }

            _lblDockerSide.Text = _lastDocker.DockerRunning ? "Docker: Ativo" : "Docker: Fechado";
            _lblDockerSide.ForeColor = _lastDocker.DockerRunning ? Theme.Emerald : Color.FromArgb(251, 191, 36);

            _lblDriveSide.Text = _lastCloud.Authenticated ? "Google Drive: Conectado" : "Google Drive: Desconectado";
            _lblDriveSide.ForeColor = _lastCloud.Authenticated ? Theme.Emerald : Theme.Rose;

            _currentPlayitAddress = !string.IsNullOrEmpty(_lastDocker.PlayitAddress)
                ? _lastDocker.PlayitAddress
                : ServerConfig.DefaultPlayitAddress;
            if (_txtDashPlayitIp != null && _txtDashPlayitIp.Text != _currentPlayitAddress)
            {
                _txtDashPlayitIp.Text = _currentPlayitAddress;
            }
            if (_lastDocker.PlayitRunning)
            {
                _btnPlayitPill.Text = "Playit: Online (Copiar)";
                _btnPlayitPill.ForeColor = Theme.Emerald;
            }
            else
            {
                _btnPlayitPill.Text = "Playit: Offline (Copiar)";
                _btnPlayitPill.ForeColor = Theme.Cyan;
            }

            _lblResourcesPill.Text = (_lastDocker.McRunning && !string.IsNullOrEmpty(_lastDocker.McCpu))
                ? string.Format("{0} | {1}", _lastDocker.McCpu, _lastDocker.McMemory)
                : "CPU/RAM: —";

            _lblLockPill.Text = _lastCloud.Locked
                ? (!string.IsNullOrEmpty(_lastCloud.LockHost) ? "Trava: " + _lastCloud.LockHost : "Trava: Em uso")
                : "Trava: Livre";

            UpdateButtonsForBusyState(_engine.IsBusy);

            _lblLocalDate.Text = _lastCloud.LocalTime.HasValue ? _lastCloud.LocalTime.Value.ToString("dd/MM/yyyy HH:mm") : "Sem save local";
            _lblCloudDate.Text = _lastCloud.CloudTime.HasValue ? _lastCloud.CloudTime.Value.ToString("dd/MM/yyyy HH:mm") : "Sem save na nuvem";

            if (_lastCloud.Locked)
            {
                _lblLockOwner.Text = !string.IsNullOrEmpty(_lastCloud.LockHost)
                    ? string.Format("{0} ({1})", _lastCloud.LockHost, _lastCloud.LockUser)
                    : "Trancado";
                _lblLockOwner.ForeColor = Color.FromArgb(251, 191, 36);
            }
            else
            {
                _lblLockOwner.Text = "Livre (sem trava)";
                _lblLockOwner.ForeColor = Theme.Emerald;
            }

            _lblDriveAuth.Text = _lastCloud.Authenticated ? string.Format("Autenticado ({0}:)", _lastCloud.Remote) : "Token expirado / Erro";
            _lblDriveAuth.ForeColor = _lastCloud.Authenticated ? Theme.Emerald : Theme.Rose;

            if (_lastCloud.QuotaTotal > 0)
            {
                _lblQuotaText.Text = string.Format("{0} / {1} ({2}%)", _lastCloud.QuotaUsedText, _lastCloud.QuotaTotalText, _lastCloud.QuotaPercent);
                _quotaBar.Value = _lastCloud.QuotaPercent;
            }
            else
            {
                _lblQuotaText.Text = _lastCloud.Authenticated ? "Disponível" : "Indisponível";
                _quotaBar.Value = 0;
            }
        }

        private static string StripCommandNamespace(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            string lower = token.Trim().ToLowerInvariant();
            int colon = lower.LastIndexOf(':');
            if (colon >= 0 && colon + 1 < lower.Length)
            {
                return lower.Substring(colon + 1);
            }
            return lower;
        }

        private static bool IsProtectedVerb(string verb)
        {
            return verb == "op" || verb == "tp" || verb == "teleport" || verb == "gamemode" || verb == "time";
        }

        private static bool IsProtectedCommand(string normalizedCmd)
        {
            if (string.IsNullOrWhiteSpace(normalizedCmd)) return false;
            string[] parts = normalizedCmd.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;

            string verb = StripCommandNamespace(parts[0]);
            if (IsProtectedVerb(verb))
            {
                return true;
            }

            if (verb == "execute")
            {
                for (int i = 1; i < parts.Length - 1; i++)
                {
                    if (string.Equals(parts[i], "run", StringComparison.OrdinalIgnoreCase))
                    {
                        string subVerb = StripCommandNamespace(parts[i + 1]);
                        if (IsProtectedVerb(subVerb))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool VerifyPasswordHash(string candidate)
        {
            if (string.IsNullOrEmpty(candidate)) return false;
            try
            {
                byte[] salt = Convert.FromBase64String(ProtectedCommandSaltB64);
                byte[] expected = Convert.FromBase64String(ProtectedCommandHashB64);
                byte[] actual;
                using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(candidate, salt, ProtectedCommandIterations))
                {
                    actual = pbkdf2.GetBytes(expected.Length);
                }
                int diff = expected.Length ^ actual.Length;
                for (int i = 0; i < expected.Length && i < actual.Length; i++)
                {
                    diff |= expected[i] ^ actual[i];
                }
                return diff == 0;
            }
            catch
            {
                return false;
            }
        }

        private bool VerifyProtectedCommandPassword(string displayCommand)
        {
            using (PasswordPromptForm dlg = new PasswordPromptForm(displayCommand, VerifyPasswordHash))
            {
                return dlg.ShowDialog(this) == DialogResult.OK;
            }
        }

        private async Task ExecuteRconFromUiAsync(string rawInput)
        {
            string cmd = (rawInput ?? "").Trim();
            if (string.IsNullOrEmpty(cmd)) return;

            _rconHistory.Insert(0, cmd);
            if (_rconHistory.Count > 30) _rconHistory.RemoveAt(30);
            _rconHistoryIdx = -1;

            string normalized = cmd;
            while (normalized.StartsWith("/"))
            {
                normalized = normalized.Substring(1).TrimStart();
            }
            if (string.IsNullOrEmpty(normalized)) return;

            bool isProtected = IsProtectedCommand(normalized);
            if (isProtected)
            {
                if (!VerifyProtectedCommandPassword("/" + normalized))
                {
                    AppendDashLog(string.Format("> /{0} [BLOQUEADO] Senha incorreta ou cancelada.", normalized), "warn");
                    var _logBlk = _engine.AppendCloudSessionLogAsync("COMANDO BLOQUEADO", "/" + normalized + " (senha incorreta/cancelada)");
                    return;
                }
            }

            bool serverRunning = _lastDocker.McRunning;
            try
            {
                if (!serverRunning)
                {
                    string offlineResult = await TryRunOfflineCommandAsync(normalized);
                    if (offlineResult != null)
                    {
                        AppendDashLog(string.Format("> /{0} => {1}", normalized, offlineResult), "success");
                        if (isProtected)
                        {
                            var _logOff = _engine.AppendCloudSessionLogAsync("COMANDO PROTEGIDO", "/" + normalized + " (offline)");
                        }
                        return;
                    }
                    throw new InvalidOperationException("O servidor Minecraft está offline. Ligue o servidor para enviar comandos ao vivo (comandos offline suportados: /op, /deop, /whitelist add, /whitelist remove).");
                }

                string res = await RconClient.SendCommandAsync(_config, normalized, 4500);
                string output = string.IsNullOrWhiteSpace(res) ? "(Comando executado com sucesso)" : res;
                AppendDashLog(string.Format("> /{0} => {1}", normalized, output), "success");
                if (isProtected)
                {
                    var _logOn = _engine.AppendCloudSessionLogAsync("COMANDO PROTEGIDO", "/" + normalized);
                }
                if (_activeTab == "console") await RefreshLogsTabAsync();
            }
            catch (Exception ex)
            {
                AppendDashLog(string.Format("> /{0} [ERRO] {1}", normalized, ex.Message), "error");
                MessageBox.Show(ex.Message, "Comando do Servidor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async Task<string> TryRunOfflineCommandAsync(string normalizedCmd)
        {
            string[] parts = normalizedCmd.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return null;

            string verb = parts[0].ToLowerInvariant();
            string action = null;
            string targetNick = null;

            if ((verb == "op" || verb == "deop") && parts.Length == 2)
            {
                action = verb;
                targetNick = parts[1];
            }
            else if (verb == "whitelist" && parts.Length >= 3)
            {
                string sub = parts[1].ToLowerInvariant();
                if (sub == "add") action = "whitelist_add";
                else if (sub == "remove") action = "whitelist_remove";
                targetNick = parts[2];
            }

            if (action == null || string.IsNullOrWhiteSpace(targetNick)) return null;

            List<PlayerInfo> known = await _playerBackupService.GetPlayersAsync(false);
            PlayerInfo match = known.Find(delegate(PlayerInfo p)
            {
                return string.Equals(p.Name, targetNick, StringComparison.OrdinalIgnoreCase);
            });

            if (match == null)
            {
                throw new InvalidOperationException(string.Format(
                    "Jogador '{0}' ainda não está em usercache.json. Ligue o servidor para executar '/{1}' online.",
                    targetNick,
                    normalizedCmd
                ));
            }

            return await _playerBackupService.PerformPlayerActionAsync(action, match, null, false);
        }

        private async Task RefreshLogsTabAsync()
        {
            string raw;
            if (_cbLogSource.SelectedIndex == 2)
            {
                raw = await _engine.FetchCloudSessionHistoryTextAsync();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    raw = "Nenhum registro de abertura ou fechamento do servidor no Google Drive ainda.";
                }
            }
            else
            {
                string source = _cbLogSource.SelectedIndex == 1 ? "playit" : "minecraft";
                raw = await _engine.GetContainerLogsAsync(source, 200);
            }
            string filter = _txtLogFilter.Text.Trim();

            if (!string.IsNullOrEmpty(filter))
            {
                List<string> filtered = new List<string>();
                foreach (string line in raw.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None))
                {
                    if (line.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        filtered.Add(line);
                    }
                }
                raw = string.Join(Environment.NewLine, filtered.ToArray());
            }

            _rtbFullLog.Text = raw;
            if (_chkAutoScroll.Checked)
            {
                _rtbFullLog.SelectionStart = _rtbFullLog.TextLength;
                _rtbFullLog.ScrollToCaret();
            }
        }

        private async Task RefreshPlayersTabAsync()
        {
            bool serverRunning = _lastDocker.McRunning;
            _cachedPlayers = await _playerBackupService.GetPlayersAsync(serverRunning);

            int onlineCount = 0;
            foreach (PlayerInfo p in _cachedPlayers)
            {
                if (p.Online) onlineCount++;
            }

            _lblPlayersSummary.Text = serverRunning
                ? string.Format("{0} online agora • {1} jogadores registrados no mundo", onlineCount, _cachedPlayers.Count)
                : string.Format("Servidor offline • {0} jogadores registrados no mundo", _cachedPlayers.Count);

            _gridPlayers.Rows.Clear();
            foreach (PlayerInfo p in _cachedPlayers)
            {
                _gridPlayers.Rows.Add(
                    p.Name,
                    p.Online ? "Online" : "Offline",
                    p.IsOp ? ("OP Lv." + p.OpLevel) : "Não",
                    p.Whitelisted ? "Sim" : "Não",
                    p.PlayTimeFormatted,
                    p.MobKills.ToString("N0"),
                    p.Deaths.ToString("N0"),
                    p.BlocksMined.ToString("N0"),
                    p.DistanceKm + " km"
                );
            }

            // Populate FezzyCraft-style Awards Hall of Fame
            List<WorldAward> awards = PlayerAndBackupService.ComputeWorldAwards(_cachedPlayers);
            for (int i = 0; i < _awardCards.Count && i < awards.Count; i++)
            {
                AwardCardPanel card = _awardCards[i];
                WorldAward aw = awards[i];
                card.AwardTitle = aw.Title;
                card.WinnerName = aw.WinnerName;
                card.StatPrefix = aw.StatPrefix;
                card.StatValue = aw.StatValue;
                card.AvatarImage = MinecraftAvatarCache.GetCachedOrDefault(aw.WinnerName);
                card.Invalidate();

                if (!string.IsNullOrWhiteSpace(aw.WinnerName))
                {
                    AwardCardPanel targetCard = card;
                    string winnerNick = aw.WinnerName;
                    var _avTask = LoadAwardAvatarAsync(targetCard, winnerNick);
                }
            }
        }

        private async Task LoadAwardAvatarAsync(AwardCardPanel card, string nick)
        {
            Image img = await MinecraftAvatarCache.FetchAvatarAsync(nick);
            if (!this.IsDisposed && card != null && !card.IsDisposed && img != null && string.Equals(card.WinnerName, nick, StringComparison.OrdinalIgnoreCase))
            {
                card.AvatarImage = img;
                card.Invalidate();
            }
        }

        private PlayerInfo GetSelectedPlayer()
        {
            if (_gridPlayers.SelectedRows.Count == 0)
            {
                MessageBox.Show("Selecione um jogador na tabela primeiro.", "Jogadores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            int idx = _gridPlayers.SelectedRows[0].Index;
            if (idx < 0 || idx >= _cachedPlayers.Count) return null;
            return _cachedPlayers[idx];
        }

        private async Task RunPlayerActionAsync(string action, PlayerInfo player, string val)
        {
            try
            {
                bool isProtectedAction = (action == "op" || action == "gamemode");
                string protectedDesc = isProtectedAction
                    ? (action == "op" ? ("/op " + player.Name) : string.Format("/gamemode {0} {1}", val, player.Name))
                    : "";
                if (isProtectedAction)
                {
                    if (!VerifyProtectedCommandPassword(protectedDesc))
                    {
                        AppendDashLog(string.Format("Ação \"{0}\" bloqueada: senha não confirmada.", protectedDesc), "warn");
                        var _logBlk = _engine.AppendCloudSessionLogAsync("COMANDO BLOQUEADO", protectedDesc + " (aba Jogadores - senha cancelada)");
                        return;
                    }
                }
                bool serverRunning = _lastDocker.McRunning;
                string msg = await _playerBackupService.PerformPlayerActionAsync(action, player, val, serverRunning);
                AppendDashLog(msg, "success");
                if (isProtectedAction)
                {
                    var _logOk = _engine.AppendCloudSessionLogAsync("COMANDO PROTEGIDO", protectedDesc + " (aba Jogadores)");
                }
                MessageBox.Show(msg, "MineSync Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await RefreshPlayersTabAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Erro na Ação", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async Task RefreshBackupsTabAsync()
        {
            List<BackupEntry> local = _playerBackupService.ListLocalBackups();
            _gridLocalBackups.Rows.Clear();
            foreach (BackupEntry b in local)
            {
                int rowIdx = _gridLocalBackups.Rows.Add(b.FileName, b.SizeFormatted, b.ModifiedAt.ToString("dd/MM/yyyy HH:mm"));
                _gridLocalBackups.Rows[rowIdx].Tag = b;
            }

            List<BackupEntry> cloud = await _engine.ListCloudBackupsAsync();
            _gridCloudBackups.Rows.Clear();
            foreach (BackupEntry b in cloud)
            {
                _gridCloudBackups.Rows.Add(b.FileName, b.SizeFormatted, b.ModifiedAt.ToString("dd/MM/yyyy HH:mm"));
            }
        }

        private async Task CreateManualBackupAsync()
        {
            _btnCreateBackup.Enabled = false;
            _btnCreateBackup.Text = "Compactando...";
            try
            {
                BackupEntry b = await _playerBackupService.CreateLocalBackupAsync("Backup_Manual");
                AppendDashLog(string.Format("Backup criado: {0} ({1})", b.FileName, b.SizeFormatted), "success");
                await RefreshBackupsTabAsync();
                MessageBox.Show("Backup criado: " + b.FileName, "MineSync Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Erro no Backup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnCreateBackup.Enabled = true;
                _btnCreateBackup.Text = "Criar Backup Agora (.zip)";
            }
        }

        private async Task RestoreSelectedBackupAsync()
        {
            if (_gridLocalBackups.SelectedRows.Count == 0) return;
            BackupEntry entry = _gridLocalBackups.SelectedRows[0].Tag as BackupEntry;
            if (entry == null) return;

            DialogResult res = MessageBox.Show(
                string.Format("Deseja restaurar \"{0}\" para dados_mine/?\n\nO servidor deve estar desligado e arquivos atuais serão substituídos.", entry.FileName),
                "Restaurar Backup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );
            if (res != DialogResult.Yes) return;

            try
            {
                await _playerBackupService.RestoreLocalBackupAsync(entry.FullPath, _lastDocker.McRunning);
                MessageBox.Show("Backup restaurado com sucesso!", "MineSync Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Erro ao Restaurar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async Task DeleteSelectedBackupAsync()
        {
            if (_gridLocalBackups.SelectedRows.Count == 0) return;
            BackupEntry entry = _gridLocalBackups.SelectedRows[0].Tag as BackupEntry;
            if (entry == null) return;

            DialogResult res = MessageBox.Show(
                string.Format("Excluir permanentemente o arquivo \"{0}\"?", entry.FileName),
                "Excluir Backup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (res != DialogResult.Yes) return;

            _playerBackupService.DeleteLocalBackup(entry.FullPath);
            await RefreshBackupsTabAsync();
        }

        private void BrowseAndSetBackupsDir()
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Selecione a pasta para salvar os backups locais (.zip)";
                fbd.SelectedPath = _config.BackupsDir;
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    _config.SetBackupPreferences(fbd.SelectedPath, _config.LocalBackupEnabled);
                    SyncBackupControlsFromConfig();
                    var _t = RefreshBackupsTabAsync();
                }
            }
        }

        private void SyncBackupControlsFromConfig()
        {
            _syncingBackupControls = true;
            try
            {
                if (_chkLocalBackupEnabled != null)
                {
                    _chkLocalBackupEnabled.Checked = _config.LocalBackupEnabled;
                    _chkLocalBackupEnabled.ForeColor = _config.LocalBackupEnabled ? Theme.Emerald : Theme.TextMuted;
                }
                if (_chkLocalBackupConfig != null)
                {
                    _chkLocalBackupConfig.Checked = _config.LocalBackupEnabled;
                }
                if (_txtBackupsDirConfig != null)
                {
                    _txtBackupsDirConfig.Text = _config.BackupsDir;
                }
                if (_lblLocalBackupsDirInfo != null)
                {
                    _lblLocalBackupsDirInfo.Text = string.Format(
                        "Pasta: {0} • {1}",
                        _config.BackupsDir,
                        _config.LocalBackupEnabled ? "Backup local ATIVADO" : "Backup local DESATIVADO (apenas Drive)"
                    );
                }
            }
            finally
            {
                _syncingBackupControls = false;
            }
        }

        private void LoadConfigFields()
        {
            _isLoadingConfigFields = true;
            try
            {
                _txtWorkspacePath.Text = _config.WorkspaceDir;
                SyncBackupControlsFromConfig();
                DockerSettings docker = _config.ReadDockerConfig();
                SelectOrAddCombo(_cbMemory, docker.Memory);
                string lockedType = _config.DetectLockedWorldServerType();
                string effectiveType = (lockedType == "PAPER" || lockedType == "FABRIC" || lockedType == "FORGE")
                    ? lockedType
                    : docker.Type;
                SelectOrAddCombo(_cbServerType, effectiveType);
                _selectedServerVersion = string.IsNullOrWhiteSpace(docker.Version) ? "latest" : docker.Version.Trim();
                _selectedPaperChannel = string.IsNullOrWhiteSpace(docker.PaperChannel) ? "default" : docker.PaperChannel.Trim().ToLowerInvariant();
                UpdateVersionDisplayLabels();
                SelectOrAddCombo(_cbOnlineMode, docker.OnlineMode.ToUpperInvariant());
                SelectOrAddCombo(_cbJavaImage, string.IsNullOrWhiteSpace(docker.JavaImageTag) ? "latest" : docker.JavaImageTag.Trim());
                _txtFabricLoader.Text = (string.IsNullOrWhiteSpace(docker.FabricLoaderVersion) || string.Equals(docker.FabricLoaderVersion, "auto", StringComparison.OrdinalIgnoreCase))
                    ? ""
                    : docker.FabricLoaderVersion.Trim();
                _txtForgeVersion.Text = (string.IsNullOrWhiteSpace(docker.ForgeVersion) || string.Equals(docker.ForgeVersion, "auto", StringComparison.OrdinalIgnoreCase))
                    ? ""
                    : docker.ForgeVersion.Trim();

                Dictionary<string, string> props = _config.ReadServerProperties();
                _txtMotd.Text = GetProp(props, "motd", "A Minecraft Server");
                SelectOrAddCombo(_cbDifficulty, GetProp(props, "difficulty", "normal"));
                SelectOrAddCombo(_cbGamemode, GetProp(props, "gamemode", "survival"));
                SetNumeric(_numMaxPlayers, GetProp(props, "max-players", "20"));
                SetNumeric(_numViewDist, GetProp(props, "view-distance", "10"));
                SetNumeric(_numSimDist, GetProp(props, "simulation-distance", "10"));
                SetNumeric(_numSpawnProt, GetProp(props, "spawn-protection", "16"));
                SelectOrAddCombo(_cbAllowFlight, GetProp(props, "allow-flight", "false"));
                SelectOrAddCombo(_cbWhitelist, GetProp(props, "white-list", "false"));
                SelectOrAddCombo(_cbHardcore, GetProp(props, "hardcore", "false"));
                SetNumeric(_numRconPort, GetProp(props, "rcon.port", "25575"));

                PaperExploitSettings paper = _config.ReadPaperExploitSettings();
                SelectOrAddCombo(_cbTntDupe, paper.AllowTntDupe ? "Ativado" : "Desativado");
                SelectOrAddCombo(_cbBedrockBreak, paper.AllowBedrockBreak ? "Ativado" : "Desativado");

                UpdatePlatformSpecificUi(effectiveType);
            }
            catch (Exception ex)
            {
                AppendDashLog("Aviso ao ler configurações: " + ex.Message, "warn");
            }
            finally
            {
                _isLoadingConfigFields = false;
            }
        }

        private void ApplyPresetToConfigFields(PerformancePreset preset)
        {
            if (preset == null) return;
            _isLoadingConfigFields = true;
            string currentSelected = Convert.ToString(_cbServerType.SelectedItem);
            string effectiveType = string.IsNullOrWhiteSpace(currentSelected) ? preset.ServerType : currentSelected.Trim().ToUpperInvariant();
            string effectiveMemory = preset.Memory;
            if (effectiveType == "FORGE" || effectiveType == "FABRIC")
            {
                if (preset.Id == "low") effectiveMemory = "4G";
                else if (preset.Id == "medium") effectiveMemory = "6G";
                else if (preset.Id == "high") effectiveMemory = "10G";
            }

            try
            {
                SelectOrAddCombo(_cbMemory, effectiveMemory);
                if (!string.IsNullOrEmpty(_config.ValidateServerTypeChange(effectiveType)))
                {
                    effectiveType = _config.DetectLockedWorldServerType();
                }
                SelectOrAddCombo(_cbServerType, effectiveType);
                _numMaxPlayers.Value = Math.Max(_numMaxPlayers.Minimum, Math.Min(_numMaxPlayers.Maximum, preset.MaxPlayers));
                _numViewDist.Value = Math.Max(_numViewDist.Minimum, Math.Min(_numViewDist.Maximum, preset.ViewDistance));
                _numSimDist.Value = Math.Max(_numSimDist.Minimum, Math.Min(_numSimDist.Maximum, preset.SimulationDistance));
            }
            finally
            {
                _isLoadingConfigFields = false;
            }
            UpdatePlatformSpecificUi(effectiveType);

            string extraNote = (effectiveType == "FORGE" || effectiveType == "FABRIC")
                ? "\n(RAM ajustada automaticamente para suportar mods no " + effectiveType + ")"
                : "";
            AppendDashLog(string.Format("Preset '{0}' preenchido ({1} RAM, {2}, View {3}, Sim {4}). Clique em 'Salvar Configurações' para aplicar.", preset.Name, effectiveMemory, effectiveType, preset.ViewDistance, preset.SimulationDistance), "info");
            MessageBox.Show(
                string.Format("Preset \"{0}\" preenchido!\n\n{1}\n• Memória RAM: {2}\n• Tipo: {3}\n• Máx. Jogadores: {4}\n• View Distance: {5}\n• Simulation Distance: {6}{7}\n\nClique em \"Salvar Configurações\" no topo para gravar.", preset.Name, preset.Recommendation, effectiveMemory, effectiveType, preset.MaxPlayers, preset.ViewDistance, preset.SimulationDistance, extraNote),
                "Preset Aplicado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        private async Task ResetConfigToDefaultsAsync()
        {
            DialogResult res = MessageBox.Show(
                "Deseja restaurar os Recursos Docker (4G RAM, latest, Online Mode TRUE), Mecânicas do Paper (Desativado) e todas as Propriedades do Mundo para o padrão?\n\nO tipo do mapa (se já estiver em Paper/Fabric/Forge), sua pasta de backups e a senha RCON serão preservados.",
                "Restaurar Padrão",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (res != DialogResult.Yes) return;

            _btnResetCfg.Enabled = false;
            _btnSaveCfg.Enabled = false;
            _btnResetCfg.Text = "Restaurando...";
            try
            {
                _config.ResetToDefaults();
                LoadConfigFields();
                AppendDashLog("Configurações de Docker, mundo e Paper restauradas para o padrão.", "warn");
                bool syncedCloud = await _engine.SyncConfigFilesToCloudAsync();
                await _engine.AppendCloudSessionLogAsync("CONFIGURAÇÃO RESTAURADA", "Docker, server.properties e Paper restaurados para o padrão");
                string msg = syncedCloud
                    ? "Configurações restauradas e sincronizadas no Google Drive! Se o servidor estiver ligado, reinicie para aplicar."
                    : "Configurações restauradas localmente (não foi possível enviar ao Google Drive agora).";
                MessageBox.Show(msg, "MineSync Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao restaurar configurações padrão: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnResetCfg.Text = "Restaurar Padrão";
                _btnResetCfg.Enabled = true;
                _btnSaveCfg.Enabled = true;
            }
        }

        private async Task SaveConfigFieldsAsync()
        {
            _btnSaveCfg.Enabled = false;
            _btnResetCfg.Enabled = false;
            _btnSaveCfg.Text = "Salvando...";
            try
            {
                string selectedType = Convert.ToString(_cbServerType.SelectedItem);
                string blockMsg = _config.ValidateServerTypeChange(selectedType);
                if (!string.IsNullOrEmpty(blockMsg))
                {
                    MessageBox.Show(blockMsg, "Tipo de Servidor Travado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    LoadConfigFields();
                    return;
                }

                string detectedWorldType = _config.DetectLockedWorldServerType();
                if (detectedWorldType == "VANILLA" && !string.Equals(selectedType, "VANILLA", StringComparison.OrdinalIgnoreCase))
                {
                    DialogResult confirm = MessageBox.Show(
                        string.Format("Atenção: você está mudando um mundo VANILLA para {0}.\n\nDepois que o servidor iniciar em {0}, o mapa será convertido e NÃO será mais possível voltar para Vanilla ou trocar para outro loader.\n\nDeseja continuar?", selectedType),
                        "Conversão de Tipo de Servidor",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning
                    );
                    if (confirm != DialogResult.Yes) return;
                }

                DockerSettings prevDocker = _config.ReadDockerConfig();
                Dictionary<string, string> prevProps = _config.ReadServerProperties();
                PaperExploitSettings prevPaper = _config.ReadPaperExploitSettings();

                _config.SetBackupPreferences(_txtBackupsDirConfig.Text, _chkLocalBackupConfig.Checked);
                SyncBackupControlsFromConfig();

                DockerSettings docker = new DockerSettings();
                docker.Memory = Convert.ToString(_cbMemory.SelectedItem);
                docker.Type = selectedType;
                docker.Version = string.IsNullOrWhiteSpace(_selectedServerVersion) ? "latest" : _selectedServerVersion.Trim();
                docker.PaperChannel = string.IsNullOrWhiteSpace(_selectedPaperChannel) ? "default" : _selectedPaperChannel.Trim();
                docker.FabricLoaderVersion = string.IsNullOrWhiteSpace(_txtFabricLoader.Text) ? "auto" : _txtFabricLoader.Text.Trim();
                docker.ForgeVersion = string.IsNullOrWhiteSpace(_txtForgeVersion.Text) ? "auto" : _txtForgeVersion.Text.Trim();
                docker.JavaImageTag = string.IsNullOrWhiteSpace(Convert.ToString(_cbJavaImage.SelectedItem)) ? "latest" : Convert.ToString(_cbJavaImage.SelectedItem);
                docker.OnlineMode = Convert.ToString(_cbOnlineMode.SelectedItem);
                _config.WriteDockerConfig(docker);

                Dictionary<string, string> props = new Dictionary<string, string>();
                props["motd"] = _txtMotd.Text;
                props["difficulty"] = Convert.ToString(_cbDifficulty.SelectedItem);
                props["gamemode"] = Convert.ToString(_cbGamemode.SelectedItem);
                props["max-players"] = _numMaxPlayers.Value.ToString();
                props["view-distance"] = _numViewDist.Value.ToString();
                props["simulation-distance"] = _numSimDist.Value.ToString();
                props["spawn-protection"] = _numSpawnProt.Value.ToString();
                props["allow-flight"] = Convert.ToString(_cbAllowFlight.SelectedItem);
                props["white-list"] = Convert.ToString(_cbWhitelist.SelectedItem);
                props["hardcore"] = Convert.ToString(_cbHardcore.SelectedItem);
                props["rcon.port"] = _numRconPort.Value.ToString();
                _config.WriteServerProperties(props);

                bool isPaper = string.Equals(selectedType, "PAPER", StringComparison.OrdinalIgnoreCase);
                bool allowTntDupe = string.Equals(Convert.ToString(_cbTntDupe.SelectedItem), "Ativado", StringComparison.OrdinalIgnoreCase);
                bool allowBedrockBreak = string.Equals(Convert.ToString(_cbBedrockBreak.SelectedItem), "Ativado", StringComparison.OrdinalIgnoreCase);
                if (isPaper)
                {
                    _config.WritePaperExploitSettings(allowTntDupe, allowBedrockBreak);
                }

                List<string> changes = new List<string>();
                if (!string.Equals(prevDocker.Memory, docker.Memory, StringComparison.OrdinalIgnoreCase)) changes.Add("RAM: " + prevDocker.Memory + " -> " + docker.Memory);
                if (!string.Equals(prevDocker.Type, docker.Type, StringComparison.OrdinalIgnoreCase)) changes.Add("Tipo: " + prevDocker.Type + " -> " + docker.Type);
                if (!string.Equals(prevDocker.Version, docker.Version, StringComparison.OrdinalIgnoreCase)) changes.Add("Versão: " + prevDocker.Version + " -> " + docker.Version);
                if (!string.Equals(prevDocker.JavaImageTag, docker.JavaImageTag, StringComparison.OrdinalIgnoreCase)) changes.Add("Java: " + prevDocker.JavaImageTag + " -> " + docker.JavaImageTag);
                if (string.Equals(selectedType, "FABRIC", StringComparison.OrdinalIgnoreCase) && !string.Equals(prevDocker.FabricLoaderVersion, docker.FabricLoaderVersion, StringComparison.OrdinalIgnoreCase))
                {
                    changes.Add("FabricLoader: " + prevDocker.FabricLoaderVersion + " -> " + docker.FabricLoaderVersion);
                }
                if (string.Equals(selectedType, "FORGE", StringComparison.OrdinalIgnoreCase) && !string.Equals(prevDocker.ForgeVersion, docker.ForgeVersion, StringComparison.OrdinalIgnoreCase))
                {
                    changes.Add("ForgeVersion: " + prevDocker.ForgeVersion + " -> " + docker.ForgeVersion);
                }
                if (!string.Equals(prevDocker.OnlineMode, docker.OnlineMode, StringComparison.OrdinalIgnoreCase)) changes.Add("OnlineMode: " + prevDocker.OnlineMode + " -> " + docker.OnlineMode);
                foreach (KeyValuePair<string, string> kv in props)
                {
                    string oldVal = GetProp(prevProps, kv.Key, "");
                    if (!string.Equals(oldVal, kv.Value ?? "", StringComparison.Ordinal))
                    {
                        changes.Add(kv.Key + ": " + (string.IsNullOrEmpty(oldVal) ? "(vazio)" : oldVal) + " -> " + (kv.Value ?? ""));
                    }
                }
                if (isPaper && prevPaper.AllowTntDupe != allowTntDupe) changes.Add("dupe-tnt: " + (prevPaper.AllowTntDupe ? "Ativado" : "Desativado") + " -> " + (allowTntDupe ? "Ativado" : "Desativado"));
                if (isPaper && prevPaper.AllowBedrockBreak != allowBedrockBreak) changes.Add("quebrar-bedrock: " + (prevPaper.AllowBedrockBreak ? "Ativado" : "Desativado") + " -> " + (allowBedrockBreak ? "Ativado" : "Desativado"));

                bool syncedCloud = await _engine.SyncConfigFilesToCloudAsync();
                if (changes.Count > 0)
                {
                    await _engine.AppendCloudSessionLogAsync("CONFIGURAÇÃO ALTERADA", string.Join(", ", changes.ToArray()));
                }

                string msg = syncedCloud
                    ? "Configurações salvas e sincronizadas no Google Drive! Se o servidor estiver ligado, reinicie para aplicar."
                    : "Configurações salvas localmente (Google Drive indisponível agora — reconecte antes de iniciar para não sobrescrever).";
                MessageBox.Show(msg, "MineSync Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar configurações: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnSaveCfg.Text = "Salvar Configurações";
                _btnSaveCfg.Enabled = true;
                _btnResetCfg.Enabled = true;
            }
        }

        private static TableLayoutPanel BuildPlatformSubGrid()
        {
            TableLayoutPanel sub = new TableLayoutPanel();
            sub.Dock = DockStyle.Fill;
            sub.Margin = new Padding(0);
            sub.ColumnCount = 4;
            sub.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185f));
            sub.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            sub.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185f));
            sub.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            return sub;
        }

        private static void AddPlatformNoteRow(TableLayoutPanel grid, string text, ref int row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
            Label lbl = Theme.CreateLabel(text, Theme.FontSmall, Theme.TextMuted);
            lbl.AutoSize = false;
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(lbl, 0, row);
            grid.SetColumnSpan(lbl, 4);
            row++;
        }

        private void UpdatePlatformSpecificUi(string serverType)
        {
            string t = (serverType ?? "PAPER").Trim().ToUpperInvariant();
            if (_panelPaperOptions != null) _panelPaperOptions.Visible = (t == "PAPER");
            if (_panelFabricOptions != null) _panelFabricOptions.Visible = (t == "FABRIC");
            if (_panelForgeOptions != null) _panelForgeOptions.Visible = (t == "FORGE");
            if (_panelVanillaOptions != null) _panelVanillaOptions.Visible = (t == "VANILLA");

            if (_lblPlatformFolderInfo != null && _btnOpenPlatformFolder != null)
            {
                if (t == "PAPER")
                {
                    int cnt = ServerConfig.CountJarFiles(_config.PluginsDir);
                    _lblPlatformFolderInfo.Text = string.Format("{0} plugin(s) (.jar)", cnt);
                    _btnOpenPlatformFolder.Text = "Abrir plugins/";
                }
                else if (t == "FABRIC" || t == "FORGE")
                {
                    int cnt = ServerConfig.CountJarFiles(_config.ModsDir);
                    _lblPlatformFolderInfo.Text = string.Format("{0} mod(s) (.jar)", cnt);
                    _btnOpenPlatformFolder.Text = "Abrir mods/";
                }
                else
                {
                    int cnt = ServerConfig.CountDatapacks(_config.DatapacksDir);
                    _lblPlatformFolderInfo.Text = string.Format("{0} datapack(s)", cnt);
                    _btnOpenPlatformFolder.Text = "Abrir datapacks/";
                }
            }
        }

        private void OpenCurrentPlatformFolder()
        {
            string t = Convert.ToString(_cbServerType != null ? _cbServerType.SelectedItem : "PAPER").Trim().ToUpperInvariant();
            string targetDir = _config.PluginsDir;
            if (t == "FABRIC" || t == "FORGE") targetDir = _config.ModsDir;
            else if (t == "VANILLA") targetDir = _config.DatapacksDir;

            try
            {
                Directory.CreateDirectory(targetDir);
                Process.Start("explorer.exe", targetDir);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível abrir a pasta: " + ex.Message, "Pasta de Extensões", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateVersionDisplayLabels()
        {
            bool isExp = string.Equals(_selectedPaperChannel, "experimental", StringComparison.OrdinalIgnoreCase);
            string display = isExp ? (_selectedServerVersion + " (Experimental)") : _selectedServerVersion;
            if (_txtServerVersion != null)
            {
                _txtServerVersion.Text = display;
            }
            if (_btnChangeVersionSide != null)
            {
                _btnChangeVersionSide.Text = isExp
                    ? string.Format("Versão: {0} (Exp)", _selectedServerVersion)
                    : string.Format("Versão: {0}", _selectedServerVersion);
                _btnChangeVersionSide.ForeColor = isExp ? Color.FromArgb(251, 191, 36) : Theme.Cyan;
            }
        }

        private async Task OpenVersionPickerAsync()
        {
            DockerSettings current = _config.ReadDockerConfig();
            string uiType = (_cbServerType != null && _cbServerType.SelectedItem != null)
                ? Convert.ToString(_cbServerType.SelectedItem)
                : current.Type;
            string serverType = string.IsNullOrWhiteSpace(uiType) ? "PAPER" : uiType.Trim().ToUpperInvariant();
            string currentVer = string.IsNullOrWhiteSpace(current.Version) ? "latest" : current.Version;
            string currentChan = string.IsNullOrWhiteSpace(current.PaperChannel) ? "default" : current.PaperChannel;

            using (VersionPickerForm picker = new VersionPickerForm(serverType, currentVer, currentChan))
            {
                if (picker.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string nextVer = picker.SelectedVersion;
                string nextChan = picker.SelectedChannel;
                string recommendedJava = ServerConfig.RecommendJavaTagForVersion(nextVer);

                // Warn on downgrade vs currently installed jar
                string installedVer = _config.DetectInstalledWorldVersion();
                if (!string.IsNullOrEmpty(installedVer) &&
                    !string.Equals(nextVer, "latest", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(nextVer, "SNAPSHOT", StringComparison.OrdinalIgnoreCase) &&
                    ServerConfig.CompareVersionStrings(nextVer, installedVer) < 0)
                {
                    DialogResult downConfirm = MessageBox.Show(
                        string.Format("ATENÇÃO — DOWNGRADE DETECTADO!\n\nSeu mapa atual está na versão {0} e você escolheu a versão {1}.\nVoltar para uma versão anterior no Minecraft pode corromper o mundo!\n\nDeseja realmente aplicar a versão {1}?", installedVer, nextVer),
                        "Aviso de Downgrade",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning
                    );
                    if (downConfirm != DialogResult.Yes) return;
                }

                if (string.Equals(nextChan, "experimental", StringComparison.OrdinalIgnoreCase))
                {
                    string autoPromoLine = serverType == "PAPER"
                        ? "\n• Assim que sair a release estável oficial de " + nextVer + ", o MineSync Pro promoverá o canal para Estável automaticamente."
                        : "";
                    DialogResult expConfirm = MessageBox.Show(
                        string.Format("Você escolheu {0} ({1} Experimental).{2}\n• Como é uma versão experimental/de testes, mantenha seu backup no Drive antes de iniciar.\n\nConfirmar mudança para {0}?", nextVer, serverType, autoPromoLine),
                        "Versão Experimental",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information
                    );
                    if (expConfirm != DialogResult.Yes) return;
                }

                string prevJava = current.JavaImageTag;
                current.Type = serverType;
                current.Version = nextVer;
                current.PaperChannel = nextChan;
                current.JavaImageTag = recommendedJava;
                _config.WriteDockerConfig(current);

                _selectedServerVersion = nextVer;
                _selectedPaperChannel = nextChan;
                UpdateVersionDisplayLabels();
                if (_cbJavaImage != null)
                {
                    SelectOrAddCombo(_cbJavaImage, recommendedJava);
                }

                string oldDesc = currentVer + (currentChan == "experimental" ? " (Experimental)" : " (Estável)");
                string newDesc = nextVer + (nextChan == "experimental" ? " (Experimental)" : " (Estável)");
                string javaNotice = !string.Equals(prevJava, recommendedJava, StringComparison.OrdinalIgnoreCase)
                    ? string.Format("\nImagem Java ajustada automaticamente para: {0}", recommendedJava)
                    : "";
                AppendDashLog(string.Format("Versão do servidor ({0}) alterada: {1} -> {2} (Java: {3})", serverType, oldDesc, newDesc, recommendedJava), "success");
                await _engine.AppendCloudSessionLogAsync("CONFIGURAÇÃO ALTERADA", string.Format("Versão ({0}): {1} -> {2} (Java: {3})", serverType, oldDesc, newDesc, recommendedJava));

                string tip = _lastDocker.McRunning
                    ? "Clique em '↻ Reiniciar' no Dashboard para aplicar a nova versão agora."
                    : "Na próxima vez que clicar em '▶ Iniciar', o servidor já subirá nessa versão.";
                MessageBox.Show("Versão atualizada para " + newDesc + "!" + javaNotice + "\n\n" + tip, "Versão do Minecraft", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string GetProp(Dictionary<string, string> props, string key, string fallback)
        {
            string val;
            return props.TryGetValue(key, out val) ? val : fallback;
        }

        private static void SelectOrAddCombo(ComboBox cb, string value)
        {
            int idx = cb.FindStringExact(value);
            if (idx >= 0) cb.SelectedIndex = idx;
            else if (!string.IsNullOrEmpty(value))
            {
                cb.Items.Add(value);
                cb.SelectedIndex = cb.Items.Count - 1;
            }
        }

        private static void SetNumeric(NumericUpDown num, string value)
        {
            int parsed;
            if (int.TryParse(value, out parsed))
            {
                num.Value = Math.Max(num.Minimum, Math.Min(num.Maximum, parsed));
            }
        }
    }
}
