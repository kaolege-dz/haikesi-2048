using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Augment2048
{
    public static class UiKit
    {
        // Warm, low-saturation farm palette. Flat fills and hard edges keep the interface tactile.
        public static readonly Color Canvas = Color.FromArgb(112, 170, 86);
        public static readonly Color Surface = Color.FromArgb(255, 240, 194);
        public static readonly Color Board = Color.FromArgb(112, 70, 43);
        public static readonly Color Empty = Color.FromArgb(191, 145, 91);
        public static readonly Color Ink = Color.FromArgb(58, 38, 24);
        public static readonly Color Muted = Color.FromArgb(117, 83, 52);
        public static readonly Color Border = Color.FromArgb(112, 70, 40);
        public static readonly Color Teal = Color.FromArgb(58, 133, 76);
        public static readonly Color TealDark = Color.FromArgb(37, 99, 61);
        public static readonly Color TealSoft = Color.FromArgb(211, 231, 165);
        public static readonly Color Amber = Color.FromArgb(223, 156, 43);
        public static readonly Color AmberSoft = Color.FromArgb(255, 229, 145);
        public static readonly Color Coral = Color.FromArgb(190, 75, 53);
        public static readonly Color CoralSoft = Color.FromArgb(241, 176, 141);
        public static readonly Color Blue = Color.FromArgb(67, 131, 165);
        public static readonly Color DarkPanel = Color.FromArgb(62, 39, 25);
        public static readonly Color Silver = Color.FromArgb(145, 158, 153);
        public static readonly Color Gold = Color.FromArgb(218, 155, 42);
        public static readonly Color Prism = Color.FromArgb(45, 145, 130);
        public static readonly Color WoodDark = Color.FromArgb(86, 52, 31);
        public static readonly Color Wood = Color.FromArgb(137, 86, 47);
        public static readonly Color Sky = Color.FromArgb(131, 200, 218);
        public static readonly Color Grass = Color.FromArgb(100, 166, 80);
        public static readonly Color GrassDark = Color.FromArgb(64, 126, 67);

        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();

        public static Font Font(float pixels, FontStyle style)
        {
            string key = pixels.ToString("0.##") + "|" + (int)style;
            Font f;
            if (!FontCache.TryGetValue(key, out f))
            {
                float snapped = Math.Max(12f, (float)Math.Round(pixels));
                f = new Font("NSimSun", snapped, style, GraphicsUnit.Pixel);
                FontCache[key] = f;
            }
            return f;
        }

        public static Font NumberFont(float pixels, FontStyle style)
        {
            string key = "num|" + pixels.ToString("0.##") + "|" + (int)style;
            Font f;
            if (!FontCache.TryGetValue(key, out f))
            {
                float snapped = Math.Max(12f, (float)Math.Round(pixels));
                // Typewriter serifs read as old farm ledgers and avoid the slashed zero of Consolas.
                f = new Font("Courier New", snapped, style, GraphicsUnit.Pixel);
                FontCache[key] = f;
            }
            return f;
        }

        public static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            if (r <= 0.1f)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }
            // Pixel cut corners: two orthogonal chamfers instead of antialiased arcs.
            float cut = Math.Min(10f, Math.Max(2f, r * 0.58f));
            float x = rect.X, y = rect.Y, w = rect.Width, h = rect.Height;
            PointF[] pts =
            {
                new PointF(x + cut, y),
                new PointF(x + w - cut, y),
                new PointF(x + w - cut * 0.45f, y + cut * 0.45f),
                new PointF(x + w, y + cut),
                new PointF(x + w, y + h - cut),
                new PointF(x + w - cut * 0.45f, y + h - cut * 0.45f),
                new PointF(x + w - cut, y + h),
                new PointF(x + cut, y + h),
                new PointF(x + cut * 0.45f, y + h - cut * 0.45f),
                new PointF(x, y + h - cut),
                new PointF(x, y + cut),
                new PointF(x + cut * 0.45f, y + cut * 0.45f)
            };
            path.AddPolygon(pts);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF rect, float radius, Color color)
        {
            using (GraphicsPath p = RoundRect(rect, radius))
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPath(b, p);
            }
        }

        public static void StrokeRound(Graphics g, RectangleF rect, float radius, Color color, float width)
        {
            using (GraphicsPath p = RoundRect(rect, radius))
            using (Pen pen = new Pen(color, width))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawPath(pen, p);
            }
        }

        public static void FillStrokeRound(Graphics g, RectangleF rect, float radius, Color fill, Color stroke, float strokeWidth)
        {
            FillRound(g, rect, radius, fill);
            StrokeRound(g, rect, radius, stroke, strokeWidth);
        }

        public static void Shadow(Graphics g, RectangleF rect, float radius, float yOffset, int alpha)
        {
            float off = Math.Max(3f, yOffset);
            RectangleF shadowRect = new RectangleF(rect.X + off * 0.62f, rect.Y + off, rect.Width, rect.Height);
            int solidAlpha = Math.Min(170, alpha + 70);
            FillRound(g, shadowRect, radius, Color.FromArgb(solidAlpha, 58, 34, 21));
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect, StringAlignment h, StringAlignment v)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = h;
                sf.LineAlignment = v;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoClip;
                g.DrawString(text, font, b, rect, sf);
            }
        }

        public static void DrawWrapped(Graphics g, string text, Font font, Color color, RectangleF rect, StringAlignment h, StringAlignment v)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = h;
                sf.LineAlignment = v;
                sf.Trimming = StringTrimming.EllipsisWord;
                g.DrawString(text, font, b, rect, sf);
            }
        }

        public static Color Alpha(Color c, int a)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color TileBack(int value)
        {
            switch (value)
            {
                case 2: return Color.FromArgb(242, 226, 178);
                case 4: return Color.FromArgb(235, 203, 125);
                case 8: return Color.FromArgb(225, 164, 83);
                case 16: return Color.FromArgb(213, 126, 69);
                case 32: return Color.FromArgb(195, 92, 61);
                case 64: return Color.FromArgb(153, 71, 52);
                case 128: return Color.FromArgb(238, 193, 79);
                case 256: return Color.FromArgb(224, 146, 49);
                case 512: return Color.FromArgb(202, 111, 43);
                case 1024: return Color.FromArgb(165, 78, 50);
                case 2048: return Color.FromArgb(82, 137, 80);
                default: return Color.FromArgb(96, 113, 77);
            }
        }

        public static Color TileInk(int value)
        {
            if (value <= 8 || value == 128) return Color.FromArgb(67, 42, 25);
            return Color.FromArgb(255, 245, 207);
        }

        public static Color RarityColor(Rarity rarity)
        {
            if (rarity == Rarity.Silver) return Color.FromArgb(132, 150, 147);
            if (rarity == Rarity.Gold) return Color.FromArgb(211, 145, 38);
            return Color.FromArgb(45, 145, 130);
        }

        public static Color RaritySoft(Rarity rarity)
        {
            if (rarity == Rarity.Silver) return Color.FromArgb(224, 231, 223);
            if (rarity == Rarity.Gold) return Color.FromArgb(255, 230, 164);
            return Color.FromArgb(215, 239, 203);
        }

        public static string RarityName(Rarity rarity)
        {
            if (rarity == Rarity.Silver) return "银色海克斯";
            if (rarity == Rarity.Gold) return "金色海克斯";
            return "彩色海克斯";
        }

        public static void DrawItemIcon(Graphics g, ItemType type, RectangleF rect, Color color)
        {
            float s = Math.Min(rect.Width, rect.Height);
            if (type == ItemType.TwoTwoTwo)
            {
                DrawText(g, "222", NumberFont(s * 0.42f, FontStyle.Bold), color,
                    new RectangleF(rect.X, rect.Y - 1, rect.Width, rect.Height), StringAlignment.Center, StringAlignment.Center);
                return;
            }
            if (type == ItemType.Multiplier)
            {
                DrawText(g, "x2", NumberFont(s * 0.56f, FontStyle.Bold), color,
                    new RectangleF(rect.X, rect.Y - 1, rect.Width, rect.Height), StringAlignment.Center, StringAlignment.Center);
                return;
            }

            string[] sprite;
            if (type == ItemType.Hammer)
            {
                sprite = new string[]
                {
                    "...######..",
                    "..########.",
                    "..########.",
                    "..########.",
                    ".....###...",
                    "....###....",
                    "....###....",
                    "...###.....",
                    "...###.....",
                    "..###......",
                    "..##......."
                };
            }
            else if (type == ItemType.Hourglass)
            {
                sprite = new string[]
                {
                    "###########",
                    ".#########.",
                    "..#######..",
                    "...#####...",
                    "....###....",
                    ".....#.....",
                    "....###....",
                    "...#####...",
                    "..###.###..",
                    ".###...###.",
                    "###########"
                };
            }
            else if (type == ItemType.Swap)
            {
                sprite = new string[]
                {
                    "....##.....",
                    "....###....",
                    "....####...",
                    "#########..",
                    "........##.",
                    ".......... ",
                    ".......... ",
                    ".##........",
                    "..#########",
                    "...####....",
                    "....###...."
                };
            }
            else if (type == ItemType.Splitter)
            {
                sprite = new string[]
                {
                    ".....##....",
                    ".....##....",
                    ".....##....",
                    "....####...",
                    "...###.##..",
                    "..###...##.",
                    ".###.....##",
                    "####......#",
                    ".##........",
                    ".##........",
                    ".##........"
                };
            }
            else
            {
                sprite = new string[]
                {
                    "#######....",
                    "#.....#....",
                    "#..#######.",
                    "#..#.....#.",
                    "#..#.....#.",
                    "#..#.....#.",
                    "#..#.....#.",
                    "#..#.....#.",
                    "#..#.....#.",
                    "#..#.....#.",
                    "####.....##"
                };
            }
            int rows = sprite.Length;
            int cols = sprite[0].Length;
            float cell = Math.Max(2f, (float)Math.Floor(s / 12f));
            float ox = rect.X + (rect.Width - cols * cell) / 2f;
            float oy = rect.Y + (rect.Height - rows * cell) / 2f;
            using (SolidBrush brush = new SolidBrush(color))
            {
                for (int r = 0; r < rows; r++)
                {
                    string row = sprite[r];
                    for (int c = 0; c < row.Length; c++)
                    {
                        if (row[c] == '#') g.FillRectangle(brush, ox + c * cell, oy + r * cell, cell, cell);
                    }
                }
            }
        }
    }
}
