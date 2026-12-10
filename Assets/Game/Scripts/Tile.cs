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
        public SpriteRenderer markRenderer;
        public int index;

        [NonSerialized] public double hp, max;
        [NonSerialized] public bool done;
        [NonSerialized] public Color color, gray;
        [NonSerialized] public float pop, flash;
        [NonSerialized] public Vector2 hitOffset;

        [NonSerialized] public TileKind kind;
        [NonSerialized] public float lastHit;
        [NonSerialized] public bool drying;

        public void Setup(Color c, double health, TileKind type)
        {
            color = c;
            float l = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            float k = (96f + l * 255f * 0.52f) / 255f;
            kind = type;
            if (kind == TileKind.Hard) k *= .73f;
            gray = new Color(k, k, k, 1f);
            lastHit = 0; drying = false;
            hp = max = health;
            done = false;
            pop = flash = 0;
            hitOffset = Vector2.zero;
        }

        void RenderMark(float clock)
        {
            if (!markRenderer) return;
            bool visible = !done && kind != TileKind.Normal;
            if (markRenderer.enabled != visible) markRenderer.enabled = visible;
            if (!visible) return;
            markRenderer.color = kind == TileKind.Hard ? new Color(.19f, .16f, .23f, .95f)
                : new Color(1f, .79f, .28f, .65f + .3f * Mathf.Sin(clock * 5 + index));
        }

        public void Render(float cell, float clock)
        {
            RenderMark(clock);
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
            fillRenderer.color = new Color(color.r, color.g, color.b, drying ? .78f : 1f);
            fillRenderer.transform.localScale = Vector3.one * s;
            fillRenderer.transform.localPosition = hitOffset * (1f - s);
        }
    }
}
