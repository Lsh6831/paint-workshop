using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        const int DropCap = 12, HitNumberCap = 40;
        const float HitMergeSeconds = .15f, HitNumberLife = .65f;
        static readonly Color HitYellow = new Color(1f, .89f, .23f);
        static readonly Color HitGold = new Color(1f, .61f, .16f);
        static readonly Color HitCrit = new Color(1f, .36f, .17f);

        sealed class HitNumber
        {
            public Text label;
            public int cell = -1;
            public float started;
            public double amount;
            public bool critical;
        }

        readonly List<HitNumber> hitNumbers = new List<HitNumber>(HitNumberCap);
        HitNumber[] hitByTile;
        Canvas hitCanvas;
        AudioSource hitAudio;
        AudioClip critTickClip;
        float nextHitTick, nextCritTick;

        int VisibleDrops(int tool) => Math.Min(own[tool], DropCap);
        double MergedPower(int tool) => Math.Max(1, (double)own[tool] / DropCap);

        double Power(int tool, int levelsAhead = 0)
        {
            double allTools = 1;
            for (int i = 0; i < lvl.Length; i++)
                if (lvl[i] + (i == tool ? levelsAhead : 0) >= PaintBalance.GlobalPowerLevel) allTools *= 2;
            return PaintBalance.Power(tools[tool].basePower, powerGrowth, lvl[tool] + levelsAhead)
                * SoulMultiplier * balance.DropUpgrade(soulLevels[1]) * MergedPower(tool) * allTools;
        }

        Drop CreateDrop(int tool)
        {
            var d = Instantiate(dropPrefab, dropRoot);
            d.name = "Drop " + tools[tool].displayName;
            d.tool = tool;
            d.body.sprite = tools[tool].sprite;
            d.transform.localScale = Vector3.one * tools[tool].spriteSize;
            StyleTrail(d);
            return d;
        }

        void StyleTrail(Drop d)
        {
            if (!d.trail) return;
            float level = 1f - 1f / (1f + lvl[d.tool] / 30f);
            var color = Color.Lerp(tools[d.tool].color, Color.white, .35f * level);
            color.a = Mathf.Lerp(.55f, 1f, level);
            d.trail.startColor = color;
            color.a = 0;
            d.trail.endColor = color;
            d.trail.time = Mathf.Lerp(.16f, .45f, level);
        }

        void RemoveSplit(Drop d)
        {
            if (!d.split) return;
            Destroy(d.split.gameObject);
            d.split = null;
        }

        void SplitDrop(Drop d, float radius)
        {
            // The companion stays active until the next picture launch.
            if (d.split && d.split.gameObject.activeSelf) return;
            if (!d.split) d.split = CreateDrop(d.tool);
            var extra = d.split;
            extra.transform.position = d.transform.position;
            extra.lastCell = d.lastCell;
            Vector2 position = d.transform.position;
            Vector2 TurnInward(float degrees)
            {
                Vector2 v = Quaternion.Euler(0, 0, degrees) * d.velocity;
                if (position.x <= Left + radius + .01f) v.x = Mathf.Abs(v.x);
                if (position.x >= Right - radius - .01f) v.x = -Mathf.Abs(v.x);
                if (position.y <= fieldBottom + radius + .01f) v.y = Mathf.Abs(v.y);
                if (position.y >= Top - radius - .01f) v.y = -Mathf.Abs(v.y);
                return v;
            }
            extra.velocity = TurnInward(-18f);
            d.velocity = TurnInward(18f);
            extra.gameObject.SetActive(true);
            if (extra.trail) extra.trail.Clear();
        }

        void AdvanceDrop(Drop d, float dt, int steps, bool canSplit)
        {
            for (int step = 0; dt > 0 && step < steps; step++) Step(d, dt / steps, canSplit);
            PoseDrop(d, dt);
        }

        void WireHitFeedback()
        {
            hitAudio = gameObject.AddComponent<AudioSource>();
            hitAudio.playOnAwake = false;
            critTickClip = Tone("critical tick", 1750, .065f, 1);
        }

        void PlayHitTick(bool critical)
        {
            float now = Time.unscaledTime;
            if (!sound || now < (critical ? nextCritTick : nextHitTick)) return;
            nextHitTick = now + .045f;
            if (critical) nextCritTick = now + .055f;
            hitAudio.pitch = Random.Range(.91f, 1.13f);
            hitAudio.PlayOneShot(critical ? critTickClip : tickClip, critical ? .45f : .25f);
        }

        HitNumber RentHitNumber(bool critical)
        {
            HitNumber oldest = null;
            foreach (var entry in hitNumbers)
            {
                if (entry.cell < 0) return entry;
                if (critical && !entry.critical && (oldest == null || entry.started < oldest.started))
                    oldest = entry;
            }
            if (hitNumbers.Count >= HitNumberCap) return oldest;

            if (!hitCanvas)
            {
                var root = new GameObject("Hit Numbers", typeof(RectTransform), typeof(Canvas));
                root.transform.SetParent(fxRoot, false);
                root.transform.localScale = Vector3.one * .01f;
                hitCanvas = root.GetComponent<Canvas>();
                hitCanvas.renderMode = RenderMode.WorldSpace;
                hitCanvas.overrideSorting = true;
                hitCanvas.sortingOrder = 35;
            }
            var item = new GameObject("Hit Number", typeof(RectTransform), typeof(Text), typeof(Outline));
            item.transform.SetParent(hitCanvas.transform, false);
            var label = item.GetComponent<Text>();
            label.font = font;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.rectTransform.sizeDelta = new Vector2(170, 52);
            var outline = item.GetComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            var result = new HitNumber { label = label };
            hitNumbers.Add(result);
            return result;
        }

        void ShowHitNumber(int cell, double amount, bool gold, bool critical)
        {
            float now = Time.unscaledTime;
            var entry = hitByTile[cell];
            if (entry == null || now - entry.started >= HitMergeSeconds)
            {
                entry = RentHitNumber(critical);
                if (entry == null) return;
                ReleaseHitNumber(entry);
                hitByTile[cell] = entry;
                entry.cell = cell;
                entry.started = now;
                entry.amount = 0;
                entry.critical = false;
                entry.label.transform.position = CellCenter(cell) + Vector2.up * .16f;
                entry.label.transform.SetAsLastSibling();
                entry.label.gameObject.SetActive(true);
            }
            entry.amount += amount;
            entry.critical |= critical;
            entry.label.fontSize = entry.critical ? 41 : 30;
            entry.label.color = entry.critical ? HitCrit : gold ? HitGold : HitYellow;
            string value = entry.amount < 1 ? entry.amount.ToString("0.##") : Fmt(entry.amount);
            entry.label.text = "+" + value + (entry.critical ? "!" : "");
        }

        void ReleaseHitNumber(HitNumber entry)
        {
            if (entry.cell >= 0 && hitByTile[entry.cell] == entry) hitByTile[entry.cell] = null;
            entry.cell = -1;
            entry.label.gameObject.SetActive(false);
        }

        void ResetHitNumbers()
        {
            foreach (var entry in hitNumbers) ReleaseHitNumber(entry);
        }

        void UpdateHitNumbers()
        {
            float now = Time.unscaledTime;
            foreach (var entry in hitNumbers)
            {
                if (entry.cell < 0) continue;
                float age = now - entry.started;
                if (age >= HitNumberLife) { ReleaseHitNumber(entry); continue; }
                entry.label.transform.position = CellCenter(entry.cell) + Vector2.up * (.16f + age * 1.15f);
                var color = entry.label.color;
                color.a = Mathf.Clamp01((HitNumberLife - age) / .25f);
                entry.label.color = color;
            }
        }
    }
}
