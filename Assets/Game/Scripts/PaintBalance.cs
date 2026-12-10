using System;

namespace PaintWorkshop
{
    [Serializable]
    public sealed class PaintBalance
    {
        public int easyPictures = 2;
        public double[] easyHp = { 1.3, 14 };
        public double firstHardHp = 300;
        public double hardGrowth = 3.2;
        public int hardStart = 3, hardCount = 6, hardCountGrowth = 3;
        public double hardCap = .30, hardMultiplier = 3;
        public int goldStart = 2, goldMin = 1, goldMax = 3;
        public double goldPayout = 5;
        public float goldCooldown = 3;
        public int dryingStart = 3;
        public float dryingDelay = 2.5f, dryingRate = .08f;
        public int bossInterval = 5;
        public float bossSeconds = 75;
        public double bossHp = 1.5, bossBonus = 3;
        public double secondPictureRewardScale = .10;
        public double hardRewardScale = .0038, rewardGrowth = 2.35;
        public float bossSkillCooldownScale = .20f;
        public double bossSkillPower = 3;
        public int skillStart = 3;
        public static readonly int[] Milestones = { 10, 25, 50, 100 };

        public double secondPictureCost = 90, thirdPictureCost = 2800, pictureCostGrowth = 3.15;
        public double firstRankMultiplier = 10, rankMultiplierGrowth = 1.35;
        public int[] rankClearPictures = { 3, 5, 7, 9, 11, 12, 13, 13, 13, 14, 14, 14, 14, 15, 15, 15, 15, 15 };
        public int prestigeRank = 7;
        public double inspirationRate = .01, soulsFactor = .15, soulPaintAndPowerPercent = .00045;
        public double[] soulBaseCosts = { 65, 85, 48 };
        public double soulCostGrowth = 3, starterPaint = 20, starterPaintGrowth = 2, dropUpgradeGrowth = 1.05;
        public double offlineBaseHours = 8, offlineHoursPerUpgrade = 1;
        public float repaintDelay = 2;

        public double PictureCost(int index) => index <= 1 ? secondPictureCost :
            Cost(thirdPictureCost, pictureCostGrowth, index - 2);
        public double RankMultiplier(int rank) => rank == 0 ? 1 : firstRankMultiplier * Math.Pow(rankMultiplierGrowth, rank - 1);
        public int RankPicture(int rank, int count)
        {
            int picture = rankClearPictures != null && rankClearPictures.Length > 0
                ? rankClearPictures[Math.Min(rank, rankClearPictures.Length - 1)] : 3 + 2 * rank;
            return Math.Max(0, Math.Min(count - 1, picture - 1));
        }
        public double SoulsFor(double inspiration) => Math.Floor(soulsFactor * Math.Sqrt(inspiration));
        public double SoulMultiplier(double lifetime) => 1 + lifetime * soulPaintAndPowerPercent;
        public double SoulCost(int item, int level) => Cost(soulBaseCosts[item], soulCostGrowth, level);
        public double StartingPaint(int level) => level <= 0 ? 0 : starterPaint * Math.Pow(starterPaintGrowth, level - 1);
        public double DropUpgrade(int level) => Math.Pow(dropUpgradeGrowth, level);
        public double OfflineHours(int level) => offlineBaseHours + level * offlineHoursPerUpgrade;

        public bool IsBoss(int p) => bossInterval > 0 && (p + 1) % bossInterval == 0;

        public double SkillPowerScale(int p) => IsBoss(p) ? bossSkillPower : 1;
        public float SkillCooldown(int p, float seconds) => seconds * (IsBoss(p) ? bossSkillCooldownScale : 1);

        public double HpFor(int p)
        {
            double hp = p < easyPictures
                ? easyHp != null && easyHp.Length > 0 ? easyHp[Math.Min(p, easyHp.Length - 1)] : 2
                : firstHardHp * Math.Pow(hardGrowth, p - easyPictures);
            return Math.Max(1, hp * (IsBoss(p) ? bossHp : 1));
        }

        public double RewardScale(int p) => p >= easyPictures
            ? hardRewardScale * Math.Pow(rewardGrowth / hardGrowth, p - easyPictures)
            : p == 0 ? 1 : secondPictureRewardScale;

        public static int MilestoneMultiplier(int level) => level >= 100 ? 3 : 2;

        public static double Power(double basis, double growth, int level)
        {
            double power = basis * Math.Pow(growth, level);
            foreach (int milestone in Milestones)
                if (level >= milestone) power *= MilestoneMultiplier(milestone);
            return power;
        }

        public static double Cost(double basis, double growth, int level) => Math.Ceiling(basis * Math.Pow(growth, level));

        public TileKind[] Layout(int p, int count)
        {
            var result = new TileKind[count];
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            var random = new Random(unchecked(3917 + 7919 * p));
            int gold = p + 1 >= goldStart ? random.Next(Math.Max(0, goldMin), Math.Max(goldMin, goldMax) + 1) : 0;
            gold = Math.Min(count, gold);
            int hard = p + 1 >= hardStart
                ? Math.Min((int)(count * hardCap), hardCount + hardCountGrowth * (p + 2 - hardStart))
                : 0;
            hard = Math.Max(0, Math.Min(count - gold, hard));
            for (int i = 0; i < gold + hard; i++)
            {
                int j = random.Next(i, count);
                int index = order[j];
                order[j] = order[i];
                result[index] = i < gold ? TileKind.Gold : TileKind.Hard;
            }
            return result;
        }
    }

    public enum TileKind { Normal, Hard, Gold }
}
