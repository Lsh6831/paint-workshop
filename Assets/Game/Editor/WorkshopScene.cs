using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static PaintWorkshop.EditorTools.SceneBuilder;

namespace PaintWorkshop.EditorTools
{
    static partial class WorkshopScene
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
            bool existing = HasLayout(game);
            if (existing && game.listTitle) return RefreshIcons(game);
            var rounded = panel.GetComponent<Image>().sprite;
            var fillSprite = game.progressFill.sprite;
            BuildBrush(game);
            var strip = Box(canvas, "FieldControls", 0, 1064, 1080, 128, Navy, rounded, true);
            var nav = Box(canvas, "Navigation", 0, 1796, 1080, 124, Navy, rounded, true);
            if (!existing)
            {
                LayoutPanel(game, panel, canvas, strip, rounded);
                LayoutHud(game, hud, canvas, strip, rounded);

                BuildWindows(game, hud, canvas, strip, nav, rounded, fillSprite);
            }
            Polish(game, panel, hud, canvas, strip, nav, rounded);
            game.confirmPanel.transform.SetAsLastSibling();
            return true;
        }

        static void BuildWindows(PaintGame game, Transform hud, Transform canvas, Transform strip,
            Transform nav, Sprite rounded, Sprite fillSprite)
        {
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
        }

        static bool HasLayout(PaintGame game)
        {
            return game.brushTrail && game.brushCursor && game.brushCursor.sprite &&
                game.windows?.Length == Titles.Length && Array.TrueForAll(game.windows, frame => frame != null && frame.root && frame.close) &&
                game.windowLinks?.Length == 11 && Array.TrueForAll(game.windowLinks, link => link) &&
                game.fieldRows?.Length == game.pictures.Length && game.galleryRows?.Length == game.pictures.Length &&
                Array.TrueForAll(game.fieldRows, row => row != null && row.button && row.preview && row.name && row.state) &&
                Array.TrueForAll(game.galleryRows, row => row != null && row.preview && row.name && row.state) &&
                game.researchButtons != null && game.researchButtons.Length >= PaintGame.BaseResearchCount &&
                game.researchButtons[0] && game.researchButtons[1] && game.researchButtons[2] &&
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
            game.researchButtons = new Button[PaintGame.BaseResearchCount];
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

        static readonly Color Accent = new Color(.482f, .247f, .769f);
        static readonly Color Surface = new Color(.133f, .212f, .353f);
        static readonly Color Yellow = new Color(1f, .784f, .239f);
        static readonly Color Rose = new Color(1f, .373f, .635f);
        static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/" + name + ".png");

        static void Polish(PaintGame game, Transform panel, Transform hud, Transform canvas, Transform strip,
            Transform nav, Sprite rounded)
        {
            BuildAtelier(game);
            Place(strip, canvas, 0, 1081, 1080, 167);
            Place(nav, canvas, 0, 1788, 1080, 132);
            Bottom((RectTransform)nav, 0);
            nav.GetComponent<Image>().color = Accent;
            Stretch(Place(panel, canvas, 0, 1248, 1080, 462), 1248, 210);
            var info = Box(canvas, "ListInfo", 0, 1710, 1080, 78, Navy, null, true);
            Bottom(info, 132);
            PolishField(game, canvas, strip, rounded);
            PolishList(game, panel, info, rounded);
            PolishNavigation(game, nav);
            PolishHud(game, hud);

            var rankFrame = (RectTransform)game.rankTabs[0].transform.parent.parent;
            rankFrame.anchorMin = rankFrame.anchorMax = rankFrame.pivot = new Vector2(.5f, 0);
            rankFrame.anchoredPosition = new Vector2(0, 20);
            rankFrame.sizeDelta = new Vector2(996, 1140);
            rankFrame.Find("Ribbon").GetComponent<Image>().color = new Color(.18f, .44f, .75f);
            for (int i = 0; i < game.rankTabs.Length; i++)
            {
                float width = 940f / game.rankTabs.Length;
                var tab = game.rankTabs[i];
                RefitButton(tab, tab.transform.parent, 8 + width * i, 6, width - 8, 74);
                Fit(tab.GetComponentInChildren<Text>(true), 32);
            }
            foreach (var rows in new[] { game.missions, game.achievements, game.starGoals })
                foreach (var row in rows)
                {
                    var card = row.label.transform.parent;
                    card.GetComponent<Image>().color = Surface;
                    Place(row.label.transform, card, 22, 8, 474, 52);
                    Fit(row.label, 34);
                    var pill = Box(card, "RewardPill", 506, 12, 212, 42, Navy, rounded);
                    Place(row.reward.transform, pill, 5, 0, 202, 42);
                    Fit(row.reward, 28);
                    Place(row.fill.transform.parent, card, 22, 75, 696, 24);
                    row.claim.transition = Selectable.Transition.None;
                }

            game.finishPanel.transform.SetAsLastSibling();
            foreach (var window in game.windows) window.root.transform.SetAsLastSibling();
            Place(game.toastText.transform, canvas, 150, 174, 780, 54).SetAsLastSibling();
            Fit(game.toastText, 36);
            var dialog = (RectTransform)game.confirmPanel.transform.Find("Dialog");
            if (dialog) Paint(dialog, Surface, rounded, true);
            StyleCanvas(canvas);
        }

        static void Bottom(RectTransform rect, float inset)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(0, inset);
        }

        static void Stretch(RectTransform rect, float top, float bottom)
        {
            float x = rect.anchoredPosition.x;
            float width = rect.sizeDelta.x;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.up;
            rect.offsetMin = new Vector2(x, bottom);
            rect.offsetMax = new Vector2(x + width, -top);
        }

        static void PolishField(PaintGame game, Transform canvas, Transform strip, Sprite rounded)
        {
            var stripe = Box(strip, "PaintStripes", 0, 0, 1080, 44, Color.white, StripeSprite());
            stripe.SetAsFirstSibling();
            var field = strip.Find("FieldButton").GetComponent<Button>();
            RefitButton(field, strip, 295, 0, 490, 44);
            field.targetGraphic.color = new Color(.84f, .34f, .08f);
            Place(game.titleText.transform, field.transform, 44, 0, 430, 44);
            Fit(game.titleText, 30);
            Paint(Node(field.transform, "PictureIcon", 14, 7, 30, 30), Color.white, Item("palette"), false).preserveAspect = true;
            RefitButton(game.bulkButton, canvas, 949, 1007, 122, 55);
            game.bulkButton.targetGraphic.color = Rose;
            Fit(game.bulkLabel, 30);
            var skills = new[] { game.bombButton, game.rollerButton };
            for (int i = 0; i < skills.Length; i++)
            {
                var skill = skills[i];
                LayoutSkill(skill, strip, 228 + 134 * i);
                Place(skill.transform, strip, 228 + 134 * i, 51, 108, 108);
                skill.button.targetGraphic.color = Surface;
                Place(skill.transform.Find("Icon"), skill.transform, 28, 5, 52, 52);
                Place(skill.cooldown.transform, skill.transform, 28, 5, 52, 52).SetSiblingIndex(1);
                Place(skill.label.transform, skill.transform, 2, 56, 104, 23);
                Place(skill.sub.transform, skill.transform, 2, 80, 104, 23);
                skill.key = (i + 1).ToString();
            }
            game.lockedSlots = new Button[3];
            for (int i = 0; i < game.lockedSlots.Length; i++)
            {
                var slot = Action(strip, "LockedSlot" + i, 496 + 134 * i, 51, 108, 108, "", out _, Surface);
                Box(slot.transform, "Diamonds", 8, 8, 92, 92, Color.white, DiamondSprite());
                Box(slot.transform, "Lock", 33, 33, 42, 42, Color.white, LockSprite());
                game.lockedSlots[i] = slot;
            }
        }

        static void PolishList(PaintGame game, Transform panel, Transform info, Sprite rounded)
        {
            var header = Box(panel, "ListHeader", 0, 0, 1080, 62, Accent, null, true);
            game.listTitle = Label(header, "Title", 22, 0, 650, 62, "▶ 도구", 37, TextAnchor.MiddleLeft);
            game.listFilters = new[]
            {
                Action(header, "AllTools", 911, 7, 70, 46, "▦", out _, Surface),
                Action(header, "UnlockedTools", 992, 7, 70, 46, "✓", out _, Surface)
            };
            game.listUp = Action(info, "Up", 12, 8, 70, 58, "▲", out _, Rose);
            game.listDown = Action(info, "Down", 92, 8, 70, 58, "▼", out _, Rose);
            var rate = Box(info, "Rate", 179, 8, 460, 58, Surface, rounded);
            Paint(Node(rate, "Icon", 14, 8, 42, 42), Color.white, Item("pipette"), false).preserveAspect = true;
            Place(game.dpsText.transform, rate, 62, 0, 384, 58);
            Fit(game.dpsText, 30);

            var tabIcons = new[] { "drop", "palette", "pipette" };
            var tabX = new[] { 678, 946, 812 };
            game.listScrolls = new ScrollRect[game.tabRoots.Length];
            for (int i = 0; i < game.tabRoots.Length; i++)
            {
                var tab = game.tabButtons[i];
                RefitButton(tab, info, tabX[i], 7, 120, 62);
                PlaceIcon(tab, Item(tabIcons[i]), 120, 62, 28, 18);
                tab.transition = Selectable.Transition.None;
                var root = game.tabRoots[i].transform;
                Stretch(Place(root, panel, 0, 67, 1080, 389), 67, 5);
                if (i == 2)
                {
                    var content = List(root, "ResearchList", 12, 0, 1056, 389, 490);
                    RefitButton(game.brushButton, content, 12, 8, 1032, 104);
                    for (int j = 0; j < game.researchButtons.Length; j++)
                        RefitButton(game.researchButtons[j], content, 12, 128 + 114 * j, 1032, 100);
                }
                var scroll = root.GetComponentInChildren<ScrollRect>(true);
                game.listScrolls[i] = scroll;
                Stretch((RectTransform)scroll.transform, 0, 0);
            }

            var tools = game.listScrolls[0].content;
            tools.sizeDelta = new Vector2(tools.sizeDelta.x, game.cards.Length * PaintGame.ToolRowStride + 12);
            for (int i = 0; i < game.cards.Length; i++)
            {
                var row = game.cards[i];
                Place(row.transform, tools, 6, 6 + i * PaintGame.ToolRowStride, 1044, 130);
                row.GetComponent<Image>().color = Surface;
                var icon = Box(row.transform, "IconBox", 12, 12, 104, 104, Navy, rounded);
                Place(row.icon.transform, icon, 9, 9, 86, 86);
                Place(row.nameText.transform, row.transform, 132, 8, 540, 46);
                Place(row.statsText.transform, row.transform, 132, 56, 338, 66);
                Fit(row.nameText, 34);
                Fit(row.statsText, 24);
                RefitButton(row.buyButton, row.transform, 692, 13, 333, 104);
                row.buyButton.transition = Selectable.Transition.None;
                row.buyText.color = Color.white;
                Place(row.buyText.transform, row.buyButton.transform, 10, 3, 239, 60);
                Fit(row.buyText, 37);
                row.buyLevel = Label(row.buyButton.transform, "Level", 14, 60, 305, 35, "", 26);
                Place(row.buyQuantity.transform.parent, row.buyButton.transform, 251, 5, 76, 39);
                Place(row.buyQuantity.transform, row.buyQuantity.transform.parent, 0, 0, 76, 39);
                row.buyQuantity.transform.parent.GetComponent<Image>().color = new Color(.065f, .05f, .08f);
                RefitButton(row.upgradeButton, row.transform, 475, 71, 197, 46);
                row.upgradeButton.targetGraphic.color = new Color(.17f, .39f, .72f);
                row.upgradeText.color = Color.white;
                Fit(row.upgradeText, 23);
                Place(row.lockOverlay.transform, row.transform, 123, 53, 554, 64);
                row.lockOverlay.GetComponent<Image>().color = new Color(.23f, .25f, .30f);
                Place(row.lockText.transform, row.lockOverlay.transform, 9, 0, 536, 64);
                row.lockText.alignment = TextAnchor.MiddleLeft;
                Fit(row.lockText, 27);
                row.lockOverlay.transform.SetAsLastSibling();
            }
        }

        /// <summary>Art/UI에 새 아이콘 파일이 생기면 이미 만든 씬의 버튼 아이콘만 바꾼다.</summary>
        static bool RefreshIcons(PaintGame game)
        {
            bool changed = false;
            void Set(Button button, string name)
            {
                if (!button) return;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/" + name + ".png");
                var icon = button.transform.Find("Icon");
                var image = icon ? icon.GetComponent<Image>() : null;
                if (!sprite || !image || image.sprite == sprite) return;
                image.sprite = sprite;
                image.preserveAspect = true;
                EditorUtility.SetDirty(image);
                changed = true;
            }
            var nav = new[] { "nav_mission", "nav_workshop", "nav_studio", "nav_rank", "nav_shop" };
            for (int i = 0; i < nav.Length && i + 6 < game.windowLinks.Length; i++) Set(game.windowLinks[i + 6], nav[i]);
            Set(game.boosterButton, "side_booster");
            if (game.windowLinks.Length > 4)
            {
                Set(game.windowLinks[2], "side_piggy");
                Set(game.windowLinks[3], "nav_mission");
                Set(game.windowLinks[4], "side_gallery");
            }
            return changed;
        }

        static Sprite UiIcon(string name, string fallback)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/" + name + ".png");
            return sprite ? sprite : Item(fallback);
        }

        static void PlaceIcon(Button button, Sprite sprite, int width, int height, int size, int fontSize)
        {
            Paint(Node(button.transform, "Icon", (width - size) / 2, 5, size, size), Color.white, sprite, false).preserveAspect = true;
            var label = button.GetComponentInChildren<Text>(true);
            Place(label.transform, button.transform, 3, size + 5, width - 6, height - size - 7);
            Fit(label, fontSize);
        }

        static void PolishNavigation(PaintGame game, Transform nav)
        {
            var names = new[] { "nav_mission", "nav_workshop", "nav_studio", "nav_rank", "nav_shop" };
            var fallback = new[] { "star", "paint", "palette", "blot", "bucket" };
            var labels = new[] { "미션", "작업실", "공방", "랭크", "상점" };
            var colors = new[] { new Color(.18f, .53f, .28f), Surface, Yellow, Accent, Surface };
            for (int i = 0; i < names.Length; i++)
            {
                var button = game.windowLinks[i + 6];
                bool center = i == 2;
                int size = center ? 124 : 110;
                RefitButton(button, nav, 108 + i * 216 - size / 2, center ? 0 : 11, size, size);
                button.GetComponentInChildren<Text>(true).text = labels[i];
                button.GetComponentInChildren<Text>(true).color = Color.white;
                button.targetGraphic.color = colors[i];
                if (center)
                {
                    var image = (Image)button.targetGraphic;
                    image.sprite = Art("circle");
                    image.type = Image.Type.Simple;
                    Box(button.transform, "Ring", 0, 0, size, size, new Color(.65f, .35f, .07f), Art("ring")).SetAsFirstSibling();
                }
                PlaceIcon(button, UiIcon(names[i], fallback[i]), size, size, center ? 63 : 56, 25);
            }
            var red = new Color(1f, .18f, .23f);
            game.navMissionDot = Box(game.windowLinks[6].transform, "Claimable", 86, 4, 21, 21, red, Art("circle")).gameObject;
            var sideCanvas = game.boosterButton.transform.parent;
            var buttons = new[] { game.boosterButton, game.windowLinks[2], game.windowLinks[3], game.windowLinks[4] };
            var sides = new[] { "side_booster", "side_piggy", "nav_mission", "side_gallery" };
            var sideFallback = new[] { "paint", "palette", "star", "pipette" };
            for (int i = 0; i < buttons.Length; i++)
            {
                RefitButton(buttons[i], sideCanvas, i < 2 ? 9 : 956, 356 + 129 * (i % 2), 115, 115);
                PlaceIcon(buttons[i], UiIcon(sides[i], sideFallback[i]), 115, 115, 48, 25);
            }
            Paint(Place(game.missionDot.transform, buttons[2].transform, 88, 4, 21, 21), red, Art("circle"), false)
                .transform.SetAsLastSibling();
            game.navMissionDot.SetActive(false);
        }

        static void PolishHud(PaintGame game, Transform hud)
        {
            Box(hud, "ResourceBar", 0, 0, 1080, 78, Navy, null, true).SetAsFirstSibling();
            Place(game.inspirationText.transform, hud, 311, 13, 175, 56);
            Place(game.moneyText.transform, hud, 76, 13, 183, 56);
            Place(game.soulHud.transform, hud, 791, 13, 190, 56);
            RefitButton(game.windowLinks[1], hud, 990, 11, 66, 56);
            var rank = game.windowLinks[0];
            RefitButton(rank, hud, 463, 67, 154, 63);
            rank.targetGraphic.color = Accent;
            Place(game.rankBadge.transform, rank.transform, 5, 27, 144, 36);
            Fit(game.rankBadge, 25);
            Paint(Node(rank.transform, "Emblem", 48, -23, 58, 58), Color.white, Item("palette"), false).preserveAspect = true;
            Place(game.progressFill.transform.parent, hud, 24, 91, 411, 15);
            Place(game.bossFill.transform.parent, hud, 24, 113, 411, 6);
            Place(game.percentText.transform, hud, 24, 121, 411, 26);
            Place(game.timeText.transform, hud, 645, 99, 411, 37);
        }

        static Sprite StripeSprite()
        {
            var colors = new[]
            {
                new Color(.85f, .22f, .34f), new Color(.95f, .52f, .16f), Yellow,
                new Color(.25f, .74f, .45f), new Color(.25f, .56f, .85f), Accent
            };
            return GeneratedUiSprite("ui-paint-stripes", 540, 22, (x, y) =>
            {
                int diagonal = x + y;
                return diagonal % 18 < 10 && y > 1 && y < 20 ? colors[diagonal / 18 % colors.Length] : Navy;
            });
        }

        static Sprite DiamondSprite() => GeneratedUiSprite("ui-slot-diamonds", 64, 64, (x, y) =>
        {
            int distance = Mathf.Abs(x % 16 - 8) + Mathf.Abs(y % 16 - 8);
            return distance >= 5 && distance <= 6 ? new Color(.32f, .43f, .63f, .55f) : Color.clear;
        });

        static Sprite LockSprite() => GeneratedUiSprite("ui-slot-lock", 32, 32, (x, y) =>
        {
            bool body = x >= 4 && x <= 27 && y >= 3 && y <= 17;
            bool keyhole = x >= 14 && x <= 17 && y >= 8 && y <= 13;
            float radius = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 20));
            bool shackle = (y >= 20 && radius >= 6 && radius <= 10) ||
                (y >= 17 && y < 20 && (x >= 6 && x <= 9 || x >= 22 && x <= 25));
            return (body && !keyhole) || shackle ? new Color(.81f, .87f, .97f) : Color.clear;
        });

        static void BuildAtelier(PaintGame game)
        {
            var wall = new Color(.43f, .27f, .24f);
            var window = new Color(.48f, .62f, .66f);
            var sprite = GeneratedUiSprite("ui-atelier", 360, 400, (x, y) =>
            {
                if (y < 46)
                    return (y + x / 18) % 14 < 2 ? new Color(.31f, .18f, .15f) : new Color(.42f, .26f, .21f);
                if (y < 54) return new Color(.32f, .19f, .16f);
                int pane = x < 180 ? x - 9 : 350 - x;
                if (pane >= 0 && pane < 42 && y >= 205 && y < 330)
                {
                    if (pane < 4 || pane > 37 || Mathf.Abs(pane - 20) <= 1 ||
                        y < 210 || y > 325 || Mathf.Abs(y - 266) <= 2) return wall;
                    return Color.Lerp(window, new Color(.84f, .78f, .58f), (330 - y) / 125f);
                }
                return Color.Lerp(wall, new Color(.69f, .51f, .39f), (y - 54) / 346f);
            });
            var world = game.board.parent;
            var existing = world.Find("AtelierBackdrop");
            var position = new Vector3(0, 3.75f, 0);
            var scale = new Vector2(game.screenWidth, 10.65f / sprite.bounds.size.y);
            if (!existing) Quad("AtelierBackdrop", world, position, scale, Color.white, -4, sprite);
        }

        static void StyleCanvas(Transform canvas)
        {
            foreach (var label in canvas.GetComponentsInChildren<Text>(true)) StyleLabel(label);
            foreach (var image in canvas.GetComponentsInChildren<Image>(true))
            {
                if (!image.sprite || image.type == Image.Type.Filled ||
                    (!image.GetComponent<Button>() && image.type != Image.Type.Sliced)) continue;
                var outline = Get<Outline>(image.gameObject);
                outline.effectColor = new Color(.055f, .045f, .095f);
                outline.effectDistance = new Vector2(3, -3);
                var shadow = Node(image.transform, "BottomShadow", 0, 0, 0, 0);
                shadow.anchorMin = new Vector2(0, 0);
                shadow.anchorMax = new Vector2(1, 0);
                shadow.offsetMin = new Vector2(5, -6);
                shadow.offsetMax = new Vector2(-5, 0);
                Paint(shadow, new Color(.055f, .045f, .095f), null, false);
                shadow.SetAsFirstSibling();
            }
        }

        static void StyleLabel(Text label)
        {
            label.fontStyle = FontStyle.Bold;
            var outline = Get<Outline>(label.gameObject);
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2, -2);
        }
    }
}
