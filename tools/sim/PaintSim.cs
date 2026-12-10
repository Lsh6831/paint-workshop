using System;
using System.Linq;
using PaintWorkshop;

static class PaintSim
{
    enum Bot { Idle, Buyer, Balanced, Active }
    const double UpgradePowerGrowth = 1.5;
    const int Cols = 12, Rows = 14, Count = Cols * Rows;
    const double Step = .1, DropHits = 6 / .64 * .35;
    static readonly double[] BasePower = { 1, 2, 5, 9 }, BaseCost = { 15, 150, 700, 2500 };
    static readonly double[] Cooldowns = { 10, 18 }, Multipliers = { 6, 4 };
    static readonly PaintBalance Balance = new PaintBalance();

    sealed class Run
    {
        readonly Bot bot;
        readonly double bossRate;
        double rate;
        readonly int[] own = { 1, 0, 0, 0 }, level = new int[4];
        readonly double[] hp = new double[Count], max = new double[Count], lastHit = new double[Count];
        readonly double[] cooldown = new double[2], hitBudget = new double[4];
        TileKind[] kind;
        int picture, remaining, brush, combo, focus, passive;
        double now, money, lastDone = -10, taps;

        public Run(Bot bot, double rate) { this.bot = bot; bossRate = rate; }

        double Power(int i) => PaintBalance.Power(BasePower[i], UpgradePowerGrowth, level[i]);
        double Brush => 2 * Math.Pow(1.5, brush);

        void Shop()
        {
            if (bot == Bot.Idle) return;
            // Keep early active input comparable to a new player using only the starter tool.
            if (picture == 0 && bot == Bot.Active && own[0] >= 3) return;
            int choice = -1;
            double cost = 0, value = 0;
            for (int i = 0; i <= picture && i < own.Length; i++)
            {
                double coverage = i == 1 ? 2.5 : 1;
                Consider(i, PaintBalance.Cost(BaseCost[i], 1.35, own[i]), Power(i) * coverage);
                if (bot <= Bot.Buyer || own[i] == 0 || picture < 2 && bot == Bot.Active) continue;
                Consider(i + 4, PaintBalance.Cost(BaseCost[i] * 1.2, 1.6, level[i]),
                    coverage * own[i] * (PaintBalance.Power(BasePower[i], UpgradePowerGrowth, level[i] + 1) - Power(i)));
            }
            if (bot == Bot.Active && picture >= 2)
                Consider(8, PaintBalance.Cost(20, 1.6, brush), 3 * Brush * .5 / DropHits);
            if (choice < 0) return;
            money -= cost;
            if (choice < 4) own[choice]++;
            else if (choice < 8) level[choice - 4]++;
            else brush++;

            void Consider(int candidate, double price, double gain)
            {
                if (price > money || gain / price <= value) return;
                choice = candidate;
                cost = price;
                value = gain / price;
            }
        }

        void StartPicture()
        {
            kind = Balance.Layout(picture, Count);
            double basis = Balance.HpFor(picture);
            for (int i = 0; i < Count; i++)
            {
                max[i] = hp[i] = basis * (kind[i] == TileKind.Hard ? Balance.hardMultiplier : 1);
                lastHit[i] = now;
            }
            remaining = Count;
            focus = passive = combo = 0;
            lastDone = now - 10;
        }

        void Hit(int i, double power)
        {
            if (hp[i] <= 0) return;
            hp[i] -= power;
            lastHit[i] = now;
            if (hp[i] > 0) return;
            remaining--;
            combo = now - lastDone < 1.2 ? combo + 1 : 1;
            lastDone = now;
            double pay = max[i] * Balance.RewardScale(picture) * (combo >= 10 ? 1.2 : 1);
            if (kind[i] == TileKind.Gold)
            {
                pay *= Balance.goldPayout;
                for (int k = 0; k < 2; k++) cooldown[k] = Math.Max(0, cooldown[k] - Balance.goldCooldown);
            }
            money += pay;
        }

        void PaintDrops()
        {
            double frequency = DropHits * Math.Sqrt((double)remaining / Count);
            for (int i = 0; i < own.Length; i++)
            {
                hitBudget[i] += own[i] * frequency * rate * Step;
                while (hitBudget[i] >= 1 && remaining > 0)
                {
                    hitBudget[i]--;
                    while (hp[passive] <= 0) passive = (passive + 1) % Count;
                    Hit(passive, Power(i));
                    if (i == 1)
                    {
                        int row = passive / Cols, col = passive % Cols;
                        for (int y = Math.Max(0, row - 1); y <= Math.Min(Rows - 1, row + 1); y++)
                            for (int x = Math.Max(0, col - 1); x <= Math.Min(Cols - 1, col + 1); x++)
                                if (y * Cols + x != passive) Hit(y * Cols + x, Power(i) * .5);
                    }
                }
            }
        }

