using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        [Header("튜토리얼")]
        public RectTransform tutorialBubble;
        public Text tutorialText;
        public Image tutorialArrow;
        public Button tutorialSkip, tutorialReplay, tutorialRankNav;

        const int TutorialDone = 5;
        static readonly string[] TutorialLines =
        {
            "판을 문질러 칠해 보세요",
            "물감으로 물방울을 사 보세요",
            "물방울이 알아서 칠해요. 그림을 완성해 보세요",
            "물감 폭탄을 눌러 보세요",
            "랭크 창에서 랭크업!"
        };

        int tutorialStep, tutorialBrushTiles;
        bool tutorialPictureComplete, tutorialBombUsed;
        Sprite generatedArrow;
        Texture2D arrowTexture;

        void WireTutorial()
        {
            if (!tutorialBubble) return;
            arrowTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float halfWidth = y < 32 ? y * .9f : y < 60 ? 12 : 0;
                float edge = halfWidth - Mathf.Abs(x - 31.5f);
                if (edge >= 0) pixels[y * 64 + x] = edge < 2 || y >= 58
                    ? new Color32(76, 42, 30, 255) : new Color32(255, 211, 77, 255);
            }
            arrowTexture.SetPixels32(pixels);
            arrowTexture.Apply(false, true);
            generatedArrow = Sprite.Create(arrowTexture, new Rect(0, 0, 64, 64), Vector2.one * .5f);
            tutorialArrow.sprite = generatedArrow;
            tutorialSkip.onClick.AddListener(() => AdvanceTutorial(TutorialDone));
            tutorialReplay.onClick.AddListener(() =>
            {
                ResetTutorial();
                DebugCloseWindow();
                SaveProgress();
            });
        }

        void ReleaseTutorialArrow()
        {
            if (generatedArrow) Destroy(generatedArrow);
            if (arrowTexture) Destroy(arrowTexture);
        }

        void ResetTutorial()
        {
            tutorialStep = tutorialBrushTiles = 0;
            tutorialPictureComplete = tutorialBombUsed = false;
        }

        void TutorialBrushTile()
        {
            if (tutorialStep != 0) return;
            if (++tutorialBrushTiles >= 6) AdvanceTutorial(1);
            else SaveProgress();
        }

        void AdvanceTutorial(int step, bool save = true)
        {
            tutorialStep = step;
            if (step == 1)
            {
                double cost = PaintBalance.Cost(tools[0].baseCost, buyGrowth, own[0]);
                if (money < cost) money = cost;
            }
            if (step == 2 && tutorialPictureComplete) tutorialStep = 3;
            if (tutorialStep == 3 && tutorialBombUsed) tutorialStep = 4;
            if (tutorialStep == 4 && rank >= RankNames.Length - 1) tutorialStep = TutorialDone;
            if (save) SaveProgress();
        }

        void UpdateTutorial()
        {
            if (!tutorialBubble) return;
            var root = tutorialBubble.parent;
            bool visible = tutorialStep < TutorialDone && !WindowOpen && finishTimer <= 0 &&
                (!offlinePanel || !offlinePanel.activeSelf) &&
                (tutorialStep != 3 || pic + 1 >= Mathf.Max(3, balance.skillStart)) &&
                (tutorialStep != 4 || CanRank);
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;

            RectTransform target = tutorialStep == 1 ? (RectTransform)cards[0].buyButton.transform
                : tutorialStep == 3 ? (RectTransform)bombButton.transform
                : tutorialStep == 4 ? tutorialRankNav.transform as RectTransform : null;
            if (tutorialStep == 1)
            {
                if (activeListTab != 0 || !target.gameObject.activeInHierarchy)
                    target = tabButtons[0].transform as RectTransform;
                else if (listTitle)
                {
                    var viewport = listScrolls[0].viewport;
                    var center = target.TransformPoint(target.rect.center);
                    if (!viewport.rect.Contains(viewport.InverseTransformPoint(center)))
                        target = listUp.transform as RectTransform;
                }
            }

            Vector2 screen = target
                ? RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center))
                : (Vector2)cam.WorldToScreenPoint(board.position + Vector3.up * rows * cellSize * .18f);
            var container = (RectTransform)root;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screen, null, out var point);
            var bounds = container.rect;
            point.x = Mathf.Clamp(point.x, bounds.xMin + 42, bounds.xMax - 42);
            float pointerY = Mathf.Clamp(point.y + 42 + Mathf.Sin(Time.unscaledTime * 9) * 9,
                bounds.yMin + 38, bounds.yMax - 142);
            tutorialArrow.rectTransform.anchoredPosition = new Vector2(point.x, pointerY);
            float margin = tutorialBubble.rect.width * .5f + 18;
            tutorialBubble.anchoredPosition = new Vector2(Mathf.Clamp(point.x, bounds.xMin + margin, bounds.xMax - margin),
                pointerY + 76);
            tutorialText.text = TutorialLines[tutorialStep];
        }
    }
}
