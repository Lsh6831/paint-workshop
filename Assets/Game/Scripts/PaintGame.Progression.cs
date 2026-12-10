
using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        [Serializable]
        public class PictureRow
        {
            public RawImage preview;
            public Button button;
            public Text name, state;
        }

        [Header("그림 · 랭크 · 환생 UI")]
        public GameObject[] tabRoots;
        public Button[] tabButtons;
        public PictureRow[] pictureRows;
        public Text inspirationText, rankStatus, prestigeStatus, soulStatus;
        public Button repaintButton, nextPictureButton, prestigeButton;
        public Text nextPictureLabel;
        public Button[] soulButtons;
        public Text[] soulLabels;
        public GameObject confirmPanel;
        public Text confirmTitle, confirmBody;
        public Button confirmYes, confirmNo;

        static readonly string[] RankNames =
        {
            "스케치 1", "스케치 2", "스케치 3", "수채화 1", "수채화 2", "수채화 3", "수채화 4", "수채화 5",
            "유화 1", "유화 2", "유화 3", "유화 4", "유화 5", "명화 1", "명화 2", "명화 3", "명화 4", "명화 5", "거장"
        };
        static readonly string[] SoulNames = { "시작 물감", "물방울 위력", "오프라인 시간" };
        int rank;
        int[] runStars, bestStars;
        readonly int[] soulLevels = new int[3];
        double inspiration, souls, lifetimeSouls;
        Action confirmAction;

        double PaintMultiplier => balance.RankMultiplier(rank) * SoulMultiplier * ResearchPaintMultiplier;
        double ActivePaintMultiplier => PaintMultiplier * (BoosterAge < boosterDuration ? boosterMultiplier : 1);
        double SoulMultiplier => balance.SoulMultiplier(lifetimeSouls);
        double PendingSouls => balance.SoulsFor(inspiration);
        int RequiredPicture => balance.RankPicture(rank, pictures.Length);
        bool CanRank => rank < RankNames.Length - 1 && runStars[RequiredPicture] > 0;
        bool PrestigeOpen => rank >= balance.prestigeRank;

        void CreditPaint(double paint)
        {
            money += paint;
            earned += paint;
            inspiration += paint * balance.inspirationRate;
        }

        void WireProgression()
        {
            if (tabButtons != null)
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    int index = i;
                    var colors = tabButtons[i].colors;
                    colors.disabledColor = new Color(1f, .86f, .6f);
                    tabButtons[i].colors = colors;
                    tabButtons[i].onClick.AddListener(() => SelectTab(index));
                }
            if (pictureRows != null)
                for (int i = 0; i < Math.Min(pictureRows.Length, pictures.Length); i++)
                {
                    int index = i;
                    var row = pictureRows[i];
                    row.name.text = $"{i + 1} · {pictures[i].title}";
                    row.button.onClick.AddListener(() => SelectPicture(index));
                    row.preview.texture = MakePreview(pictures[i]);
                }
            if (repaintButton) repaintButton.onClick.AddListener(LoadPicture);
            if (nextPictureButton) nextPictureButton.onClick.AddListener(() => SelectPicture(pic + 1));
            if (rankUpButton) rankUpButton.onClick.AddListener(DebugRankUp);
            if (prestigeButton) prestigeButton.onClick.AddListener(DebugPrestige);
            if (soulButtons != null)
                for (int i = 0; i < soulButtons.Length; i++)
                {
                    int index = i;
                    soulButtons[i].onClick.AddListener(() => BuySoulUpgrade(index));
                }
            if (confirmYes) confirmYes.onClick.AddListener(() => CloseConfirm(true));
            if (confirmNo) confirmNo.onClick.AddListener(() => CloseConfirm(false));
            if (confirmPanel) confirmPanel.SetActive(false);
            DebugTab(0);
            WireList();
        }

        Texture2D MakePreview(PictureData picture)
        {
            var preview = new Texture2D(cols, rows) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                    preview.SetPixel(col, rows - 1 - row, picture.ColorAt(col, row));
            preview.Apply(false, true);
            return preview;
        }

        void OnDestroy()
        {
            ReleaseTutorialArrow();
            if (pictureRows == null) return;
            foreach (var row in pictureRows)
                if (row?.preview && row.preview.texture) Destroy(row.preview.texture);
        }

        public void DebugTab(int index)
        {
            if (windows.Length > 0 && index == 2) DebugOpenWindow("rank");
            else SelectTab(index == 3 ? 2 : index);
        }

        void SelectTab(int index)
        {
            if (tabRoots == null || index < 0 || index >= tabRoots.Length) return;
            for (int i = 0; i < tabRoots.Length; i++)
            {
                if (i != index) tabRoots[i].SetActive(false);
                tabButtons[i].interactable = i != index;
                if (listTitle) tabButtons[i].targetGraphic.color = i == index ? SelectedGold : ListBlue;
            }
            tabRoots[index].SetActive(true);
            if (listTitle)
            {
                activeListTab = index;
                listTitle.text = "▶ " + ListTitles[index];
                foreach (var filter in listFilters) filter.gameObject.SetActive(index == 0);
            }
            RefreshPictureRows();
        }

        public void DebugUnlock(int picture)
        {
            if (picture >= 1) SelectPicture(picture - 1);
        }

        bool CanSelect(int index)
        {
            if (index < 0 || index >= pictures.Length || index == pic) return false;
            if (index <= best) return true;
            return index == best + 1 && (!balance.IsBoss(best) || runStars[best] > 0)
                && money >= balance.PictureCost(index);
        }

        void SelectPicture(int index)
        {
            if (!CanSelect(index)) return;
            if (index > best)
            {
                money -= balance.PictureCost(index);
                best = index;
            }
            pic = index;
            LoadPicture();
            SaveProgress();
            RefreshUI();
        }

        string UnlockLabel(int index)
        {
            if (index <= best) return "열기";
            if (index == best + 1 && balance.IsBoss(best) && runStars[best] == 0) return "보스 클리어 필요";
            return "잠김 · " + Fmt(balance.PictureCost(index));
        }

        public void DebugRankUp()
        {
            if (!CanRank) return;
            OpenConfirm("랭크업", $"{RankNames[rank]} → {RankNames[rank + 1]}\n물감 획득 ×{balance.RankMultiplier(rank):0.##} → ×{balance.RankMultiplier(rank + 1):0.##}\n\n물감, 도구, 붓, 그림 해금·이번 회차 별, 영감 초기화",
                () =>
                {
                    rank++;
                    if (tutorialStep == 4) AdvanceTutorial(TutorialDone, false);
                    CountGoal(7);
                    ResetRun();
                });
        }

        public void DebugPrestige()
        {
            if (!PrestigeOpen || PendingSouls < 1) return;
            double gain = PendingSouls;
            OpenConfirm("환생", $"영감 {Fmt(inspiration)} → 예술혼 +{Fmt(gain)}\n\n물감, 도구, 붓, 그림 해금·이번 회차 별, 영감 초기화\n랭크 → {RankNames[0]}",
                () => { souls += gain; lifetimeSouls += gain; rank = 0; ResetRun(); });
        }

        void OpenConfirm(string title, string body, Action action)
        {
            if (!confirmPanel || (offlinePanel && offlinePanel.activeSelf)) return;
            confirmAction = action;
            confirmTitle.text = title;
            confirmBody.text = body;
            EndStroke();
            confirmPanel.transform.SetAsLastSibling();
            confirmPanel.SetActive(true);
        }

        void CloseConfirm(bool accepted)
        {
            var action = confirmAction;
            confirmAction = null;
            confirmPanel.SetActive(false);
            if (accepted) action?.Invoke();
        }

        void ResetRun()
        {
            money = balance.StartingPaint(soulLevels[0]);
            inspiration = offlinePaint = offlineSeconds = 0;
            brush = pic = best = 0;
            Array.Clear(runStars, 0, runStars.Length);
            Array.Clear(own, 0, own.Length);
            own[0] = 1;
            Array.Clear(lvl, 0, lvl.Length);
            Array.Clear(cd, 0, cd.Length);
            clock = stopTimer = lastStop = shake = 0;
            foreach (var part in parts) part.sr.gameObject.SetActive(false);
            ResetFieldPaintRate();
            if (toastText) toastText.gameObject.SetActive(false);
            LoadPicture();
            SyncDrops();
            ShowOffline();
            DebugTab(0);
            SaveProgress();
            Play(splashClip, 1f, .8f);
            RefreshUI();
        }

        void BuySoulUpgrade(int index)
        {
            double cost = balance.SoulCost(index, soulLevels[index]);
            if (souls < cost) return;
            souls -= cost;
            soulLevels[index]++;
            SaveProgress();
            RefreshUI();
        }

        void RefreshPictureRows()
        {
            if (pictureRows != null && tabRoots != null && tabRoots.Length > 1 && tabRoots[1].activeSelf)
                RefreshFieldRows(pictureRows);
        }

        void RefreshFieldRows(PictureRow[] rows)
        {
            for (int i = 0; i < Math.Min(rows.Length, pictures.Length); i++)
            {
                var row = rows[i];
                row.state.text = $"★ {bestStars[i]}   ·   " + (i == pic ? "칠하는 중" : UnlockLabel(i));
                row.button.interactable = CanSelect(i);
            }
        }

        void RefreshProgression()
        {
            if (inspirationText) inspirationText.text = "영감 " + Fmt(inspiration);
            RefreshPictureRows();
            if (nextPictureButton && finishTimer > 0 && !celebrating)
            {
                bool hasNext = pic + 1 < pictures.Length;
                nextPictureButton.gameObject.SetActive(hasNext);
                if (hasNext)
                {
                    nextPictureButton.interactable = CanSelect(pic + 1);
                    nextPictureLabel.text = "다음 그림 열기" + (pic < best ? "" : " · " + Fmt(balance.PictureCost(pic + 1)));
                }
            }
            if (!rankStatus) return;
            rankStatus.text = $"{RankNames[rank]}   ·   물감 ×{balance.RankMultiplier(rank):0.##}\n" +
                (rank == RankNames.Length - 1 ? "최고 랭크" : $"다음 {RankNames[rank + 1]} · 물감 ×{balance.RankMultiplier(rank + 1):0.##}\n이번 회차 그림 {RequiredPicture + 1} ★ 1개");
            if (windows.Length > 0)
                rankStatus.text = rank + 1 < RankNames.Length ? $"승급 조건 · 이번 회차 그림 {RequiredPicture + 1} ★ 1개" : "";
            rankUpButton.interactable = CanRank;
            rankUpLabel.text = rank < RankNames.Length - 1 ? "랭크업 → " + RankNames[rank + 1] : "랭크업";
            prestigeStatus.text = PrestigeOpen ? $"영감 {Fmt(inspiration)} → 예술혼 +{Fmt(PendingSouls)}" :
                $"{RankNames[Mathf.Clamp(balance.prestigeRank, 0, RankNames.Length - 1)]}에서 환생 가능";
            prestigeButton.interactable = PrestigeOpen && PendingSouls >= 1;
            soulStatus.text = $"예술혼 {Fmt(souls)}   ·   누적 {Fmt(lifetimeSouls)}   ·   보너스 ×{SoulMultiplier:0.##}";
            for (int i = 0; i < soulButtons.Length; i++)
            {
                int level = soulLevels[i];
                double cost = balance.SoulCost(i, level);
                string effect;
                if (i == 0) effect = $"{Fmt(balance.StartingPaint(level))} → {Fmt(balance.StartingPaint(level + 1))}";
                else if (i == 1) effect = $"×{balance.DropUpgrade(level):0.##} → ×{balance.DropUpgrade(level + 1):0.##}";
                else effect = $"{balance.OfflineHours(level):0.#} → {balance.OfflineHours(level + 1):0.#}시간";
                soulButtons[i].interactable = souls >= cost;
                soulLabels[i].text = $"{SoulNames[i]}  {effect}  ·  예술혼 {Fmt(cost)}";
            }
        }
    }
}
