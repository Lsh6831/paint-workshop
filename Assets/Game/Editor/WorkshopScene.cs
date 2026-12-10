using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static PaintWorkshop.EditorTools.SceneBuilder;

namespace PaintWorkshop.EditorTools
{
    static class WorkshopScene
    {
        static readonly Color Navy = new Color(.08f, .12f, .24f, .99f);
        static readonly Color Card = new Color(.16f, .22f, .38f);
        static readonly Color Violet = new Color(.37f, .29f, .67f);
        static readonly Color Gold = new Color(1f, .77f, .27f);
        static readonly Color DarkInk = new Color(.19f, .13f, .07f);
        static readonly Color Pink = new Color(.95f, .37f, .57f);
        static readonly string[] Titles = { "랭크 · 환생", "미션", "작업실", "예술혼 상점", "갤러리", "설정", "그림" };
        static readonly Color[] Ribbons =
        {
            new Color(.49f, .31f, .73f), new Color(.67f, .24f, .44f), new Color(.16f, .42f, .59f),
            new Color(.42f, .30f, .66f), new Color(.18f, .44f, .52f), new Color(.30f, .36f, .57f),
            new Color(.35f, .35f, .66f)
        };
        static Sprite Item(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Items/" + name + ".png");

        internal static bool AddMissing(PaintGame game, Transform panel, Transform hud, Transform canvas)
        {
            if (HasLayout(game)) return false;
            var rounded = panel.GetComponent<Image>().sprite;
            var fillSprite = game.progressFill.sprite;
            BuildBrush(game);
            var strip = Box(canvas, "FieldControls", 0, 1064, 1080, 128, Navy, rounded, true);
            var nav = Box(canvas, "Navigation", 0, 1796, 1080, 124, Navy, rounded, true);
            LayoutPanel(game, panel, canvas, strip, rounded);
            LayoutHud(game, hud, canvas, strip, rounded);

            game.windows = new PaintGame.WindowFrame[Titles.Length];
            var bodies = new RectTransform[Titles.Length];
            for (int i = 0; i < Titles.Length; i++)
            {
                var overlay = Node(canvas, "Window_" + PaintGame.WindowNames[i], 0, 0, 1080, 1920);
                overlay.anchorMin = Vector2.zero;
                overlay.anchorMax = Vector2.one;
                overlay.offsetMin = overlay.offsetMax = Vector2.zero;
                overlay.pivot = new Vector2(.5f, .5f);
                Paint(overlay, new Color(.025f, .035f, .09f, .8f), null, true);
                overlay.SetAsLastSibling();
                var frame = Box(overlay, "Frame", 0, 0, 996, 1420, Navy, rounded, true);
                frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
                frame.anchoredPosition = Vector2.zero;
                var ribbon = Box(frame, "Ribbon", 16, 16, 964, 96, Ribbons[i], rounded);
                Label(ribbon, "Title", 100, 0, 764, 96, Titles[i], 52);
                var close = Action(ribbon, "Close", 870, 10, 78, 76, "✕", out _, Card);
                bodies[i] = Node(frame, "Body", 24, 128, 948, 1268);
                game.windows[i] = new PaintGame.WindowFrame { root = overlay.gameObject, close = close };
                overlay.gameObject.SetActive(false);
            }

            BuildRankAndShop(game, bodies[0], bodies[3], rounded);
            BuildMissions(game, bodies[1], rounded, fillSprite);
            BuildWorkshop(game, bodies[2], rounded, fillSprite);
            BuildSettings(game, bodies[5]);
            game.fieldRows = BuildPictures(game, bodies[6], false);
            game.galleryRows = BuildPictures(game, bodies[4], true);
            BuildLinks(game, hud, canvas, strip, nav, rounded);
            game.confirmPanel.transform.SetAsLastSibling();
            return true;
        }

        static bool HasLayout(PaintGame game)
        {
            return game.brushTrail && game.brushCursor && game.brushCursor.sprite &&
                game.windows?.Length == Titles.Length && Array.TrueForAll(game.windows, frame => frame != null && frame.root && frame.close) &&
                game.windowLinks?.Length == 11 && Array.TrueForAll(game.windowLinks, link => link) &&
                game.fieldRows?.Length == game.pictures.Length && game.galleryRows?.Length == game.pictures.Length &&
                Array.TrueForAll(game.fieldRows, row => row != null && row.button && row.preview && row.name && row.state) &&
                Array.TrueForAll(game.galleryRows, row => row != null && row.preview && row.name && row.state) &&
                game.researchButtons?.Length == PaintGame.ResearchNames.Length && Array.TrueForAll(game.researchButtons, button => button) &&
                game.missionTabs?.Length == 2 && Array.TrueForAll(game.missionTabs, button => button) &&
                game.rankTabs?.Length == PaintGame.RankTiers.Length && Array.TrueForAll(game.rankTabs, button => button) &&
                GoalsExist(game.missions, PaintGame.GoalNames.Length) && GoalsExist(game.achievements, PaintGame.GoalNames.Length) &&
                GoalsExist(game.starGoals, game.starTargets.Length) &&
                game.boosterButton && game.boosterLabel && game.eraseButton && game.offlineFill && game.offlineRateLabel &&
                game.offlineTimeLabel && game.missionDot && game.starSummary && game.starFill && game.rankBadge &&
                game.rankTierStatus && game.currentRankBadge && game.nextRankBadge && game.soulHud && game.dpsText && game.galleryEmpty;
        }

        static bool GoalsExist(PaintGame.GoalRow[] rows, int count) =>
            rows?.Length == count && Array.TrueForAll(rows, row => row != null && row.label && row.reward && row.fill && row.claim);

        static void BuildBrush(PaintGame game)
        {
            Transform world = game.board.parent;
            var point = world.Find("BrushStroke");
            if (!point)
            {
                point = new GameObject("BrushStroke").transform;
                point.SetParent(world, false);
            }
            game.brushTrail = Get<TrailRenderer>(point.gameObject);
            game.brushTrail.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Trail.mat");
            game.brushTrail.sortingOrder = 42;
            game.brushTrail.startWidth = .18f;
            game.brushTrail.endWidth = .04f;
            game.brushTrail.minVertexDistance = .04f;
            game.brushTrail.numCapVertices = 4;
            game.brushTrail.time = game.brushTrailSeconds;
            game.brushTrail.emitting = false;
            var cursor = point.Find("Cursor");
            if (!cursor)
            {
                cursor = new GameObject("Cursor").transform;
                cursor.SetParent(point, false);
            }
            cursor.localScale = Vector3.one * .36f;
            game.brushCursor = Get<SpriteRenderer>(cursor.gameObject);
            game.brushCursor.sprite = BrushCursorSprite();
            game.brushCursor.sortingOrder = 43;
            game.brushCursor.enabled = false;
            cursor.localPosition = Vector3.zero;
        }

        static void LayoutHud(PaintGame game, Transform hud, Transform canvas, Transform strip, Sprite rounded)
        {
            Box(hud, "ResourceBar", 12, 12, 1056, 80, Navy, rounded, true).SetAsFirstSibling();
            Place(hud.Find("MoneyIcon"), hud, 26, 28, 44, 44);
            Place(game.moneyText.transform, hud, 76, 16, 184, 72);
            HudResource(hud, "InspirationIcon", "drop", 267);
            Place(game.inspirationText.transform, hud, 314, 16, 194, 72);
            HudResource(hud, "SoulIcon", "star", 744);
            game.soulHud = Label(hud, "SoulAmount", 791, 16, 196, 72, "예술혼 0", 32);
            Fit(game.moneyText, 35);
            Fit(game.inspirationText, 32);
            Place(game.progressFill.transform.parent, hud, 24, 98, 1032, 16);
            Place(game.bossFill.transform.parent, hud, 24, 116, 1032, 6);
            Place(game.percentText.transform, hud, 24, 123, 216, 30);
            Place(game.timeText.transform, hud, 680, 123, 376, 30);
            Place(game.toastText.transform, hud, 240, 123, 432, 30);
            Place(game.comboText.transform, canvas, 740, 1020, 180, 40);
            Place(game.hintText.transform, canvas, 207, 168, 666, 44);
            game.hintText.text = "판을 문질러 칠해 보세요";
            game.hintText.gameObject.SetActive(true);
            var field = Action(strip, "FieldButton", 20, 12, 420, 102, "", out var unused, Card);
            unused.enabled = false;
            Place(game.titleText.transform, field.transform, 12, 0, 396, 102);
            game.titleText.alignment = TextAnchor.MiddleCenter;
            Fit(game.titleText, 46);
        }

        static void HudResource(Transform hud, string name, string asset, float x)
        {
            var icon = Paint(Node(hud, name, x, 29, 42, 42), Color.white, Item(asset), false);
            icon.preserveAspect = true;
        }

        static void LayoutPanel(PaintGame game, Transform panel, Transform canvas, Transform strip, Sprite rounded)
        {
            Place(panel, canvas, 0, 1198, 1080, 598);
            panel.GetComponent<Image>().color = Navy;
            panel.GetComponent<Image>().raycastTarget = true;
            var labels = new[] { "도구", "그림", "붓·연구" };
            var x = new[] { 16, 720, 368 };
            for (int i = 0; i < labels.Length; i++)
            {
                RefitButton(game.tabButtons[i], panel, x[i], 8, 344, 60);
                game.tabButtons[i].GetComponentInChildren<Text>(true).text = labels[i];
                Place(game.tabRoots[i].transform, panel, 0, 76, 1080, 514);
            }

            var toolList = List(game.tabRoots[0].transform, "ToolList", 12, 0, 1056, 510,
                game.cards.Length * 124 + 8);
            for (int i = 0; i < game.cards.Length; i++)
            {
                var view = game.cards[i];
                Place(view.transform, toolList, 4, 4 + i * 124, 1048, 116);
                view.GetComponent<Image>().color = Card;
                Place(view.icon.transform, view.transform, 14, 15, 86, 86);
                Place(view.nameText.transform, view.transform, 112, 5, 480, 44);
                Place(view.statsText.transform, view.transform, 112, 51, 480, 60);
                RefitButton(view.buyButton, view.transform, 602, 27, 210, 64);
                RefitButton(view.upgradeButton, view.transform, 820, 27, 214, 64);
                Price(view.buyButton, view.buyText);
                Place(view.buyText.transform, view.buyButton.transform, 4, 0, 146, 64);
                var badge = Box(view.buyButton.transform, "QuantityBadge", 148, 10, 56, 44, DarkInk, rounded);
                view.buyQuantity = Label(badge, "Quantity", 0, 0, 56, 44, "×1", 22);
                Price(view.upgradeButton, view.upgradeText);
                Place(view.lockOverlay.transform, view.transform, 0, 0, 1048, 116);
                Place(view.lockText.transform, view.lockOverlay.transform, 0, 0, 1048, 116);
            }

            var fields = game.tabRoots[1].GetComponentInChildren<ScrollRect>(true);
            Place(fields.transform, game.tabRoots[1].transform, 20, 0, 1040, 506);
            var research = game.tabRoots[2].transform;
            RefitButton(game.brushButton, research, 20, 10, 1040, 104);
            Price(game.brushButton, game.brushLabel);
            game.researchButtons = new Button[PaintGame.ResearchNames.Length];
            game.researchLabels = new Text[game.researchButtons.Length];
            for (int i = 0; i < game.researchButtons.Length; i++)
                game.researchButtons[i] = Action(research, "Research" + i, 20, 132 + 112 * i, 1040, 98,
                    PaintGame.ResearchNames[i], out game.researchLabels[i], Card);

            RefitButton(game.bulkButton, strip, 728, 12, 146, 102);
            game.dpsText = Label(strip, "Dps", 880, 12, 186, 102, "초당 0", 31);
            LayoutSkill(game.bombButton, strip, 460);
            LayoutSkill(game.rollerButton, strip, 590);
            if (game.galleryRoot) game.galleryRoot.parent.gameObject.SetActive(false);
        }

        static void LayoutSkill(SkillButtonView view, Transform strip, int x)
        {
            Place(view.transform, strip, x, 12, 102, 102);
            Place(view.transform.Find("Icon"), view.transform, 29, 7, 44, 44);
            Place(view.label.transform, view.transform, 1, 52, 100, 23);
            Place(view.sub.transform, view.transform, 1, 76, 100, 22);
            view.label.alignment = view.sub.alignment = TextAnchor.MiddleCenter;
            Fit(view.label, 20);
            Fit(view.sub, 18);
        }

        static void BuildLinks(PaintGame game, Transform hud, Transform canvas, Transform strip, Transform nav, Sprite rounded)
        {
            var rank = Action(hud, "RankBadge", 521, 20, 210, 64, "★ 스케치 1", out game.rankBadge, Violet);
            var settings = Action(hud, "Settings", 990, 20, 66, 64, "≡", out _, Card);
            game.boosterButton = Action(canvas, "Booster", 12, 356, 126, 126, "부스터", out game.boosterLabel, Violet);
            var workshop = Action(canvas, "WorkshopShortcut", 12, 496, 126, 126, "작업실", out _, Card);
            var mission = Action(canvas, "MissionShortcut", 942, 356, 126, 126, "미션", out _, Violet);
            var gallery = Action(canvas, "GalleryShortcut", 942, 496, 126, 126, "갤러리", out _, Card);
            ShortcutIcon(game.boosterButton, "paint");
            ShortcutIcon(workshop, "palette");
            ShortcutIcon(mission, "star");
            ShortcutIcon(gallery, "pipette");
            game.missionDot = Box(mission.transform, "Claimable", 96, 8, 20, 20, Pink, rounded).gameObject;
            game.missionDot.SetActive(false);

            var destinations = new[] { 1, 2, -1, 0, 3 };
            var labels = new[] { "미션", "작업실", "공방", "랭크/환생", "상점" };
            var widths = new[] { 190, 190, 244, 190, 190 };
            game.windowLinks = new Button[11];
            game.windowDestinations = new int[11];
            var shortcuts = new[] { rank, settings, workshop, mission, gallery, strip.Find("FieldButton").GetComponent<Button>() };
            shortcuts.CopyTo(game.windowLinks, 0);
            new[] { 0, 5, 2, 1, 4, 6 }.CopyTo(game.windowDestinations, 0);
            int x = 14;
            for (int i = 0; i < labels.Length; i++)
            {
                bool center = i == 2;
                var button = Action(nav, "Nav" + i, x, center ? 6 : 18, widths[i], center ? 110 : 92,
                    labels[i], out var label, center ? Gold : Card);
                if (center) { label.color = DarkInk; Fit(label, 48); }
                game.windowLinks[i + shortcuts.Length] = button;
                game.windowDestinations[i + shortcuts.Length] = destinations[i];
                x += widths[i] + 12;
            }
        }

        static void ShortcutIcon(Button button, string asset)
        {
            var icon = Paint(Node(button.transform, "Icon", 38, 10, 50, 50), Color.white, Item(asset), false);
            icon.preserveAspect = true;
            Place(button.transform.Find("Label"), button.transform, 3, 61, 120, 60);
            Fit(button.GetComponentInChildren<Text>(true), 29);
        }

        static void BuildRankAndShop(PaintGame game, Transform rank, Transform shop, Sprite rounded)
        {
            game.rankTabs = new Button[PaintGame.RankTiers.Length];
            for (int i = 0; i < game.rankTabs.Length; i++)
                game.rankTabs[i] = Action(rank, "Tier" + i, 5 + 188 * i, 6, 178, 74, PaintGame.RankTiers[i], out _, Violet);
            game.rankTierStatus = Label(rank, "TierStatus", 20, 98, 908, 130, "", 39);
            var current = Box(rank, "CurrentBadge", 26, 244, 432, 168, Card, rounded);
            var next = Box(rank, "NextBadge", 490, 244, 432, 168, Violet, rounded);
            game.currentRankBadge = Label(current, "Rank", 12, 4, 408, 160, "", 41);
            game.nextRankBadge = Label(next, "Rank", 12, 4, 408, 160, "", 41);
            Place(game.rankStatus.transform, rank, 24, 422, 900, 60);
            game.rankStatus.alignment = TextAnchor.MiddleCenter;
            Fit(game.rankStatus, 34);
            RefitButton(game.rankUpButton, rank, 84, 488, 780, 96);
            Label(rank, "RebirthTitle", 24, 660, 900, 80, "환생", 52);
            Place(game.prestigeStatus.transform, rank, 24, 748, 900, 92);
            game.prestigeStatus.alignment = TextAnchor.MiddleCenter;
            RefitButton(game.prestigeButton, rank, 84, 860, 780, 96);

            Place(game.soulStatus.transform, shop, 20, 14, 908, 100);
            game.soulStatus.alignment = TextAnchor.MiddleCenter;
            var shopIcons = new[] { "paint", "drop", "palette" };
            for (int i = 0; i < game.soulButtons.Length; i++)
            {
                var card = Box(shop, "UpgradeCard" + i, 20, 140 + i * 202, 908, 184, Card, rounded);
                var icon = Paint(Node(card, "Icon", 28, 38, 108, 108), Color.white, Item(shopIcons[i]), false);
                icon.preserveAspect = true;
                RefitButton(game.soulButtons[i], card, 152, 37, 724, 110);
            }
        }

        static void BuildMissions(PaintGame game, Transform body, Sprite rounded, Sprite fill)
        {
            game.missionTabs = new Button[2];
            game.missionPages = new GameObject[2];
            game.starSummary = Label(body, "StarSummary", 20, 97, 908, 55, "", 32);
            game.starFill = Bar(body, "StarMilestones", 24, 155, 900, 18, rounded, fill);
            for (int i = 0; i < 2; i++)
            {
                game.missionTabs[i] = Action(body, "MissionTab" + i, 10 + i * 470, 8, 458, 74,
                    i == 0 ? "미션" : "업적", out _, Violet);
                var page = Node(body, "MissionPage" + i, 0, 190, 948, 1064);
                game.missionPages[i] = page.gameObject;
                var rows = new PaintGame.GoalRow[PaintGame.GoalNames.Length];
                int starCount = i == 0 ? game.starTargets.Length : 0;
                var content = List(page, "Scroll", 0, 0, 948, 1064, (rows.Length + starCount) * 130 + 8);
                for (int j = 0; j < rows.Length; j++)
                    rows[j] = Goal(content, "Goal" + j, 4 + j * 130, rounded, fill);
                if (i == 0)
                {
                    game.missions = rows;
                    game.starGoals = new PaintGame.GoalRow[starCount];
                    for (int j = 0; j < starCount; j++)
                        game.starGoals[j] = Goal(content, "StarGoal" + j, 4 + (rows.Length + j) * 130, rounded, fill);
                }
                else game.achievements = rows;
            }
        }

        static PaintGame.GoalRow Goal(Transform content, string name, int y, Sprite rounded, Sprite fill)
        {
            var card = Box(content, name, 6, y, 936, 120, Card, rounded);
            return new PaintGame.GoalRow
            {
                label = Label(card, "Name", 22, 8, 470, 48, "", 34, TextAnchor.MiddleLeft),
                reward = Label(card, "Reward", 510, 8, 224, 48, "", 28),
                fill = Bar(card, "Progress", 22, 75, 678, 24, rounded, fill),
                claim = Action(card, "Claim", 750, 24, 164, 72, "받기", out _, Violet)
            };
        }

        static void BuildWorkshop(PaintGame game, Transform body, Sprite rounded, Sprite fill)
        {
            game.offlinePanel.SetActive(false);
            game.offlineRateLabel = Label(body, "Rate", 20, 50, 908, 90, "", 46);
            game.offlineTimeLabel = Label(body, "Time", 20, 176, 908, 70, "", 38);
            game.offlineFill = Bar(body, "Accumulated", 40, 266, 868, 32, rounded, fill);
            Place(game.offlineText.transform, body, 24, 350, 900, 110);
            RefitButton(game.offlineClaim, body, 84, 490, 780, 100);
        }

        static void BuildSettings(PaintGame game, Transform body)
        {
            RefitButton(game.soundButton, body, 42, 30, 864, 108);
            RefitButton(game.speedButton, body, 42, 164, 864, 108);
            game.eraseButton = Action(body, "EraseSave", 42, 360, 864, 108, "저장 데이터 지우기", out _,
                new Color(.61f, .22f, .36f));
        }

        static PaintGame.PictureRow[] BuildPictures(PaintGame game, Transform body, bool gallery)
        {
            var content = List(body, "Pictures", 0, 0, 948, 1234, game.pictures.Length * 102 + 8);
            var rows = new PaintGame.PictureRow[game.pictures.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = new PaintGame.PictureRow();
                Transform card;
                if (gallery)
                    card = Box(content, "Picture" + i, 8, 8 + 102 * i, 932, 94, Card, game.progressFill.transform.parent.GetComponent<Image>().sprite);
                else
                {
                    row.button = Action(content, "Picture" + i, 8, 8 + 102 * i, 932, 94, "", out var unused, Card);
                    unused.enabled = false;
                    card = row.button.transform;
                }
                row.name = Label(card, "Name", 100, 0, 416, 94, $"{i + 1} · {game.pictures[i].title}", 35, TextAnchor.MiddleLeft);
                row.state = Label(card, "State", 520, 0, 394, 94, "", 30);
                row.preview = Get<RawImage>(Node(card, "Preview", 14, 8, 66, 78).gameObject);
                row.preview.raycastTarget = false;
                rows[i] = row;
            }
            if (gallery)
                game.galleryEmpty = Label(body, "Empty", 24, 80, 900, 100, "완성한 그림이 없습니다", 38).gameObject;
            return rows;
        }

        static RectTransform List(Transform parent, string name, float x, float y, float w, float h, float contentHeight)
        {
            var viewport = Box(parent, name, x, y, w, h, Navy, null, true);
            var scroll = Get<ScrollRect>(viewport.gameObject);
            Get<RectMask2D>(viewport.gameObject);
            scroll.viewport = viewport;
            scroll.content = Node(viewport, "Content", 0, 0, w, Mathf.Max(h, contentHeight));
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55;
            return scroll.content;
        }

        static Image Bar(Transform parent, string name, float x, float y, float w, float h, Sprite rounded, Sprite fill)
        {
            var bg = Box(parent, name, x, y, w, h, new Color(.08f, .1f, .19f), rounded);
            var rect = Node(bg, "Fill", 0, 0, w, h);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = Paint(rect, Gold, fill, false);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillAmount = 0;
            return image;
        }

        static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var existing = parent.Find(name);
            return existing ? Place(existing, parent, x, y, w, h) : TL(name, parent, x, y, w, h);
        }

