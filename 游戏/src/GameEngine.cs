using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Augment2048
{
    public sealed class Tile
    {
        public int Id;
        public int Value;
        public int Row;
        public int Col;
        public long Stamp;
        public double PulseAt = -10.0;
    }

    public struct Cell
    {
        public int Row;
        public int Col;

        public Cell(int row, int col)
        {
            Row = row;
            Col = col;
        }

        public bool EqualsCell(Cell other)
        {
            return Row == other.Row && Col == other.Col;
        }
    }

    public sealed class MoveAnim
    {
        public int Value;
        public int FromRow;
        public int FromCol;
        public int ToRow;
        public int ToCol;
        public bool MergeSource;
    }

    public sealed class MoveOutcome
    {
        public bool Moved;
        public List<MoveAnim> Animations = new List<MoveAnim>();
        public List<Tile> MergedTiles = new List<Tile>();
        public List<Tile> SpawnedTiles = new List<Tile>();
        public int GoldEarned;
    }

    public sealed class ShopOffer
    {
        public ItemDef Item;
        public bool Purchased;
    }

    public sealed class GameEngine
    {
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private Random rng;
        private Tile[,] grid = new Tile[GameData.BoardSize, GameData.BoardSize];
        private int nextTileId = 1;
        private long nextStamp = 1;

        private long timerDeadline;
        private long lastTick;
        private bool timerActive;
        private double storedRemaining;
        private double runElapsed;

        public ScreenState State;
        public string DefeatReason = "";
        public string DefeatDetail = "";
        public int LevelIndex;
        public int TargetValue;
        public int CurrentDuration;
        public int Gold;
        public int[] Inventory = new int[7];

        public readonly HashSet<string> OwnedAugments = new HashSet<string>();
        public readonly List<string> OwnedOrder = new List<string>();
        public readonly List<ItemType> ConsumedHistory = new List<ItemType>();
        public readonly List<int> NormalMergeResults = new List<int>();
        public readonly List<ShopOffer> ShopOffers = new List<ShopOffer>();
        public readonly List<AugmentDef> CurrentOffers = new List<AugmentDef>();
        public Rarity CurrentOfferRarity;

        public Rarity[] BaseTiers = new Rarity[3];
        private int pendingTierMod;
        private int halfLevelsRemaining;
        private int refreshCounter;
        private bool firstMovePending;

        public int CarryRow = -1;
        public int CarryCol = -1;
        public int TotalGoldEarned;
        public int ItemsUsed;
        public int LevelsCleared;
        public int RefreshGoldEarned;
        public int TimeGoldEarned;
        public int RestartCount;
        public int LastReward;
        public int LastInterest;

        // Tutorial state
        public int TutorialIndex;
        public bool TutorialDone;
        public bool TutorialUsedItem;

        public GameEngine()
            : this(new Random())
        {
        }

        public GameEngine(Random random)
        {
            rng = random;
        }

        public static double NowSeconds()
        {
            return Clock.Elapsed.TotalSeconds;
        }

        public double RemainingSeconds
        {
            get
            {
                if (!timerActive) return storedRemaining;
                double value = (timerDeadline - Stopwatch.GetTimestamp()) / (double)Stopwatch.Frequency;
                if (value < 0.0) value = 0.0;
                return value;
            }
        }

        public bool TimerActive
        {
            get { return timerActive; }
        }

        public double RunElapsedSeconds
        {
            get { return runElapsed; }
        }

        public int RefreshCounter
        {
            get { return refreshCounter; }
        }

        public int HalfLevelsRemaining
        {
            get { return halfLevelsRemaining; }
        }

        public bool FirstMovePending
        {
            get { return firstMovePending; }
        }

        public bool HasAug(string id)
        {
            return OwnedAugments.Contains(id);
        }

        public Tile GetTile(int row, int col)
        {
            return grid[row, col];
        }

        public List<Tile> AllTiles()
        {
            List<Tile> list = new List<Tile>();
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    if (grid[r, c] != null) list.Add(grid[r, c]);
                }
            }
            return list;
        }

        public int EmptyCount()
        {
            int count = 0;
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (grid[r, c] == null) count++;
            return count;
        }

        public int ItemCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Inventory.Length; i++) n += Inventory[i];
                return n;
            }
        }

        public int RemainingReward
        {
            get
            {
                if (State != ScreenState.Playing && State != ScreenState.AugmentChoice && State != ScreenState.ChoosingCarryCell) return 0;
                return GameData.Levels[LevelIndex].Reward;
            }
        }

        private long NextStamp()
        {
            return nextStamp++;
        }

        private double Now()
        {
            return NowSeconds();
        }

        private Tile NewTile(int row, int col, int value)
        {
            Tile tile = new Tile();
            tile.Id = nextTileId++;
            tile.Row = row;
            tile.Col = col;
            tile.Value = value;
            tile.Stamp = NextStamp();
            tile.PulseAt = Now();
            return tile;
        }

        private void ClearBoard()
        {
            grid = new Tile[4, 4];
            nextTileId = 1;
            nextStamp = 1;
        }

        public void StartRun()
        {
            rng = new Random(rng.Next());
            ClearBoard();
            Gold = GameData.StartingGold;
            Array.Clear(Inventory, 0, Inventory.Length);
            Inventory[(int)ItemType.Hammer] = 1;
            Inventory[(int)ItemType.TwoTwoTwo] = 1;
            OwnedAugments.Clear();
            OwnedOrder.Clear();
            ConsumedHistory.Clear();
            NormalMergeResults.Clear();
            ShopOffers.Clear();
            CurrentOffers.Clear();
            pendingTierMod = 0;
            halfLevelsRemaining = 0;
            refreshCounter = 0;
            firstMovePending = false;
            CarryRow = -1;
            CarryCol = -1;
            TotalGoldEarned = 0;
            ItemsUsed = 0;
            LevelsCleared = 0;
            RefreshGoldEarned = 0;
            TimeGoldEarned = 0;
            LastReward = 0;
            LastInterest = 0;
            DefeatReason = "";
            DefeatDetail = "";
            TutorialDone = false;
            runElapsed = 0.0;
            timerActive = false;
            storedRemaining = 0.0;

            for (int i = 0; i < 3; i++) BaseTiers[i] = (Rarity)i;
            for (int i = 2; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Rarity t = BaseTiers[i];
                BaseTiers[i] = BaseTiers[j];
                BaseTiers[j] = t;
            }

            SpawnNaturalTile(false);
            SpawnNaturalTile(false);
            PrepareLevel(0);
        }

        public void StartTutorial(int index)
        {
            ClearBoard();
            timerActive = false;
            storedRemaining = 0.0;
            Gold = 0;
            Array.Clear(Inventory, 0, Inventory.Length);
            OwnedAugments.Clear();
            OwnedOrder.Clear();
            ConsumedHistory.Clear();
            NormalMergeResults.Clear();
            TutorialIndex = index;
            TutorialDone = false;
            TutorialUsedItem = false;
            State = ScreenState.Tutorial;
            LevelIndex = index == 1 ? 2 : 0;
            TargetValue = 8;
            if (index == 0)
            {
                PlaceInitial(0, 0, 4);
                PlaceInitial(0, 1, 4);
                PlaceInitial(0, 2, 2);
                PlaceInitial(0, 3, 2);
            }
            else
            {
                PlaceInitial(0, 0, 8);
                PlaceInitial(0, 1, 2);
                PlaceInitial(0, 2, 2);
                PlaceInitial(1, 0, 4);
                Inventory[(int)ItemType.Hammer] = 1;
                Inventory[(int)ItemType.TwoTwoTwo] = 1;
            }
        }

        private void PlaceInitial(int row, int col, int value)
        {
            grid[row, col] = NewTile(row, col, value);
        }

        private void PrepareLevel(int index)
        {
            LevelIndex = index;
            LevelDef def = GameData.Levels[index];
            TargetValue = ComputeTarget(def);
            CurrentDuration = def.Seconds + (HasAug("plus_two") ? 2 : 0);
            firstMovePending = HasAug("first_move");
            timerActive = false;
            storedRemaining = CurrentDuration;
            if (index == 0 || index == 3 || index == 6)
            {
                GenerateAugmentOffers(index / 3);
            }
            else
            {
                State = ScreenState.Playing;
                StartTimer(CurrentDuration);
            }
        }

        private int ComputeTarget(LevelDef def)
        {
            int value = def.Target;
            if (def.IsBoss && HasAug("coward")) value /= 2;
            if (halfLevelsRemaining > 0) value /= 2;
            if (value < 2) value = 2;
            return value;
        }

        private void StartTimer(int seconds)
        {
            storedRemaining = seconds;
            timerDeadline = Stopwatch.GetTimestamp() + (long)(seconds * (double)Stopwatch.Frequency);
            lastTick = Stopwatch.GetTimestamp();
            timerActive = true;
        }

        private void StopTimer()
        {
            storedRemaining = RemainingSeconds;
            timerActive = false;
        }

        public bool Tick()
        {
            long now = Stopwatch.GetTimestamp();
            double dt = (now - lastTick) / (double)Stopwatch.Frequency;
            if (dt < 0.0) dt = 0.0;
            lastTick = now;
            if (State == ScreenState.Playing && timerActive)
            {
                runElapsed += dt;
                if (now >= timerDeadline)
                {
                    storedRemaining = 0.0;
                    timerActive = false;
                    Fail("倒计时归零", GameData.Levels[LevelIndex].Name + " 未能在时限内提交目标。");
                    return true;
                }
            }
            return false;
        }

        private void Fail(string reason, string detail)
        {
            DefeatReason = reason;
            DefeatDetail = detail;
            State = ScreenState.Defeat;
            timerActive = false;
        }

        public void Resign()
        {
            if (State == ScreenState.Playing)
            {
                Fail("主动认输", "棋盘已无可用操作，本局结束。");
            }
        }

        public bool CanResignNow()
        {
            if (State != ScreenState.Playing || !timerActive) return false;
            if (GetOldestTarget() != null) return false;
            if (HasLegalMove()) return false;
            if (HasAnyUsableItem()) return false;
            return true;
        }

        public bool HasLegalMove()
        {
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    if (grid[r, c] == null) return true;
                    if (c < 3 && grid[r, c + 1] != null && grid[r, c].Value == grid[r, c + 1].Value) return true;
                    if (r < 3 && grid[r + 1, c] != null && grid[r, c].Value == grid[r + 1, c].Value) return true;
                }
            }
            return false;
        }

        public Tile GetOldestTarget()
        {
            Tile best = null;
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    Tile t = grid[r, c];
                    if (t != null && t.Value == TargetValue)
                    {
                        if (best == null || t.Stamp < best.Stamp) best = t;
                    }
                }
            }
            return best;
        }

        public List<Tile> GetTargets()
        {
            List<Tile> list = new List<Tile>();
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    Tile t = grid[r, c];
                    if (t != null && t.Value == TargetValue) list.Add(t);
                }
            }
            list.Sort(delegate(Tile a, Tile b) { return a.Stamp.CompareTo(b.Stamp); });
            return list;
        }

        public bool CanSubmit()
        {
            if (State == ScreenState.Tutorial)
            {
                if (TutorialDone) return false;
                if (TutorialIndex == 1 && !TutorialUsedItem) return false;
                return GetOldestTarget() != null;
            }
            return State == ScreenState.Playing && timerActive && GetOldestTarget() != null;
        }

        private int NaturalValue()
        {
            if (HasAug("eternal2")) return 2;
            if (HasAug("eternal4")) return 4;
            return rng.NextDouble() < 0.90 ? 2 : 4;
        }

        private Tile SpawnNaturalTile(bool countForRefresh)
        {
            List<Cell> empty = new List<Cell>();
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (grid[r, c] == null) empty.Add(new Cell(r, c));
            if (empty.Count == 0) return null;
            Cell cell = empty[rng.Next(empty.Count)];
            Tile tile = NewTile(cell.Row, cell.Col, NaturalValue());
            grid[cell.Row, cell.Col] = tile;
            if (countForRefresh && HasAug("weird_refresh"))
            {
                refreshCounter++;
                if (refreshCounter >= 24)
                {
                    refreshCounter -= 24;
                    Gold++;
                    TotalGoldEarned++;
                    RefreshGoldEarned++;
                }
            }
            return tile;
        }

        private int[,] BuildPositions(Direction direction)
        {
            int[,] pos = new int[4, 2];
            for (int i = 0; i < 4; i++)
            {
                if (direction == Direction.Left) { pos[i, 0] = 0; pos[i, 1] = i; }
                else if (direction == Direction.Right) { pos[i, 0] = 3; pos[i, 1] = i; }
                else if (direction == Direction.Up) { pos[i, 0] = i; pos[i, 1] = 0; }
                else { pos[i, 0] = i; pos[i, 1] = 3; }
            }
            return pos;
        }

        private Cell LineCell(Direction direction, int line, int offset)
        {
            if (direction == Direction.Left) return new Cell(line, offset);
            if (direction == Direction.Right) return new Cell(line, 3 - offset);
            if (direction == Direction.Up) return new Cell(offset, line);
            return new Cell(3 - offset, line);
        }

        public MoveOutcome Swipe(Direction direction)
        {
            MoveOutcome outcome = new MoveOutcome();
            List<Tile> newGridTiles = new List<Tile>();
            List<Tile>[] lineResults = new List<Tile>[4];
            bool moved = false;

            for (int line = 0; line < 4; line++)
            {
                List<Tile> raw = new List<Tile>();
                for (int k = 0; k < 4; k++)
                {
                    Cell c = LineCell(direction, line, k);
                    if (grid[c.Row, c.Col] != null) raw.Add(grid[c.Row, c.Col]);
                }
                List<Tile> result = new List<Tile>();
                int i = 0;
                int write = 0;
                while (i < raw.Count)
                {
                    Tile a = raw[i];
                    if (i + 1 < raw.Count && raw[i + 1].Value == a.Value)
                    {
                        Tile b = raw[i + 1];
                        Cell dest = LineCell(direction, line, write);
                        MoveAnim ma = new MoveAnim();
                        ma.Value = a.Value; ma.FromRow = a.Row; ma.FromCol = a.Col; ma.ToRow = dest.Row; ma.ToCol = dest.Col; ma.MergeSource = true;
                        outcome.Animations.Add(ma);
                        MoveAnim mb = new MoveAnim();
                        mb.Value = b.Value; mb.FromRow = b.Row; mb.FromCol = b.Col; mb.ToRow = dest.Row; mb.ToCol = dest.Col; mb.MergeSource = true;
                        outcome.Animations.Add(mb);
                        Tile merged = NewTile(dest.Row, dest.Col, a.Value + b.Value);
                        outcome.MergedTiles.Add(merged);
                        if (!NormalMergeResults.Contains(merged.Value)) NormalMergeResults.Add(merged.Value);
                        result.Add(merged);
                        moved = true;
                        i += 2;
                        write++;
                    }
                    else
                    {
                        Cell dest = LineCell(direction, line, write);
                        if (a.Row != dest.Row || a.Col != dest.Col)
                        {
                            MoveAnim ma = new MoveAnim();
                            ma.Value = a.Value; ma.FromRow = a.Row; ma.FromCol = a.Col; ma.ToRow = dest.Row; ma.ToCol = dest.Col; ma.MergeSource = false;
                            outcome.Animations.Add(ma);
                            moved = true;
                        }
                        result.Add(a);
                        i++;
                        write++;
                    }
                }
                lineResults[line] = result;
            }

            if (!moved)
            {
                outcome.Moved = false;
                return outcome;
            }

            ClearGridOnly();
            for (int line = 0; line < 4; line++)
            {
                List<Tile> result = lineResults[line];
                for (int k = 0; k < result.Count; k++)
                {
                    Cell dest = LineCell(direction, line, k);
                    Tile t = result[k];
                    t.Row = dest.Row;
                    t.Col = dest.Col;
                    grid[dest.Row, dest.Col] = t;
                }
            }

            outcome.Moved = true;
            bool suppressSpawn = firstMovePending;
            if (firstMovePending) firstMovePending = false;
            int goldBefore = Gold;
            if (!suppressSpawn)
            {
                int spawnCount = HasAug("weird_refresh") ? 2 : 1;
                for (int n = 0; n < spawnCount; n++)
                {
                    Tile spawned = SpawnNaturalTile(true);
                    if (spawned != null) outcome.SpawnedTiles.Add(spawned);
                }
            }
            outcome.GoldEarned = Gold - goldBefore;
            return outcome;
        }

        private void ClearGridOnly()
        {
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    grid[r, c] = null;
        }

        public bool Submit()
        {
            if (!CanSubmit()) return false;
            if (State == ScreenState.Tutorial)
            {
                Tile tt = GetOldestTarget();
                grid[tt.Row, tt.Col] = null;
                TutorialDone = true;
                timerActive = false;
                return true;
            }

            double remaining = RemainingSeconds;
            List<Tile> targetsBefore = GetTargets();
            int extras = Math.Max(0, targetsBefore.Count - 1);
            Tile oldest = targetsBefore[0];

            if (HasAug("time_is_money"))
            {
                int gain = (int)Math.Floor(remaining / 8.0);
                if (gain > 0)
                {
                    Gold += gain;
                    TotalGoldEarned += gain;
                    TimeGoldEarned += gain;
                }
            }
            if (HasAug("more"))
            {
                int gain = Math.Min(3, extras);
                Gold += gain;
                TotalGoldEarned += gain;
            }
            if (HasAug("buzzer") && remaining <= 3.0)
            {
                Gold += 3;
                TotalGoldEarned += 3;
            }

            grid[oldest.Row, oldest.Col] = null;
            StopTimer();

            if (HasAug("carry") && CarryRow >= 0 && CarryCol >= 0 && NormalMergeResults.Count > 0)
            {
                int value = NormalMergeResults[rng.Next(NormalMergeResults.Count)];
                grid[CarryRow, CarryCol] = NewTile(CarryRow, CarryCol, value);
            }
            if (HasAug("tip"))
            {
                GiveRandomItems(1);
            }
            LevelsCleared++;
            if (halfLevelsRemaining > 0) halfLevelsRemaining--;

            LevelDef def = GameData.Levels[LevelIndex];
            if (def.IsBoss)
            {
                State = ScreenState.Victory;
                storedRemaining = remaining;
                return true;
            }

            LastReward = def.Reward;
            Gold += def.Reward;
            TotalGoldEarned += def.Reward;
            LastInterest = CalculateInterest();
            int interest = LastInterest;
            Gold += interest;
            TotalGoldEarned += interest;
            GenerateShopOffers();
            State = ScreenState.Shop;
            storedRemaining = remaining;
            return true;
        }

        private int CalculateInterest()
        {
            int rate = HasAug("compound") ? 4 : 5;
            int cap = HasAug("compound") ? 8 : 5;
            int interest = Gold / rate;
            if (interest > cap) interest = cap;
            return interest;
        }

        public int CurrentInterestPreview()
        {
            return CalculateInterest();
        }

        private void GenerateShopOffers()
        {
            ShopOffers.Clear();
            List<ItemType> pool = new List<ItemType>();
            for (int i = 0; i < 7; i++) pool.Add((ItemType)i);
            for (int n = 0; n < 3; n++)
            {
                int idx = rng.Next(pool.Count);
                ShopOffer offer = new ShopOffer();
                offer.Item = GameData.GetItem(pool[idx]);
                offer.Purchased = false;
                ShopOffers.Add(offer);
                pool.RemoveAt(idx);
            }
        }

        public int ShopPrice(ShopOffer offer)
        {
            int price = offer.Item.Price;
            if (HasAug("bargain")) price = Math.Max(1, price - 1);
            return price;
        }

        public bool BuyOffer(int index)
        {
            if (State != ScreenState.Shop || index < 0 || index >= ShopOffers.Count) return false;
            ShopOffer offer = ShopOffers[index];
            if (offer.Purchased) return false;
            int price = ShopPrice(offer);
            if (Gold < price) return false;
            Gold -= price;
            Inventory[(int)offer.Item.Type]++;
            offer.Purchased = true;
            return true;
        }

        public void ContinueFromShop()
        {
            if (State != ScreenState.Shop) return;
            ShopOffers.Clear();
            PrepareLevel(LevelIndex + 1);
        }

        private void GenerateAugmentOffers(int stage)
        {
            int actual = (int)BaseTiers[stage] + pendingTierMod;
            pendingTierMod = 0;
            if (actual < 0) actual = 0;
            if (actual > 2) actual = 2;
            CurrentOfferRarity = (Rarity)actual;
            CurrentOffers.Clear();
            List<AugmentDef> pool = new List<AugmentDef>();
            for (int i = 0; i < GameData.Augments.Length; i++)
            {
                AugmentDef d = GameData.Augments[i];
                if (d.Rarity != CurrentOfferRarity) continue;
                if (!d.AvailableAt(stage)) continue;
                if (OwnedAugments.Contains(d.Id)) continue;
                if (!PassesAugmentCondition(d, stage)) continue;
                if (d.Id == "eternal2" && OwnedAugments.Contains("eternal4")) continue;
                if (d.Id == "eternal4" && OwnedAugments.Contains("eternal2")) continue;
                pool.Add(d);
            }
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                AugmentDef t = pool[i];
                pool[i] = pool[j];
                pool[j] = t;
            }
            int take = Math.Min(3, pool.Count);
            for (int i = 0; i < take; i++) CurrentOffers.Add(pool[i]);
            State = ScreenState.AugmentChoice;
            timerActive = false;
        }

        private bool PassesAugmentCondition(AugmentDef d, int stage)
        {
            if (d.Id == "loan" || d.Id == "loan_pp")
            {
                if (stage >= 2) return false;
                return BaseTiers[stage + 1] != Rarity.Silver;
            }
            if (d.Id == "upgrade")
            {
                if (stage >= 2) return false;
                return BaseTiers[stage + 1] != Rarity.Prismatic;
            }
            if (d.Id == "all_in") return Gold >= 1;
            if (d.Id == "item_death" || d.Id == "item_death_p") return ItemCount >= 1;
            if (d.Id == "eat_back") return ConsumedHistory.Count >= 1;
            return true;
        }

        public bool ChooseAugment(int offerIndex)
        {
            if (State != ScreenState.AugmentChoice || offerIndex < 0 || offerIndex >= CurrentOffers.Count) return false;
            AugmentDef d = CurrentOffers[offerIndex];
            OwnedAugments.Add(d.Id);
            OwnedOrder.Add(d.Id);
            ApplyAugment(d.Id);
            CurrentOffers.Clear();
            if (d.Id == "carry")
            {
                State = ScreenState.ChoosingCarryCell;
                CarryRow = -1;
                CarryCol = -1;
                return true;
            }
            FinishAugmentSelection();
            return true;
        }

        public void CompleteCarrySelection(int row, int col)
        {
            if (State != ScreenState.ChoosingCarryCell) return;
            CarryRow = row;
            CarryCol = col;
            FinishAugmentSelection();
        }

        private void FinishAugmentSelection()
        {
            State = ScreenState.Playing;
            CurrentDuration = GameData.Levels[LevelIndex].Seconds + (HasAug("plus_two") ? 2 : 0);
            TargetValue = ComputeTarget(GameData.Levels[LevelIndex]);
            firstMovePending = HasAug("first_move");
            StartTimer(CurrentDuration);
        }

        private void ApplyAugment(string id)
        {
            if (id == "hog")
            {
                int sum = 0;
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                        if (grid[r, c] != null) sum += grid[r, c].Value;
                int value = 1;
                while (value < sum) value <<= 1;
                if (value < 2) value = 2;
                ClearGridOnly();
                grid[3, 0] = NewTile(3, 0, value);
            }
            else if (id == "loan_pp") { Gold += 30; TotalGoldEarned += 30; pendingTierMod = -1; }
            else if (id == "loan") { Gold += 20; TotalGoldEarned += 20; pendingTierMod = -1; }
            else if (id == "upgrade") { pendingTierMod = 1; }
            else if (id == "money_pp") { Gold += 20; TotalGoldEarned += 20; }
            else if (id == "money_p") { Gold += 10; TotalGoldEarned += 10; }
            else if (id == "money_s") { Gold += 5; TotalGoldEarned += 5; }
            else if (id == "items_pp") { GiveRandomItems(rng.Next(6, 9)); }
            else if (id == "items_p") { GiveRandomItems(rng.Next(3, 5)); }
            else if (id == "items_s") { GiveRandomItems(rng.Next(1, 3)); }
            else if (id == "transform")
            {
                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        Tile t = grid[r, c];
                        if (t != null)
                        {
                            t.Value *= 2;
                            t.Stamp = NextStamp();
                            t.PulseAt = Now();
                        }
                    }
                }
            }
            else if (id == "all_in")
            {
                int budget = Gold;
                Gold = 0;
                while (budget > 0)
                {
                    List<ItemType> fits = new List<ItemType>();
                    for (int i = 0; i < 7; i++)
                    {
                        if (GameData.Items[i].Price <= budget) fits.Add((ItemType)i);
                    }
                    ItemType pick = fits[rng.Next(fits.Count)];
                    Inventory[(int)pick]++;
                    budget -= GameData.ItemPrice(pick);
                }
            }
            else if (id == "item_death_p" || id == "item_death")
            {
                int multiplier = id == "item_death_p" ? 2 : 1;
                int saleGold = 0;
                for (int i = 0; i < 7; i++)
                {
                    if (Inventory[i] > 0)
                    {
                        saleGold += Inventory[i] * GameData.Items[i].Price * multiplier;
                        Inventory[i] = 0;
                    }
                }
                Gold += saleGold;
                TotalGoldEarned += saleGold;
            }
            else if (id == "half_targets")
            {
                halfLevelsRemaining = 3;
                TargetValue = ComputeTarget(GameData.Levels[LevelIndex]);
            }
            else if (id == "eat_back")
            {
                List<ItemType> snapshot = new List<ItemType>(ConsumedHistory);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    if (rng.NextDouble() < 0.33) Inventory[(int)snapshot[i]]++;
                }
            }
        }

        private void GiveRandomItems(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Inventory[rng.Next(7)]++;
            }
        }

        public bool HasAnyUsableItem()
        {
            if (State != ScreenState.Playing && State != ScreenState.Tutorial) return false;
            for (int i = 0; i < 7; i++)
            {
                if (Inventory[i] > 0 && CanUseItem((ItemType)i)) return true;
            }
            return false;
        }

        public bool CanUseItem(ItemType type)
        {
            if (Inventory[(int)type] <= 0) return false;
            if (State != ScreenState.Playing && State != ScreenState.Tutorial) return false;
            if (type == ItemType.Hourglass)
            {
                if (State == ScreenState.Tutorial) return true;
                return timerActive;
            }
            if (type == ItemType.Hammer || type == ItemType.Multiplier) return CountNonEmpty() > 0;
            if (type == ItemType.TwoTwoTwo)
            {
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                        if (grid[r, c] == null || grid[r, c].Value == 2) return true;
                return false;
            }
            if (type == ItemType.Swap) return CountNonEmpty() > 0;
            if (type == ItemType.Splitter)
            {
                if (EmptyCount() < 1) return false;
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                        if (grid[r, c] != null && grid[r, c].Value >= 4) return true;
                return false;
            }
            if (type == ItemType.Copier) return CountNonEmpty() > 0 && EmptyCount() > 0;
            return false;
        }

        private int CountNonEmpty()
        {
            int n = 0;
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (grid[r, c] != null) n++;
            return n;
        }

        public List<Cell> ValidItemCells(ItemType type, List<Cell> chosen)
        {
            List<Cell> cells = new List<Cell>();
            int step = chosen == null ? 0 : chosen.Count;
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    Tile t = grid[r, c];
                    bool ok = false;
                    if (type == ItemType.Hammer || type == ItemType.Multiplier)
                    {
                        ok = step == 0 && t != null;
                    }
                    else if (type == ItemType.TwoTwoTwo)
                    {
                        ok = step == 0 && (t == null || t.Value == 2);
                    }
                    else if (type == ItemType.Swap)
                    {
                        if (step == 0) ok = true;
                        else if (step == 1 && !(r == chosen[0].Row && c == chosen[0].Col))
                        {
                            Tile first = grid[chosen[0].Row, chosen[0].Col];
                            ok = first != null || t != null;
                        }
                    }
                    else if (type == ItemType.Splitter)
                    {
                        if (step == 0) ok = t != null && t.Value >= 4;
                        else if (step == 1 && t == null) ok = true;
                    }
                    else if (type == ItemType.Copier)
                    {
                        if (step == 0) ok = t != null;
                        else if (step == 1 && t == null) ok = true;
                    }
                    if (ok) cells.Add(new Cell(r, c));
                }
            }
            return cells;
        }

        public int RequiredItemTargets(ItemType type)
        {
            if (type == ItemType.Hourglass) return 0;
            if (type == ItemType.Swap || type == ItemType.Splitter || type == ItemType.Copier) return 2;
            return 1;
        }

        public bool UseHourglass()
        {
            if (!CanUseItem(ItemType.Hourglass)) return false;
            if (State == ScreenState.Playing && timerActive)
            {
                timerDeadline += (long)(5.0 * Stopwatch.Frequency);
            }
            CompleteItemUse(ItemType.Hourglass);
            return true;
        }

        public bool FinishItemTargets(ItemType type, List<Cell> chosen)
        {
            if (!CanUseItem(type)) return false;
            if (chosen == null || chosen.Count != RequiredItemTargets(type)) return false;
            if (type == ItemType.Hammer)
            {
                Tile t = grid[chosen[0].Row, chosen[0].Col];
                if (t == null) return false;
                grid[chosen[0].Row, chosen[0].Col] = null;
            }
            else if (type == ItemType.TwoTwoTwo)
            {
                Tile t = grid[chosen[0].Row, chosen[0].Col];
                if (t == null) grid[chosen[0].Row, chosen[0].Col] = NewTile(chosen[0].Row, chosen[0].Col, 2);
                else if (t.Value == 2) { t.Value = 4; t.Stamp = NextStamp(); t.PulseAt = Now(); }
                else return false;
            }
            else if (type == ItemType.Multiplier)
            {
                Tile t = grid[chosen[0].Row, chosen[0].Col];
                if (t == null) return false;
                t.Value *= 2;
                t.Stamp = NextStamp();
                t.PulseAt = Now();
            }
            else if (type == ItemType.Swap)
            {
                Cell a = chosen[0];
                Cell b = chosen[1];
                if (a.EqualsCell(b)) return false;
                Tile ta = grid[a.Row, a.Col];
                Tile tb = grid[b.Row, b.Col];
                if (ta == null && tb == null) return false;
                grid[a.Row, a.Col] = tb;
                grid[b.Row, b.Col] = ta;
                if (tb != null) { tb.Row = a.Row; tb.Col = a.Col; tb.PulseAt = Now(); }
                if (ta != null) { ta.Row = b.Row; ta.Col = b.Col; ta.PulseAt = Now(); }
            }
            else if (type == ItemType.Splitter)
            {
                Tile t = grid[chosen[0].Row, chosen[0].Col];
                Cell dst = chosen[1];
                if (t == null || t.Value < 4 || grid[dst.Row, dst.Col] != null || dst.EqualsCell(chosen[0])) return false;
                int half = t.Value / 2;
                t.Value = half;
                t.Stamp = NextStamp();
                t.PulseAt = Now();
                grid[dst.Row, dst.Col] = NewTile(dst.Row, dst.Col, half);
            }
            else if (type == ItemType.Copier)
            {
                Tile t = grid[chosen[0].Row, chosen[0].Col];
                Cell dst = chosen[1];
                if (t == null || grid[dst.Row, dst.Col] != null || dst.EqualsCell(chosen[0])) return false;
                grid[dst.Row, dst.Col] = NewTile(dst.Row, dst.Col, t.Value);
            }
            else
            {
                return false;
            }
            CompleteItemUse(type);
            return true;
        }

        private void CompleteItemUse(ItemType type)
        {
            ItemsUsed++;
            bool kept = false;
            if (HasAug("recycle") && rng.NextDouble() < 0.25) kept = true;
            if (!kept)
            {
                Inventory[(int)type]--;
                ConsumedHistory.Add(type);
            }
            if (State == ScreenState.Tutorial)
            {
                TutorialUsedItem = true;
                TutorialDone = false;
            }
        }

        public List<ItemType> RandomItemBag(int count)
        {
            List<ItemType> result = new List<ItemType>();
            for (int i = 0; i < count; i++) result.Add((ItemType)rng.Next(7));
            return result;
        }

        public string TierName(Rarity rarity)
        {
            if (rarity == Rarity.Silver) return "银色";
            if (rarity == Rarity.Gold) return "金色";
            return "彩色";
        }
    }
}
