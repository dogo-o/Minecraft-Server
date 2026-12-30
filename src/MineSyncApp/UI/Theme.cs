using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using MineSyncApp.Core;

namespace MineSyncApp.UI
{
    public static class MinecraftTextures
    {
        public static readonly Bitmap GrassDirtBanner = BuildGrassDirtBanner();
        public static readonly Bitmap DeepslateBg = BuildDeepslateBg();
        public static readonly Bitmap DeepslateBricks = BuildDeepslateBricks();
        public static readonly Bitmap ObsidianSidebar = BuildObsidianSidebar();
        public static readonly Bitmap DefaultSteveHead = BuildDefaultSteveHead();

        private static int Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7FFFFFFF;
            }
        }

        private static void FillTexel(Bitmap bmp, int gx, int gy, int pxSize, Color color)
        {
            int startX = gx * pxSize;
            int startY = gy * pxSize;
            for (int dy = 0; dy < pxSize && startY + dy < bmp.Height; dy++)
            {
                for (int dx = 0; dx < pxSize && startX + dx < bmp.Width; dx++)
                {
                    bmp.SetPixel(startX + dx, startY + dy, color);
                }
            }
        }

        private static Bitmap BuildGrassDirtBanner()
        {
            const int px = 4;
            const int cols = 48;
            const int rows = 18;
            Bitmap bmp = new Bitmap(cols * px, rows * px);

            Color[] grassColors = new Color[]
            {
                Color.FromArgb(78, 146, 52),
                Color.FromArgb(65, 128, 43),
                Color.FromArgb(90, 162, 60),
                Color.FromArgb(56, 112, 37)
            };
            Color[] dirtColors = new Color[]
            {
                Color.FromArgb(74, 49, 29),
                Color.FromArgb(63, 41, 23),
                Color.FromArgb(84, 56, 33),
                Color.FromArgb(53, 34, 19),
                Color.FromArgb(68, 45, 26)
            };

            int[] overhang = new int[cols];
            for (int x = 0; x < cols; x++)
            {
                int h = Hash2D(x, 7, 101) % 10;
                overhang[x] = (h < 3) ? 2 : ((h < 7) ? 3 : 4);
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    int r = Hash2D(x, y, 202);
                    Color c;
                    if (y < overhang[x])
                    {
                        c = grassColors[r % grassColors.Length];
                        if (y == overhang[x] - 1)
                        {
                            c = Color.FromArgb(Math.Max(0, c.R - 14), Math.Max(0, c.G - 18), Math.Max(0, c.B - 10));
                        }
                    }
                    else
                    {
                        if ((r % 19) == 0 && y > overhang[x] + 1)
                        {
                            c = Color.FromArgb(92, 88, 82); // small pebble
                        }
                        else
                        {
                            c = dirtColors[r % dirtColors.Length];
                        }
                        if (y == overhang[x])
                        {
                            // shadow directly under overhanging grass
                            c = Color.FromArgb(Math.Max(0, c.R - 16), Math.Max(0, c.G - 12), Math.Max(0, c.B - 8));
                        }
                    }
                    FillTexel(bmp, x, y, px, c);
                }
            }
            return bmp;
        }

        private static Bitmap BuildDeepslateBg()
        {
            const int px = 4;
            const int size = 32;
            Bitmap bmp = new Bitmap(size * px, size * px);
            Color[] stone = new Color[]
            {
                Color.FromArgb(38, 40, 44),
                Color.FromArgb(43, 46, 51),
                Color.FromArgb(33, 35, 39),
                Color.FromArgb(47, 50, 56),
                Color.FromArgb(30, 32, 36),
                Color.FromArgb(41, 44, 48)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int r = Hash2D(x, y, 303);
                    Color c = stone[r % stone.Length];
                    // subtle horizontal strata feel of Minecraft deepslate
                    if ((y % 4 == 0) && (r % 3 == 0))
                    {
                        c = Color.FromArgb(Math.Max(0, c.R - 5), Math.Max(0, c.G - 5), Math.Max(0, c.B - 5));
                    }
                    FillTexel(bmp, x, y, px, c);
                }
            }
            return bmp;
        }

        private static Bitmap BuildDeepslateBricks()
        {
            const int px = 4;
            const int cols = 32; // 128px wide (2 bricks)
            const int rows = 16; // 64px tall (2 courses)
            Bitmap bmp = new Bitmap(cols * px, rows * px);

            Color[] brickBody = new Color[]
            {
                Color.FromArgb(31, 33, 38),
                Color.FromArgb(35, 38, 44),
                Color.FromArgb(28, 30, 35),
                Color.FromArgb(38, 41, 47)
            };
            Color mortar = Color.FromArgb(17, 19, 22);
            Color topEdge = Color.FromArgb(46, 50, 58);

            for (int y = 0; y < rows; y++)
            {
                int course = y / 8;
                int localY = y % 8;
                int xOffset = (course % 2 == 1) ? 8 : 0;

                for (int x = 0; x < cols; x++)
                {
                    int localX = (x + xOffset) % 16;
                    Color c;
                    if (localY == 7 || localX == 15)
                    {
                        c = mortar;
                    }
                    else if (localY == 0)
                    {
                        int r = Hash2D(x, y, 404);
                        c = (r % 4 == 0) ? brickBody[1] : topEdge;
                    }
                    else
                    {
                        int r = Hash2D(x, y, 505);
                        c = brickBody[r % brickBody.Length];
                    }
                    FillTexel(bmp, x, y, px, c);
                }
            }
            return bmp;
        }

        private static Bitmap BuildObsidianSidebar()
        {
            const int px = 4;
            const int size = 24;
            Bitmap bmp = new Bitmap(size * px, size * px);
            Color[] obs = new Color[]
            {
                Color.FromArgb(22, 24, 28),
                Color.FromArgb(26, 28, 33),
                Color.FromArgb(18, 20, 24),
                Color.FromArgb(29, 31, 37)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int r = Hash2D(x, y, 606);
                    Color c = (r % 23 == 0) ? Color.FromArgb(34, 28, 44) : obs[r % obs.Length];
                    FillTexel(bmp, x, y, px, c);
                }
            }
            return bmp;
        }

        private static Bitmap BuildDefaultSteveHead()
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(186, 140, 108)); // skin
                using (SolidBrush hair = new SolidBrush(Color.FromArgb(56, 39, 25)))
                {
                    g.FillRectangle(hair, 0, 0, 16, 4);
                    g.FillRectangle(hair, 0, 4, 2, 2);
                    g.FillRectangle(hair, 14, 4, 2, 2);
                }
                using (SolidBrush white = new SolidBrush(Color.White))
                {
                    g.FillRectangle(white, 2, 7, 2, 2);
                    g.FillRectangle(white, 12, 7, 2, 2);
                }
                using (SolidBrush eye = new SolidBrush(Color.FromArgb(72, 62, 145)))
                {
                    g.FillRectangle(eye, 4, 7, 2, 2);
                    g.FillRectangle(eye, 10, 7, 2, 2);
                }
                using (SolidBrush nose = new SolidBrush(Color.FromArgb(148, 102, 78)))
                {
                    g.FillRectangle(nose, 6, 9, 4, 2);
                }
                using (SolidBrush beard = new SolidBrush(Color.FromArgb(95, 62, 42)))
                {
                    g.FillRectangle(beard, 4, 11, 8, 2);
                    g.FillRectangle(beard, 4, 13, 2, 2);
                    g.FillRectangle(beard, 10, 13, 2, 2);
                }
            }
            return bmp;
        }
    }

    public static class MinecraftAvatarCache
    {
        private static readonly Dictionary<string, Image> MemoryCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public static Image GetCachedOrDefault(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName)) return MinecraftTextures.DefaultSteveHead;
            Image img;
            lock (MemoryCache)
            {
                if (MemoryCache.TryGetValue(playerName, out img) && img != null) return img;
            }
            try
            {
                string file = GetAvatarFilePath(playerName);
                if (File.Exists(file))
                {
                    using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        Image loaded = Image.FromStream(fs);
                        Bitmap copy = new Bitmap(loaded);
                        lock (MemoryCache) { MemoryCache[playerName] = copy; }
                        return copy;
                    }
                }
            }
            catch
            {
            }
            return MinecraftTextures.DefaultSteveHead;
        }

        public static Task<Image> FetchAvatarAsync(string playerName)
        {
            return Task.Run(delegate()
            {
                if (string.IsNullOrWhiteSpace(playerName)) return (Image)MinecraftTextures.DefaultSteveHead;
                Image existing = GetCachedOrDefault(playerName);
                if (existing != MinecraftTextures.DefaultSteveHead) return existing;

                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                    string url = "https://mc-heads.net/avatar/" + Uri.EscapeDataString(playerName.Trim()) + "/24";
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = "MineSyncPro/2.0";
                    req.Timeout = 5000;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream stream = resp.GetResponseStream())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        stream.CopyTo(ms);
                        byte[] bytes = ms.ToArray();
                        if (bytes.Length > 64)
                        {
                            string path = GetAvatarFilePath(playerName);
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            File.WriteAllBytes(path, bytes);
                            using (MemoryStream imgStream = new MemoryStream(bytes))
                            {
                                Bitmap bmp = new Bitmap(Image.FromStream(imgStream));
                                lock (MemoryCache) { MemoryCache[playerName] = bmp; }
                                return (Image)bmp;
                            }
                        }
                    }
                }
                catch
                {
                }
                return (Image)MinecraftTextures.DefaultSteveHead;
            });
        }

        private static string GetAvatarFilePath(string playerName)
        {
            string safe = playerName.Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
            return Path.Combine(ServerConfig.AppDataConfigDir, "avatars", safe + ".png");
        }
    }

    public class MinecraftSurfacePanel : Panel
    {
        private readonly Bitmap _texture;
        private readonly bool _pinTopOnly;

        public MinecraftSurfacePanel(Bitmap texture, bool pinTopOnly)
        {
            _texture = texture;
            _pinTopOnly = pinTopOnly;
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_texture == null)
            {
                base.OnPaintBackground(e);
                return;
            }
            if (_pinTopOnly)
            {
                using (TextureBrush tb = new TextureBrush(_texture, WrapMode.Tile))
                {
                    e.Graphics.FillRectangle(tb, this.ClientRectangle);
                }
                // Subtle darkening overlay + bottom dark trim so header elements pop clearly
                using (SolidBrush shade = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                {
                    e.Graphics.FillRectangle(shade, this.ClientRectangle);
                }
                using (Pen topLine = new Pen(Color.FromArgb(95, 175, 68), 1))
                {
                    e.Graphics.DrawLine(topLine, 0, 0, this.Width, 0);
                }
                using (Pen botLine1 = new Pen(Color.FromArgb(20, 22, 26), 2))
                {
                    e.Graphics.DrawLine(botLine1, 0, this.Height - 2, this.Width, this.Height - 2);
                }
                using (Pen botLine2 = new Pen(Color.FromArgb(10, 11, 13), 1))
                {
                    e.Graphics.DrawLine(botLine2, 0, this.Height - 1, this.Width, this.Height - 1);
                }
            }
            else
            {
                using (TextureBrush tb = new TextureBrush(_texture, WrapMode.Tile))
                {
                    e.Graphics.FillRectangle(tb, this.ClientRectangle);
                }
            }
        }
    }

    public class ShadowLabel : Label
    {
        public Color ShadowColor { get; set; }
        public bool DrawUnderline { get; set; }

        public ShadowLabel()
        {
            this.DoubleBuffered = true;
            this.BackColor = Color.Transparent;
            this.ShadowColor = Color.FromArgb(220, 0, 0, 0);
            this.UseMnemonic = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            if (this.TextAlign == ContentAlignment.MiddleCenter || this.TextAlign == ContentAlignment.TopCenter)
            {
                flags |= TextFormatFlags.HorizontalCenter;
            }
            else if (this.TextAlign == ContentAlignment.MiddleRight || this.TextAlign == ContentAlignment.TopRight)
            {
                flags |= TextFormatFlags.Right;
            }
            else
            {
                flags |= TextFormatFlags.Left;
            }
            if (this.TextAlign == ContentAlignment.MiddleLeft || this.TextAlign == ContentAlignment.MiddleCenter || this.TextAlign == ContentAlignment.MiddleRight)
            {
                flags |= TextFormatFlags.VerticalCenter;
            }

            Rectangle shadowRect = new Rectangle(this.ClientRectangle.X + 2, this.ClientRectangle.Y + 2, this.ClientRectangle.Width, this.ClientRectangle.Height);
            TextRenderer.DrawText(e.Graphics, this.Text, this.Font, shadowRect, ShadowColor, flags);
            TextRenderer.DrawText(e.Graphics, this.Text, this.Font, this.ClientRectangle, this.ForeColor, flags);

            if (DrawUnderline)
            {
                Size sz = TextRenderer.MeasureText(e.Graphics, this.Text, this.Font, this.ClientSize, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                int textW = Math.Min(this.Width - 4, sz.Width);
                int startX = 0;
                if (this.TextAlign == ContentAlignment.MiddleCenter || this.TextAlign == ContentAlignment.TopCenter || this.TextAlign == ContentAlignment.BottomCenter)
                {
                    startX = Math.Max(0, (this.Width - textW) / 2);
                }
                else if (this.TextAlign == ContentAlignment.MiddleRight || this.TextAlign == ContentAlignment.TopRight || this.TextAlign == ContentAlignment.BottomRight)
                {
                    startX = Math.Max(0, this.Width - textW);
                }

                int y;
                if (this.TextAlign == ContentAlignment.MiddleLeft || this.TextAlign == ContentAlignment.MiddleCenter || this.TextAlign == ContentAlignment.MiddleRight)
                {
                    y = Math.Min(this.Height - 3, (this.Height + sz.Height) / 2 + 1);
                }
                else
                {
                    y = Math.Min(this.Height - 3, sz.Height + 1);
                }

                using (Pen sp = new Pen(ShadowColor, 2))
                {
                    e.Graphics.DrawLine(sp, startX + 2, y + 1, startX + textW + 2, y + 1);
                }
                using (Pen up = new Pen(this.ForeColor, 2))
                {
                    e.Graphics.DrawLine(up, startX, y, startX + textW, y);
                }
            }
        }
    }

    public class CardPanel : Panel
    {
        public CardPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.BackColor = Theme.BgCard;
            this.Padding = new Padding(14);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (TextureBrush tb = new TextureBrush(MinecraftTextures.DeepslateBricks, WrapMode.Tile))
            {
                e.Graphics.FillRectangle(tb, this.ClientRectangle);
            }
            // Subtle dark scrim so text & inputs stay super readable
            using (SolidBrush scrim = new SolidBrush(Color.FromArgb(46, 10, 11, 14)))
            {
                e.Graphics.FillRectangle(scrim, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int w = Math.Max(4, this.Width);
            int h = Math.Max(4, this.Height);

            // Outer 1px black Minecraft frame
            using (Pen outer = new Pen(Color.FromArgb(10, 11, 13), 1))
            {
                e.Graphics.DrawRectangle(outer, 0, 0, w - 1, h - 1);
            }
            // Inner stone bevel (light top/left, dark bottom/right)
            using (Pen hi = new Pen(Color.FromArgb(84, 92, 104), 1))
            {
                e.Graphics.DrawLine(hi, 1, 1, w - 2, 1);
                e.Graphics.DrawLine(hi, 1, 1, 1, h - 2);
            }
            using (Pen lo = new Pen(Color.FromArgb(20, 22, 26), 1))
            {
                e.Graphics.DrawLine(lo, 1, h - 2, w - 2, h - 2);
                e.Graphics.DrawLine(lo, w - 2, 1, w - 2, h - 2);
            }
        }
    }

    public class AwardCardPanel : Panel
    {
        private bool _hovered;
        public string AwardTitle { get; set; }
        public string WinnerName { get; set; }
        public string StatPrefix { get; set; }
        public string StatValue { get; set; }
        public Color AccentColor { get; set; }
        public Image AvatarImage { get; set; }

        public AwardCardPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.Cursor = Cursors.Hand;
            this.AccentColor = Theme.Cyan;
            this.AvatarImage = MinecraftTextures.DefaultSteveHead;
            AwardTitle = "";
            WinnerName = "";
            StatPrefix = "";
            StatValue = "";
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            this.Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = this.Width;
            int h = this.Height;
            if (w <= 4 || h <= 4) return;

            using (TextureBrush tb = new TextureBrush(MinecraftTextures.DeepslateBricks, WrapMode.Tile))
            {
                g.FillRectangle(tb, this.ClientRectangle);
            }
            using (SolidBrush scrim = new SolidBrush(Color.FromArgb(_hovered ? 24 : 52, 8, 9, 12)))
            {
                g.FillRectangle(scrim, this.ClientRectangle);
            }

            // Outer black border + inner FezzyCraft stone bevel
            using (Pen outer = new Pen(Color.FromArgb(10, 11, 13), 1))
            {
                g.DrawRectangle(outer, 0, 0, w - 1, h - 1);
            }
            Color bevelHi = _hovered ? Theme.Gold : Color.FromArgb(92, 100, 114);
            using (Pen hi = new Pen(bevelHi, 1))
            {
                g.DrawRectangle(hi, 1, 1, w - 3, h - 3);
            }

            // 1. Award Title (Aqua + hard black drop shadow)
            Rectangle titleRect = new Rectangle(8, 7, w - 16, 22);
            TextFormatFlags centerFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, AwardTitle, Theme.FontBold, new Rectangle(titleRect.X + 2, titleRect.Y + 2, titleRect.Width, titleRect.Height), Color.Black, centerFlags);
            TextRenderer.DrawText(g, AwardTitle, Theme.FontBold, titleRect, AccentColor, centerFlags);

            // 2. Player Avatar + Winner Name
            bool hasWinner = !string.IsNullOrWhiteSpace(WinnerName);
            string displayWinner = hasWinner ? WinnerName : "(ninguém)";
            Size nameSize = TextRenderer.MeasureText(g, displayWinner, Theme.FontSmall, new Size(w - 40, 20), TextFormatFlags.NoPrefix);
            int avatarSize = hasWinner ? 18 : 0;
            int gap = hasWinner ? 6 : 0;
            int totalMidW = avatarSize + gap + nameSize.Width;
            int startX = Math.Max(8, (w - totalMidW) / 2);
            int midY = 33;

            if (hasWinner && AvatarImage != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(AvatarImage, new Rectangle(startX, midY, avatarSize, avatarSize));
                using (Pen avBorder = new Pen(Color.FromArgb(15, 17, 20), 1))
                {
                    g.DrawRectangle(avBorder, startX, midY, avatarSize - 1, avatarSize - 1);
                }
            }

            Rectangle nameRect = new Rectangle(startX + avatarSize + gap, midY - 1, Math.Max(10, w - (startX + avatarSize + gap) - 8), 20);
            Color nameColor = hasWinner ? Color.FromArgb(147, 197, 253) : Theme.TextDim;
            TextRenderer.DrawText(g, displayWinner, Theme.FontSmall, new Rectangle(nameRect.X + 1, nameRect.Y + 1, nameRect.Width, nameRect.Height), Color.Black, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, displayWinner, Theme.FontSmall, nameRect, nameColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            // 3. Stat Label + Gold Value (exactly like FezzyCraft!)
            int botY = 56;
            if (hasWinner && !string.IsNullOrEmpty(StatValue))
            {
                string prefix = (StatPrefix ?? "") + " ";
                Size pSz = TextRenderer.MeasureText(g, prefix, Theme.FontSmall, new Size(w - 16, 20), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                Size vSz = TextRenderer.MeasureText(g, StatValue, Theme.FontSmall, new Size(w - 16, 20), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                int bx = Math.Max(6, (w - (pSz.Width + vSz.Width)) / 2);

                TextRenderer.DrawText(g, prefix, Theme.FontSmall, new Point(bx + 1, botY + 1), Color.Black, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, prefix, Theme.FontSmall, new Point(bx, botY), Theme.TextPrimary, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

                int vx = bx + pSz.Width;
                TextRenderer.DrawText(g, StatValue, Theme.FontSmall, new Point(vx + 1, botY + 1), Color.Black, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, StatValue, Theme.FontSmall, new Point(vx, botY), Theme.Gold, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
            else
            {
                Rectangle emptyRect = new Rectangle(6, botY, w - 12, 18);
                TextRenderer.DrawText(g, StatPrefix ?? "", Theme.FontSmall, emptyRect, Theme.TextDim, centerFlags);
            }
        }
    }

    public class StyledButton : Button
    {
        public Color ActiveBackColor { get; set; }
        public Color ActiveForeColor { get; set; }

        private bool _hovered;
        private bool _pressed;

        private static readonly Color DisabledBackColor = Color.FromArgb(32, 35, 40);
        private static readonly Color DisabledBorderColor = Color.FromArgb(52, 56, 64);
        private static readonly Color DisabledForeColor = Color.FromArgb(92, 98, 110);

        public StyledButton(Color activeBackColor, Color activeForeColor)
        {
            this.DoubleBuffered = true;
            ActiveBackColor = activeBackColor;
            ActiveForeColor = activeForeColor;
            ApplyStateColors();
        }

        private void ApplyStateColors()
        {
            if (this.Enabled)
            {
                this.BackColor = ActiveBackColor;
                this.ForeColor = ActiveForeColor;
                this.FlatAppearance.BorderColor = ControlPaint.Light(ActiveBackColor, 0.25f);
            }
            else
            {
                this.BackColor = DisabledBackColor;
                this.ForeColor = DisabledForeColor;
                this.FlatAppearance.BorderColor = DisabledBorderColor;
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ApplyStateColors();
            this.Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            this.Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            _pressed = false;
            this.Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                this.Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _pressed = false;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            int w = this.Width;
            int h = this.Height;
            if (w <= 2 || h <= 2) return;

            if (!this.Enabled)
            {
                using (SolidBrush bg = new SolidBrush(DisabledBackColor))
                {
                    g.FillRectangle(bg, this.ClientRectangle);
                }
                using (Pen outer = new Pen(Color.FromArgb(14, 15, 18), 1))
                {
                    g.DrawRectangle(outer, 0, 0, w - 1, h - 1);
                }
                using (Pen inner = new Pen(DisabledBorderColor, 1))
                {
                    g.DrawRectangle(inner, 1, 1, w - 3, h - 3);
                }
                TextRenderer.DrawText(
                    g,
                    this.Text,
                    this.Font,
                    this.ClientRectangle,
                    DisabledForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis
                );
                return;
            }

            Color fill = ActiveBackColor;
            if (_pressed)
            {
                fill = ControlPaint.Dark(ActiveBackColor, 0.14f);
            }
            else if (_hovered)
            {
                fill = ControlPaint.Light(ActiveBackColor, 0.14f);
            }

            using (SolidBrush bg = new SolidBrush(fill))
            {
                g.FillRectangle(bg, this.ClientRectangle);
            }

            // Minecraft 3D Bevel: bright top/left, dark bottom/right, 1px black outer border
            Color hiColor = _pressed ? ControlPaint.Dark(fill, 0.35f) : ControlPaint.Light(fill, 0.34f);
            Color loColor = _pressed ? ControlPaint.Light(fill, 0.20f) : ControlPaint.Dark(fill, 0.42f);

            using (Pen hiPen = new Pen(hiColor, 2))
            {
                g.DrawLine(hiPen, 1, 2, w - 2, 2);
                g.DrawLine(hiPen, 2, 1, 2, h - 2);
            }
            using (Pen loPen = new Pen(loColor, 2))
            {
                g.DrawLine(loPen, 1, h - 2, w - 2, h - 2);
                g.DrawLine(loPen, w - 2, 1, w - 2, h - 2);
            }
            if (_hovered)
            {
                using (Pen hoverRim = new Pen(Color.FromArgb(145, 255, 255, 255), 1))
                {
                    g.DrawRectangle(hoverRim, 1, 1, w - 3, h - 3);
                }
            }
            using (Pen outer = new Pen(Color.FromArgb(8, 9, 11), 1))
            {
                g.DrawRectangle(outer, 0, 0, w - 1, h - 1);
            }

            Rectangle textRect = this.ClientRectangle;
            if (_pressed)
            {
                textRect = new Rectangle(1, 1, w - 1, h - 1);
            }
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            if (this.Text.IndexOf('\n') >= 0)
            {
                flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
            }

            Rectangle shadowRect = new Rectangle(textRect.X + 1, textRect.Y + 1, textRect.Width, textRect.Height);
            TextRenderer.DrawText(g, this.Text, this.Font, shadowRect, Color.FromArgb(180, 0, 0, 0), flags);
            TextRenderer.DrawText(g, this.Text, this.Font, textRect, this.ForeColor, flags);
        }
    }

    public class DarkTextBox : TextBox
    {
        private const int WmPaint = 0x000F;
        private const int WmNcPaint = 0x0085;
        private const int WmSetFocus = 0x0007;
        private const int WmKillFocus = 0x0008;
        private const int WmMouseMove = 0x0200;
        private const int WmMouseLeave = 0x02A3;
        private const int EmSetMargins = 0x00D3;
        private const int EcLeftMargin = 0x0001;
        private const int EcRightMargin = 0x0002;

        private bool _hovered;

        public DarkTextBox()
        {
            this.BackColor = Theme.InputSurface;
            this.ForeColor = Theme.TextPrimary;
            this.BorderStyle = BorderStyle.FixedSingle;
            this.Font = Theme.FontBase;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyInnerMargins();
        }

        private void ApplyInnerMargins()
        {
            try
            {
                if (this.IsHandleCreated)
                {
                    int margins = (8 & 0xFFFF) | ((8 & 0xFFFF) << 16);
                    Theme.SendMessageInt(this.Handle, EmSetMargins, (IntPtr)(EcLeftMargin | EcRightMargin), (IntPtr)margins);
                }
            }
            catch
            {
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            PaintBorder();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            PaintBorder();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            PaintBorder();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            PaintBorder();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WmPaint || m.Msg == WmNcPaint || m.Msg == WmSetFocus || m.Msg == WmKillFocus || m.Msg == WmMouseMove || m.Msg == WmMouseLeave)
            {
                PaintBorder();
            }
        }

        private void PaintBorder()
        {
            if (!this.IsHandleCreated || this.IsDisposed) return;
            Color borderColor = this.Focused
                ? Theme.Emerald
                : (_hovered ? Theme.BorderHover : Theme.Border);
            Theme.DrawControlWindowBorder(this.Handle, this.Width, this.Height, borderColor);
        }
    }

    public class DarkComboBox : ComboBox
    {
        private const int WmPaint = 0x000F;
        private const int WmNcPaint = 0x0085;
        private const int WmPrintClient = 0x0318;
        private const int WmSetFocus = 0x0007;
        private const int WmKillFocus = 0x0008;
        private const int WmEnable = 0x000A;
        private const int WmMouseMove = 0x0200;
        private const int WmLButtonDown = 0x0201;
        private const int WmLButtonUp = 0x0202;
        private const int WmMouseWheel = 0x020A;
        private const int WmCaptureChanged = 0x0215;
        private const int WmMouseLeave = 0x02A3;
        private const int CbSetCurSel = 0x014E;

        private bool _hovered;

        public DarkComboBox()
        {
            this.DrawMode = DrawMode.OwnerDrawFixed;
            this.DropDownStyle = ComboBoxStyle.DropDownList;
            this.FlatStyle = FlatStyle.Flat;
            this.ItemHeight = 19;
            this.BackColor = Theme.InputSurface;
            this.ForeColor = Theme.TextPrimary;
            this.Cursor = Cursors.Hand;
            this.IntegralHeight = false;
            this.MaxDropDownItems = 10;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            PaintCustomOverlay();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            PaintCustomOverlay();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            PaintCustomOverlay();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            PaintCustomOverlay();
        }

        protected override void OnDropDown(EventArgs e)
        {
            base.OnDropDown(e);
            PaintCustomOverlay();
        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            PaintCustomOverlay();
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            PaintCustomOverlay();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            bool isEditBox = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color bgColor;
            if (isEditBox)
            {
                bgColor = Theme.InputSurface;
            }
            else if (isSelected)
            {
                bgColor = Color.FromArgb(44, 96, 32);
            }
            else
            {
                bgColor = Color.FromArgb(24, 26, 31);
            }

            using (SolidBrush bgBrush = new SolidBrush(bgColor))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            if (!isEditBox && isSelected)
            {
                using (SolidBrush accent = new SolidBrush(Theme.Emerald))
                {
                    e.Graphics.FillRectangle(accent, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
                }
            }

            if (e.Index >= 0 && e.Index < this.Items.Count)
            {
                string text = this.GetItemText(this.Items[e.Index]);
                Rectangle textRect = new Rectangle(
                    e.Bounds.X + 6,
                    e.Bounds.Y,
                    Math.Max(1, e.Bounds.Width - 10),
                    e.Bounds.Height
                );
                Color fg = (!isEditBox && isSelected) ? Color.White : Theme.TextPrimary;
                TextRenderer.DrawText(
                    e.Graphics,
                    text,
                    this.Font,
                    textRect,
                    fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis
                );
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmMouseWheel && !this.DroppedDown)
            {
                int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
                Theme.ScrollParentContainer(this, delta);
                return;
            }

            base.WndProc(ref m);

            if (m.Msg == WmPaint || m.Msg == WmNcPaint || m.Msg == WmPrintClient ||
                m.Msg == WmMouseMove || m.Msg == WmMouseLeave ||
                m.Msg == WmLButtonDown || m.Msg == WmLButtonUp ||
                m.Msg == WmSetFocus || m.Msg == WmKillFocus ||
                m.Msg == WmCaptureChanged || m.Msg == WmEnable || m.Msg == CbSetCurSel)
            {
                PaintCustomOverlay();
            }
        }

        private void PaintCustomOverlay()
        {
            if (!this.IsHandleCreated || this.IsDisposed) return;
            int w = this.Width;
            int h = this.Height;
            if (w <= 6 || h <= 6) return;

            IntPtr hdc = Theme.GetWindowDC(this.Handle);
            if (hdc == IntPtr.Zero) return;
            try
            {
                using (Graphics g = Graphics.FromHdc(hdc))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;

                    using (SolidBrush frameBrush = new SolidBrush(Theme.InputSurface))
                    {
                        g.FillRectangle(frameBrush, 0, 0, w, 3);
                        g.FillRectangle(frameBrush, 0, h - 3, w, 3);
                        g.FillRectangle(frameBrush, 0, 0, 3, h);
                    }

                    int btnW = 22;
                    Rectangle btnRect = new Rectangle(w - btnW, 1, btnW - 1, h - 2);
                    Color btnBg = (this.DroppedDown || _hovered)
                        ? Theme.InputBtnHover
                        : Theme.InputBtnBg;
                    using (SolidBrush btnBrush = new SolidBrush(btnBg))
                    {
                        g.FillRectangle(btnBrush, btnRect);
                    }

                    using (Pen sepPen = new Pen(Theme.Border, 1))
                    {
                        g.DrawLine(sepPen, btnRect.X, 1, btnRect.X, h - 2);
                    }

                    float cx = btnRect.X + btnRect.Width / 2f;
                    float cy = btnRect.Y + btnRect.Height / 2f;
                    Color arrowColor = (this.DroppedDown || this.Focused || _hovered) ? Theme.Emerald : Theme.TextMuted;
                    using (Pen arrowPen = new Pen(arrowColor, 1.7f))
                    {
                        arrowPen.StartCap = LineCap.Round;
                        arrowPen.EndCap = LineCap.Round;
                        arrowPen.LineJoin = LineJoin.Round;
                        if (this.DroppedDown)
                        {
                            g.DrawLines(arrowPen, new PointF[]
                            {
                                new PointF(cx - 4f, cy + 1.8f),
                                new PointF(cx, cy - 2f),
                                new PointF(cx + 4f, cy + 1.8f)
                            });
                        }
                        else
                        {
                            g.DrawLines(arrowPen, new PointF[]
                            {
                                new PointF(cx - 4f, cy - 1.8f),
                                new PointF(cx, cy + 2f),
                                new PointF(cx + 4f, cy - 1.8f)
                            });
                        }
                    }

                    Color borderColor = (this.DroppedDown || this.Focused)
                        ? Theme.Emerald
                        : (_hovered ? Theme.BorderHover : Theme.Border);
                    using (Pen borderPen = new Pen(borderColor, 1))
                    {
                        g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
                    }
                }
            }
            catch
            {
            }
            finally
            {
                Theme.ReleaseDC(this.Handle, hdc);
            }
        }
    }

    public class DarkNumericUpDown : NumericUpDown
    {
        private const int WmPaint = 0x000F;
        private const int WmNcPaint = 0x0085;
        private const int WmSetFocus = 0x0007;
        private const int WmKillFocus = 0x0008;
        private const int EmSetMargins = 0x00D3;
        private const int EcLeftMargin = 0x0001;

        private UpDownButtonsPainter _buttonsPainter;
        private bool _hovered;

        public DarkNumericUpDown()
        {
            this.BackColor = Theme.InputSurface;
            this.ForeColor = Theme.TextPrimary;
            this.BorderStyle = BorderStyle.FixedSingle;
            this.Font = Theme.FontBase;

            if (this.Controls.Count > 1)
            {
                this.Controls[1].BackColor = Theme.InputSurface;
                this.Controls[1].ForeColor = Theme.TextPrimary;
                this.Controls[1].HandleCreated += delegate { ApplyEditMargin(); };
                this.Controls[1].MouseEnter += delegate { _hovered = true; PaintOuterBorder(); };
                this.Controls[1].MouseLeave += delegate { _hovered = false; PaintOuterBorder(); };
                this.Controls[1].GotFocus += delegate { PaintOuterBorder(); };
                this.Controls[1].LostFocus += delegate { PaintOuterBorder(); };
            }
            if (this.Controls.Count > 0)
            {
                this.Controls[0].Cursor = Cursors.Hand;
                this.Controls[0].MouseEnter += delegate { _hovered = true; PaintOuterBorder(); };
                this.Controls[0].MouseLeave += delegate { _hovered = false; PaintOuterBorder(); };
                this.Controls[0].HandleCreated += delegate { AttachButtonsPainter(); };
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AttachButtonsPainter();
            ApplyEditMargin();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            ApplyEditMargin();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (this.Visible)
            {
                ApplyEditMargin();
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            DetachButtonsPainter();
            base.OnHandleDestroyed(e);
        }

        private void ApplyEditMargin()
        {
            try
            {
                if (this.Controls.Count > 1 && this.Controls[1].IsHandleCreated)
                {
                    Theme.SendMessageInt(this.Controls[1].Handle, EmSetMargins, (IntPtr)EcLeftMargin, (IntPtr)7);
                }
            }
            catch
            {
            }
        }

        private void AttachButtonsPainter()
        {
            if (this.Controls.Count == 0 || !this.Controls[0].IsHandleCreated) return;
            DetachButtonsPainter();
            _buttonsPainter = new UpDownButtonsPainter(this, this.Controls[0]);
        }

        private void DetachButtonsPainter()
        {
            if (_buttonsPainter != null)
            {
                _buttonsPainter.ReleaseHandle();
                _buttonsPainter = null;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandledMouseEventArgs hme = e as HandledMouseEventArgs;
            if (hme != null)
            {
                hme.Handled = true;
            }
            Theme.ScrollParentContainer(this, e.Delta);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WmPaint || m.Msg == WmNcPaint || m.Msg == WmSetFocus || m.Msg == WmKillFocus)
            {
                PaintOuterBorder();
            }
        }

        public void PaintOuterBorder()
        {
            if (!this.IsHandleCreated || this.IsDisposed) return;
            bool isFocused = this.Focused || this.ContainsFocus;
            Color borderColor = isFocused
                ? Theme.Emerald
                : (_hovered ? Theme.BorderHover : Theme.Border);
            Theme.DrawControlWindowBorder(this.Handle, this.Width, this.Height, borderColor);
        }

        private class UpDownButtonsPainter : NativeWindow
        {
            private const int WmPaint = 0x000F;
            private const int WmNcPaint = 0x0085;
            private const int WmEnable = 0x000A;
            private const int WmMouseMove = 0x0200;
            private const int WmLButtonDown = 0x0201;
            private const int WmLButtonUp = 0x0202;
            private const int WmMouseLeave = 0x02A3;

            private readonly DarkNumericUpDown _owner;
            private readonly Control _target;
            private int _hoverHalf; // 0 = none, 1 = top, 2 = bottom

            public UpDownButtonsPainter(DarkNumericUpDown owner, Control target)
            {
                _owner = owner;
                _target = target;
                this.AssignHandle(target.Handle);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WmMouseMove)
                {
                    int y = (short)((m.LParam.ToInt64() >> 16) & 0xFFFF);
                    _hoverHalf = (y < _target.Height / 2) ? 1 : 2;
                }
                else if (m.Msg == WmMouseLeave)
                {
                    _hoverHalf = 0;
                }

                base.WndProc(ref m);

                if (m.Msg == WmPaint || m.Msg == WmNcPaint || m.Msg == WmEnable ||
                    m.Msg == WmMouseMove || m.Msg == WmMouseLeave ||
                    m.Msg == WmLButtonDown || m.Msg == WmLButtonUp)
                {
                    PaintButtons();
                    _owner.PaintOuterBorder();
                }
            }

            private void PaintButtons()
            {
                if (this.Handle == IntPtr.Zero || _target.IsDisposed) return;
                int w = _target.Width;
                int h = _target.Height;
                if (w <= 4 || h <= 4) return;

                IntPtr hdc = Theme.GetWindowDC(this.Handle);
                if (hdc == IntPtr.Zero) return;
                try
                {
                    using (Graphics g = Graphics.FromHdc(hdc))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        int mid = h / 2;

                        Color topBg = (_hoverHalf == 1) ? Theme.InputBtnHover : Theme.InputBtnBg;
                        Color botBg = (_hoverHalf == 2) ? Theme.InputBtnHover : Theme.InputBtnBg;

                        using (SolidBrush topBrush = new SolidBrush(topBg))
                        {
                            g.FillRectangle(topBrush, 0, 0, w, mid);
                        }
                        using (SolidBrush botBrush = new SolidBrush(botBg))
                        {
                            g.FillRectangle(botBrush, 0, mid, w, h - mid);
                        }

                        using (Pen sep = new Pen(Theme.Border, 1))
                        {
                            g.DrawLine(sep, 0, 0, 0, h);
                            g.DrawLine(sep, 1, mid, w - 1, mid);
                        }

                        float cx = (w + 1) / 2f;
                        float topCy = mid / 2f;
                        float botCy = mid + (h - mid) / 2f;

                        DrawChevron(g, cx, topCy, true, (_hoverHalf == 1) ? Theme.Emerald : Theme.TextMuted);
                        DrawChevron(g, cx, botCy, false, (_hoverHalf == 2) ? Theme.Emerald : Theme.TextMuted);
                    }
                }
                catch
                {
                }
                finally
                {
                    Theme.ReleaseDC(this.Handle, hdc);
                }
            }

            private static void DrawChevron(Graphics g, float cx, float cy, bool up, Color color)
            {
                using (Pen p = new Pen(color, 1.5f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    if (up)
                    {
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 3.2f, cy + 1.4f),
                            new PointF(cx, cy - 1.6f),
                            new PointF(cx + 3.2f, cy + 1.4f)
                        });
                    }
                    else
                    {
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 3.2f, cy - 1.4f),
                            new PointF(cx, cy + 1.6f),
                            new PointF(cx + 3.2f, cy - 1.4f)
                        });
                    }
                }
            }
        }
    }

    public static class Theme
    {
        public static readonly Color BgBase = Color.FromArgb(34, 36, 40);
        public static readonly Color BgSidebar = Color.FromArgb(22, 24, 28);
        public static readonly Color BgCard = Color.FromArgb(30, 32, 37);
        public static readonly Color BgElevated = Color.FromArgb(52, 56, 64);
        public static readonly Color BgInput = Color.FromArgb(16, 18, 21);
        public static readonly Color InputSurface = Color.FromArgb(20, 22, 26);
        public static readonly Color InputBtnBg = Color.FromArgb(42, 46, 54);
        public static readonly Color InputBtnHover = Color.FromArgb(58, 64, 74);
        public static readonly Color Border = Color.FromArgb(74, 80, 92);
        public static readonly Color BorderHover = Color.FromArgb(120, 130, 148);

        public static readonly Color TextPrimary = Color.FromArgb(245, 247, 250);
        public static readonly Color TextMuted = Color.FromArgb(174, 182, 194);
        public static readonly Color TextDim = Color.FromArgb(124, 132, 144);

        public static readonly Color Emerald = Color.FromArgb(85, 255, 85);
        public static readonly Color EmeraldDark = Color.FromArgb(60, 133, 39);
        public static readonly Color Cyan = Color.FromArgb(110, 186, 255);
        public static readonly Color Gold = Color.FromArgb(255, 255, 85);
        public static readonly Color Amber = Color.FromArgb(202, 122, 14);
        public static readonly Color Rose = Color.FromArgb(196, 45, 45);
        public static readonly Color Crimson = Color.FromArgb(138, 28, 28);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int AddFontResourceEx(string lpszFilename, uint fl, IntPtr pdv);

        private const uint FrPrivate = 0x10;
        private static readonly PrivateFontCollection BundledFonts = new PrivateFontCollection();
        private static readonly Dictionary<string, FontFamily> BundledFamilies = LoadBundledFonts();
        private static readonly HashSet<string> InstalledFonts = LoadInstalledFonts();

        private static Dictionary<string, FontFamily> LoadBundledFonts()
        {
            Dictionary<string, FontFamily> map = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string fontsDir = Path.Combine(ServerConfig.AppDataConfigDir, "fonts");
                Directory.CreateDirectory(fontsDir);

                Assembly asm = Assembly.GetExecutingAssembly();
                string[] resources = new string[] { "NVIDIASans_Rg.ttf", "NVIDIASans_Md.ttf", "NVIDIASans_Bd.ttf" };
                foreach (string resName in resources)
                {
                    try
                    {
                        string dstPath = Path.Combine(fontsDir, resName);
                        using (Stream stream = asm.GetManifestResourceStream(resName))
                        {
                            if (stream != null)
                            {
                                bool needWrite = !File.Exists(dstPath) || new FileInfo(dstPath).Length != stream.Length;
                                if (needWrite)
                                {
                                    using (FileStream fs = new FileStream(dstPath, FileMode.Create, FileAccess.Write, FileShare.Read))
                                    {
                                        stream.CopyTo(fs);
                                    }
                                }
                            }
                        }

                        if (File.Exists(dstPath))
                        {
                            AddFontResourceEx(dstPath, FrPrivate, IntPtr.Zero);
                            BundledFonts.AddFontFile(dstPath);
                        }
                    }
                    catch
                    {
                    }
                }

                foreach (FontFamily fam in BundledFonts.Families)
                {
                    map[fam.Name] = fam;
                }
            }
            catch
            {
            }
            return map;
        }

        private static HashSet<string> LoadInstalledFonts()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (InstalledFontCollection col = new InstalledFontCollection())
                {
                    foreach (FontFamily fam in col.Families)
                    {
                        set.Add(fam.Name);
                    }
                }
            }
            catch
            {
            }
            return set;
        }

        public static Font PickFont(string[] preferred, float size, FontStyle style, string fallback)
        {
            foreach (string name in preferred)
            {
                FontFamily bundled;
                if (BundledFamilies.TryGetValue(name, out bundled))
                {
                    try
                    {
                        FontStyle effStyle = bundled.IsStyleAvailable(style) ? style : FontStyle.Regular;
                        return new Font(bundled, size, effStyle);
                    }
                    catch
                    {
                    }
                }
                if (InstalledFonts.Contains(name))
                {
                    try
                    {
                        return new Font(name, size, style);
                    }
                    catch
                    {
                    }
                }
            }
            return new Font(fallback, size, style);
        }

        public static readonly Font FontBase = PickFont(new string[] { "NVIDIA Sans", "Segoe UI" }, 9.5f, FontStyle.Regular, "Segoe UI");
        public static readonly Font FontBold = PickFont(new string[] { "NVIDIA Sans Medium", "NVIDIA Sans", "Segoe UI Semibold", "Segoe UI" }, 9.75f, FontStyle.Regular, "Segoe UI");
        public static readonly Font FontTitle = PickFont(new string[] { "NVIDIA Sans", "Segoe UI" }, 12.25f, FontStyle.Bold, "Segoe UI");
        public static readonly Font FontBrand = PickFont(new string[] { "NVIDIA Sans", "Segoe UI" }, 15.5f, FontStyle.Bold, "Segoe UI");
        public static readonly Font FontSmall = PickFont(new string[] { "NVIDIA Sans", "Segoe UI" }, 8.75f, FontStyle.Regular, "Segoe UI");
        public static readonly Font FontMono = PickFont(new string[] { "Cascadia Mono", "Cascadia Code", "Ubuntu Sans Mono", "Consolas" }, 9.5f, FontStyle.Regular, "Consolas");

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        public static extern IntPtr SendMessageInt(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        private const int EmSetCueBanner = 0x1501;

        public static void DrawControlWindowBorder(IntPtr handle, int width, int height, Color borderColor)
        {
            if (handle == IntPtr.Zero || width <= 2 || height <= 2) return;
            IntPtr hdc = GetWindowDC(handle);
            if (hdc == IntPtr.Zero) return;
            try
            {
                using (Graphics g = Graphics.FromHdc(hdc))
                using (Pen p = new Pen(borderColor, 1))
                {
                    g.DrawRectangle(p, 0, 0, width - 1, height - 1);
                }
            }
            catch
            {
            }
            finally
            {
                ReleaseDC(handle, hdc);
            }
        }

        public static void ApplyDarkTitleBar(Form form)
        {
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(form.Handle, 20, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, 19, ref useDark, sizeof(int));
                }
            }
            catch
            {
            }
        }

        public static void SetPlaceholder(TextBox tb, string placeholder)
        {
            try
            {
                if (tb.IsHandleCreated)
                {
                    SendMessage(tb.Handle, EmSetCueBanner, (IntPtr)1, placeholder ?? "");
                }
                else
                {
                    tb.HandleCreated += delegate
                    {
                        SendMessage(tb.Handle, EmSetCueBanner, (IntPtr)1, placeholder ?? "");
                    };
                }
            }
            catch
            {
            }
        }

        public static Panel CreateCardHeader(string title, string subtitle, Control rightControl)
        {
            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Top;
            header.Height = string.IsNullOrEmpty(subtitle) ? 34 : 50;
            header.BackColor = Color.Transparent;
            header.ColumnCount = 2;
            header.RowCount = 1;
            header.Margin = new Padding(0);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            Panel textStack = new Panel();
            textStack.Size = new Size(100, 44);
            textStack.BackColor = Color.Transparent;
            textStack.Margin = new Padding(0);
            textStack.Dock = DockStyle.Fill;

            ShadowLabel lblTitle = new ShadowLabel();
            lblTitle.Text = title;
            lblTitle.Font = FontTitle;
            lblTitle.ForeColor = TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 0);
            textStack.Controls.Add(lblTitle);

            if (!string.IsNullOrEmpty(subtitle))
            {
                Label lblSub = new Label();
                lblSub.Text = subtitle;
                lblSub.UseMnemonic = false;
                lblSub.BackColor = Color.Transparent;
                lblSub.Font = FontSmall;
                lblSub.ForeColor = TextMuted;
                lblSub.AutoSize = true;
                lblSub.Location = new Point(0, 24);
                textStack.Controls.Add(lblSub);
            }

            header.Controls.Add(textStack, 0, 0);
            if (rightControl != null)
            {
                rightControl.Margin = new Padding(0);
                rightControl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                header.Controls.Add(rightControl, 1, 0);
            }

            return header;
        }

        public static Button CreateButton(string text, Color backColor, Color foreColor)
        {
            StyledButton btn = new StyledButton(backColor, foreColor);
            btn.Text = text;
            btn.UseMnemonic = false;
            btn.Font = FontBold;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = ControlPaint.Light(backColor, 0.25f);
            btn.Cursor = Cursors.Hand;
            btn.Height = 36;
            return btn;
        }

        public static TextBox CreateTextBox(bool readOnly)
        {
            DarkTextBox tb = new DarkTextBox();
            tb.ReadOnly = readOnly;
            return tb;
        }

        public static void ScrollParentContainer(Control ctrl, int delta)
        {
            if (ctrl == null) return;
            Control p = ctrl.Parent;
            while (p != null)
            {
                ScrollableControl sc = p as ScrollableControl;
                if (sc != null && sc.AutoScroll && sc.VerticalScroll.Visible)
                {
                    int step = (delta > 0) ? -48 : 48;
                    int nextY = -sc.AutoScrollPosition.Y + step;
                    if (nextY < 0) nextY = 0;
                    if (nextY > sc.VerticalScroll.Maximum) nextY = sc.VerticalScroll.Maximum;
                    sc.AutoScrollPosition = new Point(-sc.AutoScrollPosition.X, nextY);
                    return;
                }
                p = p.Parent;
            }
        }

        public static ComboBox CreateComboBox()
        {
            DarkComboBox cb = new DarkComboBox();
            cb.Font = FontBase;
            return cb;
        }

        public static NumericUpDown CreateNumericUpDown(int min, int max, int val)
        {
            DarkNumericUpDown num = new DarkNumericUpDown();
            num.Minimum = min;
            num.Maximum = max;
            num.Value = Math.Max(min, Math.Min(max, val));
            return num;
        }

        public static Label CreateLabel(string text, Font font, Color color)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.BackColor = Color.Transparent;
            lbl.Font = font ?? FontBase;
            lbl.ForeColor = color;
            lbl.AutoSize = true;
            return lbl;
        }

        public static void StyleDataGrid(DataGridView grid)
        {
            grid.BackgroundColor = BgInput;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.GridColor = Color.FromArgb(46, 50, 58);
            grid.EnableHeadersVisualStyles = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(44, 48, 56);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Gold;
            grid.ColumnHeadersDefaultCellStyle.Font = FontBold;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(44, 48, 56);
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersHeight = 34;

            grid.DefaultCellStyle.BackColor = Color.FromArgb(26, 28, 33);
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(44, 96, 32);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.DefaultCellStyle.Font = FontBase;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(31, 34, 40);
            grid.RowTemplate.Height = 32;
        }
    }

    public class ConflictForm : Form
    {
        public MapConflictResolution Resolution { get; private set; }

        public ConflictForm(CloudStatusInfo cloud)
        {
            Resolution = MapConflictResolution.Cancel;

            this.Text = "Conflito de Versão do Mapa — MineSync Pro";
            this.Size = new Size(560, 310);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.BgBase;
            this.ForeColor = Theme.TextPrimary;

            Theme.ApplyDarkTitleBar(this);

            Label lblTitle = Theme.CreateLabel("Os saves Local e da Nuvem estão diferentes!", Theme.FontTitle, Color.FromArgb(251, 191, 36));
            lblTitle.Location = new Point(20, 18);
            this.Controls.Add(lblTitle);

            Label lblDesc = Theme.CreateLabel(
                string.Format("Diferença detectada de {0} minutos em world/level.dat. Escolha qual save você deseja carregar:", cloud.DiffMinutes),
                Theme.FontBase,
                Theme.TextMuted
            );
            lblDesc.AutoSize = false;
            lblDesc.Size = new Size(505, 40);
            lblDesc.Location = new Point(20, 48);
            this.Controls.Add(lblDesc);

            Panel cloudBox = BuildBox(
                "NUVEM (Google Drive)",
                cloud.CloudTime.HasValue ? cloud.CloudTime.Value.ToString("dd/MM/yyyy HH:mm") : "Não encontrado",
                cloud.NewerSource == "cloud" ? "MAIS RECENTE" : "Mais antigo",
                cloud.NewerSource == "cloud" ? Theme.Emerald : Theme.Amber,
                new Point(20, 98)
            );
            this.Controls.Add(cloudBox);

            Panel localBox = BuildBox(
                "LOCAL (Este Computador)",
                cloud.LocalTime.HasValue ? cloud.LocalTime.Value.ToString("dd/MM/yyyy HH:mm") : "Não encontrado",
                cloud.NewerSource == "local" ? "MAIS RECENTE" : "Mais antigo",
                cloud.NewerSource == "local" ? Theme.Emerald : Theme.Amber,
                new Point(282, 98)
            );
            this.Controls.Add(localBox);

            Button btnCloud = Theme.CreateButton("Baixar da Nuvem", Theme.EmeraldDark, Color.White);
            btnCloud.Size = new Size(165, 38);
            btnCloud.Location = new Point(20, 212);
            btnCloud.Click += delegate
            {
                Resolution = MapConflictResolution.DownloadCloud;
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            Button btnLocal = Theme.CreateButton("Manter Save Local", Theme.Amber, Color.White);
            btnLocal.Size = new Size(165, 38);
            btnLocal.Location = new Point(195, 212);
            btnLocal.Click += delegate
            {
                Resolution = MapConflictResolution.KeepLocal;
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            Button btnCancel = Theme.CreateButton("Cancelar", Theme.BgElevated, Theme.TextPrimary);
            btnCancel.Size = new Size(155, 38);
            btnCancel.Location = new Point(370, 212);
            btnCancel.Click += delegate
            {
                Resolution = MapConflictResolution.Cancel;
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            this.Controls.Add(btnCloud);
            this.Controls.Add(btnLocal);
            this.Controls.Add(btnCancel);
        }

        private static Panel BuildBox(string title, string dateStr, string tag, Color tagColor, Point loc)
        {
            CardPanel box = new CardPanel();
            box.Padding = new Padding(10);
            box.Size = new Size(243, 96);
            box.Location = loc;

            Label t = Theme.CreateLabel(title, Theme.FontBold, Theme.TextPrimary);
            t.Location = new Point(12, 12);

            Label d = Theme.CreateLabel(dateStr, Theme.FontBase, Theme.TextMuted);
            d.Location = new Point(12, 36);

            Label b = Theme.CreateLabel(tag, Theme.FontBold, tagColor);
            b.Location = new Point(12, 64);

            box.Controls.Add(t);
            box.Controls.Add(d);
            box.Controls.Add(b);
            return box;
        }
    }

    public class PasswordPromptForm : Form
    {
        private readonly Func<string, bool> _passwordVerifier;
        private readonly TextBox _txtPassword;
        private readonly Label _lblError;

        public PasswordPromptForm(string actionDescription, Func<string, bool> passwordVerifier)
        {
            _passwordVerifier = passwordVerifier;

            this.Text = "MineSync Pro — Comando Protegido";
            this.Size = new Size(440, 228);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.BgBase;
            this.ForeColor = Theme.TextPrimary;
            this.Font = Theme.FontBase;

            Theme.ApplyDarkTitleBar(this);

            Label lblTitle = Theme.CreateLabel("Autenticação Necessária", Theme.FontTitle, Theme.Amber);
            lblTitle.Location = new Point(20, 16);
            this.Controls.Add(lblTitle);

            Label lblDesc = Theme.CreateLabel(
                string.Format("O comando \"{0}\" está protegido por senha. Digite a senha para continuar:", actionDescription),
                Theme.FontBase,
                Theme.TextMuted
            );
            lblDesc.AutoSize = false;
            lblDesc.Size = new Size(385, 38);
            lblDesc.Location = new Point(20, 44);
            this.Controls.Add(lblDesc);

            _txtPassword = Theme.CreateTextBox(false);
            _txtPassword.UseSystemPasswordChar = true;
            _txtPassword.Location = new Point(20, 88);
            _txtPassword.Size = new Size(385, 28);
            Theme.SetPlaceholder(_txtPassword, "Digite a senha...");
            this.Controls.Add(_txtPassword);

            _lblError = Theme.CreateLabel("", Theme.FontSmall, Theme.Rose);
            _lblError.Location = new Point(20, 118);
            this.Controls.Add(_lblError);

            Button btnOk = Theme.CreateButton("Confirmar", Theme.EmeraldDark, Color.White);
            btnOk.Size = new Size(130, 34);
            btnOk.Location = new Point(155, 142);
            btnOk.Click += delegate { TryConfirm(); };

            Button btnCancel = Theme.CreateButton("Cancelar", Theme.BgElevated, Theme.TextPrimary);
            btnCancel.Size = new Size(110, 34);
            btnCancel.Location = new Point(295, 142);
            btnCancel.Click += delegate
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            this.Controls.Add(btnOk);
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;

            this.Shown += delegate
            {
                _txtPassword.Focus();
            };
        }

        private void TryConfirm()
        {
            if (_passwordVerifier != null && _passwordVerifier(_txtPassword.Text ?? ""))
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
                return;
            }

            _lblError.Text = "Senha incorreta! Comando bloqueado.";
            _txtPassword.Clear();
            _txtPassword.Focus();
        }
    }

    public class ShutdownCountdownForm : Form
    {
        private readonly System.Windows.Forms.Timer _timer;
        private readonly Label _lblCountdown;
        private int _secondsRemaining;

        public ShutdownCountdownForm(int seconds)
        {
            _secondsRemaining = Math.Max(5, seconds);

            this.Text = "MineSync Pro — Desligamento Automático";
            this.Size = new Size(460, 224);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.BackColor = Theme.BgBase;
            this.ForeColor = Theme.TextPrimary;
            this.Font = Theme.FontBase;

            Theme.ApplyDarkTitleBar(this);

            Label lblTitle = Theme.CreateLabel("Tudo salvo! Desligando o PC...", Theme.FontTitle, Theme.Emerald);
            lblTitle.Location = new Point(20, 16);
            this.Controls.Add(lblTitle);

            Label lblSub = Theme.CreateLabel("O servidor foi fechado e o mapa foi salvo com segurança no Google Drive.", Theme.FontBase, Theme.TextMuted);
            lblSub.AutoSize = false;
            lblSub.Size = new Size(405, 36);
            lblSub.Location = new Point(20, 44);
            this.Controls.Add(lblSub);

            _lblCountdown = Theme.CreateLabel("", Theme.FontBold, Color.FromArgb(251, 191, 36));
            _lblCountdown.Location = new Point(20, 90);
            this.Controls.Add(_lblCountdown);
            UpdateCountdownLabel();

            Button btnNow = Theme.CreateButton("Desligar Agora", Theme.Rose, Color.White);
            btnNow.Size = new Size(150, 36);
            btnNow.Location = new Point(108, 134);
            btnNow.Click += delegate
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            Button btnCancel = Theme.CreateButton("Cancelar Desligamento", Theme.BgElevated, Theme.TextPrimary);
            btnCancel.Size = new Size(165, 36);
            btnCancel.Location = new Point(268, 134);
            btnCancel.Click += delegate
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            this.Controls.Add(btnNow);
            this.Controls.Add(btnCancel);
            this.CancelButton = btnCancel;

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 1000;
            _timer.Tick += delegate
            {
                _secondsRemaining--;
                if (_secondsRemaining <= 0)
                {
                    _timer.Stop();
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    UpdateCountdownLabel();
                }
            };
            _timer.Start();
        }

        private void UpdateCountdownLabel()
        {
            _lblCountdown.Text = string.Format("O Windows será desligado automaticamente em {0} segundos...", _secondsRemaining);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            base.OnFormClosed(e);
        }
    }

    public class VersionPickerForm : Form
    {
        private readonly string _serverType;
        private readonly string _currentVersion;
        private readonly string _currentChannel;
        private readonly CheckBox _chkExperimental;
        private readonly TextBox _txtSearch;
        private readonly DataGridView _grid;
        private readonly Label _lblStatus;
        private readonly Button _btnApply;

        private List<MinecraftVersionOption> _loadedOptions = new List<MinecraftVersionOption>();
        private List<MinecraftVersionOption> _filteredOptions = new List<MinecraftVersionOption>();

        public string SelectedVersion { get; private set; }
        public string SelectedChannel { get; private set; }

        public VersionPickerForm(string serverType, string currentVersion, string currentChannel)
        {
            _serverType = string.IsNullOrWhiteSpace(serverType) ? "PAPER" : serverType.Trim().ToUpperInvariant();
            _currentVersion = string.IsNullOrWhiteSpace(currentVersion) ? "latest" : currentVersion.Trim();
            _currentChannel = string.IsNullOrWhiteSpace(currentChannel) ? "default" : currentChannel.Trim().ToLowerInvariant();
            SelectedVersion = _currentVersion;
            SelectedChannel = _currentChannel;

            this.Text = "Mudar Versão do Minecraft — MineSync Pro";
            this.Size = new Size(880, 580);
            this.MinimumSize = new Size(700, 480);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.BgBase;
            this.ForeColor = Theme.TextPrimary;
            this.Font = Theme.FontBase;

            Theme.ApplyDarkTitleBar(this);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(16);
            root.ColumnCount = 1;
            root.RowCount = 6;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));

            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            Label lblTitle = Theme.CreateLabel("Escolher Versão do Servidor (" + _serverType + ")", Theme.FontTitle, Theme.Emerald);
            lblTitle.Location = new Point(0, 0);
            string chanLabel = _currentChannel == "experimental" ? "Experimental" : "Estável";
            Label lblSub = Theme.CreateLabel(
                string.Format("Versão configurada agora: {0} ({1})", _currentVersion, chanLabel),
                Theme.FontSmall,
                Theme.TextMuted
            );
            lblSub.Location = new Point(0, 26);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            TableLayoutPanel filterRow = new TableLayoutPanel();
            filterRow.Dock = DockStyle.Fill;
            filterRow.Margin = new Padding(0);
            filterRow.ColumnCount = 2;
            filterRow.RowCount = 1;
            filterRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
            filterRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            filterRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _chkExperimental = new CheckBox();
            _chkExperimental.Text = "Incluir versões experimentais (Alpha / RC / Snapshots)";
            _chkExperimental.UseMnemonic = false;
            _chkExperimental.Checked = (_currentChannel == "experimental") || true;
            _chkExperimental.ForeColor = Color.FromArgb(251, 191, 36);
            _chkExperimental.Font = Theme.FontBold;
            _chkExperimental.AutoSize = true;
            _chkExperimental.Anchor = AnchorStyles.Left;
            _chkExperimental.CheckedChanged += async delegate { await LoadVersionsAsync(); };

            _txtSearch = Theme.CreateTextBox(false);
            _txtSearch.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            Theme.SetPlaceholder(_txtSearch, "Filtrar versão (ex: 26.4, 26.3, 1.21)...");
            _txtSearch.TextChanged += delegate { RenderGrid(); };

            filterRow.Controls.Add(_chkExperimental, 0, 0);
            filterRow.Controls.Add(_txtSearch, 1, 0);

            _lblStatus = Theme.CreateLabel("Buscando versões disponíveis...", Theme.FontSmall, Theme.Cyan);
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;

            _grid = new DataGridView();
            Theme.StyleDataGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.Margin = new Padding(0, 4, 0, 6);
            _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            _grid.DefaultCellStyle.Padding = new Padding(4, 6, 4, 6);
            _grid.RowTemplate.MinimumHeight = 34;
            _grid.RowTemplate.Height = 34;
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            _grid.Columns.Add("Version", "Versão");
            _grid.Columns.Add("Badge", "Canal / Status");
            _grid.Columns.Add("Details", "Descrição");
            _grid.Columns[0].FillWeight = 14f;
            _grid.Columns[1].FillWeight = 22f;
            _grid.Columns[2].FillWeight = 64f;
            _grid.CellDoubleClick += delegate { ConfirmSelection(); };

            string hintText = "Dica: a imagem Java compatível será ajustada automaticamente para a versão escolhida.";
            if (_serverType == "PAPER")
            {
                hintText = "Dica Paper: se você escolher uma versão experimental (ex: 26.4), assim que sair a release estável oficial o MineSync Pro troca automaticamente para Estável.";
            }
            else if (_serverType == "FABRIC")
            {
                hintText = "Dica Fabric: lista direto da API oficial do Fabric Meta. A imagem Java compatível será ajustada automaticamente e os mods vão em dados_mine/mods.";
            }
            else if (_serverType == "FORGE")
            {
                hintText = "Dica Forge: 'Recommended' são estáveis e 'Latest' são experimentais. Versões 1.18–1.20.4 usam Java 17 automaticamente.";
            }
            else if (_serverType == "VANILLA")
            {
                hintText = "Dica Vanilla: lista direto da Mojang (Releases oficiais e Snapshots). A imagem Java compatível será ajustada automaticamente.";
            }

            Label lblHint = Theme.CreateLabel(hintText, Theme.FontSmall, Theme.TextMuted);
            lblHint.AutoSize = false;
            lblHint.Dock = DockStyle.Fill;
            lblHint.TextAlign = ContentAlignment.MiddleLeft;

            FlowLayoutPanel footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.FlowDirection = FlowDirection.RightToLeft;
            footer.Margin = new Padding(0);
            footer.Padding = new Padding(0, 6, 0, 0);

            Button btnCancel = Theme.CreateButton("Cancelar", Theme.BgElevated, Theme.TextPrimary);
            btnCancel.Size = new Size(110, 34);
            btnCancel.Margin = new Padding(8, 0, 0, 0);
            btnCancel.Click += delegate
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            _btnApply = Theme.CreateButton("Aplicar Versão", Theme.EmeraldDark, Color.White);
            _btnApply.Size = new Size(155, 34);
            _btnApply.Margin = new Padding(0);
            _btnApply.Click += delegate { ConfirmSelection(); };

            footer.Controls.Add(btnCancel);
            footer.Controls.Add(_btnApply);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(filterRow, 0, 1);
            root.Controls.Add(_lblStatus, 0, 2);
            root.Controls.Add(_grid, 0, 3);
            root.Controls.Add(lblHint, 0, 4);
            root.Controls.Add(footer, 0, 5);

            this.Controls.Add(root);
            this.CancelButton = btnCancel;

            this.Shown += async delegate
            {
                await LoadVersionsAsync();
            };
        }

        private async Task LoadVersionsAsync()
        {
            _lblStatus.Text = "Consultando lista oficial de versões (" + _serverType + ")...";
            _lblStatus.ForeColor = Theme.Cyan;
            _btnApply.Enabled = false;
            try
            {
                _loadedOptions = await ServerConfig.FetchAvailableVersionsAsync(_serverType, _chkExperimental.Checked);
                _lblStatus.Text = string.Format("{0} versões carregadas — selecione uma abaixo e clique em Aplicar Versão.", _loadedOptions.Count);
                _lblStatus.ForeColor = Theme.TextMuted;
                RenderGrid();
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Erro ao buscar versões: " + ex.Message;
                _lblStatus.ForeColor = Theme.Rose;
            }
            finally
            {
                _btnApply.Enabled = true;
            }
        }

        private void RenderGrid()
        {
            string query = (_txtSearch.Text ?? "").Trim();
            _filteredOptions = new List<MinecraftVersionOption>();
            _grid.Rows.Clear();

            int selectIdx = -1;
            foreach (MinecraftVersionOption opt in _loadedOptions)
            {
                if (!string.IsNullOrEmpty(query))
                {
                    string combined = opt.Version + " " + opt.Badge + " " + opt.Details;
                    if (combined.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                }

                _filteredOptions.Add(opt);
                int rowIdx = _grid.Rows.Add(opt.Version, opt.Badge, opt.Details);
                DataGridViewCell badgeCell = _grid.Rows[rowIdx].Cells[1];
                badgeCell.Style.ForeColor = opt.IsExperimental
                    ? Color.FromArgb(251, 191, 36)
                    : Theme.Emerald;

                if (selectIdx < 0 &&
                    string.Equals(opt.Version, _currentVersion, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(opt.Channel, _currentChannel, StringComparison.OrdinalIgnoreCase))
                {
                    selectIdx = rowIdx;
                }
            }

            if (selectIdx >= 0 && selectIdx < _grid.Rows.Count)
            {
                _grid.ClearSelection();
                _grid.Rows[selectIdx].Selected = true;
            }
            else if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }
        }

        private void ConfirmSelection()
        {
            if (_grid.SelectedRows.Count == 0) return;
            int idx = _grid.SelectedRows[0].Index;
            if (idx < 0 || idx >= _filteredOptions.Count) return;

            MinecraftVersionOption chosen = _filteredOptions[idx];
            SelectedVersion = chosen.Version;
            SelectedChannel = chosen.Channel;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
