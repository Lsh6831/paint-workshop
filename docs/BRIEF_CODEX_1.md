# Codex brief 1 — difficulty curve + extra features (물감 공방 Unity)

Project: D:/Unity/paint-workshop (Unity 6000.6.3f1, legacy UI Text, old Input Manager). Unity Editor is OPEN on this project: do NOT run Unity batchmode and do NOT edit Assets/Game/Scenes/Main.unity by hand.
Compile check: compile Assets/Game/Scripts (+ Editor with UnityEditor.dll) against the Unity managed DLLs in `C:/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Data/Managed` (+ UnityEngine module DLLs, + Library/ScriptAssemblies/UnityEngine.UI.dll) with the bundled Mono csc/mcs (`.../Editor/Data/MonoBleedingEdge`), same approach as D:/Unity/sculptor (see its Docs/PROGRESS.md). Must compile with 0 errors.

Read first: Assets/Game/Scripts/PaintGame.cs (all game logic), Tile.cs, ToolData.cs, PictureData.cs, Editor/SceneBuilder.cs, Editor/DevTools.cs.

## User request
"1~2라운드(그림)는 쉽게 깨지고 그 이후는 조금 어렵게. 부가 기능도 추가."  Currently too easy: nothing is needed beyond buying drops.

## A. Difficulty curve (tune with a simulator)
- Pictures 1–2: easy. Picture 1 done in ~25–35 s with only tapping + 1–2 drop purchases; picture 2 in ~40–60 s.
- From picture 3: noticeably harder: tile HP grows steeply (e.g. ×2.0–2.3 per picture), so the player must upgrade AND use skills; buying drops only should stall around picture 4–5.
- Replace `HpFor` with a curve that has an explicit easy start (fields in inspector: easyPictures=2, easyHp[] or base, hardGrowth...). Keep everything editable in the PaintGame inspector.
- Write `Assets/Game/Scripts/Sim/PaintSim.cs`? NO Unity dependency is not required; simplest: write a standalone C# console sim under `tools/sim/` (not in Assets) that mirrors the formulas (approximate geometry: DPS = Σ own×power×hitsPerSec, hitsPerSec≈ dropSpeed/cellSize×0.35 × remainingFraction^0.5, tap 3/s for active bot, skills on cooldown) and run bots: idle(no buys), buyer(drops only), balanced(buy+upgrade best value), active(balanced+skills+taps). Targets: active: pic1 ≤35 s, pic2 ≤60 s, pic3 60–120 s, each later picture 1.3–1.8× previous; buyer stalls (no clear in 5 min) by pic 5; idle stalls by pic 3; boss (see C) cleared by active within its time limit on first try at ~60% rate-equivalent margin. Print a table; put final numbers + table in docs/LEVEL_DESIGN.md (Korean).

## B. Special tiles (from picture 3)
- 단단한 칸 (hard): HP ×3, drawn with a dark outline/border sprite child or darker gray + small crack overlay; count grows with picture number (e.g. 6 + 3×(p-2), capped 30%).
- 황금 칸 (gold): 1–3 per picture from picture 2; gray with gold shimmer; when completed pays ×5 and reduces both skill cooldowns by 3 s, gold burst particles.
- Placement deterministic per picture index (seeded random).

## C. Pressure features
- 마르는 물감 (drying) from picture 3: a partially painted, not-done tile that has not been hit for 2.5 s regains 8 %/s of max HP up to full (fill shrinks). Inspector-tunable. Show subtle visual (fill alpha slightly lower while drying).
- 보스 그림: every 5th picture (index 4, 9, …) is a boss: title prefixed "보스 · ", HP ×1.5, time limit (inspector, default 75 s) shown as a red bar under the HUD progress bar; if time runs out: "시간 초과" toast, picture resets to gray (keep money/purchases) and player retries. Clearing a boss gives ×3 completion bonus.

## D. Growth features (from 벽돌 주식회사 analysis)
- Level milestones per tool: power level 10/25/50/100 → ×2 each (×3 at 100); show next milestone in card stats ("Lv.10 ×2까지 3").
- Bulk buy toggle ×1 / ×10 / MAX for buy & upgrade (one button in the skill bar area or bottom panel; replace the 소리 button position or add new; keep sound toggle reachable).
- Save/Load with PlayerPrefs (JSON): money, fame, pic, best, runDone, own, lvl, brush, gallery list (picture index + stars), sound, last save time; autosave every 10 s and OnApplicationPause/Quit.
- Offline reward: on load, if away ≥60 s, earn estimated DPS-based paint × 0.5, capped 8 h; popup panel "자리 비운 사이 칠한 물감 +X" with 받기 button.
- Toast text (single reusable UI Text) for messages: milestone reached, boss fail, gold tile, offline.

## E. Scene / Hierarchy (IMPORTANT: user edits objects in the Hierarchy)
- Every new UI/visual object must exist in the scene as a real GameObject wired to PaintGame fields (not created at runtime), except pooled particles/floaters/thumbnails.
- Add an editor menu `Paint Workshop/씬에 새 기능 오브젝트 추가` (Editor/SceneUpgrader.cs) that, on the currently open Main scene, creates ONLY the missing objects (boss timer bar, toast, offline popup, bulk toggle button, tile overlays for hard/gold on each Tile — e.g. child "Mark" SpriteRenderer with Tile.markRenderer field), wires them to PaintGame/Tile, marks scene dirty and saves it. Idempotent (running twice changes nothing). Reuse SceneBuilder helpers (make them internal static if needed) and also update SceneBuilder so a fresh build includes everything.
- If you need new sprites (crack/border), generate them in code like SceneBuilder.MakeTextures.
- Extend Editor/DevTools.cs commands: `menu:<path>` (EditorApplication.ExecuteMenuItem), `refresh` (AssetDatabase.Refresh), `save` (EditorSceneManager.SaveOpenScenes), `pic:<n>` (debug: jump to picture n in play mode via a public DebugJump(int) on PaintGame), `money:<x>` (debug add money).

## Output
- Code compiles (state the exact compile command you used). Update README.md briefly (Korean): features + how to apply (`Paint Workshop/씬에 새 기능 오브젝트 추가`).
- Do NOT git commit (Claude commits).
- Final reply: ≤10 lines Korean: changed files, sim table summary (seconds per picture per bot), anything not done.
