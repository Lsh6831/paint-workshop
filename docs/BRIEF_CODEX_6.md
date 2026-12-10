# Codex brief 6 — submission polish + APK build menu

D:/Unity/paint-workshop. NEVER launch Unity.exe. Compile only `& ./tools/Compile-Paint.ps1` (0 errors). No commit. Same scene rules (idempotent SceneUpgrader/WorkshopScene + SceneBuilder; new objects real GameObjects; don't hand-edit Main.unity). Note WorkshopScene.AddMissing returns early when layout exists — new objects must be added by a separate always-run idempotent step (like RefreshIcons).

## 1. First-10-minutes tutorial (save flag `tutorialStep`)
Small guided steps with a pointer hand/arrow + speech bubble (one scene object "Tutorial": dim cut-out not required, just bubble + bouncing arrow sprite generated in code):
1. "판을 문질러 칠해 보세요" → arrow over board; done after 6 brush-painted tiles.
2. "물감으로 물방울을 사 보세요" → arrow at 물방울 구매 button; done on first purchase (give enough money if short).
3. "물방울이 알아서 칠해요. 그림을 완성해 보세요" → done on first completion.
4. On picture 3 first load: "물감 폭탄을 눌러 보세요" → arrow at slot 1; done on use.
5. On first time rank-up is available: "랭크 창에서 랭크업!" → arrow at nav 랭크.
Skippable (tap bubble ✕). Never block input. 설정 window gets "튜토리얼 다시 보기".

## 2. Completion celebration
On picture complete: brief slow-mo (0.25 s), all tiles do a wave pop (staggered by distance from last tile), confetti burst (pooled particles, palette colors), stars fly in one by one with chime, reward count-up text. Then FinishPanel buttons. Keep ≤1.5 s total, skippable by tap.

## 3. Window button audit (fix anything broken)
Verify by code reading + add DevTools commands to exercise them: shop purchase (예술혼), workshop 받기, mission 받기 (when complete), star milestone claim, research purchase (영감), booster activate, gallery thumbnails, settings toggles (sound, speed, reset save with confirm, tutorial replay), field list unlock/select, rank-up, prestige. Add DevTools `click:<GameObjectPath>` (invoke Button.onClick by hierarchy path) and `dump:ui` (log every active Button path + interactable to Logs/paint_ui_dump.txt).

## 4. Art hooks
- Rank emblems: Assets/Game/Art/UI/rank_0..rank_4.png (스케치, 수채화, 유화, 명화, 거장) if present → used by HUD rank badge and rank window tier tabs/current/next. Fallback current.
- Backdrop: Assets/Game/Art/UI/bg_atelier.png if present → behind board (replace generated backdrop image sprite, preserve aspect, fill). 
- Skill slot icons: use Art/Items bucket.png / roller.png (already exist) properly sized in the slots.
All applied by an always-run idempotent refresh step.

## 5. APK build
Editor/BuildTools.cs: menu `Paint Workshop/Android APK 빌드` → switch to Android if needed (EditorUserBuildSettings.SwitchActiveBuildTarget), PlayerSettings: companyName "PaintWorkshop", productName 물감 공방, applicationIdentifier com.paintworkshop.proto, bundleVersion 0.1.0, portrait only, minSdk 26 (or Unity default min), target auto, IL2CPP ARM64 + ARMv7? (use ARM64 + x86_64 for emulator if supported in 6000.6; else ARMv7+ARM64), scripting backend IL2CPP; scenes = Main; output `Builds/PaintWorkshop.apk`; write result summary (succeeded/failed, size, errors) to Logs/paint_build.txt. Also add Builds/ to .gitignore. Also DevTools command `build:apk` that calls the same method.
Also touch input: ensure brush works with Input.touches (multi-touch: use first touch), and that UI taps on mobile aren't treated as strokes (EventSystem.IsPointerOverGameObject(touch.fingerId)).

Reply ≤8 lines Korean.
