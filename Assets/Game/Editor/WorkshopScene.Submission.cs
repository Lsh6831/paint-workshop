using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static PaintWorkshop.EditorTools.SceneBuilder;

namespace PaintWorkshop.EditorTools
{
    static partial class WorkshopScene
    {
        internal static bool RefreshSubmission(PaintGame game, Transform canvas, Sprite rounded)
        {
            bool changed = EnsureTutorial(game, canvas, rounded);
            changed |= EnsureGalleryPreview(game, rounded);
            changed |= RefreshRankEmblems(game);
            changed |= RefreshSkillIcon(game.bombButton, "bucket");
            changed |= RefreshSkillIcon(game.rollerButton, "roller");
            changed |= RefreshAtelierBackdrop(game);
            return changed;
        }

        static bool EnsureTutorial(PaintGame game, Transform canvas, Sprite rounded)
        {
            if (game.tutorialBubble && game.tutorialText && game.tutorialArrow &&
                game.tutorialSkip && game.tutorialReplay && game.tutorialRankNav) return false;
            var existing = canvas.Find("Tutorial");
            var root = existing ? (RectTransform)existing : Rect("Tutorial", canvas, Vector2.zero,
                Vector2.one, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            game.tutorialBubble = Box(root, "Bubble", 0, 0, 790, 98, Navy, rounded);
            game.tutorialBubble.anchorMin = game.tutorialBubble.anchorMax = game.tutorialBubble.pivot = Vector2.one * .5f;
            game.tutorialText = Label(game.tutorialBubble, "Message", 22, 4, 672, 90, "", 35);
            var arrow = Node(root, "Arrow", 0, 0, 70, 70);
            arrow.anchorMin = arrow.anchorMax = arrow.pivot = Vector2.one * .5f;
            game.tutorialArrow = Paint(arrow, Color.white, null, false);
            game.tutorialSkip = Action(game.tutorialBubble, "Skip", 710, 14, 66, 70, "✕", out _, Card);
            game.tutorialReplay = Action(game.eraseButton.transform.parent, "ReplayTutorial", 42, 500, 864, 108,
                "튜토리얼 다시 보기", out _, Violet);
            game.tutorialRankNav = game.windowLinks[9];
            root.gameObject.SetActive(false);
            return true;
        }

        static bool EnsureGalleryPreview(PaintGame game, Sprite rounded)
        {
            bool changed = false;
            foreach (var row in game.galleryRows)
            {
                if (row.button) continue;
                var card = row.preview.transform.parent.gameObject;
                var image = card.GetComponent<Image>();
                image.raycastTarget = true;
                row.button = Get<Button>(card);
                row.button.targetGraphic = image;
                changed = true;
            }
            if (game.galleryPreview && game.galleryPreviewClose && game.galleryPreviewTitle) return changed;
            var window = game.windows[4].root.transform;
            var detail = Box(window, "ArtworkDetail", 0, 0, 928, 1080, Navy, rounded, true);
            detail.anchorMin = detail.anchorMax = detail.pivot = Vector2.one * .5f;
            detail.anchoredPosition = Vector2.zero;
            game.galleryPreviewTitle = Label(detail, "Title", 35, 20, 766, 98, "", 42);
            game.galleryPreviewClose = Action(detail, "Close", 817, 28, 80, 80, "✕", out _, Card);
            float width = Mathf.Min(828, 850f * game.cols / game.rows);
            float height = width * game.rows / game.cols;
            game.galleryPreview = Get<RawImage>(Node(detail, "Artwork", (928 - width) / 2,
                135 + (850 - height) / 2, width, height).gameObject);
            game.galleryPreview.raycastTarget = false;
            detail.gameObject.SetActive(false);
            return true;
        }

        static Sprite SubmissionArt(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/" + name + ".png");

        static bool RefreshRankEmblems(PaintGame game)
        {
            bool changed = false;
            if (game.rankEmblems == null || game.rankEmblems.Length != game.rankTabs.Length)
            {
                game.rankEmblems = new Sprite[game.rankTabs.Length];
                changed = true;
            }
            for (int i = 0; i < game.rankTabs.Length; i++)
            {
                var sprite = SubmissionArt("rank_" + i);
                if (game.rankEmblems[i] != sprite)
                {
                    game.rankEmblems[i] = sprite;
                    changed = true;
                }
                var tab = game.rankTabs[i];
                var image = tab.transform.Find("RankEmblem")?.GetComponent<Image>();
                if (!image && !sprite) continue;
                if (image && image.sprite == sprite) continue;
                Paint(Node(tab.transform, "RankEmblem", 7, 17, 40, 40), Color.white, sprite, false).preserveAspect = true;
                tab.transform.Find("RankEmblem").gameObject.SetActive(sprite);
                var label = tab.GetComponentInChildren<Text>(true);
                Place(label.transform, tab.transform, sprite ? 49 : 0, 0, sprite ? 122 : 178, 74);
                changed = true;
            }
            if (!game.hudRankEmblem)
            {
                game.hudRankEmblem = game.rankBadge.transform.parent.Find("Emblem").GetComponent<Image>();
                changed = true;
            }
            changed |= EnsureRankCardEmblem(game.currentRankBadge, ref game.currentRankEmblem);
            changed |= EnsureRankCardEmblem(game.nextRankBadge, ref game.nextRankEmblem);
            return changed;
        }

        static bool EnsureRankCardEmblem(Text label, ref Image emblem)
        {
            if (emblem) return false;
            emblem = Paint(Node(label.transform.parent, "Emblem", 12, 47, 70, 70), Color.white, null, false);
            emblem.preserveAspect = true;
            emblem.enabled = false;
            return true;
        }

        static bool RefreshSkillIcon(SkillButtonView skill, string asset)
        {
            var sprite = Item(asset);
            if (!sprite) return false;
            var rect = (RectTransform)skill.transform.Find("Icon");
            var image = rect.GetComponent<Image>();
            if (image.sprite == sprite && image.preserveAspect && rect.sizeDelta == new Vector2(52, 52) &&
                rect.anchoredPosition == new Vector2(28, -5)) return false;
            Place(rect, skill.transform, 28, 5, 52, 52);
            image.sprite = sprite;
            image.preserveAspect = true;
            EditorUtility.SetDirty(image);
            return true;
        }

        static bool RefreshAtelierBackdrop(PaintGame game)
        {
            var renderer = game.board.parent.Find("AtelierBackdrop")?.GetComponent<SpriteRenderer>();
            if (!renderer) return false;
            var sprite = SubmissionArt("bg_atelier");
            bool custom = sprite;
            if (!custom) sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/ui-atelier.png");
            if (!sprite) return false;
            var size = sprite.bounds.size;
            var scale = new Vector3(game.screenWidth, 10.65f / size.y, 1);
            if (custom)
            {
                float fill = Mathf.Max(game.screenWidth / size.x, 10.65f / size.y);
                scale = new Vector3(fill, fill, 1);
            }
            if (renderer.sprite == sprite && renderer.transform.localScale == scale) return false;
            renderer.sprite = sprite;
            renderer.transform.localScale = scale;
            EditorUtility.SetDirty(renderer);
            return true;
        }
    }
}