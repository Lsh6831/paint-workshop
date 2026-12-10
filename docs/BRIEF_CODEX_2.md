# Codex brief 2 — field selection + rank-up + prestige (same structure as Brick Inc)

Project D:/Unity/paint-workshop. Unity Editor is OPEN: no batchmode, don't hand-edit Main.unity. Compile with `& ./tools/Compile-Paint.ps1` (0 errors). Don't git commit. Keep the rules from brief 1 (docs/BRIEF_CODEX_1.md section E): every new UI object is a real scene GameObject wired to fields, added idempotently by `Paint Workshop/씬에 새 기능 오브젝트 추가` (SceneUpgrader) AND by SceneBuilder; all numbers inspector-editable in PaintGame/PaintBalance; update tools/sim + docs/LEVEL_DESIGN.md; extend save data (bump to v2 with migration from v1 or reset cleanly).

## User request
"기존 게임(벽돌 주식회사)과 같이 환생 시스템 넣고, 그림도 자동으로 넘어가는 게 아니라 내가 선택해서 늘리는 방식으로, 기존 게임과 똑같은 구조로."

## Original structure (observed in Brick Inc v2.7.3)
- Fields = brick material stages (Ceramic, Clay, Grass, Vine, Plank, Timber…), listed as rows in a bottom tab; the player BUYS the next field with gold (e.g. Vine = Field 7 for 75M). Later fields: tougher bricks, much more gold.
- Rank-up: resets gold, Power, bullets(weapons), weapon research, fields, mine; raises a permanent gold multiplier (e.g. Expert 1 = ×12,500). Rank names form a ladder (Beginner → Standard 1..5 → Expert …).
- Prestige (opens at Standard 5): converts accumulated Power into Souls (permanent multiplier), resets the run (Power gone). Shows preview "Power X → Souls Y" before confirming.
- Weapon milestone bonuses, K/M/B/T/aa notation, current→next values on buttons (we already have most).

## Map to 물감 공방
1. 그림 = 필드. REMOVE auto-advance to the next picture on completion.
   - New bottom tab/section "그림" (scroll list, one row per picture: thumbnail (pixel preview), name, ★ best, state: 잠김(cost to unlock) / 열기 / 칠하는 중). Tap an unlocked picture to switch to it (its tiles reset gray). Unlock cost grows steeply (balanced so unlocking is the main money sink alongside tools; picture 2 cheap).
   - On completion: reward + stars, the picture STAYS; show FinishPanel with buttons "다시 칠하기" (repaint same, default after 2 s) and "다음 그림 열기 · cost" (enabled if affordable/unlocked). Repainting a completed picture gives full reward (it's the farming loop), so the player decides when to move up.
   - Picture HP/reward scale with picture index as in brief 1 (pictures 1–2 easy, 3+ harder, boss every 5th keeps its time limit; boss must be cleared to unlock the next picture after it).
   - We only have 5 PictureData assets: generate more pictures procedurally or loop with palette shifts so there are at least 15 fields (name "그림 6 · …" variations OK; better: add 10 more simple 12×14 pixel designs in SceneBuilder/asset creation code — original designs only: e.g. 사과, 집, 나무, 물고기, 하트, 달, 우산, 컵, 배, 꽃). Missing assets created by the upgrader menu too.
2. 영감 (= Power): earned continuously as a % of paint earned (shown in HUD next to money).
3. 랭크업 (= Rank-up), name ladder 「스케치 1~3 → 수채화 1~5 → 유화 1~5 → 명화 1~5 → 거장」: requirement = clear (★≥1) a specific picture (rank r needs picture index 2+2r or similar). Resets money, tools(own/lvl), brush, unlocked pictures (back to picture 1), 영감; grants permanent money multiplier (×10 → growing, e.g. ×10^(r)… tune via sim). Button "랭크업" with confirm dialog showing what resets and new multiplier.
4. 환생 (= Prestige), opens at 수채화 5 (rank index 7): converts 영감 → 예술혼 (souls): souls = floor(k·영감^0.5) (tune). Each 예술혼 = +x% to all paint & power permanently (multiplicative with rank). Resets everything rank-up resets PLUS rank back to 스케치 1. Confirm dialog shows "영감 X → 예술혼 +Y". Replace the old 전시회 button/flow with these two (rename/repurpose ExhibitionButton; gallery may stay).
5. 예술혼 shop (simple): 3 permanent upgrades bought with 예술혼: 시작 물감 ×, 물방울 위력 ×, 오프라인 시간 +1h. (Brick Inc has Soul altar; keep tiny.)
6. Confirm dialog = one reusable scene panel (title, body, 확인/취소).
7. Layout: bottom panel gets tabs [도구 | 그림 | 환생] (tab buttons + 3 content roots, only one active); keep skill bar & speed/sound/bulk visible. Must fit 1080×1920 portrait without overlaps (also fix ComboText overlapping the bulk ×1 button).
8. DevTools: add `tab:<n>`, `unlock:<n>`, `rankup`, `prestige` debug commands (or reuse money: + menu). 

## Sim targets (active bot, choosing to repaint vs unlock optimally)
- First rank-up reachable ~6–10 min; first prestige ~35–60 min; after first prestige reaching the same rank ~2× faster. Buyer-only bot stalls before rank 2. Table into docs/LEVEL_DESIGN.md.

## Output
≤10 lines Korean: changed files, compile result, sim summary, anything not done.