        static RectTransform Place(Transform obj, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)obj;
            if (rect.parent != parent) rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        static T Get<T>(GameObject obj) where T : Component
        {
            var existing = obj.GetComponent<T>();
            return existing ? existing : obj.AddComponent<T>();
        }

        static Image Paint(RectTransform rect, Color color, Sprite sprite, bool raycast)
        {
            var image = Get<Image>(rect.gameObject);
            image.sprite = sprite;
            image.color = color;
            image.type = sprite && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = raycast;
            return image;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite, bool raycast = false)
        {
            var rect = Node(parent, name, x, y, w, h);
            Paint(rect, color, sprite, raycast);
            return rect;
        }

        static Text Label(Transform parent, string name, float x, float y, float w, float h, string value, int size,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var existing = parent.Find(name);
            var label = existing ? existing.GetComponent<Text>() :
                Txt(parent, name, x, y, w, h, value, size, Color.white, alignment);
            Place(label.transform, parent, x, y, w, h);
            label.text = value;
            label.alignment = alignment;
            Fit(label, size);
            return label;
        }

        static Button Action(Transform parent, string name, float x, float y, float w, float h, string value,
            out Text label, Color color)
        {
            var existing = parent.Find(name);
            if (!existing) return Btn(parent, name, x, y, w, h, color, value, 34, Color.white, out label);
            var button = existing.GetComponent<Button>();
            RefitButton(button, parent, x, y, w, h);
            button.targetGraphic.color = color;
            label = button.GetComponentInChildren<Text>(true);
            label.text = value;
            return button;
        }

        static void RefitButton(Button button, Transform parent, float x, float y, float w, float h)
        {
            Place(button.transform, parent, x, y, w, h);
            var label = button.GetComponentInChildren<Text>(true);
            if (label) Place(label.transform, button.transform, 6, 0, w - 12, h);
        }

        static void Fit(Text label, int size)
        {
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(16, size);
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static void Price(Button button, Text label)
        {
            button.targetGraphic.color = Gold;
            label.color = DarkInk;
        }
    }
}
