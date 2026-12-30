using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Augment2048
{
    public sealed partial class GameForm
    {
        private void DrawMainMenu(Graphics g)
        {
            DrawPixelFarmBackdrop(g);

            // A wooden noticeboard holds the title and actions on the left.
            RectangleF notice = new RectangleF(62, 104, 650, 724);
            UiKit.Shadow(g, notice, 16, 10, 94);
            UiKit.FillRound(g, notice, 16, UiKit.WoodDark);
            UiKit.FillRound(g, new RectangleF(notice.X + 6, notice.Y + 6, notice.Width - 12, notice.Height - 12), 10, Color.FromArgb(248, 225, 158));
            UiKit.StrokeRound(g, notice, 16, Color.FromArgb(58, 35, 21), 2f);
            using (SolidBrush grain = new SolidBrush(Color.FromArgb(32, 139, 91, 48)))
            {
                g.FillRectangle(grain, notice.X + 18, 474, notice.Width - 36, 2);
                g.FillRectangle(grain, notice.X + 18, 575, notice.Width - 36, 2);
            }
            using (SolidBrush nail = new SolidBrush(UiKit.Amber))
            {
                g.FillRectangle(nail, notice.X + 14, notice.Y + 14, 8, 8);
                g.FillRectangle(nail, notice.Right - 22, notice.Y + 14, 8, 8);
                g.FillRectangle(nail, notice.X + 14, notice.Bottom - 22, 8, 8);
                g.FillRectangle(nail, notice.Right - 22, notice.Bottom - 22, 8, 8);
            }

            RectangleF badge = new RectangleF(114, 143, 208, 34);
            UiKit.FillStrokeRound(g, badge, 16, UiKit.TealSoft, UiKit.GrassDark, 2f);
            UiKit.DrawText(g, "限时合成  ·  随机强化", UiKit.Font(13, FontStyle.Bold), UiKit.TealDark,
                badge, StringAlignment.Center, StringAlignment.Center);

            UiKit.DrawText(g, "海克斯", UiKit.Font(88, FontStyle.Bold), Color.FromArgb(213, 150, 57),
                new RectangleF(117, 181, 560, 104), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, "海克斯", UiKit.Font(88, FontStyle.Bold), UiKit.Ink,
                new RectangleF(114, 178, 560, 104), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, "2048", UiKit.NumberFont(106, FontStyle.Bold), Color.FromArgb(53, 107, 62),
                new RectangleF(118, 285, 410, 118), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, "2048", UiKit.NumberFont(106, FontStyle.Bold), UiKit.Teal,
                new RectangleF(114, 279, 410, 118), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, "限时合成，随机强化。每一次提交，都为下一关留下筹码。", UiKit.Font(17, FontStyle.Regular), UiKit.Muted,
                new RectangleF(118, 414, 550, 38), StringAlignment.Near, StringAlignment.Center);

            DrawMenuButton(g, MenuStartRect, "开始一局", true, false);
            DrawMenuButton(g, MenuTutorialRect, "玩法教学", false, true);
            DrawMenuButton(g, MenuCodexRect, "图鉴", false, true);
            DrawMenuButton(g, MenuSettingsRect, "设置", false, true);
            DrawMenuButton(g, MenuExitRect, "退出游戏", false, false);
            UiKit.DrawText(g, "单局约20分钟  ·  鼠标滑动与点击  ·  方向键 / WASD", UiKit.Font(12.5f, FontStyle.Bold), UiKit.Muted,
                new RectangleF(112, 766, 570, 26), StringAlignment.Near, StringAlignment.Center);

            // Hand-stamped tags sit beside the buttons like little seed packets.
            DrawFeatureChip(g, new RectangleF(488, 562, 146, 42), "限时提交", UiKit.AmberSoft, UiKit.Amber);
            DrawFeatureChip(g, new RectangleF(488, 619, 146, 42), "三选一强化", UiKit.TealSoft, UiKit.Teal);
            DrawFeatureChip(g, new RectangleF(488, 676, 146, 42), "道具搭配", Color.FromArgb(232, 190, 211), Color.FromArgb(145, 76, 114));

            RectangleF artBoard = new RectangleF(760, 132, 580, 592);
            UiKit.Shadow(g, artBoard, 22, 14, 110);
            UiKit.FillRound(g, artBoard, 22, UiKit.Board);
            UiKit.StrokeRound(g, artBoard, 22, Color.FromArgb(62, 37, 22), 5f);
            using (SolidBrush seam = new SolidBrush(Color.FromArgb(90, 76, 43, 25)))
            using (SolidBrush nail = new SolidBrush(Color.FromArgb(240, 207, 128)))
            {
                g.FillRectangle(seam, artBoard.X + 12, artBoard.Y + 296, artBoard.Width - 24, 4);
                g.FillRectangle(nail, artBoard.X + 10, artBoard.Y + 10, 6, 6);
                g.FillRectangle(nail, artBoard.Right - 16, artBoard.Y + 10, 6, 6);
                g.FillRectangle(nail, artBoard.X + 10, artBoard.Bottom - 16, 6, 6);
                g.FillRectangle(nail, artBoard.Right - 16, artBoard.Bottom - 16, 6, 6);
            }
            int[,] demo =
            {
                { 0, 4, 16, 32 },
                { 2, 8, 32, 64 },
                { 4, 16, 64, 128 },
                { 0, 2, 8, 16 }
            };
            const float pad = 24f;
            const float gap = 13f;
            const float size = 123f;
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    RectangleF cell = new RectangleF(artBoard.X + pad + c * (size + gap), artBoard.Y + pad + r * (size + gap), size, size);
                    UiKit.FillRound(g, cell, 12, Color.FromArgb(72, 43, 27));
                    UiKit.FillRound(g, new RectangleF(cell.X + 4, cell.Y + 4, cell.Width - 8, cell.Height - 8), 9, UiKit.Empty);
                    if (demo[r, c] > 0)
                    {
                        DrawTileValue(g, demo[r, c], new RectangleF(cell.X + 6, cell.Y + 6, cell.Width - 12, cell.Height - 12), 1f, 1f);
                        if (demo[r, c] == 64)
                        {
                            UiKit.StrokeRound(g, new RectangleF(cell.X + 2, cell.Y + 2, cell.Width - 4, cell.Height - 4), 11, UiKit.Amber, 4f);
                        }
                    }
                }
            }
            UiKit.DrawText(g, "每一关都带着上一关的余局继续前行", UiKit.Font(15, FontStyle.Bold), Color.FromArgb(63, 38, 22),
                new RectangleF(766, 746, 580, 30), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "每一关都带着上一关的余局继续前行", UiKit.Font(15, FontStyle.Bold), Color.FromArgb(255, 239, 164),
                new RectangleF(760, 742, 580, 30), StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawPixelFarmBackdrop(Graphics g)
        {
            using (SolidBrush sky = new SolidBrush(UiKit.Sky))
            using (SolidBrush highSky = new SolidBrush(Color.FromArgb(158, 218, 226)))
            {
                g.FillRectangle(sky, 0, 0, 1440, 540);
                g.FillRectangle(highSky, 0, 0, 1440, 190);
            }
            // Pixel sun.
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(255, 224, 125)))
            using (SolidBrush core = new SolidBrush(Color.FromArgb(255, 239, 166)))
            {
                g.FillRectangle(glow, 1220, 82, 52, 52);
                g.FillRectangle(glow, 1208, 94, 76, 28);
                g.FillRectangle(glow, 1232, 68, 28, 80);
                g.FillRectangle(core, 1230, 92, 32, 32);
            }
            DrawPixelCloud(g, 676, 126, 2, Color.FromArgb(249, 240, 205));
            DrawPixelCloud(g, 1060, 214, 1, Color.FromArgb(236, 242, 221));
            DrawPixelCloud(g, 820, 52, 1, Color.FromArgb(242, 241, 215));

            using (SolidBrush far = new SolidBrush(Color.FromArgb(126, 184, 130)))
            using (SolidBrush mid = new SolidBrush(Color.FromArgb(93, 164, 104)))
            using (SolidBrush near = new SolidBrush(UiKit.Grass))
            using (SolidBrush dark = new SolidBrush(UiKit.GrassDark))
            using (SolidBrush soil = new SolidBrush(Color.FromArgb(191, 138, 79)))
            using (SolidBrush topSoil = new SolidBrush(Color.FromArgb(171, 119, 68)))
            {
                g.FillPolygon(far, new PointF[]
                {
                    new PointF(0, 500), new PointF(0, 388), new PointF(110, 340), new PointF(230, 392),
                    new PointF(390, 315), new PointF(545, 380), new PointF(720, 300), new PointF(900, 386),
                    new PointF(1090, 328), new PointF(1260, 390), new PointF(1440, 328), new PointF(1440, 520)
                });
                g.FillPolygon(mid, new PointF[]
                {
                    new PointF(0, 550), new PointF(0, 454), new PointF(170, 398), new PointF(330, 454),
                    new PointF(520, 390), new PointF(690, 460), new PointF(900, 404), new PointF(1090, 470),
                    new PointF(1260, 408), new PointF(1440, 458), new PointF(1440, 570)
                });
                g.FillRectangle(near, 0, 520, 1440, 380);
                g.FillRectangle(dark, 0, 520, 1440, 12);
                g.FillRectangle(soil, 0, 802, 1440, 98);
                g.FillRectangle(topSoil, 0, 802, 1440, 8);
                for (int y = 840; y < 900; y += 24)
                {
                    for (int x = (y / 24 % 2) * 36; x < 1440; x += 72)
                    {
                        g.FillRectangle(dark, x, y, 24, 4);
                    }
                }
            }
            // Chunky pixel grass tufts and meadow flowers around the edges.
            Random r = new Random(2048);
            for (int i = 0; i < 95; i++)
            {
                int x = r.Next(0, 1430);
                int y = r.Next(545, 790);
                if ((x > 50 && x < 730 && y > 90) || (x > 745 && x < 1355 && y > 120 && y < 750)) continue;
                Color c = i % 4 == 0 ? Color.FromArgb(235, 203, 83) : (i % 3 == 0 ? Color.FromArgb(73, 137, 67) : Color.FromArgb(133, 194, 91));
                using (SolidBrush b = new SolidBrush(c))
                {
                    g.FillRectangle(b, x, y, 4, 10);
                    g.FillRectangle(b, x - 4, y + 4, 4, 4);
                    g.FillRectangle(b, x + 4, y + 2, 4, 4);
                }
            }
            DrawPixelTree(g, 1376, 548, 2);
            DrawPixelTree(g, 8, 570, 1);
        }

        private void DrawPixelCloud(Graphics g, float x, float y, int s, Color color)
        {
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillRectangle(b, x + 16 * s, y, 34 * s, 10 * s);
                g.FillRectangle(b, x + 6 * s, y + 8 * s, 58 * s, 12 * s);
                g.FillRectangle(b, x, y + 16 * s, 74 * s, 10 * s);
                g.FillRectangle(b, x + 12 * s, y + 24 * s, 48 * s, 4 * s);
            }
        }

        private void DrawPixelTree(Graphics g, float x, float y, int s)
        {
            using (SolidBrush trunk = new SolidBrush(Color.FromArgb(111, 72, 39)))
            using (SolidBrush leaf = new SolidBrush(Color.FromArgb(52, 124, 67)))
            using (SolidBrush light = new SolidBrush(Color.FromArgb(91, 159, 76)))
            {
                g.FillRectangle(trunk, x + 10 * s, y + 26 * s, 8 * s, 26 * s);
                g.FillRectangle(leaf, x + 6 * s, y + 12 * s, 16 * s, 18 * s);
                g.FillRectangle(leaf, x, y + 18 * s, 28 * s, 12 * s);
                g.FillRectangle(leaf, x + 3 * s, y + 7 * s, 22 * s, 10 * s);
                g.FillRectangle(light, x + 8 * s, y + 10 * s, 10 * s, 6 * s);
                g.FillRectangle(light, x + 4 * s, y + 18 * s, 6 * s, 5 * s);
            }
        }

        private void DrawFeatureChip(Graphics g, RectangleF r, string text, Color fill, Color accent)
        {
            UiKit.Shadow(g, r, 8, 4, 70);
            UiKit.FillStrokeRound(g, r, 8, UiKit.Surface, UiKit.Border, 2f);
            UiKit.FillRound(g, new RectangleF(r.X + 12, r.Y + 15, 12, 12), 2, accent);
            UiKit.DrawText(g, text, UiKit.Font(13, FontStyle.Bold), UiKit.Ink,
                new RectangleF(r.X + 27, r.Y, r.Width - 34, r.Height), StringAlignment.Near, StringAlignment.Center);
        }

        private void DrawMenuButton(Graphics g, RectangleF r, string text, bool primary, bool secondary)
        {
            bool hover = IsHover(r);
            if (primary)
            {
                if (hover) r.Y -= 2;
                UiKit.Shadow(g, r, 12, 6, 120);
                UiKit.FillRound(g, r, 12, Color.FromArgb(39, 82, 48));
                UiKit.FillRound(g, new RectangleF(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 8), 9, hover ? Color.FromArgb(91, 156, 72) : UiKit.Teal);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 239, 164)))
                {
                    PointF[] tri = { new PointF(r.X + 29, r.Y + r.Height / 2 - 10), new PointF(r.X + 29, r.Y + r.Height / 2 + 8), new PointF(r.X + 45, r.Y + r.Height / 2 - 1) };
                    g.FillPolygon(b, tri);
                }
                UiKit.DrawText(g, text, UiKit.Font(21, FontStyle.Bold), Color.FromArgb(255, 245, 192), r, StringAlignment.Center, StringAlignment.Center);
            }
            else
            {
                UiKit.Shadow(g, r, 10, 5, 84);
                UiKit.FillRound(g, r, 10, Color.FromArgb(74, 44, 27));
                UiKit.FillRound(g, new RectangleF(r.X + 3, r.Y + 2, r.Width - 6, r.Height - 7), 8, hover ? Color.FromArgb(255, 226, 137) : Color.FromArgb(239, 204, 122));
                UiKit.DrawText(g, text, UiKit.Font(18, FontStyle.Bold), hover ? UiKit.TealDark : UiKit.Ink, r, StringAlignment.Center, StringAlignment.Center);
            }
        }

        private void DrawOverlay(Graphics g, int alpha)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 45, 29, 20)))
            {
                g.FillRectangle(b, 0, 0, VirtualWidth, VirtualHeight);
            }
        }

        private void DrawAugmentOverlay(Graphics g)
        {
            DrawOverlay(g, 166);
            UiKit.DrawText(g, "选择一枚海克斯", UiKit.Font(34, FontStyle.Bold), Color.White,
                new RectangleF(0, 104, VirtualWidth, 50), StringAlignment.Center, StringAlignment.Center);
            Rarity actual = engine.CurrentOfferRarity;
            string sub = UiKit.RarityName(actual) + "  ·  三张同等级且不重复";
            float sw = 320;
            RectangleF subR = new RectangleF(720 - sw / 2, 158, sw, 34);
            UiKit.FillRound(g, subR, 17, UiKit.Surface);
            UiKit.DrawText(g, sub, UiKit.Font(14, FontStyle.Bold), UiKit.RarityColor(actual), subR, StringAlignment.Center, StringAlignment.Center);

            for (int i = 0; i < engine.CurrentOffers.Count && i < 3; i++)
            {
                AugmentDef def = engine.CurrentOffers[i];
                RectangleF r = AugmentCardRects[i];
                bool hover = IsHover(r);
                if (hover) r.Y -= 8;
                Color rc = UiKit.RarityColor(def.Rarity);
                UiKit.Shadow(g, r, 18, 12, hover ? 78 : 58);
                UiKit.FillRound(g, r, 18, UiKit.Surface);
                if (def.Rarity == Rarity.Prismatic)
                {
                    Color[] colors = { Color.FromArgb(45, 145, 130), Color.FromArgb(223, 156, 43), Color.FromArgb(190, 75, 53), Color.FromArgb(67, 131, 165) };
                    using (GraphicsPath clip = UiKit.RoundRect(r, 18))
                    {
                        Region old = g.Clip;
                        g.SetClip(clip, CombineMode.Intersect);
                        for (int k = 0; k < 4; k++)
                        {
                            using (SolidBrush b = new SolidBrush(colors[k]))
                            {
                                g.FillRectangle(b, r.X + k * r.Width / 4f, r.Y, r.Width / 4f + 1, 13);
                            }
                        }
                        g.Clip = old;
                    }
                }
                else
                {
                    UiKit.FillRound(g, new RectangleF(r.X, r.Y, r.Width, 13), 7, rc);
                }

                RectangleF badge = new RectangleF(r.X + 30, r.Y + 34, 108, 30);
                UiKit.FillRound(g, badge, 15, UiKit.RaritySoft(def.Rarity));
                UiKit.DrawText(g, UiKit.RarityName(def.Rarity), UiKit.Font(12.5f, FontStyle.Bold), rc, badge, StringAlignment.Center, StringAlignment.Center);
                UiKit.DrawText(g, def.Name, UiKit.Font(28, FontStyle.Bold), UiKit.Ink,
                    new RectangleF(r.X + 30, r.Y + 82, r.Width - 60, 46), StringAlignment.Near, StringAlignment.Center);
                UiKit.DrawWrapped(g, def.Description, UiKit.Font(18, FontStyle.Regular), UiKit.Ink,
                    new RectangleF(r.X + 30, r.Y + 150, r.Width - 60, 225), StringAlignment.Near, StringAlignment.Near);
                using (Pen line = new Pen(Color.FromArgb(206, 169, 103), 2f))
                {
                    g.DrawLine(line, r.X + 30, r.Bottom - 93, r.Right - 30, r.Bottom - 93);
                }
                UiKit.DrawWrapped(g, def.Flavor, UiKit.Font(14, FontStyle.Italic), UiKit.Muted,
                    new RectangleF(r.X + 30, r.Bottom - 76, r.Width - 60, 52), StringAlignment.Near, StringAlignment.Center);
                if (hover)
                {
                    UiKit.StrokeRound(g, r, 18, rc, 2.2f);
                }
            }
            UiKit.DrawText(g, "选择立即生效  ·  本关倒计时尚未开始", UiKit.Font(14, FontStyle.Regular), Color.FromArgb(255, 236, 180),
                new RectangleF(0, 786, VirtualWidth, 32), StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawCarryOverlay(Graphics g)
        {
            DrawOverlay(g, 54);
            RectangleF banner = new RectangleF(430, 62, 580, 76);
            UiKit.Shadow(g, banner, 16, 6, 46);
            UiKit.FillRound(g, banner, 16, UiKit.DarkPanel);
            UiKit.DrawText(g, "c位的觉悟", UiKit.Font(14, FontStyle.Bold), UiKit.Amber,
                new RectangleF(banner.X + 24, banner.Y + 10, banner.Width - 48, 22), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "点击任意格子，把它设为大哥位", UiKit.Font(18, FontStyle.Bold), Color.White,
                new RectangleF(banner.X + 24, banner.Y + 32, banner.Width - 48, 34), StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawShopOverlay(Graphics g)
        {
            DrawOverlay(g, 152);
            UiKit.DrawText(g, "通关奖励已到账", UiKit.Font(15, FontStyle.Bold), Color.FromArgb(255, 224, 135),
                new RectangleF(0, 70, VirtualWidth, 26), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "看看这次需要什么", UiKit.Font(36, FontStyle.Bold), Color.White,
                new RectangleF(0, 100, VirtualWidth, 52), StringAlignment.Center, StringAlignment.Center);

            RectangleF summary = new RectangleF(472, 176, 496, 56);
            UiKit.FillStrokeRound(g, summary, 24, UiKit.Surface, UiKit.WoodDark, 3f);
            string info = "金币 " + engine.Gold + "    通关奖励 +" + engine.LastReward + "    利息 +" + engine.LastInterest;
            UiKit.DrawText(g, info, UiKit.Font(15, FontStyle.Bold), UiKit.Ink, summary, StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "每次随机展示 3 种  ·  每种限购 1 个", UiKit.Font(13.5f, FontStyle.Regular), Color.FromArgb(255, 236, 180),
                new RectangleF(0, 236, VirtualWidth, 24), StringAlignment.Center, StringAlignment.Center);

            for (int i = 0; i < engine.ShopOffers.Count && i < 3; i++)
            {
                ShopOffer offer = engine.ShopOffers[i];
                ItemDef def = offer.Item;
                RectangleF r = ShopCardRects[i];
                bool hover = IsHover(r) && !offer.Purchased;
                if (hover) r.Y -= 7;
                int price = engine.ShopPrice(offer);
                bool afford = engine.Gold >= price;
                UiKit.Shadow(g, r, 18, 11, hover ? 70 : 48);
                UiKit.FillRound(g, r, 18, UiKit.Surface);
                using (GraphicsPath clip = UiKit.RoundRect(r, 18))
                {
                    Region old = g.Clip;
                    g.SetClip(clip, CombineMode.Intersect);
                    using (SolidBrush b = new SolidBrush(UiKit.Alpha(def.Accent, 24)))
                    {
                        g.FillRectangle(b, r.X, r.Y, r.Width, 128);
                    }
                    g.Clip = old;
                }
                UiKit.FillStrokeRound(g, new RectangleF(r.X + 112, r.Y + 26, 76, 76), 14, Color.FromArgb(250, 221, 151), UiKit.Wood, 2f);
                UiKit.DrawItemIcon(g, def.Type, new RectangleF(r.X + 128, r.Y + 42, 44, 44), def.Accent);
                UiKit.DrawText(g, def.Name, UiKit.Font(25, FontStyle.Bold), UiKit.Ink,
                    new RectangleF(r.X + 18, r.Y + 126, r.Width - 36, 42), StringAlignment.Center, StringAlignment.Center);
                UiKit.DrawWrapped(g, def.Description, UiKit.Font(15, FontStyle.Regular), UiKit.Muted,
                    new RectangleF(r.X + 26, r.Y + 178, r.Width - 52, 88), StringAlignment.Center, StringAlignment.Near);

                RectangleF buy = new RectangleF(r.X + 28, r.Bottom - 86, r.Width - 56, 54);
                string buyText;
                Color buyBack;
                Color buyInk;
                if (offer.Purchased)
                {
                    buyText = "已购买";
                    buyBack = UiKit.TealSoft;
                    buyInk = UiKit.TealDark;
                }
                else if (!afford)
                {
                    buyText = price + " 金币  ·  余额不足";
                    buyBack = Color.FromArgb(204, 183, 133);
                    buyInk = Color.FromArgb(114, 91, 61);
                }
                else
                {
                    buyText = "购买  ·  " + price + " 金币";
                    buyBack = hover ? UiKit.TealDark : UiKit.Teal;
                    buyInk = Color.White;
                }
                UiKit.FillRound(g, buy, 12, buyBack);
                UiKit.DrawText(g, buyText, UiKit.Font(15.5f, FontStyle.Bold), buyInk, buy, StringAlignment.Center, StringAlignment.Center);
                if (engine.HasAug("bargain") && !offer.Purchased)
                {
                    RectangleF tag = new RectangleF(r.Right - 93, r.Y + 16, 72, 26);
                    UiKit.FillRound(g, tag, 13, UiKit.AmberSoft);
                    UiKit.DrawText(g, "砍价 -1", UiKit.Font(11.5f, FontStyle.Bold), UiKit.Amber, tag, StringAlignment.Center, StringAlignment.Center);
                }
                if (offer.Purchased)
                {
                    using (SolidBrush veil = new SolidBrush(Color.FromArgb(42, 58, 133, 76)))
                    {
                        using (GraphicsPath p = UiKit.RoundRect(r, 18)) g.FillPath(veil, p);
                    }
                    RectangleF stamp = new RectangleF(r.X + 78, r.Y + 132, r.Width - 156, 44);
                    UiKit.FillRound(g, stamp, 22, UiKit.Teal);
                    UiKit.DrawText(g, "已收入背包", UiKit.Font(15, FontStyle.Bold), Color.White, stamp, StringAlignment.Center, StringAlignment.Center);
                }
            }
            DrawPrimaryButton(g, ShopContinueRect, "继续前进", engine.ShopOffers.Count > 0 && AllOffersResolved(engine));
        }

        private bool AllOffersResolved(GameEngine e)
        {
            return true;
        }

        private void DrawTutorialDoneOverlay(Graphics g)
        {
            DrawOverlay(g, 128);
            RectangleF panel = new RectangleF(420, 250, 600, 356);
            UiKit.Shadow(g, panel, 20, 12, 62);
            UiKit.FillRound(g, panel, 20, UiKit.Surface);
            UiKit.FillRound(g, new RectangleF(panel.X + 254, panel.Y + 34, 92, 92), 46, UiKit.TealSoft);
            using (Pen pen = new Pen(UiKit.Teal, 7f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, panel.X + 282, panel.Y + 82, panel.X + 297, panel.Y + 96);
                g.DrawLine(pen, panel.X + 297, panel.Y + 96, panel.X + 325, panel.Y + 65);
            }
            UiKit.DrawText(g, engine.TutorialIndex == 0 ? "合成练习完成" : "道具练习完成", UiKit.Font(30, FontStyle.Bold), UiKit.Ink,
                new RectangleF(panel.X + 30, panel.Y + 145, panel.Width - 60, 46), StringAlignment.Center, StringAlignment.Center);
            string body = engine.TutorialIndex == 0
                ? "你已经学会用鼠标拖动棋盘，并在目标出现后主动提交。下一关认识道具。"
                : "道具在选中、瞄准、取消和生效期间都会继续计时。正式局里，每次决定都要果断。";
            UiKit.DrawWrapped(g, body, UiKit.Font(16, FontStyle.Regular), UiKit.Muted,
                new RectangleF(panel.X + 60, panel.Y + 202, panel.Width - 120, 84), StringAlignment.Center, StringAlignment.Near);
            DrawPrimaryButton(g, TutorialNextRect, engine.TutorialIndex == 0 ? "下一关：认识道具" : "返回主菜单", true);
            DrawSecondaryButton(g, TutorialBackRect, "返回主菜单", true);
        }

        private void DrawResultScreen(Graphics g)
        {
            DrawBrand(g, true);
            bool victory = engine.State == ScreenState.Victory;
            Color accent = victory ? UiKit.Teal : UiKit.Coral;
            Color soft = victory ? UiKit.TealSoft : UiKit.CoralSoft;
            RectangleF panel = new RectangleF(390, 108, 660, 676);
            UiKit.Shadow(g, panel, 22, 10, 40);
            UiKit.FillRound(g, panel, 22, UiKit.Surface);
            using (GraphicsPath clip = UiKit.RoundRect(panel, 22))
            {
                Region old = g.Clip;
                g.SetClip(clip, CombineMode.Intersect);
                using (SolidBrush b = new SolidBrush(soft))
                {
                    g.FillRectangle(b, panel.X, panel.Y, panel.Width, 188);
                }
                g.Clip = old;
            }
            UiKit.FillRound(g, new RectangleF(655, 143, 130, 130), 65, accent);
            using (Pen pen = new Pen(Color.White, 9f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                if (victory)
                {
                    g.DrawLine(pen, 692, 207, 712, 227);
                    g.DrawLine(pen, 712, 227, 749, 184);
                }
                else
                {
                    g.DrawLine(pen, 696, 184, 744, 232);
                    g.DrawLine(pen, 744, 184, 696, 232);
                }
            }
            UiKit.DrawText(g, victory ? "挑战成功" : "挑战结束", UiKit.Font(38, FontStyle.Bold), UiKit.Ink,
                new RectangleF(panel.X + 30, panel.Y + 278, panel.Width - 60, 54), StringAlignment.Center, StringAlignment.Center);
            string sub = victory ? "你完成了全部十关，把 2048 的余局带到了最后。" : (engine.DefeatReason + " · " + engine.DefeatDetail);
            UiKit.DrawWrapped(g, sub, UiKit.Font(16, FontStyle.Regular), UiKit.Muted,
                new RectangleF(panel.X + 70, panel.Y + 336, panel.Width - 140, 54), StringAlignment.Center, StringAlignment.Near);

            int secs = (int)Math.Round(engine.RunElapsedSeconds);
            string time = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
            string[] labels = { "本局用时", "清理小关", "累计金币", "使用道具", "到达关卡", "已选强化" };
            string[] values =
            {
                time,
                engine.LevelsCleared + " / 10",
                engine.TotalGoldEarned.ToString(),
                engine.ItemsUsed.ToString(),
                GameData.Levels[engine.LevelIndex].Name,
                engine.OwnedOrder.Count.ToString()
            };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                RectangleF cell = new RectangleF(panel.X + 48 + col * 190, panel.Y + 402 + row * 100, 180, 82);
                UiKit.FillStrokeRound(g, cell, 10, Color.FromArgb(248, 216, 145), UiKit.Border, 2f);
                UiKit.DrawText(g, values[i], UiKit.NumberFont(27, FontStyle.Bold), UiKit.Ink,
                    new RectangleF(cell.X + 8, cell.Y + 8, cell.Width - 16, 36), StringAlignment.Center, StringAlignment.Center);
                UiKit.DrawText(g, labels[i], UiKit.Font(12.5f, FontStyle.Bold), UiKit.Muted,
                    new RectangleF(cell.X + 8, cell.Y + 43, cell.Width - 16, 24), StringAlignment.Center, StringAlignment.Center);
            }
            DrawPrimaryButton(g, ResultPrimaryRect, "再来一局", true);
            DrawSecondaryButton(g, ResultMenuRect, "返回主菜单", true);
        }

        private void DrawResignConfirmOverlay(Graphics g)
        {
            DrawOverlay(g, 150);
            DrawPanel(g, ResignPanel, true);
            UiKit.DrawText(g, "确定要投降吗？", UiKit.Font(30, FontStyle.Bold), UiKit.Ink,
                new RectangleF(ResignPanel.X + 30, ResignPanel.Y + 34, ResignPanel.Width - 60, 48), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawWrapped(g, "确认后本局会立刻结束并进入失败结算，当前关卡、金币与道具都会失去。", UiKit.Font(17, FontStyle.Regular), UiKit.Muted,
                new RectangleF(ResignPanel.X + 70, ResignPanel.Y + 106, ResignPanel.Width - 140, 70), StringAlignment.Center, StringAlignment.Near);
            UiKit.DrawText(g, "注意：确认框打开期间倒计时仍在继续", UiKit.Font(15, FontStyle.Bold), UiKit.Coral,
                new RectangleF(ResignPanel.X + 40, ResignPanel.Y + 198, ResignPanel.Width - 80, 34), StringAlignment.Center, StringAlignment.Center);

            bool confirmHover = IsHover(ResignConfirmRect);
            UiKit.Shadow(g, ResignConfirmRect, 12, 4, 90);
            UiKit.FillRound(g, ResignConfirmRect, 11, Color.FromArgb(126, 48, 36));
            UiKit.FillRound(g, new RectangleF(ResignConfirmRect.X + 3, ResignConfirmRect.Y + 3, ResignConfirmRect.Width - 6, ResignConfirmRect.Height - 8), 9,
                confirmHover ? Color.FromArgb(224, 92, 67) : UiKit.Coral);
            UiKit.DrawText(g, "确认投降", UiKit.Font(18, FontStyle.Bold), Color.FromArgb(255, 241, 205),
                ResignConfirmRect, StringAlignment.Center, StringAlignment.Center);
            DrawPrimaryButton(g, ResignCancelRect, "继续游戏", true);
        }

        private void DrawSettingsGear(Graphics g)
        {
            bool hover = IsHover(SettingsGearRect);
            RectangleF r = SettingsGearRect;
            if (hover) r.Y += 1;
            UiKit.Shadow(g, r, 8, 4, 96);
            UiKit.FillRound(g, r, 9, UiKit.WoodDark);
            UiKit.FillRound(g, new RectangleF(r.X + 3, r.Y + 2, r.Width - 6, r.Height - 7), 7,
                hover ? Color.FromArgb(255, 219, 119) : Color.FromArgb(235, 193, 102));
            UiKit.DrawText(g, "设置", UiKit.Font(14, FontStyle.Bold), UiKit.Ink, r, StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawSettingsOverlay(Graphics g)
        {
            DrawOverlay(g, 140);
            DrawPanel(g, SettingsPanel, true);
            UiKit.DrawText(g, "设置", UiKit.Font(32, FontStyle.Bold), UiKit.Ink,
                new RectangleF(SettingsPanel.X, SettingsPanel.Y + 18, SettingsPanel.Width, 46), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "调节会立即生效并自动保存", UiKit.Font(13.5f, FontStyle.Bold), UiKit.Muted,
                new RectangleF(SettingsPanel.X, SettingsPanel.Y + 64, SettingsPanel.Width, 24), StringAlignment.Center, StringAlignment.Center);

            UiKit.DrawText(g, "音乐音量", UiKit.Font(18, FontStyle.Bold), UiKit.Ink,
                new RectangleF(500, 260, 180, 30), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, ((int)Math.Round(settings.MusicVolume * 100)).ToString(), UiKit.NumberFont(18, FontStyle.Bold), UiKit.TealDark,
                new RectangleF(830, 260, 100, 30), StringAlignment.Far, StringAlignment.Center);
            DrawPixelSlider(g, MusicSliderRect, settings.MusicVolume, UiKit.Teal);
            UiKit.DrawText(g, audio.MusicAvailable ? ("已载入并分类随机播放：" + audio.MusicSummary) : "未找到分类音乐文件", UiKit.Font(12, FontStyle.Regular), UiKit.Muted,
                new RectangleF(500, 330, 430, 22), StringAlignment.Near, StringAlignment.Center);

            UiKit.DrawText(g, "音效音量", UiKit.Font(18, FontStyle.Bold), UiKit.Ink,
                new RectangleF(500, 358, 180, 30), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, ((int)Math.Round(settings.SoundVolume * 100)).ToString(), UiKit.NumberFont(18, FontStyle.Bold), UiKit.Amber,
                new RectangleF(830, 358, 100, 30), StringAlignment.Far, StringAlignment.Center);
            DrawPixelSlider(g, SoundSliderRect, settings.SoundVolume, UiKit.Amber);
            UiKit.DrawText(g, "滑动、合并、目标、道具、购买、倒计时与结算提示音", UiKit.Font(12, FontStyle.Regular), UiKit.Muted,
                new RectangleF(500, 428, 430, 22), StringAlignment.Near, StringAlignment.Center);

            bool hoverToggle = IsHover(FullscreenToggleRect);
            UiKit.FillRound(g, FullscreenToggleRect, 10, UiKit.WoodDark);
            UiKit.FillRound(g, new RectangleF(FullscreenToggleRect.X + 3, FullscreenToggleRect.Y + 3, FullscreenToggleRect.Width - 6, FullscreenToggleRect.Height - 7), 8,
                settings.Fullscreen ? (hoverToggle ? Color.FromArgb(91, 156, 72) : UiKit.Teal) : (hoverToggle ? Color.FromArgb(255, 219, 119) : Color.FromArgb(233, 194, 110)));
            UiKit.DrawText(g, settings.Fullscreen ? "全屏显示：开启" : "全屏显示：关闭", UiKit.Font(18, FontStyle.Bold),
                settings.Fullscreen ? Color.FromArgb(255, 245, 192) : UiKit.Ink, FullscreenToggleRect, StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "F11 可随时切换全屏与窗口  ·  游戏内打开设置不会暂停倒计时", UiKit.Font(12.5f, FontStyle.Bold), UiKit.Muted,
                new RectangleF(SettingsPanel.X + 30, 574, SettingsPanel.Width - 60, 26), StringAlignment.Center, StringAlignment.Center);

            string closeLabel = engine.State == ScreenState.MainMenu ? "返回主菜单" : (engine.State == ScreenState.Tutorial ? "返回教学" : "返回游戏");
            DrawPrimaryButton(g, SettingsCloseRect, closeLabel, true);
        }

        private void DrawPixelSlider(Graphics g, RectangleF track, double value, Color fill)
        {
            UiKit.FillRound(g, new RectangleF(track.X - 4, track.Y - 4, track.Width + 8, track.Height + 8), 8, UiKit.WoodDark);
            UiKit.FillRound(g, track, 6, Color.FromArgb(234, 211, 157));
            float amount = track.Width * (float)value;
            if (amount > 6) UiKit.FillRound(g, new RectangleF(track.X, track.Y, amount, track.Height), 6, fill);
            float knobX = track.X + amount;
            RectangleF knob = new RectangleF(knobX - 10, track.Y - 8, 22, track.Height + 16);
            UiKit.Shadow(g, knob, 6, 3, 90);
            UiKit.FillRound(g, knob, 6, Color.FromArgb(255, 232, 155));
            UiKit.StrokeRound(g, knob, 6, UiKit.WoodDark, 2f);
        }

        private string StageLabel(AugmentDef def)
        {
            if (def.StageMask == GameData.AllStages) return "2-1 / 3-1 / 4-1";
            if (def.StageMask == 3) return "2-1 / 3-1";
            if (def.StageMask == 6) return "3-1 / 4-1";
            if (def.StageMask == 4) return "4-1";
            return "特殊";
        }

        private void DrawCodexOverlay(Graphics g)
        {
            DrawOverlay(g, 158);
            RectangleF panel = CodexPanel;
            UiKit.Shadow(g, panel, 18, 10, 130);
            UiKit.FillRound(g, panel, 18, UiKit.WoodDark);
            UiKit.FillRound(g, new RectangleF(panel.X + 7, panel.Y + 7, panel.Width - 14, panel.Height - 14), 12, Color.FromArgb(248, 225, 158));
            UiKit.StrokeRound(g, panel, 18, Color.FromArgb(58, 35, 21), 2f);
            using (SolidBrush nail = new SolidBrush(UiKit.Amber))
            {
                g.FillRectangle(nail, panel.X + 16, panel.Y + 16, 8, 8);
                g.FillRectangle(nail, panel.Right - 24, panel.Y + 16, 8, 8);
                g.FillRectangle(nail, panel.X + 16, panel.Bottom - 24, 8, 8);
                g.FillRectangle(nail, panel.Right - 24, panel.Bottom - 24, 8, 8);
            }
            UiKit.DrawText(g, "海克斯与道具图鉴", UiKit.Font(32, FontStyle.Bold), UiKit.Ink,
                new RectangleF(panel.X + 30, 64, panel.Width - 60, 46), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "所有可能在本局出现的强化与道具，都可以在开局前慢慢翻阅", UiKit.Font(13.5f, FontStyle.Bold), UiKit.Muted,
                new RectangleF(panel.X + 30, 104, panel.Width - 60, 24), StringAlignment.Center, StringAlignment.Center);

            string[] tabNames = { "彩色海克斯 8", "金色海克斯 11", "银色海克斯 11", "道具 7" };
            for (int i = 0; i < CodexTabRects.Length; i++)
            {
                RectangleF r = CodexTabRects[i];
                bool active = codexTab == i;
                bool hover = IsHover(r);
                Color fill = active ? UiKit.Teal : (hover ? Color.FromArgb(255, 224, 136) : Color.FromArgb(235, 199, 119));
                Color text = active ? Color.FromArgb(255, 245, 192) : UiKit.Ink;
                UiKit.FillRound(g, r, 10, UiKit.WoodDark);
                UiKit.FillRound(g, new RectangleF(r.X + 3, r.Y + 2, r.Width - 6, r.Height - 6), 8, fill);
                UiKit.DrawText(g, tabNames[i], UiKit.Font(15, FontStyle.Bold), text, r, StringAlignment.Center, StringAlignment.Center);
            }
            DrawSecondaryButton(g, CodexCloseRect, "返回", true);

            if (codexTab < 3)
            {
                Rarity rarity = codexTab == 0 ? Rarity.Prismatic : (codexTab == 1 ? Rarity.Gold : Rarity.Silver);
                System.Collections.Generic.List<AugmentDef> list = new System.Collections.Generic.List<AugmentDef>();
                for (int i = 0; i < GameData.Augments.Length; i++)
                    if (GameData.Augments[i].Rarity == rarity) list.Add(GameData.Augments[i]);
                for (int i = 0; i < list.Count && i < 12; i++)
                {
                    int col = i % 3;
                    int row = i / 3;
                    RectangleF card = new RectangleF(96 + col * 414, 210 + row * 148, 400, 132);
                    Color accent = UiKit.RarityColor(rarity);
                    UiKit.Shadow(g, card, 8, 4, 80);
                    UiKit.FillStrokeRound(g, card, 10, Color.FromArgb(252, 230, 164), UiKit.WoodDark, 2f);
                    UiKit.FillRound(g, new RectangleF(card.X + 10, card.Y + 10, 6, card.Height - 20), 2, accent);
                    UiKit.DrawText(g, list[i].Name, UiKit.Font(19, FontStyle.Bold), UiKit.Ink,
                        new RectangleF(card.X + 26, card.Y + 8, 230, 32), StringAlignment.Near, StringAlignment.Center);
                    UiKit.DrawText(g, StageLabel(list[i]), UiKit.Font(11.5f, FontStyle.Bold), UiKit.Muted,
                        new RectangleF(card.X + 246, card.Y + 8, 140, 32), StringAlignment.Far, StringAlignment.Center);
                    UiKit.DrawWrapped(g, list[i].Description, UiKit.Font(14, FontStyle.Regular), UiKit.Ink,
                        new RectangleF(card.X + 26, card.Y + 43, card.Width - 42, 78), StringAlignment.Near, StringAlignment.Near);
                }
            }
            else
            {
                for (int i = 0; i < GameData.Items.Length; i++)
                {
                    int col = i % 3;
                    int row = i / 3;
                    RectangleF card = new RectangleF(96 + col * 414, 210 + row * 148, 400, 132);
                    ItemDef item = GameData.Items[i];
                    UiKit.Shadow(g, card, 8, 4, 80);
                    UiKit.FillStrokeRound(g, card, 10, Color.FromArgb(252, 230, 164), UiKit.WoodDark, 2f);
                    RectangleF iconBox = new RectangleF(card.X + 16, card.Y + 24, 62, 62);
                    UiKit.FillStrokeRound(g, iconBox, 10, Color.FromArgb(255, 244, 196), UiKit.Wood, 2f);
                    UiKit.DrawItemIcon(g, item.Type, new RectangleF(iconBox.X + 13, iconBox.Y + 13, 36, 36), item.Accent);
                    UiKit.DrawText(g, item.Name, UiKit.Font(22, FontStyle.Bold), UiKit.Ink,
                        new RectangleF(card.X + 92, card.Y + 12, 180, 34), StringAlignment.Near, StringAlignment.Center);
                    UiKit.DrawText(g, "原价 " + item.Price + " 金币", UiKit.Font(13, FontStyle.Bold), UiKit.Amber,
                        new RectangleF(card.X + 260, card.Y + 12, 122, 34), StringAlignment.Far, StringAlignment.Center);
                    UiKit.DrawWrapped(g, item.Description, UiKit.Font(14, FontStyle.Regular), UiKit.Ink,
                        new RectangleF(card.X + 92, card.Y + 48, card.Width - 108, 72), StringAlignment.Near, StringAlignment.Near);
                }
                UiKit.DrawText(g, "道具价格受“砍价高手”影响时，商店成交价每件减1，最低为1；出售类效果仍按原价计算。", UiKit.Font(13, FontStyle.Bold), UiKit.Muted,
                    new RectangleF(panel.X + 40, 670, panel.Width - 80, 32), StringAlignment.Center, StringAlignment.Center);
            }
        }

        private void DrawPrimaryButton(Graphics g, RectangleF r, string text, bool enabled)
        {
            bool hover = enabled && IsHover(r);
            if (hover) r.Y -= 2;
            if (enabled) UiKit.Shadow(g, r, 13, 5, hover ? 42 : 28);
            UiKit.FillRound(g, r, 13, enabled ? Color.FromArgb(51, 104, 55) : Color.FromArgb(190, 167, 118));
            if (enabled)
            {
                UiKit.FillRound(g, new RectangleF(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 8), 10, hover ? Color.FromArgb(91, 156, 72) : UiKit.Teal);
            }
            UiKit.DrawText(g, text, UiKit.Font(18, FontStyle.Bold), enabled ? Color.FromArgb(255, 245, 192) : Color.FromArgb(119, 94, 61), r, StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawSecondaryButton(Graphics g, RectangleF r, string text, bool enabled)
        {
            bool hover = enabled && IsHover(r);
            if (hover) r.Y -= 2;
            UiKit.Shadow(g, r, 10, 4, 78);
            UiKit.FillStrokeRound(g, r, 11, hover ? Color.FromArgb(255, 224, 136) : Color.FromArgb(239, 204, 122), UiKit.WoodDark, 2.5f);
            UiKit.DrawText(g, text, UiKit.Font(17, FontStyle.Bold), enabled ? (hover ? UiKit.TealDark : UiKit.Ink) : Color.FromArgb(150, 160, 156),
                r, StringAlignment.Center, StringAlignment.Center);
        }
    }
}
