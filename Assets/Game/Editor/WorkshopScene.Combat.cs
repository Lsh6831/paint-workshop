using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop.EditorTools
{
    static partial class WorkshopScene
    {
        internal static bool RefreshCombat(PaintGame game, Transform hud, Transform canvas, Sprite rounded)
        {
            bool changed = EnsureCritResearch(game);
            changed |= EnsureToolInfo(game, canvas, rounded);
            changed |= EnsureCombatHud(game, hud, rounded);
            foreach (var card in game.cards)
            {
                if (card.infoButton && card.levelFill) continue;
                var iconBox = (RectTransform)card.icon.transform.parent;
                var iconBackground = iconBox.GetComponent<Image>();
                iconBackground.raycastTarget = true;
                card.icon.raycastTarget = false;
                card.infoButton = Get<Button>(iconBox.gameObject);
                card.infoButton.targetGraphic = iconBackground;
                Place(card.statsText.transform, card.transform, 132, 42, 390, 81);
                Fit(card.statsText, 24);
                Place(card.nameText.transform, card.transform, 132, 3, 540, 40);
                RefitButton(card.upgradeButton, card.transform, 529, 71, 150, 46);
                Fit(card.upgradeText, 22);
                card.levelFill = Bar(card.buyButton.transform, "LevelProgress", 14, 96, 305, 5,
                    null, game.progressFill.sprite);
                card.levelFill.color = new Color(.35f, .82f, .56f);
                EditorUtility.SetDirty(card);
                changed = true;
            }
            return changed;
        }

        static bool EnsureCritResearch(PaintGame game)
        {
            int count = PaintGame.ResearchNames.Length;
            bool changed = false;
            if (game.researchButtons.Length != count || game.researchLabels.Length != count)
            {
                Array.Resize(ref game.researchButtons, count);
                Array.Resize(ref game.researchLabels, count);
                changed = true;
            }
            var content = game.listScrolls[2].content;
            for (int i = PaintGame.BaseResearchCount; i < count; i++)
            {
                if (game.researchButtons[i] && game.researchLabels[i]) continue;
                game.researchButtons[i] = Action(content, "Research" + i, 12, 128 + 114 * i, 1032, 100,
                    PaintGame.ResearchNames[i], out game.researchLabels[i], Card);
                Fit(game.researchLabels[i], 34);
                StyleLabel(game.researchLabels[i]);
                changed = true;
            }
            float height = 128 + 114 * count;
            if (content.sizeDelta.y < height)
            {
                content.sizeDelta = new Vector2(content.sizeDelta.x, height);
                changed = true;
            }
            return changed;
        }

        static bool EnsureToolInfo(PaintGame game, Transform canvas, Sprite rounded)
        {
            if (game.toolInfo != null && game.toolInfo.root && game.toolInfo.close && game.toolInfoIcon &&
                game.toolInfoTitle && game.toolInfoDescription && game.toolInfoStats && game.toolInfoMilestones) return false;

            var overlay = Node(canvas, "ToolInfo", 0, 0, 1080, 1920);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.pivot = Vector2.one * .5f;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            Paint(overlay, new Color(.025f, .035f, .09f, .8f), null, true);
            var frame = Box(overlay, "Frame", 0, 0, 780, 590, Navy, rounded, true);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
            frame.anchoredPosition = Vector2.zero;
            var ribbon = Box(frame, "Ribbon", 16, 16, 748, 76, Violet, rounded);
            game.toolInfoTitle = Label(ribbon, "Title", 85, 0, 578, 76, "", 42);
            var close = Action(ribbon, "Close", 666, 8, 72, 60, "✕", out _, Card);
            game.toolInfo = new PaintGame.WindowFrame { root = overlay.gameObject, close = close };
            var icon = Box(frame, "IconBox", 302, 109, 176, 176, Card, rounded);
            game.toolInfoIcon = Paint(Node(icon, "Icon", 12, 12, 152, 152), Color.white, null, false);
            game.toolInfoIcon.preserveAspect = true;
            game.toolInfoDescription = Label(frame, "Description", 42, 296, 696, 76, "", 32);
            game.toolInfoStats = Label(frame, "Stats", 42, 376, 696, 49, "", 34);
            var milestones = Box(frame, "MilestoneList", 42, 438, 696, 130, Card, rounded);
            game.toolInfoMilestones = Label(milestones, "Milestones", 35, 8, 626, 114, "", 30, TextAnchor.MiddleLeft);
            foreach (var label in frame.GetComponentsInChildren<Text>(true)) StyleLabel(label);
            overlay.gameObject.SetActive(false);
            return true;
        }

        static bool EnsureCombatHud(PaintGame game, Transform hud, Sprite rounded)
        {
            if (game.fieldPaintRateText && game.boosterPillText && game.researchPillText) return false;
            var rate = Box(hud, "FieldPaintRate", 354, 134, 372, 45, Navy, rounded);
            game.fieldPaintRateText = Label(rate, "Value", 8, 0, 356, 45, "초당 물감 0", 36);
            game.fieldPaintRateText.color = Gold;
            var booster = Box(hud, "ActiveBooster", 88, 140, 254, 34, Violet, rounded);
            game.boosterPillText = Label(booster, "Value", 6, 0, 242, 34, "", 24);
            var research = Box(hud, "ActiveResearch", 738, 140, 254, 34, Violet, rounded);
            game.researchPillText = Label(research, "Value", 6, 0, 242, 34, "", 24);
            StyleLabel(game.fieldPaintRateText);
            StyleLabel(game.boosterPillText);
            StyleLabel(game.researchPillText);
            booster.gameObject.SetActive(false);
            research.gameObject.SetActive(false);
            return true;
        }
    }
}
