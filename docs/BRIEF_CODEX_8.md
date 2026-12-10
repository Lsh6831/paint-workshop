# Codex brief 8 — UI layer order (user-editable) + 고도화 2 (idle systems)  [time box ~30 min]

D:/Unity/paint-workshop. NEVER launch Unity.exe. Compile only `& ./tools/Compile-Paint.ps1` (0 errors). No commit. Scene changes only through an always-run idempotent editor step (menu `Paint Workshop/씬에 새 기능 오브젝트 추가`) + SceneBuilder. Keep save compatible; keep DevTools commands working.

## Part A — UI 앞뒤 순서 (FIRST, most important)
User: "순서를 확실히 해서 앞에 올 거 뒤에 올 거 확실하게 정해 주고, 내가 수정 가능하도록."
1. Under the main Canvas create fixed layer containers (full-stretch RectTransforms), in this sibling order, each with its own `Canvas` (overrideSorting = true, sortingOrder below) + `GraphicRaycaster`, so the user can change front/back by editing ONE number in the Inspector or by dragging in the Hierarchy:
   | Container | sortingOrder | contents |
   |---|---|---|
   | `L00_Backdrop` | 0 | atelier background (if it is UI) |
   | `L10_HUD` | 10 | top bar, rank badge, progress, buff pills |
   | `L20_FieldUI` | 20 | side icon buttons, ×1 pill, combo text, stripe band + picture tag, skill slots |
   | `L30_Panel` | 30 | list header, tool/research/field lists, bottom info bar |
   | `L40_Nav` | 40 | bottom navigation bar |
   | `L50_Windows` | 50 | dim + all modal windows (rank, mission, workshop, shop, gallery, settings, field, tool info) |
   | `L60_Popups` | 60 | finish panel, offline/workshop popups if separate, confirm dialog |
   | `L70_Tutorial` | 70 | tutorial bubble/arrow |
   | `L80_Toast` | 80 | toast text, floating UI numbers if UI-based |
   Reparent existing objects into these (keep world positions/anchors; idempotent: if already parented, skip). Remove ad-hoc SetAsLastSibling/sibling juggling in runtime code that fights this order (windows should not need to move themselves to top).
2. World (non-UI) rendering: give SpriteRenderers explicit sorting via a `SortingLayer`-free approach: `sortingOrder` constants in one place (`PaintLayers.cs` static class with named consts: Backdrop -100, BoardFrame -10, Tiles 0, TileFill 1, TileMark 2, Drops 10, Trails 9, BrushStroke 15, Effects 20, FloatingNumbers 30) used by SceneBuilder/upgrader/runtime spawns; also expose them in a ScriptableObject? No — keep consts but ALSO add a small `LayerOrder` MonoBehaviour on World root listing the values in the Inspector that applies them on Awake/OnValidate, so the user can edit. Overlay canvas UI is always above world; if the atelier backdrop is a UI image it must not cover the board (move backdrop to world SpriteRenderer at Backdrop order, or use Screen Space - Camera for L00 only — choose the robust option and explain in README).
3. Write `docs/UI_LAYERS.md` (Korean): the table above, how to change order (Inspector sortingOrder / Hierarchy drag), where each object lives.
4. UI check: add DevTools `dump:layers` → Logs/paint_layers.txt listing every active Graphic with its effective layer container + sortingOrder + rect, and flag overlaps between different containers' interactive elements in the main screen (not windows) — fix any overlaps you find in layout code.

## Part B — 고도화 2: 원작식 방치 시스템
1. 작업실 (= original Mine): produces 물감/s and 영감/s while offline AND online (pending pool), time bar "15m 42s / 4h", 받기. Upgrades bought with 영감: 생산량 Lv, 최대 보관 시간 (+1h steps to 8h). Replaces old offline popup logic (offline time feeds the pool).
2. 저금통 (left side 2nd button, icon side_piggy): 2% of all paint earned accumulates (cap = 30 min of income); open once per 24 h free → collect; shows fill bar + "가득 참".
3. 부스터: show remaining time on the side button ("0:45"), cooldown text when recharging.
4. 일일 선물 (right side 3rd button, icon side_gift; add button if missing, under 갤러리): 7-day login calendar window, rewards 물감/영감/예술혼, red dot when claimable.
5. 랭크 window "새로 열리는 것" section listing what the next rank unlocks (슬롯, 도구, 연구, 그림).
6. 미션 별 막대: claim buttons at 20/40/60/80/100 with a small burst.

Reply ≤8 lines Korean.
