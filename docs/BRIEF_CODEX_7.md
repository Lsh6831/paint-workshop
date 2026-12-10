# Codex brief 7 — 고도화 1: hit feel & numbers like the original (time box: finish within ~25 min)

D:/Unity/paint-workshop. NEVER launch Unity.exe (an APK build may be running in the editor). Compile only `& ./tools/Compile-Paint.ps1` (0 errors). No commit. Scene rules as before: new scene objects via an always-run idempotent refresh step (WorkshopScene.AddMissing returns early when the layout exists — add a step like RefreshIcons that always runs) + SceneBuilder. Keep save compatible. Don't break existing DevTools commands.

Original (벽돌 주식회사) traits to match (see docs/UI_REFERENCE.md and docs reference notes):
1. Floating numbers: every hit shows a yellow bold number with black outline rising from the tile ("+594M" style, K/M/B/T/a units); aggregate per tile per 0.15 s so it never floods (cap ~40 active, pooled). Gold-tile hits orange, crits (see 3) bigger red-orange "+X!".
2. Many projectiles: buying a tool adds visible drops (each own = 1 drop) up to a cap per tool (e.g. 12); beyond the cap extra owns raise that tool's power instead (show "×N 합쳐짐" in card). Drops leave colored trails (exist) — make trail brighter/longer for higher levels.
3. Critical hits: 5% base chance ×5 damage, upgradeable in 붓·연구 tab (치명타 확률/배율 research rows bought with 영감).
4. Tool milestones like the original (Billiard Ball: +100 3 shots, +300 ×100, +500 all ×5) scaled to our levels: Lv 25 = 동시 2발(each drop splits into 2 on wall bounce once), Lv 50 = 위력 ×10, Lv 100 = 모든 도구 위력 ×2. Show the next milestone + reward text on the card ("Lv25: 동시 2발까지 7").
5. Buttons show current→next like the original: card stats line "위력 12 → 15" and buy button price + "Lv 3/10" progress where the 10-level band fills to the next milestone.
6. Tool info popup: tap the tool icon → small window (reuse window frame style): big icon, description, level, power, own count, milestone list with ✓ for reached.
7. HUD: top-centre "초당 물감" big number under rank badge like the original's +2% buff pill: show active buffs as small pills (부스터 ×2 남은 시간, 연구 보너스 %).
8. Sound: hit tick pitch varies slightly; crit = brighter tick.

Reply ≤6 lines Korean.
