using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MineSyncApp.Core;

namespace MineSyncApp.UI
{
    public class FirstRunWizardForm : Form
    {
        private readonly ServerConfig _config;
        private readonly ToolTip _toolTip;
        private readonly List<Button> _presetButtons = new List<Button>();

        private ComboBox _cbMemory;
        private ComboBox _cbServerType;
        private TextBox _txtMotd;
        private ComboBox _cbGamemode;
        private ComboBox _cbDifficulty;
        private NumericUpDown _numMaxPlayers;
        private NumericUpDown _numViewDist;
        private NumericUpDown _numSimDist;
        private TextBox _txtBackupDir;
        private CheckBox _chkLocalBackup;

        public FirstRunWizardForm(ServerConfig config)
        {
            _config = config;
            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 12000;
            _toolTip.InitialDelay = 200;
            _toolTip.ReshowDelay = 100;
            _toolTip.ShowAlways = true;

            this.Text = "Bem-vindo ao MineSync Pro — Configuração Inicial";
            this.Size = new Size(780, 650);
            this.MinimumSize = new Size(740, 620);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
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
            }
            catch
            {
            }

            Theme.ApplyDarkTitleBar(this);
            BuildUi();
            LoadCurrentValues();
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62f));

            // Header (Grass + Dirt Banner)
            MinecraftSurfacePanel header = new MinecraftSurfacePanel(MinecraftTextures.GrassDirtBanner, true);
            header.Dock = DockStyle.Fill;
            header.Padding = new Padding(20, 14, 20, 12);

            ShadowLabel lblTitle = new ShadowLabel();
            lblTitle.Text = "Configuração Inicial do Servidor";
            lblTitle.Font = Theme.FontBrand;
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 12);

            ShadowLabel lblSub = new ShadowLabel();
            lblSub.Text = "Escolha um preset para o seu PC e ajuste as opções essenciais antes de começar.";
            lblSub.Font = Theme.FontSmall;
            lblSub.ForeColor = Theme.Gold;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(20, 44);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            // Body
            Panel bodyWrap = new Panel();
            bodyWrap.Dock = DockStyle.Fill;
            bodyWrap.Padding = new Padding(18, 12, 18, 8);
            bodyWrap.AutoScroll = true;

            TableLayoutPanel bodyGrid = new TableLayoutPanel();
            bodyGrid.Dock = DockStyle.Top;
            bodyGrid.AutoSize = true;
            bodyGrid.ColumnCount = 4;
            bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155f));
            bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155f));
            bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            int row = 0;

            // Section: Presets
            AddSection(bodyGrid, "1. Escolha um Preset de Desempenho (Opcional)", ref row);

            TableLayoutPanel presetsRow = new TableLayoutPanel();
            presetsRow.Dock = DockStyle.Fill;
            presetsRow.Margin = new Padding(0, 2, 0, 8);
            presetsRow.ColumnCount = 3;
            presetsRow.RowCount = 1;
            presetsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            presetsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            presetsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            presetsRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            List<PerformancePreset> presets = ServerConfig.GetPerformancePresets();
            Color[] presetAccents = new Color[] { Theme.Cyan, Theme.EmeraldDark, Color.FromArgb(124, 58, 237) };

            for (int i = 0; i < presets.Count; i++)
            {
                PerformancePreset preset = presets[i];
                Color accent = presetAccents[i % presetAccents.Length];
                Button btn = Theme.CreateButton(
                    string.Format("{0}\n{1}\n{2} RAM • View {3} / Sim {4}", preset.Name, preset.Recommendation, preset.Memory, preset.ViewDistance, preset.SimulationDistance),
                    Theme.BgCard,
                    Theme.TextPrimary
                );
                btn.Font = Theme.FontSmall;
                btn.Dock = DockStyle.Fill;
                btn.Margin = new Padding(i == 0 ? 0 : 5, 0, i == 2 ? 0 : 5, 0);
                btn.FlatAppearance.BorderColor = accent;
                btn.Tag = preset;
                _toolTip.SetToolTip(btn, preset.Details);

                btn.Click += delegate
                {
                    ApplyPreset(preset, btn);
                };

                _presetButtons.Add(btn);
                presetsRow.Controls.Add(btn, i, 0);
            }

            bodyGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 84f));
            bodyGrid.Controls.Add(presetsRow, 0, row);
            bodyGrid.SetColumnSpan(presetsRow, 4);
            row++;

            // Section: Server & World Essentials
            AddSection(bodyGrid, "2. Configurações Essenciais do Servidor e Mundo", ref row);

            _cbServerType = Theme.CreateComboBox();
            _cbServerType.Items.AddRange(new object[] { "PAPER", "VANILLA", "FABRIC", "FORGE" });
            _cbMemory = Theme.CreateComboBox();
            _cbMemory.Items.AddRange(new object[] { "2G", "4G", "6G", "8G", "10G", "12G", "16G" });
            AddTwoFields(bodyGrid, "Tipo de Servidor:", _cbServerType, "Memória RAM:", _cbMemory, ref row);

            _txtMotd = Theme.CreateTextBox(false);
            AddFullWidthField(bodyGrid, "Nome (MOTD):", _txtMotd, ref row);

            _cbGamemode = Theme.CreateComboBox();
            _cbGamemode.Items.AddRange(new object[] { "survival", "creative", "adventure", "spectator" });
            _cbDifficulty = Theme.CreateComboBox();
            _cbDifficulty.Items.AddRange(new object[] { "peaceful", "easy", "normal", "hard" });
            AddTwoFields(bodyGrid, "Modo de Jogo:", _cbGamemode, "Dificuldade:", _cbDifficulty, ref row);

            _numMaxPlayers = CreateNumeric(1, 200, 8);
            _numViewDist = CreateNumeric(2, 32, 10);
            AddTwoFields(bodyGrid, "Máx. Jogadores:", _numMaxPlayers, "View Distance:", _numViewDist, ref row);

            _numSimDist = CreateNumeric(2, 32, 8);
            Label spacer = Theme.CreateLabel("Chunks ativos ao redor dos jogadores", Theme.FontSmall, Theme.TextDim);
            spacer.Anchor = AnchorStyles.Left;
            AddTwoFields(bodyGrid, "Simulation Distance:", _numSimDist, "", spacer, ref row);

            // Section: Backups
            AddSection(bodyGrid, "3. Backup Local no HD", ref row);

            _txtBackupDir = Theme.CreateTextBox(true);
            _txtBackupDir.Dock = DockStyle.Fill;
            _txtBackupDir.Margin = new Padding(0, 2, 0, 2);

            Button btnBrowse = Theme.CreateButton("Alterar Pasta...", Theme.BgElevated, Theme.TextPrimary);
            btnBrowse.Font = Theme.FontSmall;
            btnBrowse.Dock = DockStyle.Fill;
            btnBrowse.Margin = new Padding(6, 0, 0, 0);
            _toolTip.SetToolTip(btnBrowse, "Escolher em qual pasta/HD os arquivos .zip de backup local serão salvos.");
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtBackupDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        _txtBackupDir.Text = fbd.SelectedPath;
                    }
                }
            };

            TableLayoutPanel bkRow = new TableLayoutPanel();
            bkRow.Dock = DockStyle.Fill;
            bkRow.Margin = new Padding(0);
            bkRow.ColumnCount = 2;
            bkRow.RowCount = 1;
            bkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128f));
            bkRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            bkRow.Controls.Add(_txtBackupDir, 0, 0);
            bkRow.Controls.Add(btnBrowse, 1, 0);

            AddFullWidthField(bodyGrid, "Pasta de Backup:", bkRow, ref row);

            _chkLocalBackup = new CheckBox();
            _chkLocalBackup.Text = "Salvar backup local (.zip) no HD ao desligar o servidor (o backup no Google Drive continua sempre ativo)";
            _chkLocalBackup.UseMnemonic = false;
            _chkLocalBackup.ForeColor = Theme.TextPrimary;
            _chkLocalBackup.AutoSize = true;
            _toolTip.SetToolTip(_chkLocalBackup, "Desmarque se quiser economizar espaço em disco no PC; o mundo e o .zip continuarão sendo salvos no Google Drive.");
            AddFullWidthField(bodyGrid, "Backup Local:", _chkLocalBackup, ref row);

            bodyWrap.Controls.Add(bodyGrid);

            // Footer
            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Theme.BgSidebar;
            footer.Padding = new Padding(18, 12, 18, 12);
            footer.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.DrawLine(new Pen(Theme.Border), 0, 0, footer.Width, 0);
            };

            Button btnSkip = Theme.CreateButton("Pular (Manter Atual)", Theme.BgElevated, Theme.TextMuted);
            btnSkip.Size = new Size(170, 36);
            btnSkip.Location = new Point(18, 13);
            _toolTip.SetToolTip(btnSkip, "Fecha o assistente mantendo exatamente as configurações atuais do servidor.");
            btnSkip.Click += delegate
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            Button btnSave = Theme.CreateButton("Salvar e Começar", Theme.EmeraldDark, Color.White);
            btnSave.Size = new Size(190, 36);
            btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSave.Location = new Point(footer.Width - 208, 13);
            _toolTip.SetToolTip(btnSave, "Aplica essas configurações no Docker e em server.properties e abre o MineSync Pro.");
            btnSave.Click += delegate { SaveAndClose(); };

            footer.Controls.Add(btnSkip);
            footer.Controls.Add(btnSave);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(bodyWrap, 0, 1);
            root.Controls.Add(footer, 0, 2);

            this.Controls.Add(root);
        }

        private void ApplyPreset(PerformancePreset preset, Button clickedBtn)
        {
            SelectOrAdd(_cbMemory, preset.Memory);
            string targetType = preset.ServerType;
            if (!string.IsNullOrEmpty(_config.ValidateServerTypeChange(targetType)))
            {
                targetType = _config.DetectLockedWorldServerType();
            }
            SelectOrAdd(_cbServerType, targetType);
            _numMaxPlayers.Value = Math.Max(_numMaxPlayers.Minimum, Math.Min(_numMaxPlayers.Maximum, preset.MaxPlayers));
            _numViewDist.Value = Math.Max(_numViewDist.Minimum, Math.Min(_numViewDist.Maximum, preset.ViewDistance));
            _numSimDist.Value = Math.Max(_numSimDist.Minimum, Math.Min(_numSimDist.Maximum, preset.SimulationDistance));

            foreach (Button b in _presetButtons)
            {
                StyledButton sb = b as StyledButton;
                bool isSelected = (b == clickedBtn);
                if (sb != null)
                {
                    sb.ActiveBackColor = isSelected ? Color.FromArgb(16, 65, 50) : Theme.BgCard;
                    sb.BackColor = sb.ActiveBackColor;
                }
            }
        }

        private void LoadCurrentValues()
        {
            try
            {
                DockerSettings docker = _config.ReadDockerConfig();
                SelectOrAdd(_cbMemory, docker.Memory);
                SelectOrAdd(_cbServerType, docker.Type);

                Dictionary<string, string> props = _config.ReadServerProperties();
                string val;
                _txtMotd.Text = props.TryGetValue("motd", out val) ? val : "A Minecraft Server";
                SelectOrAdd(_cbGamemode, props.TryGetValue("gamemode", out val) ? val : "survival");
                SelectOrAdd(_cbDifficulty, props.TryGetValue("difficulty", out val) ? val : "normal");
                SetNum(_numMaxPlayers, props.TryGetValue("max-players", out val) ? val : "8");
                SetNum(_numViewDist, props.TryGetValue("view-distance", out val) ? val : "10");
                SetNum(_numSimDist, props.TryGetValue("simulation-distance", out val) ? val : "8");

                _txtBackupDir.Text = _config.BackupsDir;
                _chkLocalBackup.Checked = _config.LocalBackupEnabled;
            }
            catch
            {
            }
        }

        private void SaveAndClose()
        {
            try
            {
                string selectedType = Convert.ToString(_cbServerType.SelectedItem);
                string blockMsg = _config.ValidateServerTypeChange(selectedType);
                if (!string.IsNullOrEmpty(blockMsg))
                {
                    MessageBox.Show(blockMsg, "Tipo de Servidor Travado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    string locked = _config.DetectLockedWorldServerType();
                    if (!string.IsNullOrEmpty(locked)) SelectOrAdd(_cbServerType, locked);
                    return;
                }

                _config.SetBackupPreferences(_txtBackupDir.Text, _chkLocalBackup.Checked);

                DockerSettings currentDocker = _config.ReadDockerConfig();
                currentDocker.Memory = Convert.ToString(_cbMemory.SelectedItem);
                currentDocker.Type = selectedType;
                _config.WriteDockerConfig(currentDocker);

                Dictionary<string, string> props = new Dictionary<string, string>();
                props["motd"] = _txtMotd.Text;
                props["gamemode"] = Convert.ToString(_cbGamemode.SelectedItem);
                props["difficulty"] = Convert.ToString(_cbDifficulty.SelectedItem);
                props["max-players"] = _numMaxPlayers.Value.ToString();
                props["view-distance"] = _numViewDist.Value.ToString();
                props["simulation-distance"] = _numSimDist.Value.ToString();
                _config.WriteServerProperties(props);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar configurações iniciais: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void AddSection(TableLayoutPanel grid, string title, ref int row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
            Label lbl = Theme.CreateLabel(title, Theme.FontBold, Theme.Emerald);
            lbl.Margin = new Padding(0, 8, 0, 2);
            grid.Controls.Add(lbl, 0, row);
            grid.SetColumnSpan(lbl, 4);
            row++;
        }

        private static void AddFullWidthField(TableLayoutPanel grid, string label, Control ctrl, ref int row)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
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
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            Label lbl1 = Theme.CreateLabel(l1, Theme.FontBase, Theme.TextMuted);
            lbl1.Anchor = AnchorStyles.Left;
            c1.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            c1.Margin = new Padding(0, 0, 14, 0);

            Label lbl2 = Theme.CreateLabel(l2, Theme.FontBase, Theme.TextMuted);
            lbl2.Anchor = AnchorStyles.Left;
            c2.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            c2.Margin = new Padding(0);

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

        private static void SelectOrAdd(ComboBox cb, string value)
        {
            int idx = cb.FindStringExact(value);
            if (idx >= 0) cb.SelectedIndex = idx;
            else if (!string.IsNullOrEmpty(value))
            {
                cb.Items.Add(value);
                cb.SelectedIndex = cb.Items.Count - 1;
            }
        }

        private static void SetNum(NumericUpDown num, string value)
        {
            int parsed;
            if (int.TryParse(value, out parsed))
            {
                num.Value = Math.Max(num.Minimum, Math.Min(num.Maximum, parsed));
            }
        }
    }
}
