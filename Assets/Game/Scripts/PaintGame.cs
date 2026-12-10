using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PaintWorkshop
{
    /// <summary>
    /// 물감 공방 게임 진행. 씬의 판·UI·이펙트 오브젝트는 Hierarchy에서 고치고,
    /// 밸런스 숫자는 이 컴포넌트 인스펙터에서 고친다.
    /// </summary>
    public partial class PaintGame : MonoBehaviour
    {
        [Header("데이터")]
        public PictureData[] pictures;
        public ToolData[] tools;

        [Header("씬 오브젝트")]
        public Camera cam;
        public CanvasScaler canvasScaler;
        public Transform board;
        public Tile[] tiles;
        public Transform launcher;
        public Transform dropRoot;
        public Drop dropPrefab;
        public Transform fxRoot;
        public SpriteRenderer bucketFx;
        public SpriteRenderer rollerFx;
        public Sprite particleSprite;
        public Sprite ringSprite;
        public Font font;

        [Header("판")]
        public int cols = 12;
        public int rows = 14;
        public float cellSize = 0.64f;
        public float fieldBottom = -1.75f;
        public float dropSpeed = 6f;
        [Tooltip("화면 위쪽 끝의 월드 y")]
        public float screenTop = 9.6f;
        [Tooltip("세로 화면에서 보이는 월드 너비")]
        public float screenWidth = 10.8f;

        [Header("밸런스")]
        public PaintBalance balance = new PaintBalance();
        public double buyGrowth = 1.35;
        public double upgradeGrowth = 1.6;
        public double powerGrowth = 1.5;
        public float bombCooldown = 10f;
        public float rollerCooldown = 18f;
        public float bombMultiplier = 6f;
        public float rollerMultiplier = 4f;
        public float starTimeBase = 35f;
        public float starTimePerPicture = 8f;
        [Header("UI")]
        public Text moneyText;
        public Text titleText;
        public Text percentText;
        public Text timeText;
        public Text comboText;
        public Text hintText;
        public Image progressFill;
        public GameObject finishPanel;
        public Text finishBonus;
        public Image[] finishStars;
        public ToolCardView[] cards;
        public SkillButtonView bombButton;
        public SkillButtonView rollerButton;
        public Button speedButton, soundButton, brushButton;
        public Text speedLabel, soundLabel, brushLabel;
        [FormerlySerializedAs("exhibitionButton")] public Button rankUpButton;
        [FormerlySerializedAs("exhibitionLabel")] public Text rankUpLabel;
        public Transform galleryRoot; // Legacy gallery reference for the scene upgrader.
        public Image bossFill;
        public Text toastText, offlineText, bulkLabel;
        public GameObject offlinePanel;
        public Button offlineClaim, bulkButton;
        int bulkMode;

        double money, earned, bonus;
        int pic, best, brush, combo, stars;
        int[] own, lvl;
        float elapsed, finishTimer, clock, lastDone = -9f, stopTimer, lastStop, shake, lastTick, speed = 1f, uiTimer;
        bool sound = true;
        readonly float[] cd = new float[2];
        readonly List<Drop> drops = new List<Drop>();

        class Part { public SpriteRenderer sr; public Vector2 v; public float t, life, size; public bool ring; }
        readonly List<Part> parts = new List<Part>();
        class Floater { public TextMesh tm; public float t; }
        readonly List<Floater> floaters = new List<Floater>();

        bool bucketActive, bucketHit; int bucketCell; float bucketT; double bucketPow;
        bool rollerActive; int rollerRow, rollerCol; float rollerT; double rollerPow;
        AudioSource sfx;
        AudioClip popClip, tickClip, boomClip, splashClip, chimeClip;

        float Left => board.position.x - cols * cellSize / 2f;
        float Right => board.position.x + cols * cellSize / 2f;
        float Top => board.position.y + rows * cellSize / 2f;
        double Power(int i) => PaintBalance.Power(tools[i].basePower, powerGrowth, lvl[i]) * SoulMultiplier * balance.DropUpgrade(soulLevels[1]);
        double BrushPow => 2 * Math.Pow(1.5, brush) * SoulMultiplier;

        float StarTarget(int p) => starTimeBase + starTimePerPicture * p;
        PictureData Current => pictures[pic];

        double SumPow() => BrushPow + DropPower();

        double DropPower()
        {
            double s = 0;
            for (int i = 0; i < tools.Length; i++) s += own[i] * Power(i);
            return s;
        }

        float cameraCenterY;

        void Awake()
        {
            if (cam) cameraCenterY = cam.transform.position.y;
            runStars = new int[pictures.Length];
            bestStars = new int[pictures.Length];
            own = new int[tools.Length];
            lvl = new int[tools.Length];
            own[0] = 1;
            Array.Sort(tiles, (a, b) => a.index.CompareTo(b.index));
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            BuildClips();
            swishClip = Tone("Brush Swish", 0, .1f, 2);
            Wire();
            FitCamera();
            Restore();
            LoadPicture();
            SyncDrops();
            ShowOffline();
            if (soundLabel) soundLabel.text = sound ? "소리 켬" : "소리 끔";
            readyToSave = true;
            SaveProgress();
            RefreshUI();
        }

        void Wire()
        {
            for (int i = 0; i < cards.Length && i < tools.Length; i++)
            {
                int k = i;
                cards[k].icon.sprite = tools[k].sprite;
                cards[k].nameText.text = tools[k].displayName;
                cards[k].buyButton.onClick.AddListener(() => Buy(k));
                cards[k].upgradeButton.onClick.AddListener(() => Upgrade(k));
            }
            bombButton.button.onClick.AddListener(() => UseSkill(0));
            rollerButton.button.onClick.AddListener(() => UseSkill(1));
            speedButton.onClick.AddListener(() => { speed = speed > 1 ? 1 : 3; speedLabel.text = "속도 ×" + speed; });
            soundButton.onClick.AddListener(() => { sound = !sound; soundLabel.text = sound ? "소리 켬" : "소리 끔"; });
            brushButton.onClick.AddListener(UpgradeBrush);
            WireProgression();
            WireWindows();
            if (offlineClaim) offlineClaim.onClick.AddListener(ClaimOffline);
            if (bulkButton) bulkButton.onClick.AddListener(() => { bulkMode = (bulkMode + 1) % 3; RefreshUI(); });
        }

        int Quote(int i, bool upgrade, out double total)
        {
            return Quote(upgrade ? lvl[i] : own[i], tools[i].baseCost * (upgrade ? 1.2 : 1),
                upgrade ? upgradeGrowth : buyGrowth, out total);
        }

        int Quote(int start, double basis, double growth, out double total)
        {
            int limit = bulkMode == 0 ? 1 : bulkMode == 1 ? 10 : 1000;
            total = 0;
            int count = 0;
            while (count < limit)
            {
                double next = PaintBalance.Cost(basis, growth, start + count);
                if (next > money - total) break;
                total += next;
                count++;
            }
            if (count == 0) total = PaintBalance.Cost(basis, growth, start);
            return count;
        }

        void Buy(int i)
        {
            if (best < tools[i].unlockPicture) return;
            int count = Quote(i, false, out double cost);
            if (count == 0) return;
            money -= cost; own[i] += count; CountGoal(3, count);
            SyncDrops(); Play(chimeClip, 1.2f, .5f); RefreshUI();
        }

        void Upgrade(int i)
        {
            if (own[i] == 0 || best < tools[i].unlockPicture) return;
            int count = Quote(i, true, out double cost);
            if (count == 0) return;
            int previous = lvl[i];
            money -= cost; lvl[i] += count;
            int reached = Array.FindLast(PaintBalance.Milestones, lv => lv > previous && lv <= lvl[i]);
            if (reached > 0) Toast($"{tools[i].displayName} Lv.{reached} 달성 · 위력 ×{PaintBalance.MilestoneMultiplier(reached)}");
            Play(chimeClip, 1.6f, .5f); RefreshUI();
        }

        void UpgradeBrush()
        {
            int count = Quote(brush, 20, 1.6, out double cost);
            if (count == 0) return;
            money -= cost; brush += count;
            Play(chimeClip, 1.4f, .5f); RefreshUI();
        }

        public void DebugJump(int picture)
        {
            pic = Mathf.Clamp(picture, 1, pictures.Length) - 1;
            best = Math.Max(best, pic);
            cd[0] = cd[1] = 0;
            LoadPicture();
            RefreshUI();
        }

        public void DebugClear()
        {
            for (int i = 0; i < tiles.Length; i++) if (!tiles[i].done) Complete(i);
        }

        public void DebugMoney(double amount)
        {
            if (!double.IsNaN(amount) && !double.IsInfinity(amount)) money = Math.Max(0, money + amount);
            RefreshUI();
        }

        // ---------- 그림 ----------
        void LoadPicture()
        {
            ResetStroke();
            var p = Current;
            double hp = balance.HpFor(pic);
            var layout = balance.Layout(pic, tiles.Length);
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].Setup(p.ColorAt(i % cols, i / cols),
                    hp * (layout[i] == TileKind.Hard ? balance.hardMultiplier : 1), layout[i]);
                tiles[i].Render(cellSize, clock);
            }
            bucketActive = rollerActive = false;
            if (bucketFx) bucketFx.gameObject.SetActive(false);
            if (rollerFx) rollerFx.gameObject.SetActive(false);
            combo = 0; lastDone = -9;
            elapsed = 0; finishTimer = 0;
            if (finishPanel) finishPanel.SetActive(false);
            foreach (var d in drops) ResetDrop(d);
            UpdateHud();
        }

        Vector2 CellCenter(int i) => new Vector2(Left + (i % cols + .5f) * cellSize, Top - (i / cols + .5f) * cellSize);

        int CellAt(Vector2 p)
        {
            int c = Mathf.FloorToInt((p.x - Left) / cellSize), r = Mathf.FloorToInt((Top - p.y) / cellSize);
            return c < 0 || c >= cols || r < 0 || r >= rows ? -1 : r * cols + c;
        }

        bool Undone(int i) => i >= 0 && i < tiles.Length && !tiles[i].done;

        int UndoneCount()
        {
            int n = 0;
            foreach (var t in tiles) if (!t.done) n++;
            return n;
        }

        void Damage(int i, double amount, Vector2 at)
        {
            if (!Undone(i)) return;
            var t = tiles[i];
            if (t.hp >= t.max)
            {
                var off = (at - CellCenter(i)) / cellSize;
                t.hitOffset = new Vector2(Mathf.Clamp(off.x, -.5f, .5f), Mathf.Clamp(off.y, -.5f, .5f));
            }
            t.hp -= amount; t.pop = 1; t.lastHit = clock; t.drying = false;
            for (int k = 0; k < 2; k++) Spark(at, t.color, 2.2f, .06f);
            if (clock - lastTick > .05f) { lastTick = clock; Play(tickClip, Random.Range(.9f, 1.25f), .25f); }
            if (t.hp <= 0) Complete(i);
        }

        void Complete(int i)
        {
            var t = tiles[i];
            CountGoal(0);
            t.done = true; t.hp = 0; t.pop = 1; t.flash = 1;
            combo = clock - lastDone < 1.2f ? combo + 1 : 1;
            lastDone = clock;
            double pay = t.max * balance.RewardScale(pic) * ActivePaintMultiplier * (combo >= 10 ? 1.2 : 1);
            if (t.kind == TileKind.Gold)
            {
                CountGoal(5);
                pay *= balance.goldPayout;
                for (int k = 0; k < cd.Length; k++) cd[k] = Mathf.Max(0, cd[k] - balance.goldCooldown);
                Toast("황금 칸 +" + Fmt(pay));
                for (int k = 0; k < 20; k++) Spark(CellCenter(i), new Color(1f, .76f, .18f), 7f, .11f);
            }
            CreditPaint(pay);
            var c = CellCenter(i);
            for (int k = 0; k < 9; k++) Spark(c, t.color, 5f, .09f);
            Ring(c, Color.Lerp(t.color, Color.white, .4f), false);
            Float(c + Vector2.up * .1f, "+" + Fmt(pay));
            if (clock - lastStop > .12f) { stopTimer = .035f; lastStop = clock; }
            Play(popClip, 1f + Mathf.Min(combo, 20) * .05f, .7f);
            if (UndoneCount() == 0) FinishPicture();
        }

        void FinishPicture()
        {
            CountGoal(1);
            if (balance.IsBoss(pic)) CountGoal(6);
            float target = StarTarget(pic);
            stars = elapsed <= target ? 3 : elapsed <= target * 2 ? 2 : 1;
            double total = 0;
            foreach (var t in tiles) total += t.max;
            bonus = total * balance.RewardScale(pic) * (1 + stars * .5) * ActivePaintMultiplier;
            if (balance.IsBoss(pic)) bonus *= balance.bossBonus;
            CreditPaint(bonus);
            finishTimer = Mathf.Max(.01f, balance.repaintDelay);
            shake = .15f;
            earnedStars += Math.Max(0, stars - runStars[pic]);
            runStars[pic] = Math.Max(runStars[pic], stars);
            bestStars[pic] = Math.Max(bestStars[pic], stars);
            SaveProgress();
            for (int k = 0; k < 40; k++)
                Spark(new Vector2(Random.Range(Left, Right), Random.Range(Top - rows * cellSize, Top)), k % 2 == 0 ? new Color(1f, .88f, .54f) : Color.white, 3f, .07f);
            if (finishPanel) finishPanel.SetActive(true);
            if (finishBonus) finishBonus.text = "완성 보너스 +" + Fmt(bonus);
            RefreshProgression();
            Play(chimeClip, 1f, 1f);
        }

        // ---------- 물방울 ----------
        void SyncDrops()
        {
            for (int i = 0; i < tools.Length; i++)
            {
                int have = 0;
                foreach (var d in drops) if (d.tool == i) have++;
                while (have < own[i])
                {
                    var d = Instantiate(dropPrefab, dropRoot);
                    d.name = "Drop " + tools[i].displayName;
                    d.tool = i;
                    d.body.sprite = tools[i].sprite;
                    d.transform.localScale = Vector3.one * tools[i].spriteSize;
                    if (d.trail)
                    {
                        var c = tools[i].color;
                        d.trail.startColor = new Color(c.r, c.g, c.b, .55f);
                        d.trail.endColor = new Color(c.r, c.g, c.b, 0f);
                    }
                    drops.Add(d); ResetDrop(d); have++;
                }
                while (have > own[i])
                {
                    var d = drops.Find(x => x.tool == i);
                    drops.Remove(d); Destroy(d.gameObject); have--;
                }
            }
        }

        void ResetDrop(Drop d)
        {
            var p = launcher ? (Vector2)launcher.position : new Vector2(0, fieldBottom + .3f);
            d.transform.position = new Vector3(p.x + Random.Range(-1.5f, 1.5f), Mathf.Max(p.y, fieldBottom + .3f), 0);
            float a = (90f + Random.Range(-60f, 60f)) * Mathf.Deg2Rad;
            d.velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dropSpeed;
            d.lastCell = -1;
            if (d.trail) d.trail.Clear();
        }

        void Seek(Drop d)
        {
            if (tools[d.tool].kind != ToolKind.Seeker) return;
            int n = UndoneCount();
            if (n == 0) return;
            int pickIndex = Random.Range(0, n);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i].done) continue;
                if (pickIndex-- == 0)
                {
                    d.velocity = (CellCenter(i) - (Vector2)d.transform.position).normalized * dropSpeed;
                    return;
                }
            }
        }

        void HitBy(Drop d, int i)
        {
            double p = Power(d.tool);
            Vector2 at = d.transform.position;
            Damage(i, p, at);
            if (tools[d.tool].kind != ToolKind.Blot) return;
            int r0 = i / cols, c0 = i % cols;
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    if (x == 0 && y == 0) continue;
                    int r = r0 + y, c = c0 + x;
                    if (r >= 0 && r < rows && c >= 0 && c < cols) Damage(r * cols + c, p * .5, at);
                }
        }

        void Step(Drop d, float h)
        {
            bool pierce = tools[d.tool].kind == ToolKind.Pierce;
            float rad = tools[d.tool].spriteSize * .3f;
            Vector2 pos = d.transform.position;
            var v = d.velocity;

            float nx = pos.x + v.x * h;
            if (nx < Left + rad) { nx = Left + rad; v.x = Mathf.Abs(v.x); d.velocity = v; Seek(d); v = d.velocity; }
            else if (nx > Right - rad) { nx = Right - rad; v.x = -Mathf.Abs(v.x); d.velocity = v; Seek(d); v = d.velocity; }
            int i = CellAt(new Vector2(nx + Mathf.Sign(v.x) * .1f, pos.y));
            if (Undone(i))
            {
                if (pierce) { if (i != d.lastCell) { d.velocity = v; HitBy(d, i); d.lastCell = i; } }
                else { d.velocity = v; HitBy(d, i); v.x = -v.x; nx = pos.x; }
            }
            else if (pierce) d.lastCell = -1;
            pos.x = nx;

            float ny = pos.y + v.y * h;
            if (ny > Top - rad) { ny = Top - rad; v.y = -Mathf.Abs(v.y); d.velocity = v; Seek(d); v = d.velocity; }
            else if (ny < fieldBottom + rad) { ny = fieldBottom + rad; v.y = Mathf.Abs(v.y); d.velocity = v; Seek(d); v = d.velocity; }
            i = CellAt(new Vector2(pos.x, ny + Mathf.Sign(v.y) * .1f));
            if (Undone(i))
            {
                if (pierce) { if (i != d.lastCell) { d.velocity = v; HitBy(d, i); d.lastCell = i; } }
                else { d.velocity = v; HitBy(d, i); v.y = -v.y; ny = pos.y; }
            }
            pos.y = ny;

            if (Mathf.Abs(v.y) < dropSpeed * .22f)
            {
                v.y = (v.y < 0 ? -1 : 1) * dropSpeed * .22f;
                v = v.normalized * dropSpeed;
            }
            d.velocity = v;
            d.transform.position = new Vector3(pos.x, pos.y, 0);
        }

        void PoseDrop(Drop d, float dt)
        {
            var v = d.velocity;
            float z;
            switch (tools[d.tool].kind)
            {
                case ToolKind.Drop: z = Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg; break;
                case ToolKind.Seeker: z = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 225f; break;
                case ToolKind.Blot: d.spin += dt * 240f; z = d.spin; break;
                default: d.spin += dt * 480f; z = d.spin; break;
            }
            d.transform.rotation = Quaternion.Euler(0, 0, z);
            float baseSize = tools[d.tool].spriteSize;
            if (tools[d.tool].kind == ToolKind.Blot)
            {
                float w = 1 + Mathf.Sin(clock * 16f + d.spin * .01f) * .08f;
                d.transform.localScale = new Vector3(baseSize * w, baseSize / w, 1);
            }
        }

        // ---------- 스킬 ----------
        float SkillCooldown(int k) => balance.SkillCooldown(pic, k == 0 ? bombCooldown : rollerCooldown) / (1 + researchLevels[1] * researchBonus[1]);

        void UseSkill(int k)
        {
            if (pic + 1 < balance.skillStart || cd[k] > 0 || finishTimer > 0 || UndoneCount() == 0) return;
            if (k == 0 ? bucketActive : rollerActive) return;
            double pw = SumPow() * balance.SkillPowerScale(pic);
            cd[k] = SkillCooldown(k);
            CountGoal(2);
            if (k == 0)
            {
                int bestCell = -1; double bestScore = -1;
                for (int i = 0; i < tiles.Length; i++)
                {
                    if (tiles[i].done) continue;
                    int r0 = i / cols, c0 = i % cols; double s = 0;
                    for (int j = 0; j < tiles.Length; j++)
                    {
                        if (tiles[j].done) continue;
                        int dr = j / cols - r0, dc = j % cols - c0;
                        if (dr * dr + dc * dc <= 5) s += Math.Min(tiles[j].hp, pw * bombMultiplier);
                    }
                    if (s > bestScore) { bestScore = s; bestCell = i; }
                }
                bucketActive = true; bucketHit = false; bucketT = 0; bucketCell = bestCell; bucketPow = pw * bombMultiplier;
                if (bucketFx) bucketFx.gameObject.SetActive(true);
                Play(tickClip, .5f, .6f);
            }
            else
            {
                int bestRow = 0; double bestScore = -1;
                for (int r = 0; r < rows - 1; r++)
                {
                    double s = 0;
                    for (int c = 0; c < cols; c++)
                        for (int rr = r; rr <= r + 1; rr++) { var t = tiles[rr * cols + c]; if (!t.done) s += t.hp; }
                    if (s > bestScore) { bestScore = s; bestRow = r; }
                }
                rollerActive = true; rollerT = 0; rollerRow = bestRow; rollerCol = -1; rollerPow = pw * rollerMultiplier;
                if (rollerFx) rollerFx.gameObject.SetActive(true);
                Play(splashClip, 1.2f, .6f);
            }
        }

        void UpdateSkills(float dt)
        {
            if (bucketActive)
            {
                bucketT += dt;
                const float dur = .38f;
                Vector2 target = CellCenter(bucketCell);
                float k = Mathf.Min(1, bucketT / dur);
                if (bucketFx)
                {
                    bucketFx.transform.position = new Vector3(target.x, Mathf.Lerp(screenTop + 1.5f, target.y, k * k), 0);
                    bucketFx.transform.rotation = Quaternion.Euler(0, 0, 180f + k * 160f);
                }
                if (!bucketHit && bucketT >= dur)
                {
                    bucketHit = true;
                    int r0 = bucketCell / cols, c0 = bucketCell % cols;
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            int dr = r - r0, dc = c - c0;
                            if (dr * dr + dc * dc <= 5) Damage(r * cols + c, bucketPow, target + new Vector2(dc, -dr) * .15f);
                        }
                    for (int n = 0; n < 44; n++) Spark(target, tiles[(bucketCell + n * 7) % tiles.Length].color, 9f, .13f);
                    Ring(target, Color.white, true);
                    shake = .3f; stopTimer = .07f;
                    Play(boomClip, 1f, 1f); Play(splashClip, .8f, .8f);
                }
                if (bucketT > dur + .2f) { bucketActive = false; if (bucketFx) bucketFx.gameObject.SetActive(false); }
            }
            if (rollerActive)
            {
                rollerT += dt;
                const float dur = .6f;
                float x = Mathf.Lerp(Left - .8f, Right + .8f, Mathf.Min(1, rollerT / dur));
                float y = Top - (rollerRow + 1) * cellSize;
                if (rollerFx) rollerFx.transform.position = new Vector3(x, y, 0);
                int col = Mathf.FloorToInt((x - Left) / cellSize);
                while (rollerCol < col && rollerCol < cols - 1)
                {
                    rollerCol++;
                    if (rollerCol < 0) continue;
                    for (int rr = rollerRow; rr <= rollerRow + 1; rr++)
                        Damage(rr * cols + rollerCol, rollerPow, CellCenter(rr * cols + rollerCol));
                }
                shake = Mathf.Max(shake, .06f);
                if (rollerT > dur + .1f) { rollerActive = false; if (rollerFx) rollerFx.gameObject.SetActive(false); }
            }
        }

        // ---------- 이펙트 ----------
        Part GetPart()
        {
            foreach (var p in parts) if (!p.sr.gameObject.activeSelf) { p.sr.gameObject.SetActive(true); return p; }
            if (parts.Count >= 400) return parts[Random.Range(0, parts.Count)];
            var go = new GameObject("Spark", typeof(SpriteRenderer));
            go.transform.SetParent(fxRoot, false);
            var np = new Part { sr = go.GetComponent<SpriteRenderer>() };
            np.sr.sortingOrder = 30;
            parts.Add(np);
            return np;
        }

        void Spark(Vector2 at, Color c, float spd, float size)
        {
            var p = GetPart();
            float a = Random.value * Mathf.PI * 2, v = spd * Random.Range(.4f, 1.2f);
            p.v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v + Vector2.up * spd * .3f;
            p.t = 0; p.life = Random.Range(.5f, .8f); p.ring = false; p.size = size * Random.Range(1.2f, 2.8f);
            p.sr.sprite = particleSprite; p.sr.color = c;
            p.sr.transform.position = at;
            p.sr.transform.localScale = Vector3.one * p.size;
        }

        void Ring(Vector2 at, Color c, bool big)
        {
            var p = GetPart();
            p.v = Vector2.zero; p.t = 0; p.life = .35f; p.ring = true; p.size = big ? 1 : 0;
            p.sr.sprite = ringSprite; p.sr.color = c;
            p.sr.transform.position = at;
        }

        void Float(Vector2 at, string text)
        {
            Floater f = floaters.Find(x => !x.tm.gameObject.activeSelf);
            if (f == null)
            {
                var go = new GameObject("Float", typeof(MeshRenderer), typeof(TextMesh));
                go.transform.SetParent(fxRoot, false);
                var tm = go.GetComponent<TextMesh>();
                tm.font = font; tm.fontSize = 48; tm.characterSize = .045f; tm.anchor = TextAnchor.MiddleCenter;
                var mr = go.GetComponent<MeshRenderer>();
                if (font) mr.sharedMaterial = font.material;
                mr.sortingOrder = 35;
                f = new Floater { tm = tm };
                floaters.Add(f);
            }
            f.tm.gameObject.SetActive(true);
            f.tm.text = text; f.t = 0; f.tm.color = Color.white;
            f.tm.transform.position = at;
        }

        void UpdateFx(float dt)
        {
            foreach (var p in parts)
            {
                if (!p.sr.gameObject.activeSelf) continue;
                p.t += dt;
                float k = p.t / p.life;
                if (k >= 1) { p.sr.gameObject.SetActive(false); continue; }
                var c = p.sr.color; c.a = 1 - k; p.sr.color = c;
                if (p.ring)
                {
                    float s = p.size > 0 ? .5f + k * 3.6f : .15f + k * 1f;
                    p.sr.transform.localScale = Vector3.one * s;
                }
                else
                {
                    p.v.y -= 16f * dt;
                    p.sr.transform.position += (Vector3)(p.v * dt);
                }
            }
            foreach (var f in floaters)
            {
                if (!f.tm.gameObject.activeSelf) continue;
                f.t += dt;
                if (f.t > .8f) { f.tm.gameObject.SetActive(false); continue; }
                f.tm.transform.position += Vector3.up * dt;
                var c = f.tm.color; c.a = 1 - f.t / .8f; f.tm.color = c;
            }
        }

        // ---------- 소리 ----------
        void BuildClips()
        {
            popClip = Tone("pop", 420, .12f, 0);
            tickClip = Tone("tick", 1000, .04f, 1);
            boomClip = Tone("boom", 110, .4f, 0);
            splashClip = Tone("splash", 0, .45f, 2);
            chimeClip = Tone("chime", 660, .25f, 1);
        }

        static AudioClip Tone(string name, float freq, float dur, int type)
        {
            const int rate = 44100;
            int len = Mathf.Max(1, (int)(rate * dur));
            var data = new float[len];
            float ph = 0;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                ph += freq * Mathf.Lerp(1f, .55f, t) / rate;
                float w = type == 0 ? Mathf.Sin(ph * Mathf.PI * 2)
                        : type == 1 ? Mathf.PingPong(ph * 4f, 2f) - 1f
                        : Random.value * 2f - 1f;
                data[i] = w * (1 - t) * (1 - t) * .45f;
            }
            var clip = AudioClip.Create(name, len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Play(AudioClip clip, float pitch, float volume)
        {
            if (!sound || clip == null) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip, volume);
        }

        // ---------- 루프 ----------
        void FitCamera()
        {
            if (!cam) return;
            float tall = 9f / 16f;
            bool narrow = cam.aspect <= tall;
            cam.orthographicSize = narrow ? screenWidth / 2f / cam.aspect : screenWidth / 2f / tall;
            if (listTitle)
            {
                // Keep the world aligned with the top-anchored field controls on taller screens.
                var position = cam.transform.position;
                position.y = cameraCenterY + screenWidth / (2f * tall) - cam.orthographicSize;
                cam.transform.position = position;
            }
            if (canvasScaler) canvasScaler.matchWidthOrHeight = narrow ? 0 : 1;
        }

        void Update()
        {
            if (Time.unscaledTime >= autosaveAt) SaveProgress();
            if (toastText && Time.unscaledTime >= toastUntil && toastText.gameObject.activeSelf)
                toastText.gameObject.SetActive(false);
            UpdateWindowBack();
            if ((offlinePanel && offlinePanel.activeSelf) || (confirmPanel && confirmPanel.activeSelf)) { EndStroke(); return; }
            float dt = Mathf.Min(.05f, Time.deltaTime);
            if (stopTimer > 0) { stopTimer -= dt; dt = 0; }
            dt *= speed;
            clock += dt;

            FitCamera();
            UpdateStroke();
            if (!WindowOpen && Input.GetKeyDown(KeyCode.Alpha1)) UseSkill(0);
            if (!WindowOpen && Input.GetKeyDown(KeyCode.Alpha2)) UseSkill(1);

            if (finishTimer > 0)
            {
                finishTimer -= Time.unscaledDeltaTime;
                if (finishTimer <= 0) LoadPicture();
            }
            else
            {
                elapsed += dt;
                if (balance.IsBoss(pic) && elapsed >= balance.bossSeconds)
                {
                    Toast("시간 초과");
                    LoadPicture();
                }
            }

            cd[0] = Mathf.Max(0, cd[0] - dt);
            cd[1] = Mathf.Max(0, cd[1] - dt);

            foreach (var d in drops)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(dropSpeed * dt / .12f));
                for (int s = 0; dt > 0 && s < n; s++) Step(d, dt / n);
                PoseDrop(d, dt);
            }
            UpdateSkills(dt);
            UpdateFx(dt);
            foreach (var t in tiles)
            {
                if (t.pop > 0) t.pop = Mathf.Max(0, t.pop - dt * 5);
                if (t.flash > 0) t.flash = Mathf.Max(0, t.flash - dt * 4);
                t.drying = pic + 1 >= balance.dryingStart && !t.done && t.hp < t.max
                    && clock - t.lastHit >= balance.dryingDelay && balance.dryingRate > 0;
                if (t.drying) t.hp = Math.Min(t.max, t.hp + t.max * balance.dryingRate * dt / (1 + researchLevels[2] * researchBonus[2]));
                t.Render(cellSize, clock);
            }
            if (clock - lastDone > 1.2f) combo = 0;

            if (cam)
            {
                float ortho = cam.orthographicSize;
                var basePos = new Vector3(0, screenTop - ortho, -10);
                cam.transform.position = basePos + (Vector3)(Random.insideUnitCircle * shake);
            }
            shake = Mathf.Max(0, shake - Time.deltaTime * 1.5f);

            UpdateHud();
            uiTimer -= Time.deltaTime;
            if (uiTimer <= 0) { uiTimer = .15f; RefreshUI(); }
        }

        static string Clock(float s) => Mathf.FloorToInt(s / 60) + ":" + Mathf.FloorToInt(s % 60).ToString("00");

        void UpdateHud()
        {
            int undone = UndoneCount();
            float pct = 1f - (float)undone / tiles.Length;
            if (moneyText) moneyText.text = (windows.Length > 0 ? "물감 " : "") + Fmt(money);
            bool boss = balance.IsBoss(pic);
            if (titleText) titleText.text = (boss ? "보스 · " : "") + $"그림 {pic + 1} · {Current.title}";
            if (bossFill)
            {
                if (bossFill.transform.parent.gameObject.activeSelf != boss)
                    bossFill.transform.parent.gameObject.SetActive(boss);
                bossFill.fillAmount = Mathf.Clamp01(1 - elapsed / Mathf.Max(.01f, balance.bossSeconds));
            }
            if (progressFill) progressFill.fillAmount = pct;
            if (percentText) percentText.text = Mathf.RoundToInt(pct * 100) + "% 칠함";
            if (timeText)
            {
                float tg = StarTarget(pic);
                string s = elapsed <= tg ? "★★★" : elapsed <= tg * 2 ? "★★" : "★";
                timeText.text = boss ? $"{Clock(Mathf.Ceil(Mathf.Max(0, balance.bossSeconds - elapsed)))} 남음"
                    : $"{Clock(elapsed)}  ·  {s} 목표 {Clock(tg)}";
                timeText.color = elapsed <= tg ? new Color(1f, .88f, .54f) : elapsed <= tg * 2 ? new Color(.8f, .75f, .84f) : new Color(1f, .56f, .56f);
            }
            if (comboText)
            {
                bool show = combo >= 3 && finishTimer <= 0;
                if (comboText.gameObject.activeSelf != show) comboText.gameObject.SetActive(show);
                if (show)
                {
                    comboText.text = "콤보 ×" + combo;
                    comboText.color = combo >= 10 ? new Color(1f, .88f, .54f) : Color.white;
                    comboText.transform.localScale = Vector3.one * (1 + Mathf.Max(0, .3f - (clock - lastDone)) * 1.5f);
                }
            }
            if (hintText) hintText.gameObject.SetActive(clock < 6 && earned <= 0);
            if (finishPanel && finishPanel.activeSelf && finishStars != null)
            {
                float since = balance.repaintDelay - finishTimer;
                for (int s = 0; s < finishStars.Length; s++)
                {
                    bool on = s < stars;
                    float popK = on ? 1 + Mathf.Max(0, .25f - Mathf.Abs(since - .35f - s * .18f)) * 2 : 1;
                    finishStars[s].color = new Color(1, 1, 1, on ? 1 : .22f);
                    finishStars[s].transform.localScale = Vector3.one * popK;
                }
            }
        }

        void RefreshUI()
        {
            for (int i = 0; i < cards.Length && i < tools.Length; i++)
            {
                var t = tools[i]; var c = cards[i];
                bool locked = best < t.unlockPicture;
                if (c.lockOverlay) c.lockOverlay.SetActive(locked);
                if (c.lockText) c.lockText.text = $"{t.unlockPicture + 1}번째 그림에서 열림";
                int next = Array.Find(PaintBalance.Milestones, lv => lv > lvl[i]);
                string goal = next > 0 ? $"Lv.{next} ×{PaintBalance.MilestoneMultiplier(next)}까지 {next - lvl[i]}" : t.description;
                c.statsText.text = $"×{own[i]} · Lv.{lvl[i]} · 위력 {Fmt(Power(i))}\n{goal}";
                int buys = Quote(i, false, out double bc), upgrades = Quote(i, true, out double uc);
                c.buyText.text = (bulkMode != 0 && !c.buyQuantity ? $"구매 ×{buys} " : "구매 ") + Fmt(bc);
                if (c.buyQuantity) c.buyQuantity.text = "×" + Math.Max(1, buys);
                if (c.buyLevel)
                {
                    c.buyLevel.text = next > 0 ? $"Lv {lvl[i]}/{next}" : $"Lv {lvl[i]}";
                    c.buyButton.targetGraphic.color = locked ? LockedGray : SelectedGold;
                    c.icon.color = locked ? new Color(.42f, .44f, .49f) : Color.white;
                    c.nameText.color = locked ? new Color(.72f, .74f, .79f) : Color.white;
                    c.upgradeButton.gameObject.SetActive(!locked);
                }
                c.upgradeText.text = (bulkMode == 0 ? "강화 " : $"강화 ×{upgrades} ") + Fmt(uc);
                c.buyButton.interactable = !locked && buys > 0;
                c.upgradeButton.interactable = !locked && own[i] > 0 && upgrades > 0;
            }
            LayoutVisibleTools();
            if (bulkLabel) bulkLabel.text = bulkMode == 0 ? "×1" : bulkMode == 1 ? "×10" : "MAX";
            SkillUI(bombButton, 0, SkillCooldown(0), "5×5 범벅");
            SkillUI(rollerButton, 1, SkillCooldown(1), "두 줄 밀기");
            int brushCount = Quote(brush, 20, 1.6, out double brushCost);
            string brushAction = bulkMode == 0 ? "붓 강화" : $"붓 강화 ×{brushCount}";
            if (brushLabel) brushLabel.text = $"{brushAction} {Fmt(brushCost)}  · Lv.{brush} · 위력 {Fmt(BrushPow)} · {BrushWidthLabel}";
            if (brushButton) brushButton.interactable = brushCount > 0;
            RefreshProgression();
            RefreshWindows();
        }

        void SkillUI(SkillButtonView v, int k, float max, string ready)
        {
            if (!v) return;
            if (v.cooldown) v.cooldown.fillAmount = max > 0 ? cd[k] / max : 0;
            if (v.sub)
            {
                string state = cd[k] > 0 ? Mathf.CeilToInt(cd[k]) + "초" : ready;
                if (pic + 1 < balance.skillStart) state = $"그림 {balance.skillStart}";
                v.sub.text = string.IsNullOrEmpty(v.key) ? state : $"[{v.key}] {state}";
            }
            v.button.interactable = pic + 1 >= balance.skillStart && cd[k] <= 0 && finishTimer <= 0
                && !(k == 0 ? bucketActive : rollerActive);
        }

        public static string Fmt(double n)
        {
            if (n < 1000) return Math.Floor(n).ToString();
            if (double.IsInfinity(n)) return "∞";
            string[] units = { "K", "M", "B", "T" };
            int group = 0;
            while (n >= 1000) { n /= 1000; group++; }
            int letters = group - units.Length - 1;
            string suffix = letters < 0 ? units[group - 1] : $"{(char)('a' + letters / 26)}{(char)('a' + letters % 26)}";
            return (n < 10 ? n.ToString("0.00") : n < 100 ? n.ToString("0.0") : Math.Floor(n).ToString()) + suffix;
        }
    }
}
