using UnityEngine;
using UnityEngine.EventSystems;

namespace PaintWorkshop
{
    public partial class PaintGame
    {
        [Header("붓 입력")]
        public TrailRenderer brushTrail;
        public SpriteRenderer brushCursor;
        public float brushRehitSeconds = .12f, brushTrailSeconds = .35f, brushSwishSeconds = .12f;
        [Range(.05f, .3f)] public float brushStepCells = .25f;
        public int brushCrossLevel = 25, brushSquareLevel = 75;
        public float brushTilesPerSecond = 6f;

        const int MousePointer = -1, NoPointer = -2;
        int brushPointer = NoPointer, previousCell = -1;
        Vector2 previousPoint;
        float[] brushHitAt;
        float swishAt;
        Color brushColor = Color.white;
        AudioClip swishClip;
        int BrushWidth => brush >= brushSquareLevel ? 2 : brush >= brushCrossLevel ? 1 : 0;

        void ResetStroke()
        {
            EndStroke();
            brushHitAt = new float[tiles.Length];
            if (brushTrail) brushTrail.Clear();
        }

        void EndStroke()
        {
            brushPointer = NoPointer;
            previousCell = -1;
            if (brushTrail) brushTrail.emitting = false;
            if (brushCursor) brushCursor.enabled = false;
        }

        void BeginStroke(int pointer, Vector2 point)
        {
            brushPointer = pointer;
            previousPoint = point;
            previousCell = -1;
            if (brushTrail) brushTrail.Clear();
            AdvanceStroke(point);
        }

        void AdvanceStroke(Vector2 point)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(previousPoint, point) /
                (cellSize * Mathf.Clamp(brushStepCells, .05f, .3f))));
            float now = Time.unscaledTime;
            bool hit = false;
            var last = previousPoint;
            for (int s = 1; s <= steps && finishTimer <= 0; s++)
            {
                var sample = Vector2.Lerp(previousPoint, point, (float)s / steps);
                // A short step can cross two grid edges and graze a third cell.
                var startGrid = new Vector2((last.x - Left) / cellSize, (Top - last.y) / cellSize);
                var endGrid = new Vector2((sample.x - Left) / cellSize, (Top - sample.y) / cellSize);
                int col = Mathf.FloorToInt(startGrid.x), row = Mathf.FloorToInt(startGrid.y);
                if (col != Mathf.FloorToInt(endGrid.x) && row != Mathf.FloorToInt(endGrid.y))
                {
                    float tx = (col + (endGrid.x > startGrid.x ? 1 : 0) - startGrid.x) / (endGrid.x - startGrid.x);
                    float ty = (row + (endGrid.y > startGrid.y ? 1 : 0) - startGrid.y) / (endGrid.y - startGrid.y);
                    if (tx != ty) hit |= BrushSample(Vector2.Lerp(last, sample, (tx + ty) * .5f), now);
                }
                if (finishTimer <= 0) hit |= BrushSample(sample, now);
                last = sample;
            }
            previousPoint = point;
            if (hit && now >= swishAt)
            {
                swishAt = now + brushSwishSeconds;
                Play(swishClip, 1, .22f);
            }
            bool onBoard = CellAt(point) >= 0;
            if (brushCursor)
            {
                brushCursor.enabled = onBoard;
                brushCursor.color = Color.Lerp(brushColor, Color.white, .35f);
            }
            if (brushTrail)
            {
                brushTrail.time = Mathf.Max(.01f, brushTrailSeconds);
                if (!onBoard) brushTrail.emitting = false;
                else brushTrail.transform.position = point;
                brushTrail.startColor = brushColor;
                brushTrail.endColor = new Color(brushColor.r, brushColor.g, brushColor.b, 0);
                brushTrail.emitting = onBoard;
            }
        }

        bool BrushSample(Vector2 sample, float now)
        {
            int center = CellAt(sample);
            if (center == previousCell) return false;
            int prior = previousCell;
            previousCell = center;
            if (center < 0) return false;
            brushColor = tiles[center].color;
            bool hit = false;
            int width = BrushWidth;
            int radius = width == 0 ? 0 : 1;
            for (int dy = -radius; dy <= radius && finishTimer <= 0; dy++)
            for (int dx = -radius; dx <= radius && finishTimer <= 0; dx++)
            {
                if (width == 1 && dx != 0 && dy != 0) continue;
                int row = center / cols + dy, col = center % cols + dx;
                if (row < 0 || row >= rows || col < 0 || col >= cols) continue;
                if (prior >= 0)
                {
                    int px = Mathf.Abs(col - prior % cols);
                    int py = Mathf.Abs(row - prior / cols);
                    if (px <= radius && py <= radius && (width != 1 || px + py <= 1)) continue;
                }
                int i = row * cols + col;
                if (!Undone(i) || now < brushHitAt[i]) continue;
                brushHitAt[i] = now + brushRehitSeconds;
                CountGoal(4);
                Damage(i, BrushPow, dx == 0 && dy == 0 ? sample : CellCenter(i));
                hit = true;
            }
            return hit;
        }

        readonly System.Collections.Generic.List<RaycastResult> pointerHits =
            new System.Collections.Generic.List<RaycastResult>();

        bool OverUi(Vector2 screenPoint)
        {
            var events = EventSystem.current;
            if (!events) return false;
            events.RaycastAll(new PointerEventData(events) { position = screenPoint }, pointerHits);
            bool blocked = pointerHits.Count > 0;
            pointerHits.Clear();
            return blocked;
        }

        void UpdateStroke()
        {
            if (!cam || finishTimer > 0 || WindowOpen) { EndStroke(); return; }
            if (Input.touchCount > 0)
            {
                if (brushPointer == MousePointer) EndStroke();
                bool found = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (brushPointer == touch.fingerId)
                    {
                        found = true;
                        if (touch.phase != TouchPhase.Canceled) AdvanceStroke(cam.ScreenToWorldPoint(touch.position));
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) EndStroke();
                        break;
                    }
                    if (brushPointer == NoPointer && touch.phase == TouchPhase.Began && !OverUi(touch.position))
                    {
                        BeginStroke(touch.fingerId, cam.ScreenToWorldPoint(touch.position));
                        found = true;
                        break;
                    }
                }
                if (!found) EndStroke();
                return;
            }

            if (brushPointer >= 0) EndStroke();
            if (Input.GetMouseButtonDown(0) && !OverUi(Input.mousePosition))
                BeginStroke(MousePointer, cam.ScreenToWorldPoint(Input.mousePosition));
            else if (brushPointer == MousePointer)
            {
                if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
                    AdvanceStroke(cam.ScreenToWorldPoint(Input.mousePosition));
                if (!Input.GetMouseButton(0)) EndStroke();
            }
        }

        public void DebugStroke(int r0, int c0, int r1, int c1)
        {
            if (r0 < 0 || r0 >= rows || r1 < 0 || r1 >= rows || c0 < 0 || c0 >= cols || c1 < 0 || c1 >= cols)
                throw new System.ArgumentOutOfRangeException(nameof(r0), "판 안의 0부터 시작하는 행·열이 필요합니다.");
            if (WindowOpen || finishTimer > 0) return;
            BeginStroke(MousePointer, CellCenter(r0 * cols + c0));
            AdvanceStroke(CellCenter(r1 * cols + c1));
            EndStroke();
            RefreshUI();
        }
    }
}
