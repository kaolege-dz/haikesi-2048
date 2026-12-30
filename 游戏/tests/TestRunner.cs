using System;
using System.Collections.Generic;
using System.Reflection;
using Augment2048;

internal static class TestRunner
{
    private static int failures = 0;
    private static int passes = 0;

    private static void Check(bool condition, string name)
    {
        if (condition) { passes++; Console.WriteLine("PASS " + name); }
        else { failures++; Console.WriteLine("FAIL " + name); }
    }

    private static object PrivateGet(object target, string field)
    {
        return target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static void PrivateSet(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }

    private static void PrivateCall(object target, string method, params object[] args)
    {
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    }

    private static void SetBoard(GameEngine e, int[,] values)
    {
        Tile[,] grid = new Tile[4, 4];
        long stamp = 1000;
        for (int r = 0; r < 4; r++)
        {
            for (int c = 0; c < 4; c++)
            {
                if (values[r, c] <= 0) continue;
                Tile t = new Tile();
                t.Id = 10000 + r * 4 + c;
                t.Value = values[r, c];
                t.Row = r;
                t.Col = c;
                t.Stamp = stamp++;
                grid[r, c] = t;
            }
        }
        PrivateSet(e, "grid", grid);
    }

    private static void FinishOpening(GameEngine e, int choice)
    {
        for (int guard = 0; guard < 8 && e.State == ScreenState.AugmentChoice; guard++)
        {
            int index = Math.Min(choice, e.CurrentOffers.Count - 1);
            e.ChooseAugment(index);
            if (e.State == ScreenState.ChoosingCarryCell) e.CompleteCarrySelection(3, 2);
        }
    }

    private static GameEngine PlayingEngine(int seed, int choice)
    {
        GameEngine e = new GameEngine(new Random(seed));
        e.StartRun();
        FinishOpening(e, choice);
        return e;
    }

    public static int Main()
    {
        TutorialTests();
        MoveTests();
        TargetTests();
        ItemTests();
        AugmentEffectTests();
        FullRunTests();

        Console.WriteLine();
        Console.WriteLine(failures == 0 ? "ALL TESTS PASSED (" + passes + ")" : failures + " TEST(S) FAILED, " + passes + " PASSED");
        return failures == 0 ? 0 : 1;
    }

    private static void TutorialTests()
    {
        GameEngine t0 = new GameEngine(new Random(1));
        t0.StartTutorial(0);
        Check(t0.State == ScreenState.Tutorial, "tutorial 1 starts");
        MoveOutcome left = t0.Swipe(Direction.Left);
        Check(left.Moved, "tutorial 1 swipe moves");
        Check(t0.GetOldestTarget() != null && t0.GetOldestTarget().Value == 8, "tutorial 1 merge creates target 8");
        Check(t0.Submit() && t0.TutorialDone, "tutorial 1 submit completes");

        GameEngine t1 = new GameEngine(new Random(2));
        t1.StartTutorial(1);
        Check(!t1.CanSubmit(), "tutorial 2 requires an item first");
        List<Cell> cells = new List<Cell>();
        cells.Add(new Cell(3, 3));
        Check(t1.FinishItemTargets(ItemType.TwoTwoTwo, cells), "tutorial 2 accepts 222 on empty cell");
        Check(t1.CanSubmit() && t1.Submit() && t1.TutorialDone, "tutorial 2 unlocks and completes");
    }

