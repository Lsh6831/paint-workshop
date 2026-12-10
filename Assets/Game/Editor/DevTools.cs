using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop.EditorTools
{
    /// <summary>
    /// 개발 도우미.
    /// 1) 게임 화면을 세로 1080×1920으로 맞추는 메뉴(처음 열 때 한 번 자동 적용)
    /// 2) Temp/paint_request.txt에 적힌 명령(play, wait:초, skill:0, shot:경로, stop)을 차례로 실행 — 자동 확인용
    /// </summary>
    [InitializeOnLoad]
    static class DevTools
    {
        const string RequestPath = "Temp/paint_request.txt";
        const string LogPath = "Logs/paint_devtools.log";
        const string StateKey = "PaintWorkshop.DevQueue";
        static double waitUntil;
        static PaintGame captureHost;

        static DevTools()
        {
            EditorApplication.update += Poll;
            // 에디터가 뒤에 있어도 Play가 멈추지 않게 (모바일 빌드에는 영향 없음)
            if (!PlayerSettings.runInBackground) PlayerSettings.runInBackground = true;
            EditorApplication.delayCall += () =>
            {
                if (!EditorPrefs.GetBool("PaintWorkshop.PortraitSet", false))
                {
                    EditorPrefs.SetBool("PaintWorkshop.PortraitSet", true);
                    SetPortrait();
                }
            };
        }

        [MenuItem("Paint Workshop/게임 화면 세로 1080×1920")]
        static void SetPortrait()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes = single.GetProperty("instance").GetValue(null);
                var group = sizesType.GetProperty("currentGroup").GetValue(sizes);
                var gType = group.GetType();
                int total = (int)gType.GetMethod("GetTotalCount").Invoke(group, null);
                int found = -1;
                for (int i = 0; i < total; i++)
                {
                    var s = gType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    var st = s.GetType();
                    if ((int)st.GetProperty("width").GetValue(s) == 1080 && (int)st.GetProperty("height").GetValue(s) == 1920) { found = i; break; }
                }
                if (found < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var kind = asm.GetType("UnityEditor.GameViewSizeType");
                    var ctor = sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) });
                    var size = ctor.Invoke(new object[] { Enum.ToObject(kind, 1), 1080, 1920, "세로 1080×1920" });
                    gType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    found = (int)gType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                var gv = EditorWindow.GetWindow(gvType);
                var sel = gvType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                sel?.Invoke(gv, new object[] { found, null });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PaintWorkshop] 게임 화면 크기를 바꾸지 못했습니다. Game 창 위쪽 해상도 목록에서 직접 고르세요. " + e.Message);
            }
        }

        static void Log(string s)
        {
            Directory.CreateDirectory("Logs");
            File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss ") + s + Environment.NewLine);
        }

        static PaintGame PlayGame()
        {
            var game = EditorApplication.isPlaying ? UnityEngine.Object.FindAnyObjectByType<PaintGame>() : null;
            if (!game) throw new InvalidOperationException("Play 모드의 PaintGame이 필요합니다.");
            return game;
        }

        static string HierarchyPath(Transform item)
        {
            string path = item.name;
            while (item.parent)
            {
                item = item.parent;
                path = item.name + "/" + path;
            }
            return path;
        }

        static Button[] ActiveButtons() =>
            UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude);

        static void ClickButton(string path)
        {
            PlayGame();
            path = path.Trim().TrimStart('/');
            var matches = Array.FindAll(ActiveButtons(), button => HierarchyPath(button.transform) == path);
            if (matches.Length != 1) throw new InvalidOperationException("활성 버튼 경로가 유일하지 않습니다: " + path);
            var button = matches[0];
            if (!button.isActiveAndEnabled || !button.IsInteractable())
                throw new InvalidOperationException("사용할 수 없는 버튼입니다: " + path);
            button.onClick.Invoke();
        }

        static void DumpUi()
        {
            PlayGame();
            var lines = Array.ConvertAll(ActiveButtons(), button =>
                HierarchyPath(button.transform) + "\tinteractable=" + (button.isActiveAndEnabled && button.IsInteractable()));
            Array.Sort(lines, StringComparer.Ordinal);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/paint_ui_dump.txt", lines);
        }

        static IEnumerator CaptureAfterFrame(string path)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D screenshot = null;
            try
            {
                screenshot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(path, screenshot.EncodeToPNG());
                Log("ok shot:" + path);
            }
            catch (Exception e) { Log("ERROR shot:" + path + " " + e.Message); }
            finally
            {
                if (screenshot) UnityEngine.Object.Destroy(screenshot);
                captureHost = null;
            }
        }

        static void Poll()
        {
            if (BuildTools.IsPending || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode || captureHost) return;
            if (File.Exists(RequestPath))
            {
                var lines = File.ReadAllLines(RequestPath);
                File.Delete(RequestPath);
                SessionState.SetString(StateKey, string.Join("\n", lines));
                Log("--- queued " + lines.Length);
            }
            string q = SessionState.GetString(StateKey, "");
            if (string.IsNullOrEmpty(q) || EditorApplication.timeSinceStartup < waitUntil) return;
            var list = new List<string>(q.Split('\n'));
            string cmd = list[0].Trim();
            list.RemoveAt(0);
            SessionState.SetString(StateKey, string.Join("\n", list));
            try
            {
                if (cmd == "play") { EditorApplication.isPlaying = true; waitUntil = EditorApplication.timeSinceStartup + 3; }
                else if (cmd == "stop") EditorApplication.isPlaying = false;
                else if (cmd == "build:apk") BuildTools.BuildApk();
                else if (cmd == "dump:ui") DumpUi();
                else if (cmd.StartsWith("click:", StringComparison.Ordinal)) ClickButton(cmd.Substring(6));
                else if (cmd.StartsWith("wait:")) waitUntil = EditorApplication.timeSinceStartup + double.Parse(cmd.Substring(5));
                else if (cmd.StartsWith("skill:")) UnityEngine.Object.FindAnyObjectByType<PaintGame>()?.SendMessage("UseSkill", int.Parse(cmd.Substring(6)));
                else if (cmd.StartsWith("speed")) UnityEngine.Object.FindAnyObjectByType<PaintGame>()?.speedButton.onClick.Invoke();
                else if (cmd.StartsWith("shot:"))
                {
                    // 에디터가 뒤에 있으면 프레임이 안 그려져 코루틴 캡처가 멈춘다. 비동기 캡처 + 0.6초 대기.
                    ScreenCapture.CaptureScreenshot(cmd.Substring(5));
                    waitUntil = EditorApplication.timeSinceStartup + 0.6;
                }
                else if (cmd == "portrait") SetPortrait();
                else if (cmd.StartsWith("menu:"))
                {
                    if (!EditorApplication.ExecuteMenuItem(cmd.Substring(5)))
                        throw new InvalidOperationException("메뉴를 실행할 수 없습니다.");
                }
                else if (cmd == "refresh") AssetDatabase.Refresh();
                else if (cmd == "save")
                {
                    if (!UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes())
                        throw new InvalidOperationException("씬을 저장할 수 없습니다.");
                }
                else if (cmd.StartsWith("win:")) PlayGame().DebugOpenWindow(cmd.Substring(4));
                else if (cmd == "closewin") PlayGame().DebugCloseWindow();
                else if (cmd.StartsWith("stroke:"))
                {
                    var cells = Array.ConvertAll(cmd.Substring(7).Split(','), int.Parse);
                    if (cells.Length != 4) throw new FormatException("stroke:r0,c0,r1,c1");
                    PlayGame().DebugStroke(cells[0], cells[1], cells[2], cells[3]);
                }
                else if (cmd.StartsWith("tab:")) PlayGame().DebugTab(int.Parse(cmd.Substring(4)));
                else if (cmd.StartsWith("unlock:")) PlayGame().DebugUnlock(int.Parse(cmd.Substring(7)));
                else if (cmd == "clear") PlayGame().DebugClear();
                else if (cmd == "rankup") PlayGame().DebugRankUp();
                else if (cmd == "prestige") PlayGame().DebugPrestige();
                else if (cmd == "confirm") PlayGame().confirmYes.onClick.Invoke();
                else if (cmd.StartsWith("pic:")) PlayGame().DebugJump(int.Parse(cmd.Substring(4)));
                else if (cmd.StartsWith("money:"))
                    PlayGame().DebugMoney(double.Parse(cmd.Substring(6), System.Globalization.CultureInfo.InvariantCulture));
                Log("ok " + cmd);
            }
            catch (Exception e) { Log("ERROR " + cmd + " " + e.Message); }
        }
    }
}
