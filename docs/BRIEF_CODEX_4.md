# Codex brief 4 — brush stroke input + multi-window UI like the original

D:/Unity/paint-workshop. NEVER launch Unity.exe (editor is open). Compile only with `& ./tools/Compile-Paint.ps1` (0 errors). No git commit. Keep rules from brief 1 §E: every UI object is a real scene GameObject wired to fields, created idempotently by `Paint Workshop/씬에 새 기능 오브젝트 추가` (SceneUpgrader / ProgressionScene) AND by SceneBuilder; existing objects get repositioned/reparented idempotently (don't duplicate). Don't hand-edit Main.unity. Numbers inspector-editable. Keep save compatible (add fields with defaults). Update README (Korean).

## 1. 붓 (replace tap)
User: "클릭 대신 손으로 하는 건 한 줄씩 슥슥 그을 수 있는 붓으로".
- Mouse/touch DRAG over the board paints: every tile the stroke passes through (interpolate between frames so fast swipes don't skip cells; use line stepping at ≤0.3 cell) gets brush damage once per stroke-pass, with a per-tile re-hit cooldown (~0.12 s) so holding still doesn't machine-gun. A single tap still paints one tile.
- Brush damage = current tap damage formula (brush level). Brush "width" upgrade: brush level milestones widen the stroke (1 cell → 3-cell cross at Lv 25 → 3×3 at Lv 75) — show in 붓 card.
- Visual: a paint stroke trail following the finger (LineRenderer or TrailRenderer in the scene: World/BrushStroke, color = color of last tile touched, fades ~0.35 s), small brush cursor sprite (generated round soft sprite) at the pointer while dragging, soft "슥" swish sound (procedural noise burst) throttled.
- Ignore strokes starting over UI. Hint text: "판을 문질러 칠해 보세요".
- Sim: brush DPS assumption ~6 tiles/s for active bot; retune lightly if picture 1–2 targets break.

## 2. UI = several windows like 벽돌 주식회사 (portrait 1080×1920)
Reference layout (original): top resource bar (gems, gold, menu ≡) with rank badge in the centre; vertical icon buttons on the left (Booster, Piggy bank) and right (Mission, Event, gifts) beside the field; under the field a label "Field: N" + a row of equipped slots; a lower panel with a sub-tab list (weapons rows: icon, name, stats, big yellow price button with ×1 badge); DPS readout; a bottom NAV BAR of 5 big buttons; every other system opens as a MODAL WINDOW (dark-blue panel, coloured title ribbon, close ✕, own tabs) — Rank window (tabs per tier, current/next badge, reward ×N, button), Mission window (tabs 미션/업적, rows with progress bar + 받기 buttons, star milestone bar), Research lab, Mine window (rates per sec, accumulated time bar "15m 42s / 4h", Claim), Shop window (sections).

Implement for 물감 공방 (original art: reuse our generated sprites/9-slice; no copied assets):
- 상단 바: 물감, 영감, 예술혼 with icons, ≡ 설정 button (opens 설정 window: 소리, 속도, 저장 데이터 지우기(confirm)). Centre: 랭크 배지 (rank name, tap → 랭크 window).
- 판 옆 아이콘 열: left = 부스터 (watch-free: tap to get ×2 물감 for 60 s, cooldown 5 min, shows remaining), 작업실 (opens 작업실 window). Right = 미션 (red dot when claimable), 갤러리 (window with completed pictures + stars).
- 판 아래: "그림 3 · 고양이" label (tap → 그림 window) + skill slots (물감 폭탄, 롤러 as square slot buttons with cooldown fill) + ×1/×10/MAX toggle + DPS readout "초당 X".
- 하단 패널: list with sub-tabs [도구 | 붓·연구 | 그림] — 도구 rows like original weapon rows (icon, name, Lv/위력, milestone note, yellow price button), 붓·연구 = brush upgrade + 3 research rows bought with 영감 (물감 획득 +%, 스킬 쿨타임 −%, 마르는 속도 −%), 그림 = field list (existing).
- 하단 내비게이션 바 (5): 미션 · 작업실 · 공방(centre, big, closes all windows) · 랭크/환생 · 상점(예술혼 상점).
- Windows (one reusable WindowFrame prefab-like structure per window, all present in scene, inactive by default; only one open at a time; dim background; ✕ closes; Android back/Esc closes):
  - 랭크 window: tabs 스케치/수채화/유화/명화/거장, current & next rank, multiplier, requirement, 랭크업 button; 환생 section (영감 → 예술혼 preview, 환생 button) — move these out of the bottom tab.
  - 미션 window: tabs 미션/업적. ~8 repeatable missions (칸 N개 칠하기, 그림 완성 N회, 스킬 N회, 도구 N회 구매, 붓으로 N칸, 황금 칸 N개, 보스 클리어, 랭크업) with progress bars and 받기 (reward 물감/영감), star milestone bar (20/40/60/80/100 stars → 예술혼/영감 rewards). Achievements = one-time tiers. Save progress.
  - 작업실 window (= Mine/offline): shows offline rate per sec, accumulated time bar vs max hours, pending reward, 받기 (replaces the old offline popup; old popup removed/disabled).
  - 상점 window: 예술혼 상점 upgrades (existing) as card sections.
  - 갤러리, 설정, 그림 (field list can also open here) windows.
- Remove the old 3-tab bottom (도구|그림|환생) and the old speed/sound buttons from the main layout (moved into 설정); keep skill access.
- Everything must fit 1080×1920 without overlap; text single-line best-fit where needed.

## 3. DevTools
Add `win:<name>` (open window by name: rank, mission, workshop, shop, gallery, settings, field), `closewin`, `stroke:r0,c0,r1,c1` (simulate a brush stroke across cells in play mode), keep existing commands working.

## Output
≤10 lines Korean: changed files, compile result, what's not done.
