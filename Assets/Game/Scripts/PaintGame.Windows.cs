using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        [Serializable] public class WindowFrame
        {
            public GameObject root;
            public Button close;
        }

        [Serializable] public class GoalRow
        {
            public Text label, reward;
            public Image fill;
            public Button claim;
        }

        public static readonly string[] WindowNames = { "rank", "mission", "workshop", "shop", "gallery", "settings", "field" };
        public static readonly string[] RankTiers = { "스케치", "수채화", "유화", "명화", "거장" };
        static readonly int[] TierStart = { 0, 3, 8, 13, 18 };
        public static readonly string[] GoalNames =
            { "칸 칠하기", "그림 완성", "스킬 사용", "도구 구매", "붓으로 칠하기", "황금 칸 칠하기", "보스 클리어", "랭크업" };
        public static readonly string[] ResearchNames = { "물감 획득", "스킬 쿨타임", "마르는 속도", "치명타 확률", "치명타 배율" };
        public const int BaseResearchCount = 3;
        const int CritChanceResearch = 3, CritMultiplierResearch = 4;

        [Header("창 UI")]
        public WindowFrame[] windows = Array.Empty<WindowFrame>();
        public Button[] windowLinks, rankTabs, missionTabs, researchButtons;
        public int[] windowDestinations;
        public GameObject[] missionPages;
        public PictureRow[] fieldRows, galleryRows;
        public GoalRow[] missions, achievements, starGoals;
        public Button boosterButton, eraseButton;
        public Button galleryPreviewClose;
        public RawImage galleryPreview;
        public Text galleryPreviewTitle;
        public Sprite[] rankEmblems;
        public Image hudRankEmblem, currentRankEmblem, nextRankEmblem;
        Sprite defaultHudRankEmblem;
        public Text rankBadge, currentRankBadge, nextRankBadge, rankTierStatus, soulHud, boosterLabel, dpsText, offlineRateLabel, offlineTimeLabel, starSummary;
        public Text[] researchLabels;
        public Image offlineFill, starFill;
        public GameObject missionDot, galleryEmpty;
        public GameObject navMissionDot;
        public Text listTitle;
        public Button listUp, listDown;
        public Button[] listFilters, lockedSlots;
        public ScrollRect[] listScrolls;
        public const int ToolRowStride = 140;
        static readonly Color SelectedGold = new Color(1f, .784f, .239f);
        static readonly Color ListBlue = new Color(.133f, .212f, .353f);
        static readonly Color LockedGray = new Color(.32f, .34f, .40f);
        static readonly string[] ListTitles = { "도구", "그림", "붓·연구" };
        int activeListTab;
        bool unlockedOnly;

        [Header("연구 · 부스터 · 미션")]
        public float boosterDuration = 60, boosterCooldown = 300, boosterMultiplier = 2;
        public double[] researchCost = { 100, 150, 200 };
        public double researchGrowth = 1.8;
        public float[] researchBonus = { .1f, .12f, .15f };
        public double critChanceResearchCost = 250, critMultiplierResearchCost = 300;
        public int[] missionTargets = { 100, 2, 5, 5, 40, 4, 1, 1 };
        public double missionPaintReward = 60, missionInspirationReward = 30;
        public int[] achievementMultipliers = { 1, 5, 20 };
        public int[] starTargets = { 20, 40, 60, 80, 100 };
        public double starInspirationReward = 100, starSoulReward = 1;

        readonly int[] researchLevels = new int[ResearchNames.Length];
        readonly int[] missionProgress = new int[GoalNames.Length];
        readonly int[] lifetimeGoals = new int[GoalNames.Length];
        readonly int[] achievementTiers = new int[GoalNames.Length];
        int claimedStarGoals, earnedStars, completedMissions, activeWindow = -1;
        long boosterStarted;
        double offlineSeconds;
        static long UtcSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        float BoosterAge => boosterStarted <= 0 ? float.PositiveInfinity : Mathf.Max(0, UtcSeconds - boosterStarted);
        bool WindowOpen => activeWindow >= 0 || inspectedTool >= 0 || (confirmPanel && confirmPanel.activeSelf);
        string BrushWidthLabel => BrushWidth == 2 ? "3×3" : BrushWidth == 1 ? $"십자 · Lv.{brushSquareLevel}에 3×3" : $"1칸 · Lv.{brushCrossLevel}에 십자";
        double OfflineMaxSeconds => balance.OfflineHours(soulLevels[2]) * 3600;
        double DropDps => DropPower() * dropSpeed / cellSize * .35;
        double OfflineRate => DropDps * .5 * PaintMultiplier;
        double ResearchPaintMultiplier => 1 + researchLevels[0] * researchBonus[0];
        float CritChance => CritChanceAt(researchLevels[CritChanceResearch]);
        double CritMultiplier => CritMultiplierAt(researchLevels[CritMultiplierResearch]);
        static float CritChanceAt(int level) => Mathf.Min(100, 5 + level) * .01f;
        static double CritMultiplierAt(int level) => 5 + .5 * level;

        void WireWindows()
        {
            if (toolInfo != null && toolInfo.root)
            {
                toolInfo.close.onClick.AddListener(DebugCloseWindow);
                toolInfo.root.SetActive(false);
            }
            if (windows.Length == 0) return;
            if (hudRankEmblem) defaultHudRankEmblem = hudRankEmblem.sprite;
            foreach (var frame in windows)
            {
                frame.close.onClick.AddListener(DebugCloseWindow);
                frame.root.SetActive(false);
            }
            for (int i = 0; i < windowLinks.Length; i++)
            {
                int destination = windowDestinations[i];
                windowLinks[i].onClick.AddListener(() => OpenWindow(destination));
            }
            for (int i = 0; i < rankTabs.Length; i++)
            {
                int index = i;
                rankTabs[i].onClick.AddListener(() => SetRankTier(index));
            }
            for (int i = 0; i < missionTabs.Length; i++)
            {
                int index = i;
                missionTabs[i].onClick.AddListener(() => SetMissionPage(index));
            }
            SetMissionPage(0);
            for (int i = 0; i < researchButtons.Length; i++)
            {
                int index = i;
                researchButtons[i].onClick.AddListener(() => BuyResearch(index));
            }
            WireGoals(missions, i => ClaimGoal(i, false));
            WireGoals(achievements, i => ClaimGoal(i, true));
            WireGoals(starGoals, ClaimStars);
            for (int i = 0; i < fieldRows.Length; i++)
            {
                int index = i;
                fieldRows[i].preview.texture = pictureRows[i].preview.texture;
                galleryRows[i].preview.texture = pictureRows[i].preview.texture;
                if (galleryRows[i].button && galleryPreview)
                    galleryRows[i].button.onClick.AddListener(() => ShowGalleryPreview(index));
                fieldRows[i].button.onClick.AddListener(() =>
                {
                    if (!CanSelect(index)) return;
                    SelectPicture(index);
                    DebugCloseWindow();
                });
            }
            boosterButton.onClick.AddListener(() =>
            {
                if (BoosterAge < Mathf.Max(boosterDuration, boosterCooldown)) return;
                boosterStarted = UtcSeconds;
                SaveProgress();
                RefreshWindows();
            });
            eraseButton.onClick.AddListener(() => OpenConfirm("저장 데이터 지우기", "모든 진행과 구매 기록을 초기화할까요?", EraseProgress));
            if (galleryPreviewClose) galleryPreviewClose.onClick.AddListener(CloseGalleryPreview);
        }

        void ShowGalleryPreview(int index)
        {
            if (bestStars[index] == 0) return;
            galleryPreview.texture = galleryRows[index].preview.texture;
            galleryPreviewTitle.text = pictures[index].title + "  " + new string('★', bestStars[index]);
            galleryPreview.transform.parent.gameObject.SetActive(true);
        }

        void CloseGalleryPreview()
        {
            if (galleryPreview) galleryPreview.transform.parent.gameObject.SetActive(false);
        }

        void WireList()
        {
            if (!listTitle) return;
            listUp.onClick.AddListener(() => ScrollActiveList(1));
            listDown.onClick.AddListener(() => ScrollActiveList(-1));
            listFilters[0].onClick.AddListener(() => FilterTools(false));
            listFilters[1].onClick.AddListener(() => FilterTools(true));
            foreach (var slot in lockedSlots)
                slot.onClick.AddListener(() => Toast("랭크업 시 열림"));
            FilterTools(false);
        }

        void ScrollActiveList(int direction)
        {
            var list = listScrolls[activeListTab];
            float travel = list.content.rect.height - list.viewport.rect.height;
            if (travel <= 0) return;
            list.StopMovement();
            list.verticalNormalizedPosition = Mathf.Clamp01(list.verticalNormalizedPosition +
                direction * list.viewport.rect.height * .7f / travel);
        }

        void FilterTools(bool onlyUnlocked)
        {
            unlockedOnly = onlyUnlocked;
            for (int i = 0; i < listFilters.Length; i++)
                listFilters[i].targetGraphic.color = (i == 1) == unlockedOnly ? SelectedGold : ListBlue;
            LayoutVisibleTools();
            if (!listScrolls[0].isActiveAndEnabled) return;
            listScrolls[0].StopMovement();
            listScrolls[0].verticalNormalizedPosition = 1;
        }

        void LayoutVisibleTools()
        {
            if (!listTitle) return;
            int visible = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                var rect = (RectTransform)cards[i].transform;
                bool show = !unlockedOnly || best >= tools[i].unlockPicture;
                if (rect.gameObject.activeSelf != show) rect.gameObject.SetActive(show);
                if (show) rect.anchoredPosition = new Vector2(6, -6 - ToolRowStride * visible++);
            }
            var content = listScrolls[0].content;
            content.sizeDelta = new Vector2(content.sizeDelta.x, visible * ToolRowStride + 12);
        }

        static void WireGoals(GoalRow[] rows, Action<int> claim)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].claim.onClick.AddListener(() => claim(index));
            }
        }

        public void DebugOpenWindow(string name)
        {
            int index = Array.IndexOf(WindowNames, name.Trim().ToLowerInvariant());
            if (index < 0 || index >= windows.Length) throw new ArgumentException("열 수 없는 창: " + name);
            OpenWindow(index);
        }

        public void DebugCloseWindow()
        {
            if (confirmPanel && confirmPanel.activeSelf) CloseConfirm(false);
            CloseGalleryPreview();
            if (inspectedTool >= 0)
            {
                toolInfo.root.SetActive(false);
                inspectedTool = -1;
            }
            if (activeWindow >= 0) windows[activeWindow].root.SetActive(false);
            activeWindow = -1;
        }

        void OpenWindow(int index)
        {
            DebugCloseWindow();
            if (index < 0) return;
            EndStroke();
            activeWindow = index;
            windows[index].root.SetActive(true);
            if (index == 0) SetRankTier(Array.FindLastIndex(TierStart, start => start <= rank));
            RefreshWindows();
        }

        void UpdateWindowBack()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (confirmPanel && confirmPanel.activeSelf) CloseConfirm(false);
            else if (galleryPreview && galleryPreview.transform.parent.gameObject.activeInHierarchy) CloseGalleryPreview();
            else DebugCloseWindow();
        }

        void SetRankTier(int index)
        {
            for (int i = 0; i < rankTabs.Length; i++) rankTabs[i].interactable = i != index;
            int end = index + 1 == TierStart.Length ? RankNames.Length : TierStart[index + 1];
            rankTierStatus.text = string.Join("  ·  ", RankNames, TierStart[index], end - TierStart[index]) +
                $"\n물감 ×{balance.RankMultiplier(TierStart[index]):0.##} ~ ×{balance.RankMultiplier(end - 1):0.##}";
        }

        void SetMissionPage(int index)
        {
            for (int i = 0; i < missionPages.Length; i++)
            {
                missionPages[i].SetActive(i == index);
                missionTabs[i].interactable = i != index;
            }
        }

        double ResearchCost(int i)
        {
            double basis = i == CritChanceResearch ? critChanceResearchCost :
                i == CritMultiplierResearch ? critMultiplierResearchCost : researchCost[i];
            return PaintBalance.Cost(basis, researchGrowth, researchLevels[i]);
        }

        bool ResearchMaxed(int i) => i == CritChanceResearch && CritChance >= 1f;

        void BuyResearch(int i)
        {
            double cost = ResearchCost(i);
            if (ResearchMaxed(i) || inspiration < cost) return;
            inspiration -= cost;
            researchLevels[i]++;
            SaveProgress();
            RefreshUI();
        }

        void CountGoal(int i, int count = 1)
        {
            completedMissions &= ~(1 << i);
            missionProgress[i] = (int)Math.Min(int.MaxValue, (long)missionProgress[i] + count);
            lifetimeGoals[i] = (int)Math.Min(int.MaxValue, (long)lifetimeGoals[i] + count);
        }

        int GoalTarget(int i, bool achievement)
        {
            int tier = achievementTiers[i];
            int multiplier = achievement && achievementMultipliers.Length > 0
                ? achievementMultipliers[Math.Min(tier, achievementMultipliers.Length - 1)] : 1;
            return (int)Math.Min(int.MaxValue, (long)Mathf.Max(1, missionTargets[i]) * Mathf.Max(1, multiplier));
        }

        void ClaimGoal(int i, bool achievement)
        {
            int target = GoalTarget(i, achievement);
            if (achievement)
            {
                if (achievementTiers[i] >= achievementMultipliers.Length || lifetimeGoals[i] < target) return;
                achievementTiers[i]++;
                inspiration += missionInspirationReward * target;
            }
            else
            {
                if (missionProgress[i] < target) return;
                missionProgress[i] -= target;
                if (missionProgress[i] == 0) completedMissions |= 1 << i;
                if (i % 2 == 0) CreditPaint(missionPaintReward);
                else inspiration += missionInspirationReward;
            }
            SaveProgress();
            RefreshUI();
        }

        void ClaimStars(int i)
        {
            if ((claimedStarGoals & (1 << i)) != 0 || earnedStars < starTargets[i]) return;
            claimedStarGoals |= 1 << i;
            if (i % 2 == 0) inspiration += starInspirationReward * (i + 1);
            else
            {
                souls += starSoulReward * (i + 1);
                lifetimeSouls += starSoulReward * (i + 1);
            }
            SaveProgress();
            RefreshUI();
        }

        static bool ShowGoal(GoalRow row, string label, int progress, int target, string reward, bool claimed)
        {
            if (claimed) progress = target;
            row.label.text = $"{label}  {Math.Min(progress, target)}/{target}";
            row.reward.text = claimed ? "수령 완료" : reward;
            row.fill.fillAmount = (float)progress / Mathf.Max(1, target);
            row.claim.interactable = !claimed && progress >= target;
            row.claim.gameObject.SetActive(true);
            row.claim.GetComponentInChildren<Text>().text = claimed ? "완료" : "받기";
            row.claim.targetGraphic.color = row.claim.interactable ? new Color(.22f, .79f, .35f) : LockedGray;
            return row.claim.interactable;
        }

        void RefreshWindows()
        {
            RefreshToolInfo();
            RefreshCombatHud();
            if (windows.Length == 0) return;
            rankBadge.text = (listTitle ? "" : "★ ") + RankNames[rank];
            bool currentArt = SetRankEmblem(currentRankEmblem, rank);
            bool nextArt = SetRankEmblem(nextRankEmblem, rank + 1);
            if (hudRankEmblem)
            {
                var emblem = RankEmblem(rank);
                hudRankEmblem.sprite = emblem ? emblem : defaultHudRankEmblem;
            }
            currentRankBadge.text = $"현재\n{(currentArt ? "" : "★ ")}{RankNames[rank]}\n물감 ×{balance.RankMultiplier(rank):0.##}";
            nextRankBadge.text = rank + 1 < RankNames.Length
                ? $"다음\n{(nextArt ? "" : "★ ")}{RankNames[rank + 1]}\n물감 ×{balance.RankMultiplier(rank + 1):0.##}" : "최고 랭크";
            soulHud.text = "예술혼 " + Fmt(souls);
            dpsText.text = fieldPaintRateText ? fieldPaintRateText.text :
                "초당 물감 " + Fmt(DropDps + BrushPow * brushTilesPerSecond);
            float age = BoosterAge;
            boosterLabel.text = age < boosterDuration ? $"×{boosterMultiplier:0.##}\n{Clock(boosterDuration - age)}" :
                age < boosterCooldown ? $"충전\n{Clock(boosterCooldown - age)}" : "부스터";
            boosterButton.interactable = age >= Mathf.Max(boosterDuration, boosterCooldown);

            bool ready = false;
            for (int i = 0; i < missions.Length; i++)
            {
                ready |= ShowGoal(missions[i], GoalNames[i], missionProgress[i], GoalTarget(i, false),
                    i % 2 == 0 ? "물감 +" + Fmt(missionPaintReward) : "영감 +" + Fmt(missionInspirationReward),
                    (completedMissions & (1 << i)) != 0);
                bool done = achievementTiers[i] >= achievementMultipliers.Length;
                int target = GoalTarget(i, true);
                ready |= ShowGoal(achievements[i], $"{GoalNames[i]} · {Math.Min(achievementTiers[i] + 1, achievementMultipliers.Length)}단계",
                    lifetimeGoals[i], target, "영감 +" + Fmt(missionInspirationReward * target), done);
            }
            int total = earnedStars;
            starSummary.text = $"누적 별 {total}  ·  {string.Join(" / ", starTargets)}";
            starFill.fillAmount = starTargets.Length == 0 ? 0 : (float)total / Mathf.Max(1, starTargets[starTargets.Length - 1]);
            for (int i = 0; i < starGoals.Length; i++)
                ready |= ShowGoal(starGoals[i], "별 보상", total, starTargets[i],
                    i % 2 == 0 ? "영감 +" + Fmt(starInspirationReward * (i + 1)) : "예술혼 +" + Fmt(starSoulReward * (i + 1)),
                    (claimedStarGoals & (1 << i)) != 0);
            missionDot.SetActive(ready);
            if (navMissionDot) navMissionDot.SetActive(ready);

            for (int i = 0; i < researchButtons.Length; i++)
            {
                double cost = ResearchCost(i);
                int level = researchLevels[i];
                bool maxed = ResearchMaxed(i);
                string effect;
                if (i == CritChanceResearch)
                    effect = maxed ? $"{CritChance:P0}" : $"{CritChance:P0} → {CritChanceAt(level + 1):P0}";
                else if (i == CritMultiplierResearch)
                    effect = $"×{CritMultiplier:0.#} → ×{CritMultiplierAt(level + 1):0.#}";
                else
                {
                    double factor = 1 + level * researchBonus[i];
                    effect = i == 0 ? $"+{factor - 1:P0}" : $"−{1 - 1 / factor:P0}";
                }
                string price = maxed ? "최대" : "영감 " + Fmt(cost);
                researchLabels[i].text = $"{ResearchNames[i]} · Lv.{level} · {effect} · {price}";
                researchButtons[i].interactable = !maxed && inspiration >= cost;
            }

            if (activeWindow == 2)
            {
                offlineRateLabel.text = $"초당 물감 {OfflineRate:0.##}";
                offlineTimeLabel.text = $"{(int)(offlineSeconds / 60)}m {(int)(offlineSeconds % 60):00}s / {OfflineMaxSeconds / 3600:0.#}h";
                offlineFill.fillAmount = (float)(offlineSeconds / Math.Max(1, OfflineMaxSeconds));
                offlineText.text = "쌓인 물감 " + Fmt(offlinePaint);
                offlineClaim.interactable = offlinePaint > 0 || offlineSeconds > 0;
            }
            if (activeWindow == 6) RefreshFieldRows(fieldRows);
            if (activeWindow == 4)
            {
                int visible = 0;
                for (int i = 0; i < galleryRows.Length; i++)
                {
                    var row = galleryRows[i];
                    var rect = row.preview.transform.parent.GetComponent<RectTransform>();
                    rect.gameObject.SetActive(bestStars[i] > 0);
                    if (bestStars[i] == 0) continue;
                    rect.anchoredPosition = new Vector2(8, -8 - 102 * visible++);
                    row.state.text = new string('★', bestStars[i]);
                }
                galleryEmpty.SetActive(visible == 0);
                var content = (RectTransform)galleryRows[0].preview.transform.parent.parent;
                content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(1234, visible * 102 + 8));
            }
        }

        void EraseProgress()
        {
            DebugCloseWindow();
            ResetTutorial();
            Array.Clear(bestStars, 0, bestStars.Length);
            Array.Clear(soulLevels, 0, soulLevels.Length);
            Array.Clear(researchLevels, 0, researchLevels.Length);
            Array.Clear(missionProgress, 0, missionProgress.Length);
            Array.Clear(lifetimeGoals, 0, lifetimeGoals.Length);
            Array.Clear(achievementTiers, 0, achievementTiers.Length);
            claimedStarGoals = earnedStars = completedMissions = rank = bulkMode = 0;
            earned = souls = lifetimeSouls = 0;
            boosterStarted = 0;
            sound = true;
            speed = 1;
            soundLabel.text = "소리 켬";
            speedLabel.text = "속도 ×1";
            PlayerPrefs.DeleteKey(SaveKey);
            ResetRun();
        }

        Sprite RankEmblem(int level)
        {
            if (level >= RankNames.Length || rankEmblems == null) return null;
            int tier = Array.FindLastIndex(TierStart, first => first <= level);
            return tier < rankEmblems.Length ? rankEmblems[tier] : null;
        }

        bool SetRankEmblem(Image image, int level)
        {
            if (!image) return false;
            var emblem = RankEmblem(level);
            image.sprite = emblem;
            image.enabled = emblem;
            return emblem;
        }
    }
}
