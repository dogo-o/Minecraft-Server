using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MineSyncApp.Core
{
    public class PerformancePreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Recommendation { get; set; }
        public string Details { get; set; }
        public string Memory { get; set; }
        public string ServerType { get; set; }
        public int MaxPlayers { get; set; }
        public int ViewDistance { get; set; }
        public int SimulationDistance { get; set; }

        public PerformancePreset()
        {
            Id = "";
            Name = "";
            Recommendation = "";
            Details = "";
            Memory = "4G";
            ServerType = "PAPER";
            MaxPlayers = 8;
            ViewDistance = 10;
            SimulationDistance = 8;
        }
    }

    public class SessionLogEntry
    {
        public string Timestamp { get; set; }
        public string Action { get; set; }
        public string HostUser { get; set; }
        public string Details { get; set; }

        public SessionLogEntry()
        {
            Timestamp = "";
            Action = "";
            HostUser = "";
            Details = "";
        }
    }

    public class PaperExploitSettings
    {
        public bool AllowTntDupe { get; set; }
        public bool AllowBedrockBreak { get; set; }
        public bool ConfigFileExists { get; set; }
    }

    public class DockerSettings
    {
        public string Memory { get; set; }
        public string Type { get; set; }
        public string Version { get; set; }
        public string OnlineMode { get; set; }
        public bool PlayitConfigured { get; set; }
        public string PlayitKeyMasked { get; set; }
        public int PlayitPort { get; set; }

        public DockerSettings()
        {
            Memory = "4G";
            Type = "VANILLA";
            Version = "latest";
            OnlineMode = "TRUE";
            PlayitPort = 25565;
            PlayitKeyMasked = "";
        }
    }

    public class ServerConfig
    {
        public const string DefaultPlayitAddress = "stammer-czech.tun.ply.gg";

        public string WorkspaceDir { get; private set; }

        public static string AppDataConfigDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MineSyncPro"
                );
            }
        }

        public static string WorkspacePointerFile
        {
            get { return Path.Combine(AppDataConfigDir, "workspace.txt"); }
        }

        public static string BackupSettingsFile
        {
            get { return Path.Combine(AppDataConfigDir, "backup_settings.txt"); }
        }

        public static string FirstRunFlagFile
        {
            get { return Path.Combine(AppDataConfigDir, "setup_done.txt"); }
        }

        public static bool IsFirstRunPending()
        {
            return !File.Exists(FirstRunFlagFile);
        }

        public static void MarkFirstRunCompleted()
        {
            try
            {
                Directory.CreateDirectory(AppDataConfigDir);
                File.WriteAllText(FirstRunFlagFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static List<PerformancePreset> GetPerformancePresets()
        {
            List<PerformancePreset> list = new List<PerformancePreset>();

            PerformancePreset low = new PerformancePreset();
            low.Id = "low";
            low.Name = "PC Fraco (Econômico)";
            low.Recommendation = "PC com 8 GB de RAM • até 2-3 jogadores online";
            low.Details = "Aloca 2G RAM, usa PAPER (mais leve), View Distance 12 e Simulation 10 para evitar travamentos.";
            low.Memory = "2G";
            low.ServerType = "PAPER";
            low.MaxPlayers = 4;
            low.ViewDistance = 12;
            low.SimulationDistance = 10;
            list.Add(low);

            PerformancePreset mid = new PerformancePreset();
            mid.Id = "medium";
            mid.Name = "PC Médio (Equilibrado)";
            mid.Recommendation = "PC com 16 GB de RAM • até 4-8 jogadores online";
            mid.Details = "Aloca 4G RAM, usa PAPER, View Distance 14 e Simulation 12 para ótimo equilíbrio entre desempenho e alcance visual.";
            mid.Memory = "4G";
            mid.ServerType = "PAPER";
            mid.MaxPlayers = 8;
            mid.ViewDistance = 14;
            mid.SimulationDistance = 12;
            list.Add(mid);

            PerformancePreset high = new PerformancePreset();
            high.Id = "high";
            high.Name = "PC Forte (Máximo)";
            high.Recommendation = "PC com 32 GB+ de RAM • 10+ jogadores online";
            high.Details = "Aloca 8G RAM, usa PAPER, View Distance 16 e Simulation 12 para máxima distância de renderização e fluidez.";
            high.Memory = "8G";
            high.ServerType = "PAPER";
            high.MaxPlayers = 20;
            high.ViewDistance = 16;
            high.SimulationDistance = 12;
            list.Add(high);

            return list;
        }

        public static DockerSettings GetDefaultDockerSettings()
        {
            DockerSettings d = new DockerSettings();
            d.Memory = "4G";
            d.Type = "VANILLA";
            d.Version = "latest";
            d.OnlineMode = "TRUE";
            return d;
        }

        public static Dictionary<string, string> GetDefaultWorldProperties()
        {
            Dictionary<string, string> props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            props["motd"] = "A Minecraft Server";
            props["difficulty"] = "normal";
            props["gamemode"] = "survival";
            props["max-players"] = "10";
            props["view-distance"] = "10";
            props["simulation-distance"] = "10";
            props["spawn-protection"] = "16";
            props["allow-flight"] = "false";
            props["white-list"] = "false";
            props["hardcore"] = "false";
            props["rcon.port"] = "25575";
            return props;
        }

        public void ResetToDefaults()
        {
            DockerSettings defaults = GetDefaultDockerSettings();
            string lockedType = DetectLockedWorldServerType();
            if (lockedType == "PAPER" || lockedType == "FABRIC" || lockedType == "FORGE")
            {
                defaults.Type = lockedType;
            }
            WriteDockerConfig(defaults);
            WriteServerProperties(GetDefaultWorldProperties());
            if (File.Exists(PaperGlobalConfigFile))
            {
                WritePaperExploitSettings(false, false);
            }
        }

        public string DetectLockedWorldServerType()
        {
            try
            {
                if (!Directory.Exists(DadosMineDir) || !File.Exists(LevelDatFile))
                {
                    return "";
                }

                bool hasPaper = Directory.Exists(Path.Combine(DadosMineDir, ".paper"))
                    || File.Exists(PaperGlobalConfigFile)
                    || File.Exists(Path.Combine(DadosMineDir, ".paper.env"))
                    || File.Exists(Path.Combine(DadosMineDir, ".papermc-manifest.json"))
                    || File.Exists(Path.Combine(DadosMineDir, "bukkit.yml"))
                    || File.Exists(Path.Combine(DadosMineDir, "spigot.yml"))
                    || Directory.Exists(Path.Combine(DadosMineDir, "world_nether"))
                    || Directory.GetFiles(DadosMineDir, "paper-*.jar").Length > 0;
                if (hasPaper)
                {
                    return "PAPER";
                }

                bool hasFabric = Directory.Exists(Path.Combine(DadosMineDir, ".fabric"))
                    || File.Exists(Path.Combine(DadosMineDir, ".fabric.env"))
                    || File.Exists(Path.Combine(DadosMineDir, ".fabric-manifest.json"))
                    || File.Exists(Path.Combine(DadosMineDir, ".install-fabric.env"))
                    || Directory.GetFiles(DadosMineDir, "fabric-*.jar").Length > 0;
                if (hasFabric)
                {
                    return "FABRIC";
                }

                bool hasForge = Directory.Exists(Path.Combine(DadosMineDir, "libraries", "net", "minecraftforge"))
                    || File.Exists(Path.Combine(DadosMineDir, ".forge.env"))
                    || File.Exists(Path.Combine(DadosMineDir, ".forge-manifest.json"))
                    || File.Exists(Path.Combine(DadosMineDir, ".install-forge.env"))
                    || Directory.GetFiles(DadosMineDir, "forge-*.jar").Length > 0;
                if (hasForge)
                {
                    return "FORGE";
                }

                return "VANILLA";
            }
            catch
            {
                return "";
            }
        }

        public string ValidateServerTypeChange(string targetType)
        {
            string target = (targetType ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(target)) return null;

            string locked = DetectLockedWorldServerType();
            if (string.IsNullOrEmpty(locked) || string.Equals(locked, target, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (locked == "PAPER")
            {
                return string.Format(
                    "Troca bloqueada: este mapa já foi convertido para PAPER e não pode ser alterado para {0}.\n\nO Paper modifica a estrutura e metadados das dimensões (Overworld, Nether e End). Voltar para Vanilla ou outro loader pode corromper o mundo ou causar crash ao abrir.",
                    target
                );
            }

            if (locked == "FABRIC" || locked == "FORGE")
            {
                return string.Format(
                    "Troca bloqueada: este mapa usa {0} e não pode ser alterado para {1}.\n\nMundos com {0} gravam registros e dados de mods nos chunks e em level.dat; trocar de plataforma pode apagar itens/blocos ou corromper o save.",
                    locked,
                    target
                );
            }

            return null;
        }

        public string DadosMineDir { get { return Path.Combine(WorkspaceDir, "dados_mine"); } }
        public string WorldDir { get { return Path.Combine(DadosMineDir, "world"); } }
        public string LevelDatFile { get { return Path.Combine(WorldDir, "level.dat"); } }
        public string BackupsDir { get; private set; }
        public bool LocalBackupEnabled { get; private set; }
        public string PlayitTomlFile { get { return Path.Combine(WorkspaceDir, "playit_config", "playit.toml"); } }
        public string RcloneExe { get { return Path.Combine(WorkspaceDir, "rclone.exe"); } }
        public string RcloneConf { get { return Path.Combine(WorkspaceDir, "rclone.conf"); } }
        public string DockerComposeFile { get { return Path.Combine(WorkspaceDir, "docker-compose.yml"); } }
        public string EnvFile { get { return Path.Combine(WorkspaceDir, ".env"); } }
        public string ServerPropertiesFile { get { return Path.Combine(DadosMineDir, "server.properties"); } }
        public string PaperGlobalConfigFile { get { return Path.Combine(DadosMineDir, "config", "paper-global.yml"); } }
        public string SessionHistoryFile { get { return Path.Combine(WorkspaceDir, "minesync_history.log"); } }
        public string LegacySessionHistoryFile { get { return Path.Combine(DadosMineDir, "minesync_history.log"); } }
        public string LockFile { get { return Path.Combine(WorkspaceDir, "lock.txt"); } }

        public static string BuildSessionLogLine(string action, string details)
        {
            return string.Format(
                "[{0}] {1} | PC: {2} ({3}){4}",
                DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                action ?? "EVENTO",
                Environment.MachineName,
                Environment.UserName,
                string.IsNullOrWhiteSpace(details) ? "" : (" | " + details)
            );
        }

        public static string MergeSessionLogTexts(string primaryText, string secondaryText, string newLine)
        {
            List<string> ordered = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            string[] sources = new string[] { primaryText ?? "", secondaryText ?? "", newLine ?? "" };
            foreach (string src in sources)
            {
                if (string.IsNullOrWhiteSpace(src)) continue;
                string[] lines = src.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string raw in lines)
                {
                    string clean = raw.Trim();
                    if (string.IsNullOrEmpty(clean)) continue;
                    if (seen.Add(clean))
                    {
                        ordered.Add(clean);
                    }
                }
            }

            if (ordered.Count == 0) return "";
            return string.Join(Environment.NewLine, ordered.ToArray()) + Environment.NewLine;
        }

        public void WriteLocalSessionHistoryCache(string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(SessionHistoryFile);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SessionHistoryFile, content ?? "", new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public string ReadLocalSessionHistoryRaw()
        {
            string mainRaw = "";
            string legacyRaw = "";
            try
            {
                if (File.Exists(SessionHistoryFile))
                {
                    mainRaw = ReadAllTextShared(SessionHistoryFile);
                }
            }
            catch
            {
            }
            try
            {
                if (File.Exists(LegacySessionHistoryFile))
                {
                    legacyRaw = ReadAllTextShared(LegacySessionHistoryFile);
                }
            }
            catch
            {
            }
            return MergeSessionLogTexts(legacyRaw, mainRaw, null);
        }

        public void AppendSessionLog(string action, string details)
        {
            try
            {
                string existing = ReadLocalSessionHistoryRaw();
                string merged = MergeSessionLogTexts(existing, null, BuildSessionLogLine(action, details));
                WriteLocalSessionHistoryCache(merged);
            }
            catch
            {
            }
        }

        public string ReadSessionLog(int maxLines)
        {
            try
            {
                string raw = ReadLocalSessionHistoryRaw();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return "Nenhum registro de abertura ou fechamento do servidor ainda.";
                }
                string[] lines = raw.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length == 0)
                {
                    return "Nenhum registro de abertura ou fechamento do servidor ainda.";
                }
                int start = Math.Max(0, lines.Length - maxLines);
                return string.Join(Environment.NewLine, lines, start, lines.Length - start);
            }
            catch (Exception ex)
            {
                return "Erro ao ler histórico de sessões: " + ex.Message;
            }
        }

        public static List<SessionLogEntry> ParseSessionEntries(string rawText)
        {
            List<SessionLogEntry> entries = new List<SessionLogEntry>();
            if (string.IsNullOrWhiteSpace(rawText)) return entries;

            string[] lines = rawText.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawLine in lines)
            {
                string line = (rawLine ?? "").Trim();
                if (string.IsNullOrEmpty(line)) continue;

                SessionLogEntry entry = new SessionLogEntry();
                if (line.StartsWith("["))
                {
                    int closeBracket = line.IndexOf(']');
                    if (closeBracket > 1)
                    {
                        entry.Timestamp = line.Substring(1, closeBracket - 1).Trim();
                        line = line.Substring(closeBracket + 1).Trim();
                    }
                }

                string[] parts = line.Split(new char[] { '|' });
                if (parts.Length >= 1) entry.Action = parts[0].Trim();
                if (parts.Length >= 2)
                {
                    string hostPart = parts[1].Trim();
                    if (hostPart.StartsWith("PC:", StringComparison.OrdinalIgnoreCase))
                    {
                        hostPart = hostPart.Substring(3).Trim();
                    }
                    entry.HostUser = hostPart;
                }
                if (parts.Length >= 3)
                {
                    entry.Details = string.Join(" | ", parts, 2, parts.Length - 2).Trim();
                }
                entries.Add(entry);
            }
            entries.Reverse();
            return entries;
        }

        public List<SessionLogEntry> ReadSessionEntries()
        {
            try
            {
                return ParseSessionEntries(ReadLocalSessionHistoryRaw());
            }
            catch
            {
                return new List<SessionLogEntry>();
            }
        }

        public void ClearSessionLog()
        {
            try
            {
                if (File.Exists(SessionHistoryFile))
                {
                    File.WriteAllText(SessionHistoryFile, "", new UTF8Encoding(false));
                }
                if (File.Exists(LegacySessionHistoryFile))
                {
                    File.WriteAllText(LegacySessionHistoryFile, "", new UTF8Encoding(false));
                }
            }
            catch
            {
            }
        }

        public ServerConfig()
        {
            WorkspaceDir = DiscoverWorkspaceDir();
            LoadBackupPreferences();
        }

        public static string GetDefaultBackupsDir(string workspaceDir)
        {
            try
            {
                if (Directory.Exists(@"E:\"))
                {
                    return @"E:\BACKUPS SERVER MINE";
                }
            }
            catch
            {
            }
            return Path.Combine(workspaceDir, "Backups");
        }

        private void LoadBackupPreferences()
        {
            BackupsDir = GetDefaultBackupsDir(WorkspaceDir);
            LocalBackupEnabled = true;

            try
            {
                if (File.Exists(BackupSettingsFile))
                {
                    foreach (string line in File.ReadAllLines(BackupSettingsFile, Encoding.UTF8))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim().ToUpperInvariant();
                        string val = line.Substring(eq + 1).Trim();
                        if (key == "BACKUPS_DIR" && !string.IsNullOrEmpty(val))
                        {
                            BackupsDir = val;
                        }
                        else if (key == "LOCAL_BACKUP_ENABLED")
                        {
                            LocalBackupEnabled = !string.Equals(val, "false", StringComparison.OrdinalIgnoreCase) && val != "0";
                        }
                    }
                }
            }
            catch
            {
            }
        }

        public void SetBackupPreferences(string backupsDir, bool localBackupEnabled)
        {
            if (!string.IsNullOrWhiteSpace(backupsDir))
            {
                BackupsDir = Path.GetFullPath(backupsDir.Trim());
            }
            LocalBackupEnabled = localBackupEnabled;

            try
            {
                Directory.CreateDirectory(AppDataConfigDir);
                string content = string.Format(
                    "BACKUPS_DIR={0}\r\nLOCAL_BACKUP_ENABLED={1}\r\n",
                    BackupsDir,
                    LocalBackupEnabled ? "true" : "false"
                );
                File.WriteAllText(BackupSettingsFile, content, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static bool IsValidWorkspace(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
            {
                return false;
            }
            return File.Exists(Path.Combine(dir, "docker-compose.yml")) ||
                   Directory.Exists(Path.Combine(dir, "dados_mine"));
        }

        public static string DiscoverWorkspaceDir()
        {
            List<string> candidates = new List<string>();
            candidates.Add(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/'));
            candidates.Add(Environment.CurrentDirectory.TrimEnd('\\', '/'));

            try
            {
                if (File.Exists(WorkspacePointerFile))
                {
                    string saved = File.ReadAllText(WorkspacePointerFile, Encoding.UTF8).Trim();
                    if (!string.IsNullOrEmpty(saved))
                    {
                        candidates.Add(saved);
                    }
                }
            }
            catch
            {
            }

            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            candidates.Add(Path.Combine(docs, "Minecraft-Server"));
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            candidates.Add(Path.Combine(desktop, "Minecraft-Server"));

            foreach (string c in candidates)
            {
                if (IsValidWorkspace(c))
                {
                    return Path.GetFullPath(c);
                }
            }

            return Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
        }

        public void SetWorkspaceDir(string newDir)
        {
            string full = Path.GetFullPath(newDir);
            WorkspaceDir = full;
            SaveWorkspacePointer(full);
        }

        public static void SaveWorkspacePointer(string dir)
        {
            Directory.CreateDirectory(AppDataConfigDir);
            File.WriteAllText(WorkspacePointerFile, dir, Encoding.UTF8);
        }

        public string GetRemoteName()
        {
            try
            {
                if (File.Exists(RcloneConf))
                {
                    string content = File.ReadAllText(RcloneConf, Encoding.UTF8);
                    Match m = Regex.Match(content, @"^\s*\[([^\]]+)\]", RegexOptions.Multiline);
                    if (m.Success)
                    {
                        return m.Groups[1].Value.Trim();
                    }
                }
            }
            catch
            {
            }
            return "gdrive0";
        }

        public string GetRcloneExecutable()
        {
            return File.Exists(RcloneExe) ? RcloneExe : "rclone";
        }

        public string GetRcloneConfigArgs()
        {
            if (File.Exists(RcloneConf))
            {
                return string.Format("--config \"{0}\"", RcloneConf);
            }
            return "";
        }

        public static string ReadAllTextShared(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        public static string[] ReadAllLinesShared(string path)
        {
            string text = ReadAllTextShared(path);
            return text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
        }

        public Dictionary<string, string> ReadServerProperties()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(ServerPropertiesFile))
            {
                return map;
            }

            string[] lines = ReadAllLinesShared(ServerPropertiesFile);
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                {
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1);
                map[key] = val;
            }
            return map;
        }

        public void WriteServerProperties(Dictionary<string, string> updates)
        {
            if (updates == null) return;

            bool exists = File.Exists(ServerPropertiesFile);
            string raw = exists ? ReadAllTextShared(ServerPropertiesFile) : "#Minecraft server properties";
            string eol = raw.Contains("\r\n") ? "\r\n" : "\n";
            string[] lines = raw.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);

            Dictionary<string, string> remaining = new Dictionary<string, string>(updates, StringComparer.OrdinalIgnoreCase);
            List<string> output = new List<string>(lines.Length + remaining.Count);

            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                {
                    output.Add(line);
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    output.Add(line);
                    continue;
                }
                string key = line.Substring(0, eq).Trim();
                string newVal;
                if (remaining.TryGetValue(key, out newVal))
                {
                    output.Add(key + "=" + (newVal ?? ""));
                    remaining.Remove(key);
                }
                else
                {
                    output.Add(line);
                }
            }

            foreach (KeyValuePair<string, string> kv in remaining)
            {
                output.Add(kv.Key + "=" + (kv.Value ?? ""));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ServerPropertiesFile));
            File.WriteAllText(ServerPropertiesFile, string.Join(eol, output.ToArray()), new UTF8Encoding(false));
        }

        private Dictionary<string, string> ReadEnvMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(EnvFile)) return map;

            foreach (string line in File.ReadAllLines(EnvFile, Encoding.UTF8))
            {
                string trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#")) continue;
                int eq = trimmed.IndexOf('=');
                if (eq <= 0) continue;
                map[trimmed.Substring(0, eq).Trim()] = trimmed.Substring(eq + 1).Trim();
            }
            return map;
        }

        private static string ExtractComposeVar(string yaml, string envName, string propName, string fallback)
        {
            Match m1 = Regex.Match(yaml, string.Format(@"{0}:\s*[""']?\$\{{{1}:-([^}}""']+)[}}][""']?", propName, envName));
            if (m1.Success) return m1.Groups[1].Value.Trim();

            Match m2 = Regex.Match(yaml, string.Format(@"{0}:\s*[""']?([^\s""']+)[""']?", propName));
            if (m2.Success) return m2.Groups[1].Value.Trim();

            return fallback;
        }

        private static string ReplaceComposeVar(string yaml, string envName, string propName, string nextVal)
        {
            string pattern1 = string.Format(@"({0}:\s*[""']?\$\{{{1}:-)([^}}""']+)(}}?[""']?)", propName, envName);
            if (Regex.IsMatch(yaml, pattern1))
            {
                return Regex.Replace(yaml, pattern1, "${1}" + nextVal + "${3}");
            }
            string pattern2 = string.Format(@"({0}:\s*)([""']?)([^\s""']+)([""']?)", propName);
            if (Regex.IsMatch(yaml, pattern2))
            {
                return Regex.Replace(yaml, pattern2, "${1}\"" + nextVal + "\"");
            }
            return yaml;
        }

        public DockerSettings ReadDockerConfig()
        {
            DockerSettings settings = new DockerSettings();
            Dictionary<string, string> env = ReadEnvMap();
            string yaml = File.Exists(DockerComposeFile)
                ? File.ReadAllText(DockerComposeFile, Encoding.UTF8)
                : "";

            string val;
            settings.Memory = env.TryGetValue("MC_MEMORY", out val) ? val : ExtractComposeVar(yaml, "MC_MEMORY", "MEMORY", "4G");
            settings.Type = env.TryGetValue("MC_TYPE", out val) ? val : ExtractComposeVar(yaml, "MC_TYPE", "TYPE", "VANILLA");
            settings.Version = env.TryGetValue("MC_VERSION", out val) ? val : ExtractComposeVar(yaml, "MC_VERSION", "VERSION", "latest");
            settings.OnlineMode = env.TryGetValue("MC_ONLINE_MODE", out val) ? val : ExtractComposeVar(yaml, "MC_ONLINE_MODE", "ONLINE_MODE", "TRUE");

            if (File.Exists(PlayitTomlFile))
            {
                string toml = File.ReadAllText(PlayitTomlFile, Encoding.UTF8);
                Match km = Regex.Match(toml, @"secret_key\s*=\s*""([^""]+)""");
                Match pm = Regex.Match(toml, @"local_port\s*=\s*(\d+)");
                if (km.Success)
                {
                    string rawKey = km.Groups[1].Value;
                    settings.PlayitConfigured = !string.IsNullOrEmpty(rawKey);
                    settings.PlayitKeyMasked = rawKey.Length > 12
                        ? rawKey.Substring(0, 6) + "..." + rawKey.Substring(rawKey.Length - 6)
                        : rawKey;
                }
                int portParsed;
                if (pm.Success && int.TryParse(pm.Groups[1].Value, out portParsed))
                {
                    settings.PlayitPort = portParsed;
                }
            }

            return settings;
        }

        public void WriteDockerConfig(DockerSettings settings)
        {
            if (settings == null) return;

            if (File.Exists(DockerComposeFile))
            {
                string yaml = File.ReadAllText(DockerComposeFile, Encoding.UTF8);
                yaml = ReplaceComposeVar(yaml, "MC_MEMORY", "MEMORY", settings.Memory.Trim());
                yaml = ReplaceComposeVar(yaml, "MC_TYPE", "TYPE", settings.Type.Trim());
                yaml = ReplaceComposeVar(yaml, "MC_VERSION", "VERSION", settings.Version.Trim());
                yaml = ReplaceComposeVar(yaml, "MC_ONLINE_MODE", "ONLINE_MODE", settings.OnlineMode.Trim());
                File.WriteAllText(DockerComposeFile, yaml, Encoding.UTF8);
            }

            if (File.Exists(EnvFile))
            {
                string raw = File.ReadAllText(EnvFile, Encoding.UTF8);
                string eol = raw.Contains("\r\n") ? "\r\n" : "\n";
                string[] lines = raw.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                Dictionary<string, string> updates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                updates["MC_MEMORY"] = settings.Memory.Trim();
                updates["MC_TYPE"] = settings.Type.Trim();
                updates["MC_VERSION"] = settings.Version.Trim();
                updates["MC_ONLINE_MODE"] = settings.OnlineMode.Trim();

                List<string> nextLines = new List<string>();
                foreach (string line in lines)
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        nextLines.Add(line);
                        continue;
                    }
                    string k = line.Substring(0, eq).Trim();
                    string v;
                    if (updates.TryGetValue(k, out v))
                    {
                        nextLines.Add(k + "=" + v);
                        updates.Remove(k);
                    }
                    else
                    {
                        nextLines.Add(line);
                    }
                }
                foreach (KeyValuePair<string, string> kv in updates)
                {
                    nextLines.Add(kv.Key + "=" + kv.Value);
                }
                File.WriteAllText(EnvFile, string.Join(eol, nextLines.ToArray()), Encoding.UTF8);
            }
        }

        private static bool ReadYamlBool(string yaml, string key, bool fallback)
        {
            if (string.IsNullOrEmpty(yaml)) return fallback;
            Match m = Regex.Match(yaml, @"(?m)^[ \t]*" + Regex.Escape(key) + @":[ \t]*(true|false)\b", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                return string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
            }
            return fallback;
        }

        private static string UpsertPaperUnsupportedBool(string yaml, string key, bool value, string eol)
        {
            string valStr = value ? "true" : "false";
            string keyPattern = @"(?m)^([ \t]*" + Regex.Escape(key) + @":[ \t]*)(true|false)\b";
            if (Regex.IsMatch(yaml, keyPattern, RegexOptions.IgnoreCase))
            {
                return Regex.Replace(yaml, keyPattern, "${1}" + valStr, RegexOptions.IgnoreCase);
            }

            string sectionPattern = @"(?m)^([ \t]*unsupported-settings:[ \t]*)$";
            if (Regex.IsMatch(yaml, sectionPattern))
            {
                return Regex.Replace(yaml, sectionPattern, "${1}" + eol + "  " + key + ": " + valStr);
            }

            if (!yaml.EndsWith("\n") && yaml.Length > 0)
            {
                yaml += eol;
            }
            return yaml + "unsupported-settings:" + eol + "  " + key + ": " + valStr + eol;
        }

        public PaperExploitSettings ReadPaperExploitSettings()
        {
            PaperExploitSettings res = new PaperExploitSettings();
            try
            {
                if (!File.Exists(PaperGlobalConfigFile))
                {
                    return res;
                }
                res.ConfigFileExists = true;
                string yaml = ReadAllTextShared(PaperGlobalConfigFile);
                res.AllowTntDupe = ReadYamlBool(yaml, "allow-piston-duplication", false);
                res.AllowBedrockBreak = ReadYamlBool(yaml, "allow-permanent-block-break-exploits", false);
            }
            catch
            {
            }
            return res;
        }

        public void WritePaperExploitSettings(bool allowTntDupe, bool allowBedrockBreak)
        {
            bool exists = File.Exists(PaperGlobalConfigFile);
            if (!exists && !allowTntDupe && !allowBedrockBreak)
            {
                return;
            }

            string raw = exists ? ReadAllTextShared(PaperGlobalConfigFile) : "";
            string eol = raw.Contains("\r\n") ? "\r\n" : "\n";

            raw = UpsertPaperUnsupportedBool(raw, "allow-piston-duplication", allowTntDupe, eol);
            raw = UpsertPaperUnsupportedBool(raw, "allow-permanent-block-break-exploits", allowBedrockBreak, eol);
            raw = UpsertPaperUnsupportedBool(raw, "allow-headless-pistons", allowBedrockBreak, eol);

            Directory.CreateDirectory(Path.GetDirectoryName(PaperGlobalConfigFile));
            File.WriteAllText(PaperGlobalConfigFile, raw, new UTF8Encoding(false));
        }
    }
}
