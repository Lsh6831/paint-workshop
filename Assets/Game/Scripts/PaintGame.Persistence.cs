using System;
using UnityEngine;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        const string SaveKey = "PaintWorkshop.Progress.v2";
        const float AutosaveSeconds = 10;
        const double OfflineMinimumSeconds = 60;
        double offlinePaint;
        float autosaveAt, toastUntil;
        bool readyToSave;

        [Serializable]
        class Progress
        {
            public double money, earned, offlinePaint, inspiration, souls, lifetimeSouls;
            public int pic, best, brush, rank;
            public int tutorialStep, tutorialBrushTiles;
            public bool tutorialPictureComplete, tutorialBombUsed;
            public int[] own, lvl;
            public bool sound;
            public long savedAt, boosterStarted;
            public double offlineSeconds;
            public float speed = 1;
            public int[] researchLevels, missionProgress, lifetimeGoals, achievementTiers;
            public int claimedStarGoals, earnedStars, completedMissions;
            public int[] runStars, bestStars, soulLevels;
        }

        void Restore()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            Progress data;
            try { data = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(SaveKey)); }
            catch (ArgumentException) { return; }
            if (data == null || data.savedAt <= 0) return;

            money = data.money; earned = data.earned;
            best = Mathf.Clamp(data.best, 0, pictures.Length - 1);
            pic = Mathf.Clamp(data.pic, 0, best);
            brush = data.brush; sound = data.sound;
            rank = Mathf.Clamp(data.rank, 0, RankNames.Length - 1);
            tutorialStep = Mathf.Clamp(data.tutorialStep, 0, TutorialDone);
            tutorialBrushTiles = Mathf.Clamp(data.tutorialBrushTiles, 0, 6);
            tutorialPictureComplete = data.tutorialPictureComplete;
            tutorialBombUsed = data.tutorialBombUsed;
            inspiration = data.inspiration; souls = data.souls; lifetimeSouls = data.lifetimeSouls;
            if (data.runStars != null) Array.Copy(data.runStars, runStars, Math.Min(data.runStars.Length, runStars.Length));
            var savedBest = data.bestStars ?? data.runStars;
            if (savedBest != null) Array.Copy(savedBest, bestStars, Math.Min(savedBest.Length, bestStars.Length));
            if (data.soulLevels != null) Array.Copy(data.soulLevels, soulLevels, Math.Min(data.soulLevels.Length, soulLevels.Length));
            if (data.own != null) Array.Copy(data.own, own, Math.Min(data.own.Length, own.Length));
            if (data.lvl != null) Array.Copy(data.lvl, lvl, Math.Min(data.lvl.Length, lvl.Length));

            RestoreCounters(data.researchLevels, researchLevels);
            RestoreCounters(data.missionProgress, missionProgress);
            RestoreCounters(data.lifetimeGoals, lifetimeGoals);
            RestoreCounters(data.achievementTiers, achievementTiers);
            claimedStarGoals = data.claimedStarGoals;
            completedMissions = data.completedMissions;
            earnedStars = data.earnedStars;
            if (earnedStars == 0) foreach (int count in bestStars) earnedStars += count;
            boosterStarted = data.boosterStarted;
            offlineSeconds = Math.Max(0, data.offlineSeconds);
            speed = data.speed > 1 ? data.speed : 1;
            speedLabel.text = "속도 ×" + speed;
            offlinePaint = data.offlinePaint;
            if (offlineSeconds == 0 && offlinePaint > 0 && OfflineRate > 0)
                offlineSeconds = Math.Min(OfflineMaxSeconds, offlinePaint / OfflineRate);
            AwardOffline(data.savedAt);
        }

        static void RestoreCounters(int[] saved, int[] current)
        {
            if (saved != null) Array.Copy(saved, current, Math.Min(saved.Length, current.Length));
        }

        void AwardOffline(long savedAt)
        {
            double away = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - savedAt;
            if (away < OfflineMinimumSeconds) return;
            double seconds = Math.Min(away, Math.Max(0, OfflineMaxSeconds - offlineSeconds));
            offlineSeconds += seconds;
            offlinePaint += Math.Floor(OfflineRate * seconds);
        }

        void ShowOffline()
        {
            if (!offlinePanel) return;
            offlinePanel.SetActive(windows.Length == 0 && offlinePaint > 0);
            if (offlineText && windows.Length == 0) offlineText.text = "자리 비운 사이 칠한 물감 +" + Fmt(offlinePaint);
        }

        void ClaimOffline()
        {
            if (offlinePaint <= 0 && offlineSeconds <= 0) return;
            double pay = offlinePaint;
            offlinePaint = offlineSeconds = 0;
            CreditPaint(pay);
            ShowOffline();
            Toast("오프라인 물감 +" + Fmt(pay));
            SaveProgress();
            RefreshUI();
        }

        void SaveProgress()
        {
            if (!readyToSave) return;
            var data = new Progress
            {
                money = money, earned = earned, offlinePaint = offlinePaint,
                inspiration = inspiration, souls = souls, lifetimeSouls = lifetimeSouls,
                pic = pic, best = best, brush = brush, rank = rank, runStars = runStars, bestStars = bestStars, soulLevels = soulLevels,
                own = own, lvl = lvl, sound = sound, speed = speed,
                offlineSeconds = offlineSeconds, boosterStarted = boosterStarted,
                researchLevels = researchLevels, missionProgress = missionProgress, lifetimeGoals = lifetimeGoals,
                achievementTiers = achievementTiers, claimedStarGoals = claimedStarGoals, earnedStars = earnedStars,
                completedMissions = completedMissions,
                tutorialStep = tutorialStep, tutorialBrushTiles = tutorialBrushTiles,
                tutorialPictureComplete = tutorialPictureComplete, tutorialBombUsed = tutorialBombUsed,
                savedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            autosaveAt = Time.unscaledTime + AutosaveSeconds;
        }

        long pausedAt;
        void OnApplicationPause(bool paused)
        {
            if (!readyToSave) return;
            if (paused)
            {
                SaveProgress();
                pausedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }
            else if (pausedAt > 0)
            {
                AwardOffline(pausedAt);
                pausedAt = 0;
                ShowOffline();
                SaveProgress();
            }
        }

        void OnApplicationQuit() => SaveProgress();

        void Toast(string message)
        {
            if (!toastText) return;
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + 2.6f;
        }
    }
}
