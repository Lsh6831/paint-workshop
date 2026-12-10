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
            public int[] own, lvl;
            public bool sound;
            public long savedAt;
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
            inspiration = data.inspiration; souls = data.souls; lifetimeSouls = data.lifetimeSouls;
            if (data.runStars != null) Array.Copy(data.runStars, runStars, Math.Min(data.runStars.Length, runStars.Length));
            var savedBest = data.bestStars ?? data.runStars;
            if (savedBest != null) Array.Copy(savedBest, bestStars, Math.Min(savedBest.Length, bestStars.Length));
            if (data.soulLevels != null) Array.Copy(data.soulLevels, soulLevels, Math.Min(data.soulLevels.Length, soulLevels.Length));
            if (data.own != null) Array.Copy(data.own, own, Math.Min(data.own.Length, own.Length));
            if (data.lvl != null) Array.Copy(data.lvl, lvl, Math.Min(data.lvl.Length, lvl.Length));

            offlinePaint = data.offlinePaint;
            AwardOffline(data.savedAt);
        }

        void AwardOffline(long savedAt)
        {
            double away = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - savedAt;
            if (away < OfflineMinimumSeconds) return;
            double power = 0;
            for (int i = 0; i < tools.Length; i++) power += own[i] * Power(i);
            double dps = power * dropSpeed / cellSize * .35;
            offlinePaint += Math.Floor(dps * Math.Min(away, balance.OfflineHours(soulLevels[2]) * 3600) * .5 * PaintMultiplier);
        }

        void ShowOffline()
        {
            if (!offlinePanel) return;
            offlinePanel.SetActive(offlinePaint > 0);
            if (offlineText) offlineText.text = "자리 비운 사이 칠한 물감 +" + Fmt(offlinePaint);
        }

        void ClaimOffline()
        {
            if (offlinePaint <= 0) return;
            double pay = offlinePaint;
            offlinePaint = 0;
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
                own = own, lvl = lvl, sound = sound,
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
