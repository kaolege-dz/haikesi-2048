using System;
using System.Collections.Generic;
using System.Drawing;

namespace Augment2048
{
    public enum Rarity
    {
        Silver = 0,
        Gold = 1,
        Prismatic = 2
    }

    public enum ItemType
    {
        Hammer = 0,
        TwoTwoTwo = 1,
        Hourglass = 2,
        Swap = 3,
        Multiplier = 4,
        Splitter = 5,
        Copier = 6
    }

    public enum Direction
    {
        Left,
        Up,
        Right,
        Down
    }

    public enum ScreenState
    {
        MainMenu,
        Tutorial,
        Playing,
        AugmentChoice,
        ChoosingCarryCell,
        Shop,
        Victory,
        Defeat
    }

    public sealed class ItemDef
    {
        public ItemType Type;
        public string Name;
        public int Price;
        public string Description;
        public Color Accent;

        public ItemDef(ItemType type, string name, int price, string description, Color accent)
        {
            Type = type;
            Name = name;
            Price = price;
            Description = description;
            Accent = accent;
        }
    }

    public sealed class AugmentDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string Flavor;
        public Rarity Rarity;
        public int StageMask;

        public AugmentDef(string id, string name, string description, string flavor, Rarity rarity, int stageMask)
        {
            Id = id;
            Name = name;
            Description = description;
            Flavor = flavor;
            Rarity = rarity;
            StageMask = stageMask;
        }

