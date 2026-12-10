using System;
using System.Collections.Generic;
using UnityEngine;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        const string SaveKey = "PaintWorkshop.Progress.v1";
        const float AutosaveSeconds = 10;
        const double OfflineMinimumSeconds = 60, OfflineMaximumSeconds = 8 * 3600;
        readonly List<GalleryEntry> gallery = new List<GalleryEntry>();
        double offlinePaint;
        float autosaveAt, toastUntil;
        bool readyToSave;

        [Serializable]
        class GalleryEntry
        {
            public int picture, stars;
        }

        [Serializable]
        class Progress
        {
            public double money, earned, runEarned, offlinePaint;
            public int fame, pic, best, runDone, brush;
            public int[] own, lvl;
            public bool sound;
            public long savedAt;
            public List<GalleryEntry> gallery;
        }

        void Restore()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            Progress data;
            try { data = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(SaveKey)); }
            catch (ArgumentException) { return; }
            if (data == null || data.savedAt <= 0) return;

            money = data.money; earned = data.earned; runEarned = data.runEarned;
            fame = data.fame; pic = Math.Max(0, data.pic); best = Math.Max(pic, data.best);
            runDone = data.runDone; brush = data.brush; sound = data.sound;
            if (data.own != null) Array.Copy(data.own, own, Math.Min(data.own.Length, own.Length));
            if (data.lvl != null) Array.Copy(data.lvl, lvl, Math.Min(data.lvl.Length, lvl.Length));
            if (data.gallery != null) gallery.AddRange(data.gallery);
            foreach (var entry in gallery) AddThumb(pictures[entry.picture % pictures.Length], entry.stars);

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
            offlinePaint += Math.Floor(dps * Math.Min(away, OfflineMaximumSeconds) * .5);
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
            money += pay; earned += pay; runEarned += pay;
            ShowOffline();
            Toast("오프라인 물감 +" + Fmt(pay));
            SaveProgress();
            RefreshUI();
        }

        void SaveProgress()
        {
            if (!readyToSave) return;
            int next = finishTimer > 0 ? pic + 1 : pic;
            var data = new Progress
            {
                money = money, earned = earned, runEarned = runEarned, offlinePaint = offlinePaint,
                fame = fame, pic = next, best = Math.Max(best, next), runDone = runDone, brush = brush,
                own = own, lvl = lvl, sound = sound, gallery = gallery,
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
