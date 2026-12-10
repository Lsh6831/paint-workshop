using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        [Header("도구 정보 · 전투 HUD")]
        public WindowFrame toolInfo = new WindowFrame();
        public Image toolInfoIcon;
        public Text toolInfoTitle, toolInfoDescription, toolInfoStats, toolInfoMilestones;
        public Text fieldPaintRateText, boosterPillText, researchPillText;
        int inspectedTool = -1;
        double paintSinceSample, fieldPaintRate;
        float paintSampleAt;

        static string MilestoneReward(int level)
        {
            switch (level)
            {
                case PaintBalance.SplitLevel: return "동시 2발";
                case PaintBalance.PowerLevel: return "위력 ×10";
                case PaintBalance.GlobalPowerLevel: return "모든 도구 위력 ×2";
                default: return "";
            }
        }

        static string PowerLabel(double power) => power < 1000 ? power.ToString("0.##") : Fmt(power);

        void RefreshToolStats(ToolCardView card, int i)
        {
            int level = lvl[i];
            int next = Array.Find(PaintBalance.Milestones, lv => lv > level);
            string stock = $"보유 {own[i]}";
            if (own[i] > DropCap) stock += $" · ×{MergedPower(i):0.##} 합쳐짐";
            string goal = next > 0 ? $"Lv{next}: {MilestoneReward(next)}까지 {next - level}" : "마일스톤 완료";
            card.statsText.text = $"위력 {PowerLabel(Power(i))} → {PowerLabel(Power(i, 1))}\n{stock}\n{goal}";

            int bandStart = level / 10 * 10;
            int bandEnd = bandStart + 10;
            foreach (int milestone in PaintBalance.Milestones)
            {
                if (milestone <= level) bandStart = Math.Max(bandStart, milestone);
                else bandEnd = Math.Min(bandEnd, milestone);
            }
            if (card.buyLevel) card.buyLevel.text = $"Lv {level}/{bandEnd}";
            if (card.levelFill) card.levelFill.fillAmount = (float)(level - bandStart) / (bandEnd - bandStart);
        }

        void OpenToolInfo(int index)
        {
            if (toolInfo == null || !toolInfo.root) return;
            DebugCloseWindow();
            EndStroke();
            inspectedTool = index;
            toolInfo.root.transform.SetAsLastSibling();
            toolInfo.root.SetActive(true);
            RefreshToolInfo();
        }

        void RefreshToolInfo()
        {
            if (inspectedTool < 0) return;
            int i = inspectedTool;
            var tool = tools[i];
            toolInfoIcon.sprite = tool.sprite;
            toolInfoTitle.text = tool.displayName;
            toolInfoDescription.text = tool.description;
            toolInfoStats.text = $"Lv {lvl[i]}  ·  위력 {PowerLabel(Power(i))}  ·  보유 {own[i]}";
            toolInfoMilestones.text = string.Join("\n", Array.ConvertAll(PaintBalance.Milestones,
                level => $"{(lvl[i] >= level ? "✓" : "○")}  Lv {level}   {MilestoneReward(level)}"));
        }

        void RecordFieldPaint(double amount) => paintSinceSample += amount;

        void ResetFieldPaintRate()
        {
            paintSinceSample = fieldPaintRate = 0;
            paintSampleAt = Time.unscaledTime;
        }

        void RefreshCombatHud()
        {
            float now = Time.unscaledTime;
            float elapsedSample = now - paintSampleAt;
            if (elapsedSample >= 1f)
            {
                double rate = paintSinceSample / elapsedSample;
                double weight = 1 - Math.Exp(-elapsedSample / 2);
                fieldPaintRate = fieldPaintRate * (1 - weight) + rate * weight;
                paintSinceSample = 0;
                paintSampleAt = now;
            }
            if (fieldPaintRateText) fieldPaintRateText.text = "초당 물감 " + Fmt(fieldPaintRate);
            if (boosterPillText)
            {
                float remaining = boosterDuration - BoosterAge;
                boosterPillText.transform.parent.gameObject.SetActive(remaining > 0);
                if (remaining > 0) boosterPillText.text = $"부스터 ×{boosterMultiplier:0.##}  {Clock(Mathf.Ceil(remaining))}";
            }
            if (researchPillText)
            {
                double bonus = ResearchPaintMultiplier - 1;
                researchPillText.transform.parent.gameObject.SetActive(bonus > 0);
                if (bonus > 0) researchPillText.text = $"연구 보너스 +{bonus:P0}";
            }
        }
    }
}