        public bool AvailableAt(int stage)
        {
            return (StageMask & (1 << stage)) != 0;
        }
    }

    public sealed class LevelDef
    {
        public int Index;
        public string Name;
        public int Target;
        public int Seconds;
        public int Reward;
        public bool IsBoss;

        public LevelDef(int index, string name, int target, int seconds, int reward, bool isBoss)
        {
            Index = index;
            Name = name;
            Target = target;
            Seconds = seconds;
            Reward = reward;
            IsBoss = isBoss;
        }
    }

    public static class GameData
    {
        public const int BoardSize = 4;
        public const int AllStages = 7;
        public const int StartingGold = 5;

        public static readonly ItemDef[] Items = new ItemDef[]
        {
            new ItemDef(ItemType.Hammer, "锤子", 2, "选择一个非空方块，将它砸掉并变成空格。", Color.FromArgb(224, 101, 84)),
            new ItemDef(ItemType.TwoTwoTwo, "222", 1, "空格变为2，或把一个2升级为4。", Color.FromArgb(76, 153, 137)),
            new ItemDef(ItemType.Hourglass, "小沙漏", 3, "给本关剩余倒计时增加5秒。", Color.FromArgb(222, 154, 61)),
            new ItemDef(ItemType.Swap, "置换", 4, "交换两个格子的内容，至少一个格子要有数字。", Color.FromArgb(78, 132, 190)),
            new ItemDef(ItemType.Multiplier, "倍增器", 7, "选择一个非空方块，将它的数值翻倍。", Color.FromArgb(206, 104, 56)),
            new ItemDef(ItemType.Splitter, "拆解器", 4, "把不小于4的方块拆成两个一半数值的方块。", Color.FromArgb(132, 117, 181)),
            new ItemDef(ItemType.Copier, "复印机", 6, "选择一个数字，在空格中复制出相同数字。", Color.FromArgb(71, 148, 171))
        };

        public static readonly LevelDef[] Levels = new LevelDef[]
        {
            new LevelDef(0, "2-1", 64, 45, 6, false),
            new LevelDef(1, "2-2", 64, 40, 6, false),
            new LevelDef(2, "2-3", 64, 35, 7, false),
            new LevelDef(3, "3-1", 128, 75, 8, false),
            new LevelDef(4, "3-2", 128, 70, 8, false),
            new LevelDef(5, "3-3", 128, 65, 9, false),
            new LevelDef(6, "4-1", 256, 120, 10, false),
            new LevelDef(7, "4-2", 256, 115, 11, false),
            new LevelDef(8, "4-3", 256, 110, 12, false),
            new LevelDef(9, "5-1", 512, 200, 0, true)
        };

        public static readonly AugmentDef[] Augments = BuildAugments();

        public static ItemDef GetItem(ItemType type)
        {
            return Items[(int)type];
        }

        public static int ItemPrice(ItemType type)
        {
            return Items[(int)type].Price;
        }

        public static int ItemsPrice(IEnumerable<ItemType> items)
        {
            int total = 0;
            foreach (ItemType item in items) total += ItemPrice(item);
            return total;
        }

        public static AugmentDef GetAugment(string id)
        {
            for (int i = 0; i < Augments.Length; i++)
            {
                if (Augments[i].Id == id) return Augments[i];
            }
            return null;
        }

        private static AugmentDef A(string id, string name, string desc, string flavor, Rarity rarity, int stages)
        {
            return new AugmentDef(id, name, desc, flavor, rarity, stages);
        }

        private static AugmentDef[] BuildAugments()
        {
            List<AugmentDef> a = new List<AugmentDef>();

            // Prismatic
            a.Add(A("hog", "厚积“爆”发",
                "把所有非空数字压缩到左下角，数值取不小于总和的最近2的幂，其余格子清空。",
                "我重生了，这次我要拿回我的一切", Rarity.Prismatic, 6));
            a.Add(A("loan_pp", "贷款++",
                "立即获得30金币。下一个海克斯槽位降一级，下一轮三张候选全部降级。",
                "跑路了兄弟，又要跑路了...", Rarity.Prismatic, 3));
            a.Add(A("items_pp", "来点道具++",
                "立即随机获得6到8个道具，可重复。",
                "嘤嘤嘤，真又双叒叕没道具了", Rarity.Prismatic, AllStages));
            a.Add(A("weird_refresh", "这个刷新不对劲",
                "每次有效移动自然生成两个数字。每累计自然生成24个数字获得1金币，进度跨关保留，不设上限。",
                "混乱起来吧，混乱也能换钱", Rarity.Prismatic, AllStages));
            a.Add(A("money_pp", "来点钱++",
                "立即获得20金币。",
                "嘤嘤嘤，真又双叒叕没钱了", Rarity.Prismatic, AllStages));
            a.Add(A("time_is_money", "时间就是金钱",
                "每次提交时，每剩余8秒获得1金币，不足8秒不计，不设整局上限。金币计入随后利息。",
                "别催，已经在按秒计费了", Rarity.Prismatic, AllStages));
            a.Add(A("tip", "辛苦费",
                "每次小关提交成功后，立即随机获得1个道具。",
                "来都来了，总不能让我空手走吧", Rarity.Prismatic, AllStages));
            a.Add(A("compound", "利滚利",
                "利息改为每满4金币得1，单次利息上限提高到8；本金与复利方式不变。",
                "钱不花，就会自己生小钱", Rarity.Prismatic, AllStages));

            // Gold
            a.Add(A("eternal2", "永恒的“2”",
                "自然生成的新数字一定为2，原本可能生成4的情况也改为2。",
                "1生2，2生4，4生万物...", Rarity.Gold, AllStages));
            a.Add(A("eternal4", "永恒的“4”",
                "自然生成的新数字一定为4，原本可能生成2的情况也改为4。",
                "2生4，4生万物，这次直接从4开始", Rarity.Gold, AllStages));
            a.Add(A("loan", "贷款+",
                "立即获得20金币。下一个海克斯槽位降一级，下一轮三张候选全部降级。",
                "跑路了兄弟，跑路了...", Rarity.Gold, 3));
            a.Add(A("transform", "变形重组器",
                "当前棋盘上所有非空数字立即翻倍，空格不变。",
                "我变我变我变变变", Rarity.Gold, AllStages));
            a.Add(A("recycle", "循环利用",
                "每次使用道具生效后，有25%概率不被消耗。未消耗的使用不计入“吃的给我吐出来”。",
                "洗一洗还能接着用，主打一个勤俭持家", Rarity.Gold, AllStages));
            a.Add(A("all_in", "梭哈",
                "失去全部金币，随机获得总原价恰好等于所失金币的道具。",
                "梭哈是一种智慧。。。", Rarity.Gold, 6));
            a.Add(A("items_p", "来点道具+",
                "立即随机获得3到4个道具，可重复。",
                "嘤嘤嘤，真又没道具了", Rarity.Gold, AllStages));
            a.Add(A("item_death_p", "道具之亡+",
                "失去全部道具，每个道具按原价的两倍换成金币。",
                "真男人从来不需要很多道具", Rarity.Gold, 6));
            a.Add(A("half_targets", "这阶段没难度",
                "接下来3个小关（含当前关）提交目标减半，不是整数时向下取整。",
                "我不行了......", Rarity.Gold, 3));
            a.Add(A("money_p", "来点钱+",
                "立即获得10金币。",
                "嘤嘤嘤，真又没钱了", Rarity.Gold, AllStages));
            a.Add(A("more", "多多益善",
                "提交时，除将被提交的目标外，每多1个独立目标额外得1金币，单次最多3金币。",
                "等等，先别交，还能再多做几个", Rarity.Gold, AllStages));

            // Silver
            a.Add(A("upgrade", "强化之能量",
                "下一个海克斯槽位升一级，下一轮三张候选全部升级。",
                "君子报仇，十年不晚", Rarity.Silver, 3));
            a.Add(A("money_s", "来点钱",
                "立即获得5金币。",
                "嘤嘤嘤，真没钱了", Rarity.Silver, AllStages));
            a.Add(A("coward", "懦夫",
                "最终boss关的提交目标减半，不是整数时向下取整。",
                "未雨绸缪，谋定而后动", Rarity.Silver, AllStages));
            a.Add(A("items_s", "来点道具",
                "立即随机获得1到2个道具，可重复。",
                "嘤嘤嘤，真没道具了", Rarity.Silver, AllStages));
            a.Add(A("carry", "c位的觉悟",
                "指定一格为大哥位。每次提交后，在下一关开始前向该格放入一个本局正常合成过的随机结果，已有数字会被顶掉。",
                "我不当大哥好多年！", Rarity.Silver, AllStages));
            a.Add(A("plus_two", "再给我两秒",
                "每个小关的倒计时总时长增加2秒，包含最终boss关。",
                "真的只要两秒，最后两秒...", Rarity.Silver, AllStages));
            a.Add(A("bargain", "砍价高手",
                "在商店购买道具时，每件少付1金币，最低支付1金币。",
                "老板，便宜点，下次还来", Rarity.Silver, AllStages));
            a.Add(A("first_move", "先手",
                "每个小关的第一次有效方向移动后不会自然生成任何新数字。",
                "开局先让一步，讲究一个礼貌", Rarity.Silver, AllStages));
            a.Add(A("buzzer", "压哨球",
                "点击提交时若倒计时剩余不超过3秒，额外获得3金币。",
                "压着哨声提交，进球有效", Rarity.Silver, AllStages));
            a.Add(A("eat_back", "吃的给我吐出来",
                "获得时，本局此前实际消耗掉的每个道具分别有33%概率回到手中。",
                "吸星大法说是？", Rarity.Silver, 4));
            a.Add(A("item_death", "道具之亡",
                "失去全部道具，每个道具按其原价换成金币。",
                "真男人从来不需要很多道具", Rarity.Silver, 6));

            return a.ToArray();
        }
    }
}
