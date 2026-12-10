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

        readonly int[] own = { 1, 0, 0, 0 }, level = new int[4];
        readonly double[] hp = new double[Count], max = new double[Count], lastHit = new double[Count];
        readonly double[] cooldown = new double[2], hitBudget = new double[4];
        TileKind[] kind;
        int picture, remaining, brush, combo, focus, passive, rank, starterLevel, dropLevel;
        double inspiration, lifetimeSouls, soulWallet;
        readonly double reserve;
        bool farming;
        double now, money, lastDone = -10, taps;

        public Run(Bot bot, double reserve) { this.bot = bot; this.reserve = reserve; }

        double SoulMultiplier => Balance.SoulMultiplier(lifetimeSouls);
        double Power(int i) => PaintBalance.Power(BasePower[i], UpgradePowerGrowth, level[i]) * SoulMultiplier * Balance.DropUpgrade(dropLevel);
        double Brush => 2 * Math.Pow(1.5, brush) * SoulMultiplier;

        void Credit(double payout)
        {
            double paint = payout * Balance.RankMultiplier(rank) * SoulMultiplier;
            money += paint;
            inspiration += paint * Balance.inspirationRate;
        }

        void ResetRun()
        {
            money = Balance.StartingPaint(starterLevel);
            inspiration = 0;
            brush = 0;
            Array.Clear(own, 0, own.Length);
            own[0] = 1;
            Array.Clear(level, 0, level.Length);
            Array.Clear(cooldown, 0, cooldown.Length);
            Array.Clear(hitBudget, 0, hitBudget.Length);
            taps = 0;
        }

        void Shop()
        {
            if (bot == Bot.Idle) return;
            // Keep early active input comparable to a new player using only the starter tool.
            if (picture == 0 && rank == 0 && lifetimeSouls == 0 && bot == Bot.Active && own[0] >= 3) return;
            int choice = -1;
            double cost = 0, value = 0;
            for (int i = 0; i <= picture && i < own.Length; i++)
            {
                double coverage = i == 1 ? 2.5 : 1;
                Consider(i, PaintBalance.Cost(BaseCost[i], 1.35, own[i]), Power(i) * coverage);
                if (bot <= Bot.Buyer || own[i] == 0 || picture < 2 && rank == 0 && lifetimeSouls == 0 && bot == Bot.Active) continue;
                Consider(i + 4, PaintBalance.Cost(BaseCost[i] * 1.2, 1.6, level[i]),
                    coverage * own[i] * Power(i) * (PaintBalance.Power(BasePower[i], UpgradePowerGrowth, level[i] + 1) /
                        PaintBalance.Power(BasePower[i], UpgradePowerGrowth, level[i]) - 1));
            }
            if (bot == Bot.Active && (picture >= 2 || rank > 0 || lifetimeSouls > 0))
                Consider(8, PaintBalance.Cost(20, 1.6, brush), 6 * Brush * .5 / DropHits);
            if (choice < 0) return;
            money -= cost;
            if (choice < 4) own[choice]++;
            else if (choice < 8) level[choice - 4]++;
            else brush++;

            void Consider(int candidate, double price, double gain)
            {
                double bank = farming && bot == Bot.Active ? reserve * Balance.PictureCost(picture + 1) : 0;
                if (price > money - bank || gain / price <= value) return;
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
            Credit(pay);
        }

        void PaintDrops()
        {
            double frequency = DropHits * Math.Sqrt((double)remaining / Count);
            for (int i = 0; i < own.Length; i++)
            {
                hitBudget[i] += own[i] * frequency * Step;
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

        double Play(int p)
        {
            picture = p;
            StartPicture();
            double attempt = 0;
            for (int ticks = 1; ticks <= 300 / Step; ticks++)
            {
                now += Step;
                attempt += Step;
                for (int k = 0; k < 2; k++) cooldown[k] = Math.Max(0, cooldown[k] - Step);
                Shop();
                PaintDrops();
                if (bot == Bot.Active)
                {
                    taps += 6 * Step;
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
                    Credit(max.Sum() * Balance.RewardScale(p) * (1 + stars * .5) * (Balance.IsBoss(p) ? Balance.bossBonus : 1));
                    return ticks * Step;
                }
                if (p + 1 >= Balance.dryingStart)
                    for (int i = 0; i < Count; i++)
                        if (hp[i] > 0 && hp[i] < max[i] && now - lastHit[i] >= Balance.dryingDelay)
                            hp[i] = Math.Min(max[i], hp[i] + max[i] * Balance.dryingRate * Step);
                if (Balance.IsBoss(p) && attempt >= Balance.bossSeconds)
                {
                    attempt = 0;
                    StartPicture();
                }
            }
            return double.PositiveInfinity;
        }
        bool ClearTo(int target, ref int repaints)
        {
            const double maxFarmSeconds = 1800;
            double runStart = now;
            for (int p = 0; p <= target; p++)
            {
                farming = false;
                if (double.IsPositiveInfinity(Play(p))) return false;
                if (p == target) return true;

                double nextCost = Balance.PictureCost(p + 1);
                farming = true;
                while (money < nextCost)
                {
                    if (now - runStart >= maxFarmSeconds) return false;
                    now += Balance.repaintDelay;
                    for (int k = 0; k < 2; k++) cooldown[k] = Math.Max(0, cooldown[k] - Balance.repaintDelay);
                    repaints++;
                    if (double.IsPositiveInfinity(Play(p))) return false;
                }
                money -= nextCost;
            }
            return true;
        }

        public (double first, double second, double gate, double prestige, int repaints, double souls) Climb(bool ascend)
        {
            const int fieldCount = 15;
            double started = now;
            double first = double.PositiveInfinity, second = double.PositiveInfinity;
            int repaints = 0;
            for (rank = 0; rank < Balance.prestigeRank; rank++)
            {
                if (!ClearTo(Balance.RankPicture(rank, fieldCount), ref repaints))
                    return (first, second, double.PositiveInfinity, double.PositiveInfinity, repaints, 0);
                if (rank == 0) first = now - started;
                if (rank == 1) second = now - started;
                ResetRun();
            }
            double gate = now - started;

            // The new rank begins with zero inspiration. Clear that rank's target once
            // before converting so the first and return trips use the same cash-out rule.
            if (!ClearTo(Balance.RankPicture(rank, fieldCount), ref repaints))
                return (first, second, gate, double.PositiveInfinity, repaints, 0);
            double gain = Balance.SoulsFor(inspiration);
            if (ascend && gain > 0)
            {
                lifetimeSouls += gain;
                soulWallet += gain;
                // Retain the passive bonus on every lifetime soul, even after spending.
                for (int i = 0; i < 2; i++)
                {
                    double price = Balance.SoulCost(1, dropLevel);
                    if (soulWallet < price) break;
                    soulWallet -= price;
                    dropLevel++;
                }
                double starterPrice = Balance.SoulCost(0, starterLevel);
                if (soulWallet >= starterPrice)
                {
                    soulWallet -= starterPrice;
                    starterLevel++;
                }
                ResetRun();
            }
            return (first, second, gate, now - started, repaints, gain);
        }
    }

    static void Main()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Console.WriteLine("Bot / reserve       Rank #1    Rank #2    Gate       Prestige     Repaints    Souls    Return     Speedup");
        foreach (Bot bot in Enum.GetValues(typeof(Bot)))
            foreach (double reserve in bot == Bot.Active ? new[] { 0d, .25, .50, .60, .65, .70, .75, .80, .85, .90, 1 } : new[] { 0d })
            {
                var run = new Run(bot, reserve);
                var first = run.Climb(true);
                double again = first.souls > 0 ? run.Climb(false).prestige : double.PositiveInfinity;
                Console.WriteLine($"{bot,-10}{reserve,7:P0} {Minutes(first.first),10} {Minutes(first.second),10} {Minutes(first.gate),9} {Minutes(first.prestige),11} {first.repaints,11} {first.souls,8} {Minutes(again),9} {(double.IsPositiveInfinity(again) ? "—" : (first.prestige / again).ToString("0.00")),9}");
            }
    }

    static string Minutes(double seconds) => double.IsPositiveInfinity(seconds) ? "stalled" : $"{seconds / 60:0.00}m";
}
