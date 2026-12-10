
using System;
using UnityEngine;
using UnityEngine.UI;
using static PaintWorkshop.EditorTools.SceneBuilder;

namespace PaintWorkshop.EditorTools
{
    static class ProgressionScene
    {
        static readonly Color Surface = new Color(.23f, .18f, .29f);
        static readonly Color Accent = new Color(.47f, .29f, .73f);
        static readonly Color Ink = new Color(.93f, .89f, .97f);
        static readonly string[] TabNames = { "Tools", "Pictures", "Prestige" };

        internal static bool AddMissing(PaintGame game, Transform panel, Transform hud, Transform canvas)
        {
            var pictures = Pictures();
            bool changed = game.pictures == null || game.pictures.Length != pictures.Length;
            if (changed)
            {
                var previous = game.pictures ?? Array.Empty<PictureData>();
                for (int i = 0; i < Math.Min(previous.Length, pictures.Length); i++)
                    if (previous[i]) pictures[i] = previous[i];
                game.pictures = pictures;
            }

            if (!game.inspirationText)
            {
                game.inspirationText = Label(hud, "Inspiration", 390, 22, 275, 76, "영감 0");
                game.moneyText.rectTransform.sizeDelta = new Vector2(254, 76);
                game.titleText.rectTransform.anchoredPosition = new Vector2(676, -30);
                game.titleText.rectTransform.sizeDelta = new Vector2(380, 56);
                changed = true;
            }

            if (game.tabRoots == null || game.tabRoots.Length == 0)
            {
                BuildTabs(game, panel);
                changed = true;
            }
            else if (game.tabRoots.Length == TabNames.Length && game.tabButtons?.Length == TabNames.Length)
            {
                for (int i = 0; i < TabNames.Length; i++)
                {
                    var root = panel.Find(TabNames[i] + "Content");
                    var button = Find<Button>(panel, TabNames[i] + "Tab");
                    if (root && game.tabRoots[i] != root.gameObject)
                    {
                        game.tabRoots[i] = root.gameObject;
                        changed = true;
                    }
                    if (button && game.tabButtons[i] != button)
                    {
                        game.tabButtons[i] = button;
                        changed = true;
                    }
                }
            }

            if (game.pictureRows == null || game.pictureRows.Length != game.pictures.Length ||
                Array.Exists(game.pictureRows, row => row == null || !row.button || !row.preview || !row.name || !row.state))
            {
                BuildRows(game);
                changed = true;
            }

            if (!game.repaintButton)
            {
                var finish = (RectTransform)game.finishPanel.transform;
                finish.sizeDelta = new Vector2(760, 376);
                game.repaintButton = Action(finish, "RepaintButton", 20, 292, 340, 66, "다시 칠하기", out _);
                game.nextPictureButton = Action(finish, "NextPictureButton", 374, 292, 366, 66,
                    "다음 그림 열기", out game.nextPictureLabel);
                changed = true;
            }

            if (!game.confirmPanel)
            {
                BuildConfirm(game, canvas);
                changed = true;
            }
            return changed;
        }

        static void BuildTabs(PaintGame game, Transform panel)
        {
            var labels = new[] { "도구", "그림", "환생" };
            game.tabButtons = new Button[labels.Length];
            game.tabRoots = new GameObject[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                game.tabButtons[i] = Action(panel, TabNames[i] + "Tab", 20 + 350 * i, 164, 340, 56, labels[i], out _);
                game.tabButtons[i].interactable = i != 0;
                game.tabRoots[i] = TL(TabNames[i] + "Content", panel, 0, 228, 1080, 562).gameObject;
                game.tabRoots[i].SetActive(i == 0);
            }

            var tools = game.tabRoots[0].transform;
            foreach (var card in game.cards) MoveToContent((RectTransform)card.transform, tools);
            MoveToContent((RectTransform)game.brushButton.transform, tools);
            if (game.galleryRoot) game.galleryRoot.parent.gameObject.SetActive(false);

            var pictureRoot = game.tabRoots[1].transform;
            var target = TL("PictureScroll", pictureRoot, 20, 4, 1040, 538);
            Img(target, Surface, null, false).raycastTarget = true;
            var scroll = target.gameObject.AddComponent<ScrollRect>();
            target.gameObject.AddComponent<RectMask2D>();
            scroll.viewport = target;
            scroll.content = TL("Rows", target, 0, 0, 1040, 538);
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55;

            var prestige = game.tabRoots[2].transform;
            game.rankStatus = Label(prestige, "RankStatus", 28, 4, 635, 104, "스케치 1");
            game.prestigeStatus = Label(prestige, "PrestigeStatus", 28, 110, 635, 76, "환생 조건");
            if (game.rankUpButton)
            {
                var rect = (RectTransform)game.rankUpButton.transform;
                rect.name = "RankUpButton";
                rect.SetParent(prestige, false);
                rect.anchoredPosition = new Vector2(672, -16);
                rect.sizeDelta = new Vector2(388, 72);
                game.rankUpLabel.rectTransform.sizeDelta = rect.sizeDelta;
                game.rankUpLabel.text = "랭크업";
            }
            else
                game.rankUpButton = Action(prestige, "RankUpButton", 672, 16, 388, 72, "랭크업", out game.rankUpLabel);
            game.prestigeButton = Action(prestige, "PrestigeButton", 672, 110, 388, 72, "환생", out _);
            game.soulStatus = Label(prestige, "SoulStatus", 28, 204, 1024, 62, "예술혼 0");
            var upgrades = new[] { "시작 물감", "물방울 위력", "오프라인 시간" };
            game.soulButtons = new Button[upgrades.Length];
            game.soulLabels = new Text[upgrades.Length];
            for (int i = 0; i < upgrades.Length; i++)
                game.soulButtons[i] = Action(prestige, $"SoulUpgrade{i + 1}", 20, 275 + 80 * i, 1040, 70,
                    upgrades[i], out game.soulLabels[i]);
        }

