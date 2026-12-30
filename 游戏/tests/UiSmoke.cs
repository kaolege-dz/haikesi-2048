using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Windows.Forms;
using Augment2048;

internal static class UiSmoke
{
    [STAThread]
    public static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string outDir = args.Length > 0 ? args[0] : "build";
        using (GameForm form = new GameForm())
        {
            form.ClientSize = new Size(1440, 900);
            form.Show();
            Application.DoEvents();
            GameEngine e = (GameEngine)typeof(GameForm)
                .GetField("engine", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(form);

            Save(form, System.IO.Path.Combine(outDir, "smoke_menu.png"));
            Type overlayType = typeof(GameForm).GetNestedType("OverlayKind", BindingFlags.NonPublic);
            FieldInfo overlayField = typeof(GameForm).GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic);
            overlayField.SetValue(form, Enum.Parse(overlayType, "Codex"));
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_codex.png"));
            overlayField.SetValue(form, Enum.Parse(overlayType, "Settings"));
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_settings.png"));
            overlayField.SetValue(form, Enum.Parse(overlayType, "ResignConfirm"));
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_resign_confirm.png"));
            overlayField.SetValue(form, Enum.Parse(overlayType, "None"));
            e.StartRun();
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_augment.png"));
            e.ChooseAugment(0);
            if (e.State == ScreenState.ChoosingCarryCell) e.CompleteCarrySelection(2, 2);
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_play.png"));

            int[,] board = new int[4, 4];
            board[0, 0] = e.TargetValue;
            SetBoard(e, board);
            e.Submit();
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_shop.png"));
            e.ContinueFromShop();
            if (e.State == ScreenState.AugmentChoice)
            {
                e.ChooseAugment(0);
                if (e.State == ScreenState.ChoosingCarryCell) e.CompleteCarrySelection(1, 1);
            }
            e.LevelIndex = 9;
            e.LevelsCleared = 10;
            e.TotalGoldEarned = 92;
            e.ItemsUsed = 7;
            e.State = ScreenState.Victory;
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_victory.png"));
            e.LevelIndex = 5;
            e.LevelsCleared = 6;
            e.DefeatReason = "倒计时归零";
            e.DefeatDetail = "4-1 未能在时限内提交目标。";
            e.State = ScreenState.Defeat;
            Application.DoEvents();
            Save(form, System.IO.Path.Combine(outDir, "smoke_defeat.png"));
            form.Close();
        }
        Console.WriteLine("UI_SMOKE_OK");
        return 0;
    }

    private static void Save(Form form, string path)
    {
        form.Refresh();
        using (Bitmap bmp = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
        {
            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static void SetBoard(GameEngine e, int[,] values)
    {
        Tile[,] grid = new Tile[4, 4];
        for (int r = 0; r < 4; r++)
        {
            for (int c = 0; c < 4; c++)
            {
                if (values[r, c] <= 0) continue;
                Tile t = new Tile();
                t.Id = 500 + r * 4 + c;
                t.Row = r; t.Col = c; t.Value = values[r, c]; t.Stamp = 500 + r * 4 + c;
                grid[r, c] = t;
            }
        }
        typeof(GameEngine).GetField("grid", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(e, grid);
    }
}
