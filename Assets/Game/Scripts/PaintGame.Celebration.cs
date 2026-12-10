using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        const float CelebrationDuration = 1.35f;
        bool celebrating, confettiBurst;
        float celebrationTime;
        int celebrationFrame, celebrationEndedFrame = -1, celebrationOrigin, starsChimed;
        Vector2[] starPositions;

        void StartCelebration(int lastTile)
        {
            celebrating = true;
            celebrationFrame = Time.frameCount;
            celebrationTime = 0;
            celebrationOrigin = lastTile;
            starsChimed = 0;
            confettiBurst = false;
            foreach (var tile in tiles) tile.pop = 0;
            if (repaintButton) repaintButton.gameObject.SetActive(false);
            if (nextPictureButton) nextPictureButton.gameObject.SetActive(false);
            if (finishStars != null && starPositions == null)
            {
                starPositions = new Vector2[finishStars.Length];
                for (int i = 0; i < finishStars.Length; i++)
                    starPositions[i] = finishStars[i].rectTransform.anchoredPosition;
            }
        }

        void UpdateCelebration()
        {
            if (!celebrating) return;
            bool tap = Input.touchCount > 0 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            celebrationTime += Time.unscaledDeltaTime;
            if (celebrationTime >= CelebrationDuration || (tap && Time.frameCount != celebrationFrame))
            {
                ResetCelebration();
                celebrationEndedFrame = Time.frameCount;
                ShowFinishResult(true);
                if (repaintButton) repaintButton.gameObject.SetActive(true);
                RefreshProgression();
                return;
            }

            if (!confettiBurst && celebrationTime >= .25f)
            {
                confettiBurst = true;
                Vector2 center = board.position;
                for (int i = 0; i < 64; i++)
                {
                    var color = tiles[Random.Range(0, tiles.Length)].color;
                    Spark(center + Random.insideUnitCircle * 2f, color, 8f, .09f, true);
                }
            }
            if (celebrationTime >= .43f) ShowFinishResult(false);
        }

        void UpdateCelebrationTile(Tile tile)
        {
            if (!celebrating) return;
            float distance = Vector2.Distance(CellCenter(celebrationOrigin), CellCenter(tile.index)) / cellSize;
            float phase = (celebrationTime - .08f - distance * .028f) / .24f;
            tile.pop = phase > 0 && phase < 1 ? Mathf.Sin(phase * Mathf.PI) : 0;
        }

        void ShowFinishResult(bool final)
        {
            if (finishPanel && !finishPanel.activeSelf) finishPanel.SetActive(true);
            if (finishBonus)
                finishBonus.text = "완성 보너스 +" + Fmt(bonus * (final ? 1f :
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.43f, 1.23f, celebrationTime))));
            if (starPositions == null) return;
            for (int i = 0; i < finishStars.Length; i++)
            {
                var image = finishStars[i];
                float start = .46f + i * .18f;
                float flight = final ? 1 : Mathf.InverseLerp(start, start + .24f, celebrationTime);
                bool earnedStar = i < stars;
                image.color = new Color(1, 1, 1, earnedStar ? flight : .22f);
                image.rectTransform.anchoredPosition = starPositions[i] +
                    (earnedStar ? new Vector2(-140, 110) * (1 - flight) * (1 - flight) : Vector2.zero);
                image.transform.localScale = Vector3.one * (earnedStar ?
                    Mathf.Lerp(.65f, 1, flight) + Mathf.Sin(flight * Mathf.PI) * .25f : 1);
                if (!final && earnedStar && flight >= 1 && starsChimed <= i)
                {
                    Play(chimeClip, 1f + i * .2f, .8f);
                    starsChimed = i + 1;
                }
            }
        }

        void ResetCelebration()
        {
            if (!celebrating) return;
            celebrating = false;
            foreach (var tile in tiles) tile.pop = 0;
            foreach (var part in parts)
                if (part.confetti) part.sr.gameObject.SetActive(false);
        }
    }
}