        static void MoveToContent(RectTransform rect, Transform content)
        {
            var position = rect.anchoredPosition;
            rect.SetParent(content, false);
            rect.anchoredPosition = position + new Vector2(0, 164);
        }

        static void BuildRows(PaintGame game)
        {
            var scroll = game.tabRoots[1].GetComponentInChildren<ScrollRect>(true);
            var content = scroll.content;
            content.sizeDelta = new Vector2(1040, game.pictures.Length * 102 + 8);
            Array.Resize(ref game.pictureRows, game.pictures.Length);
            for (int i = 0; i < game.pictures.Length; i++)
            {
                var existing = content.Find($"Picture{i + 1}");
                var button = existing ? existing.GetComponent<Button>() : null;
                Text label;
                if (!button)
                    button = Action(content, $"Picture{i + 1}", 8, 8 + i * 102, 1024, 94, "", out label);
                else
                    label = Find<Text>(button.transform, "Label") ??
                        Label(button.transform, "Label", 96, 0, 500, 94, "");
                label.text = $"{i + 1} · {game.pictures[i].title}";
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.anchoredPosition = new Vector2(96, 0);
                label.rectTransform.sizeDelta = new Vector2(500, 94);
                var preview = Find<RawImage>(button.transform, "Preview") ??
                    TL("Preview", button.transform, 12, 5, 72, 84).gameObject.AddComponent<RawImage>();
                preview.raycastTarget = false;
                game.pictureRows[i] = new PaintGame.PictureRow
                {
                    button = button,
                    preview = preview,
                    name = label,
                    state = Find<Text>(button.transform, "State") ??
                        Label(button.transform, "State", 600, 0, 420, 94, i == 0 ? "칠하는 중" : "잠김")
                };
            }
        }

        static void BuildConfirm(PaintGame game, Transform canvas)
        {
            var overlay = Rect("ConfirmPanel", canvas, Vector2.zero, Vector2.one, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            Img(overlay, new Color(.08f, .06f, .11f, .72f), null, false).raycastTarget = true;
            var box = Rect("Dialog", overlay, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(880, 480));
            Img(box, Surface, null, false);
            game.confirmTitle = Txt(box, "Title", 32, 26, 816, 70, "", 50, Ink, TextAnchor.MiddleCenter);
            game.confirmBody = Txt(box, "Body", 40, 112, 800, 235, "", 34, Ink, TextAnchor.MiddleCenter);
            game.confirmNo = Btn(box, "Cancel", 32, 370, 394, 78, Surface, "취소", 34, Ink, out _);
            game.confirmYes = Action(box, "Confirm", 454, 370, 394, 78, "확인", out _);
            game.confirmPanel = overlay.gameObject;
            game.confirmPanel.SetActive(false);
        }

        static T Find<T>(Transform parent, string name) where T : Component
        {
            var child = parent.Find(name);
            return child ? child.GetComponent<T>() : null;
        }

        static Button Action(Transform parent, string name, float x, float y, float w, float h, string value, out Text label)
            => Btn(parent, name, x, y, w, h, Accent, value, 31, Color.white, out label);

        static Text Label(Transform parent, string name, float x, float y, float w, float h, string value)
            => Txt(parent, name, x, y, w, h, value, 31, Ink, TextAnchor.MiddleLeft);
    }
}
