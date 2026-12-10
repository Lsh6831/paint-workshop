using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{

    /// <summary>그림의 한 칸. 회색에서 시작해 맞을수록 원래 색이 번져 차오른다.</summary>
    public class Tile : MonoBehaviour
    {
        public SpriteRenderer baseRenderer;
        public SpriteRenderer fillRenderer;
        public int index;

        [NonSerialized] public double hp, max;
        [NonSerialized] public bool done;
        [NonSerialized] public Color color, gray;
        [NonSerialized] public float pop, flash;
        [NonSerialized] public Vector2 hitOffset;

        public void Setup(Color c, double health)
        {
            color = c;
            float l = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            float k = (96f + l * 255f * 0.52f) / 255f;
            gray = new Color(k, k, k, 1f);
            hp = max = health;
            done = false;
            pop = flash = 0;
            hitOffset = Vector2.zero;
        }

        public void Render(float cell)
        {
            if (done)
            {
                baseRenderer.color = Color.Lerp(color, Color.white, flash * 0.85f);
                transform.localScale = Vector3.one * cell * (1f + pop * 0.3f);
                baseRenderer.sortingOrder = pop > 0 ? 6 : 2;
                if (fillRenderer.gameObject.activeSelf) fillRenderer.gameObject.SetActive(false);
                return;
            }
            baseRenderer.color = gray;
            baseRenderer.sortingOrder = 2;
            transform.localScale = Vector3.one * cell * 0.9f * (1f - pop * 0.12f);
            float p = max > 0 ? (float)(1 - hp / max) : 0;
            bool show = p > 0;
            if (fillRenderer.gameObject.activeSelf != show) fillRenderer.gameObject.SetActive(show);
            if (!show) return;
            float s = Mathf.Sqrt(Mathf.Clamp01(p));
            fillRenderer.color = color;
            fillRenderer.transform.localScale = Vector3.one * s;
            fillRenderer.transform.localPosition = hitOffset * (1f - s);
        }
    }
}