    private static void MoveTests()
    {
        GameEngine e = new GameEngine(new Random(4));
        e.StartTutorial(0);
        // [4,4,2,2] left => [8,4,0,0] plus one natural spawn.
        MoveOutcome move = e.Swipe(Direction.Left);
        Tile a = e.GetTile(0, 0);
        Tile b = e.GetTile(0, 1);
        Check(move.Moved && a != null && a.Value == 8, "2048 merge 4+4 creates 8");
        Check(b != null && b.Value == 4, "2048 non-merged 2+2 pair follows merged tile");
        Check(e.EmptyCount() == 13, "valid move spawns exactly one tile");
        Check(e.NormalMergeResults.Contains(8), "normal merge result recorded for carry augment");

        GameEngine i = PlayingEngine(5, 0);
        SetBoard(i, new int[,] { { 2, 2, 2, 2 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        i.Swipe(Direction.Left);
        Check(i.GetTile(0, 0).Value == 4 && i.GetTile(0, 1).Value == 4, "triple/quad line merges only once per tile");
    }

    private static void TargetTests()
    {
        GameEngine e = PlayingEngine(6, 0);
        PrivateSet(e, "grid", new Tile[4, 4]);
        Tile late = MakeTile(0, 0, 64, 50);
        Tile early = MakeTile(2, 2, 64, 10);
        Tile other = MakeTile(3, 3, 32, 5);
        Grid(e)[0, 0] = late;
        Grid(e)[2, 2] = early;
        Grid(e)[3, 3] = other;
        Check(e.GetOldestTarget() == early, "submit target selects earliest independent target");
        Check(e.Submit(), "submit with target succeeds");
        Check(e.GetTile(0, 0) == late && e.GetTile(2, 2) == null, "submit removes oldest target and keeps newer target");
        Check(e.State == ScreenState.Shop, "submit transitions to shop");
    }

    private static Tile MakeTile(int r, int c, int value, long stamp)
    {
        Tile t = new Tile();
        t.Id = 20000 + r * 4 + c;
        t.Row = r; t.Col = c; t.Value = value; t.Stamp = stamp;
        return t;
    }

    private static Tile[,] Grid(GameEngine e)
    {
        return (Tile[,])PrivateGet(e, "grid");
    }

    private static void ItemTests()
    {
        GameEngine e = PlayingEngine(7, 0);
        SetBoard(e, new int[,] { { 2, 0, 0, 0 }, { 0, 4, 16, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        e.Inventory[(int)ItemType.Hammer] = 1;
        List<Cell> c = new List<Cell>(); c.Add(new Cell(0, 0));
        Check(e.FinishItemTargets(ItemType.Hammer, c) && e.GetTile(0, 0) == null && e.Inventory[(int)ItemType.Hammer] == 0, "hammer removes tile and consumes item");

        SetBoard(e, new int[,] { { 2, 0, 0, 0 }, { 0, 4, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        e.Inventory[(int)ItemType.TwoTwoTwo] = 2;
        c.Clear(); c.Add(new Cell(0, 0));
        e.FinishItemTargets(ItemType.TwoTwoTwo, c);
        Check(e.GetTile(0, 0).Value == 4, "222 upgrades 2 to 4");
        c.Clear(); c.Add(new Cell(3, 3));
        e.FinishItemTargets(ItemType.TwoTwoTwo, c);
        Check(e.GetTile(3, 3) != null && e.GetTile(3, 3).Value == 2, "222 creates 2 in empty cell");

        SetBoard(e, new int[,] { { 4, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        e.Inventory[(int)ItemType.Multiplier] = 1;
        c.Clear(); c.Add(new Cell(0, 0));
        e.FinishItemTargets(ItemType.Multiplier, c);
        Check(e.GetTile(0, 0).Value == 8, "multiplier doubles selected tile");

        SetBoard(e, new int[,] { { 8, 4, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        e.Inventory[(int)ItemType.Swap] = 1;
        c.Clear(); c.Add(new Cell(0, 0)); c.Add(new Cell(0, 2));
        e.FinishItemTargets(ItemType.Swap, c);
        Check(e.GetTile(0, 0) == null && e.GetTile(0, 2).Value == 8, "swap exchanges tile with empty cell");

        GameEngine split = PlayingEngine(8, 0);
        SetBoard(split, new int[,] { { 64, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        split.Inventory[(int)ItemType.Splitter] = 1;
        c.Clear(); c.Add(new Cell(0, 0)); c.Add(new Cell(2, 2));
        split.FinishItemTargets(ItemType.Splitter, c);
        Check(split.GetTile(0, 0).Value == 32 && split.GetTile(2, 2).Value == 32, "splitter creates two half tiles");

        GameEngine copy = PlayingEngine(9, 0);
        SetBoard(copy, new int[,] { { 16, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        copy.Inventory[(int)ItemType.Copier] = 1;
        c.Clear(); c.Add(new Cell(0, 0)); c.Add(new Cell(3, 3));
        copy.FinishItemTargets(ItemType.Copier, c);
        Check(copy.GetTile(0, 0).Value == 16 && copy.GetTile(3, 3).Value == 16, "copier duplicates tile into empty cell");

        GameEngine glass = PlayingEngine(10, 0);
        glass.Inventory[(int)ItemType.Hourglass] = 1;
        double before = glass.RemainingSeconds;
        Check(glass.UseHourglass(), "hourglass can be used during active level");
        double after = glass.RemainingSeconds;
        Check(after - before > 4.5, "hourglass adds about five seconds");
        Check(glass.ConsumedHistory.Count == 1 && glass.ConsumedHistory[0] == ItemType.Hourglass, "consumed item recorded for eat-back augment");
    }

    private static void AugmentEffectTests()
    {
        GameEngine e = PlayingEngine(11, 0);
        SetBoard(e, new int[,] { { 2, 4, 4, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        PrivateCall(e, "ApplyAugment", "hog");
        Check(e.GetTile(3, 0) != null && e.GetTile(3, 0).Value == 16 && e.AllTiles().Count == 1, "hog compresses sum and rounds up to power of two");

        SetBoard(e, new int[,] { { 2, 4, 9, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0, 0, 0, 0 } });
        PrivateCall(e, "ApplyAugment", "transform");
        Check(e.GetTile(0, 0).Value == 4 && e.GetTile(0, 1).Value == 8 && e.GetTile(0, 2).Value == 18, "transform doubles every non-empty tile");

        int goldBefore = e.Gold;
        PrivateCall(e, "ApplyAugment", "money_pp");
        Check(e.Gold == goldBefore + 20, "money++ grants 20 gold");

        e.Inventory[(int)ItemType.Multiplier] = 2;
        int g0 = e.Gold;
        int expectedSale = 0;
        for (int i = 0; i < 7; i++) expectedSale += e.Inventory[i] * GameData.Items[i].Price * 2;
        PrivateCall(e, "ApplyAugment", "item_death_p");
        Check(e.ItemCount == 0 && e.Gold == g0 + expectedSale, "item death+ sells every item for double original price");

        PrivateCall(e, "ApplyAugment", "half_targets");
        Check(e.TargetValue == 32, "half-target augment halves current level target");

        Check(GameData.GetAugment("weird_refresh").Description.Contains("24"), "refresh augment description uses 24-number cadence");
        Check(GameData.GetAugment("time_is_money").Description.Contains("8"), "time augment description uses 8-second cadence");
    }

    private static void FullRunTests()
    {
        for (int seed = 20; seed < 26; seed++)
        {
            GameEngine e = new GameEngine(new Random(seed));
            e.StartRun();
            bool ok = true;
            for (int step = 0; step < 40 && e.State != ScreenState.Victory && e.State != ScreenState.Defeat; step++)
            {
                if (e.State == ScreenState.AugmentChoice)
                {
                    int idx = Math.Min(step % 3, e.CurrentOffers.Count - 1);
                    e.ChooseAugment(idx);
                    if (e.State == ScreenState.ChoosingCarryCell) e.CompleteCarrySelection(3, 1);
                }
                else if (e.State == ScreenState.Playing)
                {
                    int[,] board = new int[4, 4];
                    board[0, 0] = e.TargetValue;
                    SetBoard(e, board);
                    if (!e.CanSubmit() || !e.Submit()) { ok = false; break; }
                }
                else if (e.State == ScreenState.Shop)
                {
                    if (e.ShopOffers.Count != 3) ok = false;
                    HashSet<int> seen = new HashSet<int>();
                    for (int k = 0; k < e.ShopOffers.Count; k++) seen.Add((int)e.ShopOffers[k].Item.Type);
                    if (seen.Count != 3) ok = false;
                    for (int k = 0; k < e.ShopOffers.Count; k++)
                    {
                        int before = e.Inventory[(int)e.ShopOffers[k].Item.Type];
                        bool bought = e.BuyOffer(k);
                        if (bought)
                        {
                            if (e.Inventory[(int)e.ShopOffers[k].Item.Type] != before + 1) ok = false;
                            if (e.BuyOffer(k)) ok = false;
                        }
                    }
                    e.ContinueFromShop();
                }
            }
            Check(ok && e.State == ScreenState.Victory && e.LevelsCleared == 10, "full run seed " + seed + " reaches victory with shop invariants");
        }
    }
}
