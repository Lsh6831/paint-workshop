using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PaintWorkshop.EditorTools.SceneBuilder;

namespace PaintWorkshop.EditorTools
{
    static class SceneUpgrader
    {
        [MenuItem("Paint Workshop/씬에 새 기능 오브젝트 추가")]
        static void UpgradeOpenMain()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/Main.unity")
            {
                Debug.LogWarning("편집 모드에서 Main 씬을 활성화하세요.");
                return;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var game = root.GetComponentInChildren<PaintGame>(true);
                if (!game) continue;
                if (AddMissing(game))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        Debug.LogError("Main 씬을 저장하지 못했습니다.");
                }
                return;
            }
            Debug.LogWarning("Main 씬에서 PaintGame을 찾지 못했습니다.");
        }

        static T Existing<T>(Transform parent, string name) where T : Component
        {
            var child = parent.Find(name);
            return child ? child.GetComponent<T>() : null;
        }

        internal static bool AddMissing(PaintGame game)
        {
            bool changed = false;
            var hud = game.progressFill.transform.parent.parent;
            var panel = game.soundButton.transform.parent;
            var canvas = game.canvasScaler.transform;
            SetUiStyle(game.font, panel.GetComponent<Image>().sprite);

            if (!game.bossFill)
            {
                var track = Existing<Image>(hud, "BossTimerBar");
                if (!track)
                {
                    track = Img(TL("BossTimerBar", hud, 24, 135, 1032, 7), new Color(.24f, .08f, .12f), null, false);
                    track.gameObject.SetActive(false);
                }
                game.bossFill = Existing<Image>(track.transform, "Fill");
                if (!game.bossFill)
                {
                    var fill = Rect("Fill", track.transform, Vector2.zero, Vector2.one, Vector2.one * .5f, Vector2.zero, Vector2.zero);
                    var sprite = game.progressFill.sprite;
                    game.bossFill = Img(fill, new Color(1f, .24f, .32f), sprite, false);
                    game.bossFill.type = Image.Type.Filled;
                    game.bossFill.fillMethod = Image.FillMethod.Horizontal;
                }
                changed = true;
            }
            if (!game.toastText)
            {
                game.toastText = Existing<Text>(hud, "Toast");
                if (!game.toastText)
                {
                    game.toastText = Txt(hud, "Toast", 140, 174, 800, 52, "시간 초과", 36,
                        new Color(1f, .85f, .52f), TextAnchor.MiddleCenter);
                    game.toastText.gameObject.AddComponent<Outline>();
                    game.toastText.gameObject.SetActive(false);
                }
                changed = true;
            }
            if (!game.bulkButton || !game.bulkLabel)
            {
                if (!game.bulkButton) game.bulkButton = Existing<Button>(panel, "BulkButton");
                if (!game.bulkButton)
                    game.bulkButton = Btn(panel, "BulkButton", 820, -54, 240, 48, new Color(.28f, .22f, .34f),
                        "×1", 28, Color.white, out game.bulkLabel);
                if (!game.bulkLabel)
                {
                    var buttonRect = (RectTransform)game.bulkButton.transform;
                    game.bulkLabel = Existing<Text>(buttonRect, "Label");
                    if (!game.bulkLabel)
                        game.bulkLabel = Txt(buttonRect, "Label", 0, 0, buttonRect.rect.width, buttonRect.rect.height,
                            "×1", 28, Color.white, TextAnchor.MiddleCenter);
                }
                changed = true;
            }
            if (!game.offlinePanel || !game.offlineText || !game.offlineClaim)
            {
                var popup = game.offlinePanel ? game.offlinePanel.transform : canvas.Find("OfflinePopup");
                if (!popup)
                {
                    var rect = Rect("OfflinePopup", canvas, Vector2.one * .5f, Vector2.one * .5f,
                        Vector2.one * .5f, Vector2.zero, new Vector2(820, 280));
                    Img(rect, new Color(.16f, .12f, .20f, .98f), null, false).raycastTarget = true;
                    popup = rect;
                    popup.gameObject.SetActive(false);
                }
                game.offlinePanel = popup.gameObject;
                if (!game.offlineText) game.offlineText = Existing<Text>(popup, "Reward");
                if (!game.offlineText)
                    game.offlineText = Txt(popup, "Reward", 30, 36, 760, 116, "자리 비운 사이 칠한 물감 +0",
                        42, Color.white, TextAnchor.MiddleCenter);
                if (!game.offlineClaim) game.offlineClaim = Existing<Button>(popup, "Claim");
                if (!game.offlineClaim)
                    game.offlineClaim = Btn(popup, "Claim", 260, 172, 300, 72, new Color(.37f, .69f, .28f),
                        "받기", 36, Color.white, out _);
                changed = true;
            }
            foreach (var tile in game.tiles)
            {
                if (!tile || tile.markRenderer) continue;
                tile.markRenderer = Existing<SpriteRenderer>(tile.transform, "Mark");
                if (!tile.markRenderer)
                {
                    tile.markRenderer = Quad("Mark", tile.transform, Vector3.zero, Vector2.one * .94f,
                        Color.white, 4, game.ringSprite);
                    tile.markRenderer.enabled = false;
                }
                EditorUtility.SetDirty(tile);
                changed = true;
            }
            changed |= ProgressionScene.AddMissing(game, panel, hud, canvas);
            var title = game.titleText;
            if (title && (title.horizontalOverflow != HorizontalWrapMode.Overflow ||
                !title.resizeTextForBestFit || title.resizeTextMinSize != 24))
            {
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 24;
                changed = true;
            }
            var combo = game.comboText;
            if (combo && (combo.rectTransform.anchoredPosition != ComboPosition ||
                combo.fontSize != ComboFontSize || combo.resizeTextMaxSize != ComboFontSize))
            {
                combo.rectTransform.anchoredPosition = ComboPosition;
                combo.rectTransform.sizeDelta = new Vector2(420, 44);
                combo.fontSize = ComboFontSize;
                combo.resizeTextMaxSize = ComboFontSize;
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(game);
            return changed;
        }
    }
}
