# Codex brief 3 — bug fixes found in Play (1080×1920)

D:/Unity/paint-workshop. NEVER launch Unity.exe (the editor is open; last time a stray batch instance hung on a license dialog). Compile with `& ./tools/Compile-Paint.ps1` only. No git commit.

Observed via DevTools (play, tab:1, tab:2, money:1e12, unlock:3, pic:3, rankup):
1. `tab:1` (그림 tab) shows exactly the same content as `tab:2` (환생: 랭크업 row, 환생 button, 예술혼 shop) and the tab highlight stays on 도구. The picture list never appears. Fix DebugTab / tab button handlers / content root activation (check SceneUpgrader wiring: maybe the 그림 root ref points to the prestige root, or both roots active and prestige drawn on top). Tab highlight must follow the selected tab.
2. After `rankup` (confirm) the board shows every tile fully colored (like the edit-time preview), money 0, timer 0:00, hint text visible, i.e. the run reset did not reload picture 1 as gray tiles. ResetRun / prestige must reinitialize the current picture (gray tiles, hp, timer) exactly like a fresh start. Same check for prestige.
3. HUD title "1번째 그림 · 해질녘 바다" wraps to 2 lines and overlaps; make TitleText single-line with best-fit/shrink (resizeTextForBestFit, min 24) or shorten format to "1 · 해질녘 바다". Also rankup should leave the tab on 도구.
4. ComboText still overlaps the board's bottom-right; move it so it never covers tiles (e.g. above the board top-right under the HUD, or left of launcher) — apply in SceneUpgrader (idempotent position fix on existing object) and SceneBuilder.
5. `shot:` sometimes produces no file when issued right after `play`/`pic:` — make DevTools `shot:` wait until end of a rendered frame in play mode (e.g. queue it and capture in next EditorApplication.update after isPlaying and a frame passed) — low priority.

Reply ≤6 lines Korean: cause of each, files changed, compile result.