        void PaintSkills()
        {
            double power = Brush;
            for (int i = 0; i < own.Length; i++) power += own[i] * Power(i);
            for (int k = 0; k < 2 && remaining > 0; k++)
            {
                if (cooldown[k] > 0) continue;
                double best = -1, damage = power * Multipliers[k] * Balance.SkillPowerScale(picture);
                int target = 0;
                for (int i = 0; i < (k == 0 ? Count : Rows - 1); i++)
                {
                    if (k == 0 && hp[i] <= 0) continue;
                    double score = 0;
                    foreach (int j in SkillCells(k, i))
                        if (hp[j] > 0) score += k == 0 ? Math.Min(hp[j], damage) : hp[j];
                    if (score > best) { best = score; target = i; }
                }
                cooldown[k] = Balance.SkillCooldown(picture, (float)Cooldowns[k]);
                foreach (int j in SkillCells(k, target)) Hit(j, damage);
            }
        }

        static System.Collections.Generic.IEnumerable<int> SkillCells(int k, int target)
        {
            if (k == 1)
            {
                for (int i = target * Cols; i < (target + 2) * Cols; i++) yield return i;
                yield break;
            }
            int row = target / Cols, col = target % Cols;
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                    if (x * x + y * y <= 5 && row + y >= 0 && row + y < Rows && col + x >= 0 && col + x < Cols)
                        yield return (row + y) * Cols + col + x;
        }

        public string Play(int p)
        {
            picture = p;
            rate = Balance.IsBoss(p) ? bossRate : 1;
            StartPicture();
            int retries = 0;
            double attempt = 0;
            for (int ticks = 1; ticks <= 300 / Step; ticks++)
            {
                now += Step;
                attempt += Step;
                for (int k = 0; k < 2; k++) cooldown[k] = Math.Max(0, cooldown[k] - Step * rate);
                Shop();
                PaintDrops();
                if (bot == Bot.Active)
                {
                    taps += 3 * rate * Step;
                    while (taps >= 1 && remaining > 0)
                    {
                        taps--;
                        while (hp[focus] <= 0) focus = (focus + Count - 1) % Count;
                        Hit(focus, Brush);
                    }
                    if (p + 1 >= Balance.skillStart) PaintSkills();
                }
                if (remaining == 0)
                {
                    double target = 35 + 8 * p;
                    int stars = attempt <= target ? 3 : attempt <= target * 2 ? 2 : 1;
                    money += max.Sum() * Balance.RewardScale(p) * (1 + stars * .5) * (Balance.IsBoss(p) ? Balance.bossBonus : 1);
                    for (int k = 0; k < 2; k++) cooldown[k] = Math.Max(0, cooldown[k] - 2.2);
                    return (ticks * Step).ToString("0.0") + (retries > 0 ? $" (retry {retries})" : "");
                }
                if (p + 1 >= Balance.dryingStart)
                    for (int i = 0; i < Count; i++)
                        if (hp[i] > 0 && hp[i] < max[i] && now - lastHit[i] >= Balance.dryingDelay)
                            hp[i] = Math.Min(max[i], hp[i] + max[i] * Balance.dryingRate * Step);
                if (Balance.IsBoss(p) && attempt >= Balance.bossSeconds)
                {
                    retries++;
                    attempt = 0;
                    StartPicture();
                }
            }
            return ">300";
        }
    }

    static void Main()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Console.WriteLine("Bot                 " + string.Join(" ", Enumerable.Range(1, 10).Select(i => $"P{i, -13}")));
        foreach (Bot bot in Enum.GetValues(typeof(Bot))) Print(bot, 1);
        Print(Bot.Active, .6);
    }

    static void Print(Bot bot, double rate)
    {
        var run = new Run(bot, rate);
        string name = rate == 1 ? bot.ToString() : "Active boss at 60%";
        Console.Write($"{name,-20}");
        bool stalled = false;
        for (int i = 0; i < 10; i++)
        {
            string time = stalled ? "-" : run.Play(i);
            Console.Write($"{time,-15}");
            stalled |= time == ">300";
        }
        Console.WriteLine();
    }
}
