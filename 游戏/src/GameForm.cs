using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Augment2048
{
    public sealed partial class GameForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        public const float VirtualWidth = 1440f;
        public const float VirtualHeight = 900f;

        private enum OverlayKind { None, Settings, Codex, ResignConfirm }

        private readonly GameEngine engine = new GameEngine();
        private readonly Timer frameTimer = new Timer();
        private readonly UserSettings settings;
        private readonly AudioManager audio;

        private float viewScale = 1f;
        private float viewOffsetX = 0f;
        private float viewOffsetY = 0f;
        private PointF mouseVirtual = new PointF(-1000, -1000);
        private bool mouseInside = false;

        private bool dragging;
        private bool dragLocked;
        private PointF dragStart;
        private MoveOutcome moveOutcome;
        private double moveAnimStart = -10.0;

        private ItemType? selectedItem;
        private readonly List<Cell> selectedCells = new List<Cell>();
        private string toastText = "";
        private double toastUntil = -1.0;
        private string hoverTooltipTitle = "";
        private string hoverTooltipBody = "";
        private Color hoverTooltipAccent = UiKit.Teal;
        private OverlayKind overlay = OverlayKind.None;
        private int codexTab = 0;
        private int draggingSlider = -1;
        private int lastCountdownTick = -1;
        private int frameCounter;

        public static readonly RectangleF BoardRect = new RectangleF(400, 150, 640, 640);
        public static readonly RectangleF LevelCard = new RectangleF(56, 150, 320, 114);
        public static readonly RectangleF TargetCard = new RectangleF(56, 276, 320, 168);
        public static readonly RectangleF TimeCard = new RectangleF(56, 456, 320, 140);
        public static readonly RectangleF GoldCard = new RectangleF(56, 608, 320, 82);
        public static readonly RectangleF SubmitRect = new RectangleF(56, 704, 320, 66);
        public static readonly RectangleF ResignRect = new RectangleF(56, 786, 320, 42);
        public static readonly RectangleF ItemsPanel = new RectangleF(1064, 150, 320, 374);
        public static readonly RectangleF AugmentsPanel = new RectangleF(1064, 540, 320, 250);

        public static readonly RectangleF MenuStartRect = new RectangleF(118, 530, 318, 64);
        public static readonly RectangleF MenuTutorialRect = new RectangleF(118, 606, 152, 54);
        public static readonly RectangleF MenuCodexRect = new RectangleF(284, 606, 152, 54);
        public static readonly RectangleF MenuSettingsRect = new RectangleF(118, 672, 152, 50);
        public static readonly RectangleF MenuExitRect = new RectangleF(284, 672, 152, 50);
        public static readonly RectangleF SettingsGearRect = new RectangleF(1314, 30, 72, 38);

        public static readonly RectangleF SettingsPanel = new RectangleF(390, 130, 660, 610);
        public static readonly RectangleF MusicSliderRect = new RectangleF(500, 304, 430, 24);
        public static readonly RectangleF SoundSliderRect = new RectangleF(500, 402, 430, 24);
        public static readonly RectangleF FullscreenToggleRect = new RectangleF(528, 500, 384, 54);
        public static readonly RectangleF SettingsCloseRect = new RectangleF(605, 638, 230, 56);

        public static readonly RectangleF ResignPanel = new RectangleF(420, 240, 600, 370);
        public static readonly RectangleF ResignConfirmRect = new RectangleF(488, 512, 220, 58);
        public static readonly RectangleF ResignCancelRect = new RectangleF(732, 512, 220, 58);

        public static readonly RectangleF CodexPanel = new RectangleF(70, 42, 1300, 816);
        public static readonly RectangleF CodexCloseRect = new RectangleF(1206, 72, 118, 44);
        public static readonly RectangleF[] CodexTabRects =
        {
            new RectangleF(120, 138, 182, 46),
            new RectangleF(314, 138, 182, 46),
            new RectangleF(508, 138, 182, 46),
            new RectangleF(702, 138, 182, 46)
        };

        public static readonly RectangleF[] AugmentCardRects =
        {
            new RectangleF(90, 244, 400, 500),
            new RectangleF(520, 244, 400, 500),
            new RectangleF(950, 244, 400, 500)
        };

        public static readonly RectangleF[] ShopCardRects =
        {
            new RectangleF(205, 270, 300, 390),
            new RectangleF(570, 270, 300, 390),
            new RectangleF(935, 270, 300, 390)
        };

        public static readonly RectangleF ShopContinueRect = new RectangleF(608, 720, 224, 62);
        public static readonly RectangleF HourglassConfirmRect = new RectangleF(758, 812, 120, 42);
        public static readonly RectangleF ItemCancelRect = new RectangleF(890, 812, 68, 42);

        public static readonly RectangleF ResultPrimaryRect = new RectangleF(536, 710, 180, 60);
        public static readonly RectangleF ResultMenuRect = new RectangleF(730, 710, 180, 60);
        public static readonly RectangleF TutorialNextRect = new RectangleF(575, 696, 180, 56);
        public static readonly RectangleF TutorialBackRect = new RectangleF(770, 696, 160, 56);

        public GameForm()
        {
            settings = UserSettings.Load();
            audio = new AudioManager(Application.StartupPath);
            audio.SetVolumes(settings.MusicVolume, settings.SoundVolume);

            Text = "海克斯2048";
            ClientSize = new Size(1440, 900);
            MinimumSize = new Size(800, 600);
            StartPosition = FormStartPosition.Manual;
            BackColor = UiKit.Canvas;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoScaleMode = AutoScaleMode.None;
            Font = UiKit.Font(16, FontStyle.Regular);
            ApplyFullscreen(settings.Fullscreen, false);
            FormClosing += delegate
            {
                settings.Save();
                audio.Dispose();
            };

            frameTimer.Interval = 16;
            frameTimer.Tick += delegate
            {
                audio.UpdateMusic();
                bool failed = engine.Tick();
                if (failed)
                {
                    ClearItemSelection();
                    overlay = OverlayKind.None;
                    audio.SetMusicState(ScreenState.Defeat);
                    audio.PlaySfx("defeat");
                    lastCountdownTick = -1;
                }
                else if (engine.State == ScreenState.Playing && engine.TimerActive)
                {
                    double rem = engine.RemainingSeconds;
                    if (rem <= 3.05)
                    {
                        int sec = (int)Math.Ceiling(rem);
                        if (sec != lastCountdownTick)
                        {
                            lastCountdownTick = sec;
                            audio.PlaySfx("tick");
                        }
                    }
                    else lastCountdownTick = -1;
                }
                else lastCountdownTick = -1;
                frameCounter++;
                bool fastRedraw = engine.State == ScreenState.Playing
                    || engine.State == ScreenState.Tutorial
                    || engine.TimerActive
                    || dragging
                    || draggingSlider >= 0;
                // Static menus repaint at 30 fps; active gameplay and drags repaint every tick.
                if (fastRedraw || (frameCounter & 1) == 0) Invalidate();
            };
            frameTimer.Start();
            audio.SetMusicState(engine.State);
        }

        [STAThread]
        public static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new GameForm());
        }

        private void UpdateViewTransform()
        {
            viewScale = Math.Min(ClientSize.Width / VirtualWidth, ClientSize.Height / VirtualHeight);
            if (viewScale <= 0f) viewScale = 1f;
            viewOffsetX = (ClientSize.Width - VirtualWidth * viewScale) / 2f;
            viewOffsetY = (ClientSize.Height - VirtualHeight * viewScale) / 2f;
        }

        private void ApplyFullscreen(bool fullscreen, bool persist)
        {
            settings.Fullscreen = fullscreen;
            if (persist) settings.Save();
            if (fullscreen)
            {
                MinimumSize = Size.Empty;
                MaximizeBox = false;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                MaximizeBox = true;
                MinimumSize = new Size(800, 600);
                WindowState = FormWindowState.Normal;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                int w = Math.Max(800, Math.Min(1280, area.Width - 80));
                int h = Math.Max(600, Math.Min(800, area.Height - 80));
                ClientSize = new Size(w, h);
                CenterToScreen();
            }
            UpdateViewTransform();
            Invalidate();
        }

        private PointF ToVirtual(Point p)
        {
            UpdateViewTransform();
            return new PointF((p.X - viewOffsetX) / viewScale, (p.Y - viewOffsetY) / viewScale);
        }

        public static RectangleF CellRect(int row, int col)
        {
            const float pad = 22f;
            const float gap = 12f;
            const float size = 140f;
            return new RectangleF(BoardRect.X + pad + col * (size + gap), BoardRect.Y + pad + row * (size + gap), size, size);
        }

        public static RectangleF ItemRect(int index)
        {
            int row = index / 3;
            int col = index % 3;
            return new RectangleF(1080 + col * 98, 202 + row * 102, 92, 92);
        }

        public static RectangleF AugmentRowRect(int index)
        {
            return new RectangleF(1080, 594 + index * 58, 288, 50);
        }

        private Cell? CellAt(PointF p)
        {
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    if (CellRect(r, c).Contains(p)) return new Cell(r, c);
                }
            }
            return null;
        }

        private bool IsHover(RectangleF r)
        {
            return mouseInside && r.Contains(mouseVirtual);
        }

        private void ShowToast(string text, double seconds)
        {
            toastText = text;
            toastUntil = GameEngine.NowSeconds() + seconds;
        }

        private void ClearItemSelection()
        {
            selectedItem = null;
            selectedCells.Clear();
        }

        private void OpenSettings()
        {
            overlay = OverlayKind.Settings;
            draggingSlider = -1;
            ClearItemSelection();
            audio.PlaySfx("click");
            Invalidate();
        }

        private void OpenCodex()
        {
            overlay = OverlayKind.Codex;
            codexTab = 0;
            audio.PlaySfx("click");
            Invalidate();
        }

        private void UpdateSliderFromMouse()
        {
            if (draggingSlider < 0) return;
            RectangleF track = draggingSlider == 0 ? MusicSliderRect : SoundSliderRect;
            double value = (mouseVirtual.X - track.X) / track.Width;
            if (value < 0.0) value = 0.0;
            if (value > 1.0) value = 1.0;
            if (draggingSlider == 0) settings.MusicVolume = value;
            else settings.SoundVolume = value;
            audio.SetVolumes(settings.MusicVolume, settings.SoundVolume);
            settings.Save();
        }

        private void HandleOverlayClick(PointF p)
        {
            if (overlay == OverlayKind.Settings)
            {
                RectangleF musicHit = new RectangleF(MusicSliderRect.X, MusicSliderRect.Y - 22, MusicSliderRect.Width, MusicSliderRect.Height + 44);
                RectangleF soundHit = new RectangleF(SoundSliderRect.X, SoundSliderRect.Y - 22, SoundSliderRect.Width, SoundSliderRect.Height + 44);
                if (musicHit.Contains(p))
                {
                    draggingSlider = 0;
                    UpdateSliderFromMouse();
                    audio.PlaySfx("click");
                }
                else if (soundHit.Contains(p))
                {
                    draggingSlider = 1;
                    UpdateSliderFromMouse();
                    audio.PlaySfx("tick");
                }
                else if (FullscreenToggleRect.Contains(p))
                {
                    audio.PlaySfx("click");
                    ApplyFullscreen(!settings.Fullscreen, true);
                }
                else if (SettingsCloseRect.Contains(p))
                {
                    audio.PlaySfx("click");
                    overlay = OverlayKind.None;
                    draggingSlider = -1;
                }
                return;
            }
            if (overlay == OverlayKind.Codex)
            {
                for (int i = 0; i < CodexTabRects.Length; i++)
                {
                    if (CodexTabRects[i].Contains(p))
                    {
                        codexTab = i;
                        audio.PlaySfx("click");
                        return;
                    }
                }
                if (CodexCloseRect.Contains(p))
                {
                    audio.PlaySfx("click");
                    overlay = OverlayKind.None;
                }
                return;
            }
            if (overlay == OverlayKind.ResignConfirm)
            {
                if (ResignConfirmRect.Contains(p))
                {
                    overlay = OverlayKind.None;
                    engine.Resign();
                    audio.SetMusicState(engine.State);
                    audio.PlaySfx("defeat");
                }
                else if (ResignCancelRect.Contains(p))
                {
                    audio.PlaySfx("click");
                    overlay = OverlayKind.None;
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateViewTransform();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            mouseInside = true;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!dragging) mouseInside = false;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            mouseVirtual = ToVirtual(e.Location);
            mouseInside = true;
            if (draggingSlider >= 0 && (Control.MouseButtons & MouseButtons.Left) != 0)
            {
                UpdateSliderFromMouse();
                return;
            }
            if (dragging && !dragLocked && e.Button == MouseButtons.Left)
            {
                float dx = mouseVirtual.X - dragStart.X;
                float dy = mouseVirtual.Y - dragStart.Y;
                float threshold = BoardRect.Width * 0.05f;
                if (dx * dx + dy * dy >= threshold * threshold)
                {
                    dragLocked = true;
                    Direction dir;
                    if (Math.Abs(dx) >= Math.Abs(dy)) dir = dx >= 0 ? Direction.Right : Direction.Left;
                    else dir = dy >= 0 ? Direction.Down : Direction.Up;
                    PerformSwipe(dir);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            mouseVirtual = ToVirtual(e.Location);
            mouseInside = true;
            if (overlay != OverlayKind.None)
            {
                if (e.Button == MouseButtons.Right)
                {
                    overlay = OverlayKind.None;
                    draggingSlider = -1;
                }
                else if (e.Button == MouseButtons.Left)
                {
                    HandleOverlayClick(mouseVirtual);
                }
                return;
            }
            if (e.Button == MouseButtons.Right)
            {
                if (selectedItem.HasValue)
                {
                    ClearItemSelection();
                    ShowToast("已取消道具使用", 0.9);
                }
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            if (engine.State == ScreenState.Tutorial && engine.TutorialDone)
            {
                HandleTutorialDoneClick(mouseVirtual);
                return;
            }

            if (engine.State == ScreenState.Playing || engine.State == ScreenState.Tutorial)
            {
                if (BoardRect.Contains(mouseVirtual))
                {
                    if (selectedItem.HasValue)
                    {
                        HandleItemBoardClick(mouseVirtual);
                    }
                    else if (engine.State == ScreenState.Tutorial && engine.TutorialIndex == 0 && engine.TutorialDone)
                    {
                        // Completed tutorial: ignore board gestures.
                    }
                    else
                    {
                        dragging = true;
                        dragLocked = false;
                        dragStart = mouseVirtual;
                        Capture = true;
                    }
                    return;
                }
                HandleGameplayUiClick(mouseVirtual);
                return;
            }

            if (engine.State == ScreenState.ChoosingCarryCell)
            {
                Cell? c = CellAt(mouseVirtual);
                if (c.HasValue)
                {
                    engine.CompleteCarrySelection(c.Value.Row, c.Value.Col);
                    ShowToast("大哥位已选定：第" + (c.Value.Row + 1) + "行第" + (c.Value.Col + 1) + "列", 1.4);
                }
                return;
            }

            if (engine.State == ScreenState.MainMenu) HandleMenuClick(mouseVirtual);
            else if (engine.State == ScreenState.AugmentChoice) HandleAugmentClick(mouseVirtual);
            else if (engine.State == ScreenState.Shop) HandleShopClick(mouseVirtual);
            else if (engine.State == ScreenState.Victory || engine.State == ScreenState.Defeat) HandleResultClick(mouseVirtual);
            else if (engine.State == ScreenState.Tutorial && engine.TutorialDone) HandleTutorialDoneClick(mouseVirtual);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                draggingSlider = -1;
                dragging = false;
                dragLocked = false;
                Capture = false;
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                dragging = false;
                dragLocked = false;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F11)
            {
                ApplyFullscreen(!settings.Fullscreen, true);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                if (overlay != OverlayKind.None)
                {
                    overlay = OverlayKind.None;
                    draggingSlider = -1;
                    e.Handled = true;
                    return;
                }
                if (selectedItem.HasValue)
                {
                    ClearItemSelection();
                    ShowToast("已取消道具使用", 0.9);
                    e.Handled = true;
                }
                return;
            }
            if ((engine.State == ScreenState.Playing || engine.State == ScreenState.Tutorial) && !selectedItem.HasValue)
            {
                Direction d;
                bool matched = true;
                if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) d = Direction.Left;
                else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) d = Direction.Right;
                else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) d = Direction.Up;
                else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) d = Direction.Down;
                else { matched = false; d = Direction.Left; }
                if (matched)
                {
                    if (!(engine.State == ScreenState.Tutorial && engine.TutorialDone)) PerformSwipe(d);
                    e.Handled = true;
                }
            }
        }

        private void PerformSwipe(Direction direction)
        {
            bool hadTarget = engine.GetOldestTarget() != null;
            MoveOutcome outcome = engine.Swipe(direction);
            if (outcome.Moved)
            {
                audio.PlaySfx(outcome.MergedTiles.Count > 0 ? "merge" : "move");
                if (!hadTarget && engine.GetOldestTarget() != null) audio.PlaySfx("target");
                moveOutcome = outcome;
                moveAnimStart = GameEngine.NowSeconds();
                if (outcome.GoldEarned > 0)
                {
                    ShowToast("+" + outcome.GoldEarned + " 金币 · 刷新进度 " + engine.RefreshCounter + "/24", 1.35);
                }
            }
        }

        private void HandleItemBoardClick(PointF p)
        {
            if (!selectedItem.HasValue) return;
            Cell? maybe = CellAt(p);
            if (!maybe.HasValue)
            {
                audio.PlaySfx("error");
                ShowToast("请选择一个棋盘格子", 0.9);
                return;
            }
            ItemType type = selectedItem.Value;
            Cell cell = maybe.Value;
            List<Cell> valid = engine.ValidItemCells(type, selectedCells);
            bool ok = false;
            for (int i = 0; i < valid.Count; i++) if (valid[i].EqualsCell(cell)) ok = true;
            if (!ok)
            {
                audio.PlaySfx("error");
                ShowToast("这里不是合法目标", 0.9);
                return;
            }
            selectedCells.Add(cell);
            if (selectedCells.Count >= engine.RequiredItemTargets(type))
            {
                List<Cell> used = new List<Cell>(selectedCells);
                if (engine.FinishItemTargets(type, used))
                {
                    audio.PlaySfx("item");
                    moveOutcome = null;
                    ShowToast("已使用：" + GameData.GetItem(type).Name, 1.0);
                    ClearItemSelection();
                }
                else
                {
                    audio.PlaySfx("error");
                    selectedCells.RemoveAt(selectedCells.Count - 1);
                    ShowToast("目标无效，请重新选择", 1.0);
                }
            }
        }

        private void HandleGameplayUiClick(PointF p)
        {
            if (SettingsGearRect.Contains(p))
            {
                OpenSettings();
                return;
            }
            if (selectedItem.HasValue && selectedItem.Value == ItemType.Hourglass)
            {
                if (HourglassConfirmRect.Contains(p))
                {
                    if (engine.UseHourglass())
                    {
                        audio.PlaySfx("item");
                        ShowToast("倒计时 +5 秒", 1.15);
                        ClearItemSelection();
                    }
                    return;
                }
                if (ItemCancelRect.Contains(p))
                {
                    ClearItemSelection();
                    ShowToast("已取消道具使用", 0.9);
                    return;
                }
            }
            if (SubmitRect.Contains(p))
            {
                if (selectedItem.HasValue)
                {
                    ShowToast("请先完成或取消当前道具", 1.0);
                    return;
                }
                if (engine.Submit())
                {
                    audio.PlaySfx(engine.State == ScreenState.Victory ? "victory" : "submit");
                    moveOutcome = null;
                    ClearItemSelection();
                    return;
                }
                else
                {
                    audio.PlaySfx("error");
                }
            }
            if (ResignRect.Contains(p) && engine.State == ScreenState.Playing)
            {
                ClearItemSelection();
                draggingSlider = -1;
                overlay = OverlayKind.ResignConfirm;
                audio.PlaySfx("click");
                return;
            }
            if (selectedItem.HasValue) return;
            for (int i = 0; i < 7; i++)
            {
                if (!ItemRect(i).Contains(p)) continue;
                ItemType type = (ItemType)i;
                if (!engine.CanUseItem(type))
                {
                    audio.PlaySfx("error");
                    if (engine.Inventory[i] <= 0) ShowToast("没有“" + GameData.Items[i].Name + "”", 1.0);
                    else ShowToast("当前没有可用目标", 1.0);
                    return;
                }
                selectedItem = type;
                selectedCells.Clear();
                audio.PlaySfx("click");
                return;
            }
        }

        private void HandleMenuClick(PointF p)
        {
            if (MenuStartRect.Contains(p))
            {
                audio.PlaySfx("click");
                moveOutcome = null;
                ClearItemSelection();
                engine.StartRun();
                audio.SetMusicState(engine.State);
            }
            else if (MenuTutorialRect.Contains(p))
            {
                audio.PlaySfx("click");
                moveOutcome = null;
                ClearItemSelection();
                engine.StartTutorial(0);
                audio.SetMusicState(engine.State);
            }
            else if (MenuCodexRect.Contains(p))
            {
                OpenCodex();
            }
            else if (MenuSettingsRect.Contains(p))
            {
                OpenSettings();
            }
            else if (MenuExitRect.Contains(p))
            {
                audio.PlaySfx("click");
                Close();
            }
        }

        private void HandleAugmentClick(PointF p)
        {
            for (int i = 0; i < engine.CurrentOffers.Count && i < 3; i++)
            {
                if (AugmentCardRects[i].Contains(p))
                {
                    AugmentDef d = engine.CurrentOffers[i];
                    moveOutcome = null;
                    ClearItemSelection();
                    audio.PlaySfx("select");
                    engine.ChooseAugment(i);
                    if (engine.State == ScreenState.ChoosingCarryCell)
                    {
                        ShowToast("请选择一个格子作为大哥位", 2.0);
                    }
                    else if (engine.State == ScreenState.Playing)
                    {
                        ShowToast("已选择：" + d.Name, 1.2);
                    }
                    return;
                }
            }
        }

        private void HandleShopClick(PointF p)
        {
            for (int i = 0; i < engine.ShopOffers.Count && i < 3; i++)
            {
                if (ShopCardRects[i].Contains(p))
                {
                    ShopOffer offer = engine.ShopOffers[i];
                    if (offer.Purchased) return;
                    int price = engine.ShopPrice(offer);
                    if (engine.Gold < price)
                    {
                        audio.PlaySfx("error");
                        ShowToast("金币不足", 1.0);
                        return;
                    }
                    if (engine.BuyOffer(i))
                    {
                        audio.PlaySfx("buy");
                        ShowToast("已购买：" + offer.Item.Name, 1.0);
                    }
                    return;
                }
            }
            if (ShopContinueRect.Contains(p))
            {
                audio.PlaySfx("click");
                engine.ContinueFromShop();
                moveOutcome = null;
                ClearItemSelection();
            }
        }

        private void HandleResultClick(PointF p)
        {
            if (ResultPrimaryRect.Contains(p))
            {
                audio.PlaySfx("click");
                moveOutcome = null;
                ClearItemSelection();
                engine.StartRun();
                audio.SetMusicState(engine.State);
            }
            else if (ResultMenuRect.Contains(p))
            {
                audio.PlaySfx("click");
                moveOutcome = null;
                ClearItemSelection();
                engine.State = ScreenState.MainMenu;
                audio.SetMusicState(engine.State);
            }
        }

        private void HandleTutorialDoneClick(PointF p)
        {
            if (engine.State != ScreenState.Tutorial || !engine.TutorialDone) return;
            if (TutorialNextRect.Contains(p))
            {
                audio.PlaySfx("click");
                if (engine.TutorialIndex == 0)
                {
                    ClearItemSelection();
                    moveOutcome = null;
                    engine.StartTutorial(1);
                    audio.SetMusicState(engine.State);
                }
                else
                {
                    engine.State = ScreenState.MainMenu;
                    audio.SetMusicState(engine.State);
                }
            }
            else if (TutorialBackRect.Contains(p))
            {
                audio.PlaySfx("click");
                engine.State = ScreenState.MainMenu;
                audio.SetMusicState(engine.State);
            }
        }
    }
}
