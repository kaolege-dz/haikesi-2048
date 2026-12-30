using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Augment2048
{
    public sealed partial class GameForm
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            UpdateViewTransform();
            Graphics g = e.Graphics;
            g.Clear(Color.FromArgb(184, 133, 78));
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            // Keep the typeface pixel/typewriter character while staying readable when Windows scales the window.
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.TranslateTransform(viewOffsetX, viewOffsetY);
            g.ScaleTransform(viewScale, viewScale);
            g.SetClip(new RectangleF(0, 0, VirtualWidth, VirtualHeight));

            hoverTooltipTitle = "";
            hoverTooltipBody = "";
            using (SolidBrush bg = new SolidBrush(UiKit.Canvas))
            {
                g.FillRectangle(bg, 0, 0, VirtualWidth, VirtualHeight);
            }
            DrawParchmentPattern(g);

            if (engine.State == ScreenState.MainMenu)
            {
                DrawMainMenu(g);
            }
            else if (engine.State == ScreenState.Victory || engine.State == ScreenState.Defeat)
            {
                DrawResultScreen(g);
            }
            else
            {
                DrawGameScreen(g);
                if (engine.State == ScreenState.AugmentChoice) DrawAugmentOverlay(g);
                else if (engine.State == ScreenState.ChoosingCarryCell) DrawCarryOverlay(g);
                else if (engine.State == ScreenState.Shop) DrawShopOverlay(g);
                else if (engine.State == ScreenState.Tutorial && engine.TutorialDone) DrawTutorialDoneOverlay(g);
            }

            if (overlay == OverlayKind.Settings) DrawSettingsOverlay(g);
            else if (overlay == OverlayKind.Codex) DrawCodexOverlay(g);
            else if (overlay == OverlayKind.ResignConfirm) DrawResignConfirmOverlay(g);

            if (GameEngine.NowSeconds() < toastUntil && toastText.Length > 0)
            {
                DrawToast(g, toastText);
            }
            if (hoverTooltipTitle.Length > 0)
            {
                DrawTooltip(g);
            }
        }

        private void DrawBrand(Graphics g, bool compact)
        {
            if (compact)
            {
                UiKit.DrawText(g, "AUGMENT", UiKit.NumberFont(22, FontStyle.Bold), Color.FromArgb(58, 35, 21),
                    new RectangleF(59, 37, 128, 32), StringAlignment.Near, StringAlignment.Center);
                UiKit.DrawText(g, "AUGMENT", UiKit.NumberFont(22, FontStyle.Bold), Color.FromArgb(255, 241, 181),
                    new RectangleF(56, 34, 128, 32), StringAlignment.Near, StringAlignment.Center);
                UiKit.DrawText(g, "2048", UiKit.NumberFont(22, FontStyle.Bold), Color.FromArgb(58, 35, 21),
                    new RectangleF(187, 37, 64, 32), StringAlignment.Near, StringAlignment.Center);
                UiKit.DrawText(g, "2048", UiKit.NumberFont(22, FontStyle.Bold), Color.FromArgb(255, 211, 83),
                    new RectangleF(184, 34, 64, 32), StringAlignment.Near, StringAlignment.Center);
                UiKit.DrawText(g, "限时合成 · 随机强化", UiKit.Font(13, FontStyle.Bold), Color.FromArgb(255, 240, 183),
                    new RectangleF(258, 34, 220, 32), StringAlignment.Near, StringAlignment.Center);
            }
            else
            {
                UiKit.DrawText(g, "AUGMENT 2048", UiKit.NumberFont(46, FontStyle.Bold), UiKit.Ink,
                    new RectangleF(0, 0, 1, 1), StringAlignment.Near, StringAlignment.Center);
            }
        }

        private void DrawGameScreen(Graphics g)
        {
            DrawBrand(g, true);
            if ((engine.State == ScreenState.Playing || engine.State == ScreenState.Tutorial) && overlay == OverlayKind.None)
                DrawSettingsGear(g);
            DrawBoard(g);
            DrawLeftHud(g);
            DrawRightHud(g);
            if (engine.State == ScreenState.Playing || engine.State == ScreenState.Tutorial)
            {
                DrawItemPrompt(g);
                DrawTutorialHint(g);
            }
        }

        private void DrawPanel(Graphics g, RectangleF rect, bool shadow)
        {
            if (shadow) UiKit.Shadow(g, rect, 12, 5, 22);
            UiKit.FillRound(g, rect, 12, UiKit.WoodDark);
            UiKit.FillRound(g, new RectangleF(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8), 8, UiKit.Surface);
            UiKit.StrokeRound(g, rect, 12, Color.FromArgb(74, 44, 27), 1f);
        }

        private void DrawParchmentPattern(Graphics g)
        {
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(42, 55, 119, 62)))
            using (SolidBrush light = new SolidBrush(Color.FromArgb(38, 165, 204, 110)))
            {
                for (int y = 8; y < 900; y += 32)
                {
                    for (int x = (y / 32 % 2) * 16 + 8; x < 1440; x += 32)
                    {
                        g.FillRectangle(dark, x, y, 4, 4);
                        g.FillRectangle(light, x + 10, y + 10, 4, 4);
                        g.FillRectangle(dark, x + 20, y + 4, 2, 2);
                    }
                }
            }
        }

        private void DrawBoard(Graphics g)
        {
            UiKit.Shadow(g, BoardRect, 18, 8, 36);
            UiKit.FillRound(g, BoardRect, 18, UiKit.Board);
            UiKit.StrokeRound(g, BoardRect, 18, UiKit.WoodDark, 4f);
            // Plank seams and hand-placed nails give the board a built wooden frame.
            using (SolidBrush seam = new SolidBrush(Color.FromArgb(70, 77, 45, 28)))
            using (SolidBrush nail = new SolidBrush(Color.FromArgb(210, 214, 157, 82)))
            {
                g.FillRectangle(seam, BoardRect.X + 10, BoardRect.Y + 319, BoardRect.Width - 20, 3);
                g.FillRectangle(nail, BoardRect.X + 9, BoardRect.Y + 9, 5, 5);
                g.FillRectangle(nail, BoardRect.Right - 14, BoardRect.Y + 9, 5, 5);
                g.FillRectangle(nail, BoardRect.X + 9, BoardRect.Bottom - 14, 5, 5);
                g.FillRectangle(nail, BoardRect.Right - 14, BoardRect.Bottom - 14, 5, 5);
            }
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    RectangleF er = CellRect(r, c);
                    UiKit.FillRound(g, er, 10, Color.FromArgb(73, 43, 28));
                    UiKit.FillRound(g, new RectangleF(er.X + 3, er.Y + 3, er.Width - 6, er.Height - 6), 8, UiKit.Empty);
                }
            }

            double animationAge = GameEngine.NowSeconds() - moveAnimStart;
            bool animating = moveOutcome != null && moveOutcome.Moved && animationAge >= 0.0 && animationAge < 0.115;
            if (animating)
            {
                float raw = (float)(animationAge / 0.115);
                float t = 1f - (1f - raw) * (1f - raw) * (1f - raw);
                bool[,] destUsed = new bool[4, 4];
                bool[,] mergeDest = new bool[4, 4];
                for (int i = 0; i < moveOutcome.Animations.Count; i++)
                {
                    MoveAnim a = moveOutcome.Animations[i];
                    destUsed[a.ToRow, a.ToCol] = true;
                    if (a.MergeSource) mergeDest[a.ToRow, a.ToCol] = true;
                }
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        Tile tile = engine.GetTile(r, c);
                        if (tile != null && !destUsed[r, c]) DrawTile(g, tile, CellRect(r, c), 1f);
                    }
                }
                for (int i = 0; i < moveOutcome.Animations.Count; i++)
                {
                    MoveAnim a = moveOutcome.Animations[i];
                    RectangleF from = CellRect(a.FromRow, a.FromCol);
                    RectangleF to = CellRect(a.ToRow, a.ToCol);
                    float x = from.X + (to.X - from.X) * t;
                    float y = from.Y + (to.Y - from.Y) * t;
                    DrawTileValue(g, a.Value, new RectangleF(x, y, from.Width, from.Height), 1f, a.MergeSource ? (1f - raw * 0.18f) : 1f);
                }
                if (raw > 0.48f)
                {
                    float k = (raw - 0.48f) / 0.52f;
                    float scale = 0.86f + 0.14f * k + 0.035f * (float)Math.Sin(k * Math.PI);
                    for (int r = 0; r < 4; r++)
                    {
                        for (int c = 0; c < 4; c++)
                        {
                            if (!mergeDest[r, c]) continue;
                            Tile tile = engine.GetTile(r, c);
                            if (tile != null) DrawTile(g, tile, CellRect(r, c), scale, false);
                        }
                    }
                }
            }
            else
            {
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        Tile tile = engine.GetTile(r, c);
                        if (tile != null) DrawTile(g, tile, CellRect(r, c), 1f);
                    }
                }
                moveOutcome = null;
            }

            if (engine.State == ScreenState.Playing || engine.State == ScreenState.Tutorial)
            {
                Tile oldest = engine.GetOldestTarget();
                if (oldest != null && (!animating || animationAge > 0.07))
                {
                    RectangleF rr = CellRect(oldest.Row, oldest.Col);
                    UiKit.StrokeRound(g, new RectangleF(rr.X + 2, rr.Y + 2, rr.Width - 4, rr.Height - 4), 9, UiKit.Amber, 4.2f);
                    RectangleF badge = new RectangleF(rr.Right - 54, rr.Y + 8, 44, 24);
                    UiKit.FillRound(g, badge, 8, UiKit.Amber);
                    UiKit.DrawText(g, "目标", UiKit.Font(12, FontStyle.Bold), Color.White, badge, StringAlignment.Center, StringAlignment.Center);
                }

                if (selectedItem.HasValue && selectedItem.Value != ItemType.Hourglass)
                {
                    List<Cell> valid = engine.ValidItemCells(selectedItem.Value, selectedCells);
                    for (int i = 0; i < valid.Count; i++)
                    {
                        RectangleF rr = CellRect(valid[i].Row, valid[i].Col);
                        UiKit.FillRound(g, new RectangleF(rr.X + 2, rr.Y + 2, rr.Width - 4, rr.Height - 4), 9, Color.FromArgb(48, 93, 174, 76));
                        UiKit.StrokeRound(g, new RectangleF(rr.X + 2, rr.Y + 2, rr.Width - 4, rr.Height - 4), 9, UiKit.Teal, 3f);
                    }
                    for (int i = 0; i < selectedCells.Count; i++)
                    {
                        RectangleF rr = CellRect(selectedCells[i].Row, selectedCells[i].Col);
                        UiKit.StrokeRound(g, new RectangleF(rr.X + 4, rr.Y + 4, rr.Width - 8, rr.Height - 8), 9, UiKit.Amber, 5f);
                    }
                }
            }
            else if (engine.State == ScreenState.ChoosingCarryCell)
            {
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        RectangleF rr = CellRect(r, c);
                        bool hover = rr.Contains(mouseVirtual);
                        UiKit.FillRound(g, new RectangleF(rr.X + 2, rr.Y + 2, rr.Width - 4, rr.Height - 4), 9,
                            hover ? Color.FromArgb(105, 97, 177, 75) : Color.FromArgb(48, 93, 174, 76));
                        UiKit.StrokeRound(g, new RectangleF(rr.X + 2, rr.Y + 2, rr.Width - 4, rr.Height - 4), 9, UiKit.Teal, hover ? 4f : 2.5f);
                    }
                }
            }
        }

        private void DrawTile(Graphics g, Tile tile, RectangleF rect, float scale)
        {
            DrawTile(g, tile, rect, scale, true);
        }

        private void DrawTile(Graphics g, Tile tile, RectangleF rect, float scale, bool allowPulse)
        {
            float pulse = 1f;
            if (allowPulse)
            {
                double age = GameEngine.NowSeconds() - tile.PulseAt;
                if (age >= 0.0 && age < 0.15)
                {
                    float k = (float)(age / 0.15);
                    pulse = 1f + 0.08f * (float)Math.Sin((1f - k) * Math.PI * 0.5f);
                }
            }
            DrawTileValue(g, tile.Value, rect, scale * pulse, allowPulse ? pulse : 1f);
        }

        private void DrawTileValue(Graphics g, int value, RectangleF rect, float scale, float alphaScale)
        {
            float w = rect.Width * scale;
            float h = rect.Height * scale;
            RectangleF rr = new RectangleF(rect.X + (rect.Width - w) / 2f, rect.Y + (rect.Height - h) / 2f, w, h);
            Color back = UiKit.TileBack(value);
            Color ink = UiKit.TileInk(value);
            float radius = 10f * Math.Max(0.75f, scale);
            UiKit.FillRound(g, new RectangleF(rr.X + 3, rr.Y + 4, rr.Width, rr.Height), radius, Color.FromArgb(92, 55, 32, 21));
            UiKit.FillRound(g, rr, radius, Color.FromArgb(80, 48, 29));
            RectangleF inner = new RectangleF(rr.X + 3, rr.Y + 3, rr.Width - 6, rr.Height - 6);
            UiKit.FillRound(g, inner, Math.Max(3, radius - 2), back);
            using (SolidBrush shine = new SolidBrush(UiKit.Alpha(Color.White, 42)))
            {
                g.FillRectangle(shine, inner.X + 4, inner.Y + 3, inner.Width - 8, 3);
            }
            string text = value.ToString();
            int digits = text.Length;
            float fontPx = rr.Width * (digits <= 2 ? 0.36f : (digits == 3 ? 0.33f : (digits == 4 ? 0.285f : (digits == 5 ? 0.235f : 0.195f))));
            UiKit.DrawText(g, text, UiKit.NumberFont(fontPx, FontStyle.Bold), ink,
                new RectangleF(rr.X - 1, rr.Y - 1, rr.Width, rr.Height), StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawLeftHud(Graphics g)
        {
            LevelDef def = GameData.Levels[engine.LevelIndex];
            DrawPanel(g, LevelCard, true);
            UiKit.DrawText(g, engine.State == ScreenState.Tutorial ? "教学关" : "当前关卡", UiKit.Font(13, FontStyle.Bold), UiKit.Muted,
                new RectangleF(LevelCard.X + 18, LevelCard.Y + 13, 120, 22), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, engine.State == ScreenState.Tutorial ? ("1-" + (engine.TutorialIndex + 1)) : def.Name,
                UiKit.NumberFont(36, FontStyle.Bold), UiKit.Ink,
                new RectangleF(LevelCard.X + 18, LevelCard.Y + 36, 138, 54), StringAlignment.Near, StringAlignment.Center);
            string chapter = engine.State == ScreenState.Tutorial ? "自由练习" : (def.IsBoss ? "最终挑战" : ("正式进度  " + (engine.LevelIndex + 1) + " / 10"));
            UiKit.DrawText(g, chapter, UiKit.Font(13, FontStyle.Regular), UiKit.Muted,
                new RectangleF(LevelCard.X + 142, LevelCard.Y + 48, 160, 28), StringAlignment.Far, StringAlignment.Center);
            for (int i = 0; i < 10; i++)
            {
                Color c = i < engine.LevelIndex ? UiKit.Teal : (i == engine.LevelIndex ? UiKit.Amber : UiKit.Border);
                if (engine.State != ScreenState.Tutorial)
                    UiKit.FillRound(g, new RectangleF(LevelCard.X + 146 + (i % 5) * 27, LevelCard.Y + 75 + (i / 5) * 10, 20, 5), 2.5f, c);
            }

            DrawPanel(g, TargetCard, true);
            UiKit.DrawText(g, "提交目标", UiKit.Font(13, FontStyle.Bold), UiKit.Muted,
                new RectangleF(TargetCard.X + 18, TargetCard.Y + 13, 120, 22), StringAlignment.Near, StringAlignment.Center);
            RectangleF targetTile = new RectangleF(TargetCard.X + 18, TargetCard.Y + 43, 92, 92);
            DrawTileValue(g, engine.TargetValue, targetTile, 1f, 1f);
            UiKit.DrawText(g, "只提交这一个数字", UiKit.Font(14, FontStyle.Bold), UiKit.Ink,
                new RectangleF(TargetCard.X + 126, TargetCard.Y + 50, 176, 28), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawWrapped(g, "棋盘出现目标后按钮点亮，可由你决定何时提交。", UiKit.Font(13, FontStyle.Regular), UiKit.Muted,
                new RectangleF(TargetCard.X + 126, TargetCard.Y + 81, 174, 62), StringAlignment.Near, StringAlignment.Near);

            DrawPanel(g, TimeCard, true);
            double rem = engine.RemainingSeconds;
            bool danger = engine.State == ScreenState.Playing && rem <= 10.0;
            UiKit.DrawText(g, "倒计时", UiKit.Font(13, FontStyle.Bold), UiKit.Muted,
                new RectangleF(TimeCard.X + 18, TimeCard.Y + 13, 100, 22), StringAlignment.Near, StringAlignment.Center);
            string timeText;
            if (engine.State == ScreenState.Tutorial) timeText = "∞";
            else if (engine.State == ScreenState.AugmentChoice || engine.State == ScreenState.ChoosingCarryCell)
                timeText = FormatTime(engine.CurrentDuration);
            else timeText = FormatTime(rem);
            Color timeColor = danger ? UiKit.Coral : UiKit.Ink;
            UiKit.DrawText(g, timeText, UiKit.NumberFont(43, FontStyle.Bold), timeColor,
                new RectangleF(TimeCard.X + 18, TimeCard.Y + 34, 250, 56), StringAlignment.Near, StringAlignment.Center);
            RectangleF barBg = new RectangleF(TimeCard.X + 18, TimeCard.Y + 102, 284, 12);
            UiKit.FillRound(g, barBg, 6, Color.FromArgb(220, 188, 123));
            double ratio = engine.State == ScreenState.Tutorial ? 1.0 : (engine.State == ScreenState.Playing ? rem / Math.Max(1.0, engine.CurrentDuration) : 1.0);
            if (ratio < 0) ratio = 0;
            if (ratio > 1) ratio = 1;
            if (ratio > 0.015)
                UiKit.FillRound(g, new RectangleF(barBg.X, barBg.Y, Math.Max(12, barBg.Width * (float)ratio), barBg.Height), 6, danger ? UiKit.Coral : UiKit.Teal);

            DrawPanel(g, GoldCard, true);
            UiKit.DrawText(g, "金币", UiKit.Font(13, FontStyle.Bold), UiKit.Muted,
                new RectangleF(GoldCard.X + 18, GoldCard.Y + 12, 70, 22), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, engine.Gold.ToString(), UiKit.NumberFont(38, FontStyle.Bold), UiKit.Amber,
                new RectangleF(GoldCard.X + 18, GoldCard.Y + 29, 96, 44), StringAlignment.Near, StringAlignment.Center);
            string interestText = engine.HasAug("compound") ? "利滚利：每4金币 +1\n单次上限 8" : "基础利息：每5金币 +1\n单次上限 5";
            UiKit.DrawWrapped(g, interestText, UiKit.Font(12.5f, FontStyle.Regular), UiKit.Muted,
                new RectangleF(GoldCard.X + 124, GoldCard.Y + 16, 176, 52), StringAlignment.Far, StringAlignment.Center);

            bool canSubmit = engine.CanSubmit();
            bool hoverSubmit = canSubmit && IsHover(SubmitRect);
            Color submitBack = canSubmit ? (hoverSubmit ? UiKit.TealDark : UiKit.Teal) : Color.FromArgb(193, 169, 119);
            if (canSubmit) UiKit.Shadow(g, SubmitRect, 12, 4, 34);
            UiKit.FillRound(g, SubmitRect, 12, submitBack);
            string submitText = canSubmit ? ("提交 " + engine.TargetValue) : "提交 " + engine.TargetValue;
            UiKit.DrawText(g, submitText, UiKit.Font(22, FontStyle.Bold), canSubmit ? Color.FromArgb(255, 250, 222) : Color.FromArgb(119, 94, 61),
                SubmitRect, StringAlignment.Center, StringAlignment.Center);

            if (engine.State == ScreenState.Playing)
            {
                bool hover = IsHover(ResignRect);
                UiKit.Shadow(g, ResignRect, 9, 3, 70);
                UiKit.FillStrokeRound(g, ResignRect, 10, hover ? Color.FromArgb(248, 162, 127) : Color.FromArgb(247, 205, 171), UiKit.Coral, 2f);
                string resignLabel = engine.CanResignNow() ? "已无可用操作 · 认输并重开" : "投降并重开本局";
                UiKit.DrawText(g, resignLabel, UiKit.Font(13.5f, FontStyle.Bold), UiKit.Coral,
                    ResignRect, StringAlignment.Center, StringAlignment.Center);
            }
        }

        private string FormatTime(double seconds)
        {
            if (seconds < 0) seconds = 0;
            int whole = (int)Math.Ceiling(seconds);
            int m = whole / 60;
            int s = whole % 60;
            return m.ToString("00") + ":" + s.ToString("00");
        }

        private void DrawRightHud(Graphics g)
        {
            bool interactive = overlay == OverlayKind.None && (engine.State == ScreenState.Playing || engine.State == ScreenState.Tutorial);
            DrawPanel(g, ItemsPanel, true);
            UiKit.DrawText(g, "随身道具", UiKit.Font(16, FontStyle.Bold), UiKit.Ink,
                new RectangleF(ItemsPanel.X + 18, ItemsPanel.Y + 14, 120, 28), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, "点击使用", UiKit.Font(12, FontStyle.Regular), UiKit.Muted,
                new RectangleF(ItemsPanel.X + 190, ItemsPanel.Y + 14, 112, 28), StringAlignment.Far, StringAlignment.Center);

            for (int i = 0; i < 7; i++)
            {
                RectangleF rr = ItemRect(i);
                ItemDef def = GameData.Items[i];
                bool has = engine.Inventory[i] > 0;
                bool usable = engine.CanUseItem((ItemType)i);
                bool hover = interactive && IsHover(rr);
                bool selected = selectedItem.HasValue && (int)selectedItem.Value == i;
                Color fill = selected ? UiKit.TealSoft : (hover && usable ? Color.FromArgb(255, 232, 158) : Color.FromArgb(249, 220, 154));
                Color border = selected ? UiKit.Teal : (hover && usable ? UiKit.GrassDark : UiKit.Border);
                UiKit.FillStrokeRound(g, rr, 10, fill, border, selected ? 2.4f : 1.1f);
                int alpha = usable ? 255 : (has ? 115 : 55);
                UiKit.DrawItemIcon(g, (ItemType)i, new RectangleF(rr.X + 27, rr.Y + 7, 38, 38), UiKit.Alpha(def.Accent, alpha));
                UiKit.DrawText(g, def.Name, UiKit.Font(13, FontStyle.Bold), UiKit.Alpha(UiKit.Ink, alpha),
                    new RectangleF(rr.X + 3, rr.Y + 51, rr.Width - 6, 24), StringAlignment.Center, StringAlignment.Center);
                RectangleF badge = new RectangleF(rr.Right - 27, rr.Y + 6, 22, 22);
                UiKit.FillRound(g, badge, 11, has ? def.Accent : Color.FromArgb(173, 153, 113));
                UiKit.DrawText(g, engine.Inventory[i].ToString(), UiKit.NumberFont(12, FontStyle.Bold), Color.White,
                    badge, StringAlignment.Center, StringAlignment.Center);
                if (hover)
                {
                    hoverTooltipTitle = def.Name + "  ·  " + def.Price + " 金币";
                    hoverTooltipBody = def.Description;
                    hoverTooltipAccent = def.Accent;
                }
            }

            DrawPanel(g, AugmentsPanel, true);
            UiKit.DrawText(g, "已选海克斯", UiKit.Font(16, FontStyle.Bold), UiKit.Ink,
                new RectangleF(AugmentsPanel.X + 18, AugmentsPanel.Y + 14, 140, 28), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, engine.OwnedOrder.Count + " / 3", UiKit.NumberFont(13, FontStyle.Bold), UiKit.Muted,
                new RectangleF(AugmentsPanel.X + 220, AugmentsPanel.Y + 14, 82, 28), StringAlignment.Far, StringAlignment.Center);
            if (engine.OwnedOrder.Count == 0)
            {
                UiKit.DrawText(g, "尚未选择强化", UiKit.Font(14, FontStyle.Regular), UiKit.Muted,
                    new RectangleF(AugmentsPanel.X + 18, AugmentsPanel.Y + 88, 284, 32), StringAlignment.Center, StringAlignment.Center);
            }
            else
            {
                for (int i = 0; i < engine.OwnedOrder.Count && i < 3; i++)
                {
                    AugmentDef def = GameData.GetAugment(engine.OwnedOrder[i]);
                    RectangleF rr = AugmentRowRect(i);
                    bool hover = interactive && IsHover(rr);
                    UiKit.FillStrokeRound(g, rr, 8, hover ? Color.FromArgb(255, 225, 150) : Color.FromArgb(248, 216, 144), UiKit.Border, 1.5f);
                    Color rc = UiKit.RarityColor(def.Rarity);
                    UiKit.FillRound(g, new RectangleF(rr.X, rr.Y + 8, 5, rr.Height - 16), 2.5f, rc);
                    UiKit.DrawText(g, def.Name, UiKit.Font(13.5f, FontStyle.Bold), UiKit.Ink,
                        new RectangleF(rr.X + 16, rr.Y + 5, 190, 40), StringAlignment.Near, StringAlignment.Center);
                    UiKit.DrawText(g, UiKit.RarityName(def.Rarity), UiKit.Font(11.5f, FontStyle.Bold), rc,
                        new RectangleF(rr.X + 190, rr.Y + 5, 86, 40), StringAlignment.Far, StringAlignment.Center);
                    if (hover)
                    {
                        hoverTooltipTitle = def.Name;
                        hoverTooltipBody = def.Description;
                        hoverTooltipAccent = rc;
                    }
                }
            }
        }

        private void DrawItemPrompt(Graphics g)
        {
            if (!selectedItem.HasValue) return;
            ItemType type = selectedItem.Value;
            ItemDef def = GameData.GetItem(type);
            if (type == ItemType.Hourglass)
            {
                RectangleF panel = new RectangleF(470, 798, 500, 70);
                UiKit.Shadow(g, panel, 14, 4, 28);
                UiKit.FillRound(g, panel, 14, UiKit.DarkPanel);
                UiKit.DrawItemIcon(g, type, new RectangleF(486, 814, 36, 36), UiKit.Amber);
                UiKit.DrawText(g, "小沙漏：倒计时 +5 秒", UiKit.Font(14, FontStyle.Bold), Color.White,
                    new RectangleF(532, 808, 214, 46), StringAlignment.Near, StringAlignment.Center);
                bool confirmHover = IsHover(HourglassConfirmRect);
                UiKit.FillRound(g, HourglassConfirmRect, 10, confirmHover ? UiKit.TealDark : UiKit.Teal);
                UiKit.DrawText(g, "确认使用", UiKit.Font(14, FontStyle.Bold), Color.White,
                    HourglassConfirmRect, StringAlignment.Center, StringAlignment.Center);
                bool cancelHover = IsHover(ItemCancelRect);
                UiKit.FillStrokeRound(g, ItemCancelRect, 10, cancelHover ? Color.FromArgb(104, 67, 40) : UiKit.DarkPanel,
                    Color.FromArgb(190, 146, 89), 1.5f);
                UiKit.DrawText(g, "取消", UiKit.Font(13, FontStyle.Bold), Color.FromArgb(255, 239, 188),
                    ItemCancelRect, StringAlignment.Center, StringAlignment.Center);
            }
            else
            {
                int need = engine.RequiredItemTargets(type);
                string text;
                if (type == ItemType.Hammer) text = "锤子：选择 1 个非空方块";
                else if (type == ItemType.TwoTwoTwo) text = "222：选择空格或数字 2";
                else if (type == ItemType.Multiplier) text = "倍增器：选择 1 个非空方块";
                else if (type == ItemType.Swap) text = selectedCells.Count == 0 ? "置换：选择第 1 个格子" : "置换：选择第 2 个格子";
                else if (type == ItemType.Splitter) text = selectedCells.Count == 0 ? "拆解器：选择不小于 4 的方块" : "拆解器：选择另一个空格";
                else text = selectedCells.Count == 0 ? "复印机：选择要复制的数字" : "复印机：选择一个空格";
                RectangleF panel = new RectangleF(510, 806, 420, 54);
                UiKit.Shadow(g, panel, 14, 4, 30);
                UiKit.FillRound(g, panel, 14, UiKit.DarkPanel);
                UiKit.DrawText(g, text + "  ·  右键取消", UiKit.Font(14, FontStyle.Bold), Color.White,
                    new RectangleF(panel.X + 16, panel.Y, panel.Width - 32, panel.Height), StringAlignment.Center, StringAlignment.Center);
            }
        }

        private void DrawTutorialHint(Graphics g)
        {
            if (engine.State != ScreenState.Tutorial || engine.TutorialDone || selectedItem.HasValue) return;
            RectangleF panel = new RectangleF(504, 812, 432, 46);
            UiKit.FillRound(g, panel, 14, UiKit.DarkPanel);
            string text = engine.TutorialIndex == 0
                ? "按住棋盘向左、右、上或下拖动，合成目标 8"
                : (engine.TutorialUsedItem ? "很好，现在点击左下角的“提交 8”" : "点击右下道具，再用鼠标点击一个合法格子");
            if (engine.TutorialIndex == 0 && engine.GetOldestTarget() != null) text = "8 已经出现，点击左侧“提交 8”";
            UiKit.DrawText(g, text, UiKit.Font(13.5f, FontStyle.Bold), Color.White,
                panel, StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawToast(Graphics g, string text)
        {
            Font f = UiKit.Font(14, FontStyle.Bold);
            SizeF measured = g.MeasureString(text, f);
            float w = Math.Max(150, measured.Width + 42);
            RectangleF rr = new RectangleF(720 - w / 2f, 84, w, 42);
            UiKit.Shadow(g, rr, 14, 3, 26);
            UiKit.FillRound(g, rr, 14, UiKit.DarkPanel);
            UiKit.DrawText(g, text, f, Color.White, rr, StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawTooltip(Graphics g)
        {
            Font titleFont = UiKit.Font(14, FontStyle.Bold);
            Font bodyFont = UiKit.Font(13, FontStyle.Regular);
            SizeF ts = g.MeasureString(hoverTooltipTitle, titleFont);
            SizeF bs = g.MeasureString(hoverTooltipBody, bodyFont, 310);
            float bodyH = Math.Max(24, bs.Height + 4);
            float w = Math.Max(210, Math.Min(350, Math.Max(ts.Width + 36, bs.Width + 32)));
            float h = 48 + bodyH + 16;
            float x = mouseVirtual.X + 18;
            float y = mouseVirtual.Y + 18;
            if (x + w > 1424) x = mouseVirtual.X - w - 16;
            if (y + h > 884) y = mouseVirtual.Y - h - 16;
            if (x < 16) x = 16;
            if (y < 16) y = 16;
            RectangleF rr = new RectangleF(x, y, w, h);
            UiKit.Shadow(g, rr, 12, 5, 58);
            UiKit.FillRound(g, rr, 12, UiKit.DarkPanel);
            UiKit.FillRound(g, new RectangleF(rr.X, rr.Y, 6, rr.Height), 3, hoverTooltipAccent);
            UiKit.DrawText(g, hoverTooltipTitle, titleFont, Color.White,
                new RectangleF(rr.X + 18, rr.Y + 9, rr.Width - 28, 26), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawWrapped(g, hoverTooltipBody, bodyFont, Color.FromArgb(247, 224, 170),
                new RectangleF(rr.X + 18, rr.Y + 40, rr.Width - 30, bodyH), StringAlignment.Near, StringAlignment.Near);
        }
    }
}
