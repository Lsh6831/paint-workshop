using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaintWorkshop.EditorTools
{
    /// <summary>
    /// 처음 한 번 Main 씬을 만들어 Hierarchy에 모든 오브젝트를 저장한다.
    /// 이후에는 씬을 직접 고치면 되고, 이 메뉴는 처음부터 다시 만들 때만 쓴다.
    /// 그림·도구 데이터 에셋은 이미 있으면 덮어쓰지 않는다.
    /// </summary>
    public static class SceneBuilder
    {
        const string Root = "Assets/Game";
        const string ScenePath = Root + "/Scenes/Main.unity";
        static Font font;
        static Sprite square, round, circle, ring;
        internal static void SetUiStyle(Font uiFont, Sprite rounded) { font = uiFont; round = rounded; }

        [MenuItem("Paint Workshop/Main 씬 다시 만들기 (덮어쓰기)")]
        static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Main 씬 다시 만들기",
                    "Main 씬을 새로 만들어 덮어씁니다. Hierarchy에서 고친 내용은 사라집니다.\n그림·도구 데이터 에셋은 그대로 둡니다.", "다시 만들기", "취소"))
                return;
            BuildAll();
        }

        public static void BuildAll()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var f in new[] { "Art", "Art/Items", "Data/Pictures", "Data/Tools", "Prefabs", "Scenes" })
                Directory.CreateDirectory(Path.Combine(Root, f));
            MakeTextures();
            ImportItems();
            font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/malgun.ttf");
            var pics = Pictures();
            var tools = Tools();
            var drop = DropPrefab();
            BuildScene(scene, pics, tools, drop);
            PlayerSettings.companyName = "PaintWorkshop";
            PlayerSettings.productName = "물감 공방";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("[PaintWorkshop] Main 씬 생성 완료");
        }

        // ---------- 텍스처 ----------
        static void MakeTextures()
        {
            Tex("square", 64, (x, y) => 1f);
            Tex("circle", 64, (x, y) => Mathf.Clamp01(31.5f - Vector2.Distance(new Vector2(x, y), new Vector2(32, 32))));
            Tex("ring", 128, (x, y) => Mathf.Clamp01(5f - Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(64, 64)) - 56f)));
            Tex("round", 64, (x, y) =>
            {
                float qx = Mathf.Max(Mathf.Abs(x - 32) - 8, 0), qy = Mathf.Max(Mathf.Abs(y - 32) - 8, 0);
                return Mathf.Clamp01(24.5f - Mathf.Sqrt(qx * qx + qy * qy));
            });
            AssetDatabase.Refresh();
            square = SpriteAt(Root + "/Art/square.png", 64, Vector4.zero);
            circle = SpriteAt(Root + "/Art/circle.png", 64, Vector4.zero);
            ring = SpriteAt(Root + "/Art/ring.png", 128, Vector4.zero);
            round = SpriteAt(Root + "/Art/round.png", 64, new Vector4(28, 28, 28, 28));
        }

        internal static Sprite BrushCursorSprite()
        {
            const string name = "brush-soft";
            string path = $"{Root}/Art/{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite) return sprite;
            Tex(name, 64, (x, y) => 1 - Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(9, 32, Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)))));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return SpriteAt(path, 64, Vector4.zero);
        }

        internal static Sprite GeneratedUiSprite(string name, int width, int height, System.Func<int, int, Color> pixel)
        {
            string path = $"{Root}/Art/{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite) return sprite;
            if (!File.Exists(path))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        pixels[y * width + x] = pixel(x, y);
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return SpriteAt(path, width, Vector4.zero);
        }

        static void Tex(string name, int size, System.Func<float, float, float> alpha)
        {
            string path = $"{Root}/Art/{name}.png";
            if (File.Exists(path)) return;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    t.SetPixel(x, y, new Color(1, 1, 1, alpha(x + .5f, y + .5f)));
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        static Sprite SpriteAt(string path, float ppu, Vector4 border)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = border;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void ImportItems()
        {
            string src = Path.GetFullPath(Path.Combine(Application.dataPath, "../prototype/assets"));
            if (Directory.Exists(src))
                foreach (var f in Directory.GetFiles(src, "*.png"))
                {
                    string dst = Path.Combine(Root, "Art/Items", Path.GetFileName(f));
                    if (!File.Exists(dst)) File.Copy(f, dst);
                }
            AssetDatabase.Refresh();
            foreach (var n in new[] { "drop", "blot", "pipette", "spray", "bucket", "roller", "palette", "paint", "star" })
                if (File.Exists(Item(n))) SpriteAt(Item(n), 256, Vector4.zero);
        }

        static string Item(string n) => $"{Root}/Art/Items/{n}.png";
        static Sprite ItemSprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Item(n));

        // ---------- 데이터 ----------
        internal static PictureData[] Pictures()
        {
            var defs = new (string file, string title, string pal, string[] rows)[]
            {
                ("01_Sunset", "해질녘 바다", "p#6b4c9a n#e8664a o#f29e4c y#ffd65a s#2f6fb0 l#8fd3f4",
                    new[] { "pppppppppppp", "pppppppppppp", "nnnnnnnnnnnn", "nnnnyyyynnnn", "oooyyyyyyooo", "oooyyyyyyooo", "ooooyyyyoooo", "yyyyyyyyyyyy", "ssssllllssss", "sssssllsssss", "sllsssssslls", "ssssssssssss", "ssslsssslsss", "ssssssssssss" }),
                ("02_House", "작은 집", "s#9fd8ff r#d9423b c#7a7f8c y#ffd66b w#5fb8e8 d#8a5532 g#5cbf4a",
                    new[] { "ssssssssssss", "sssssrrsccss", "ssssrrrrccss", "sssrrrrrrsss", "ssrrrrrrrrss", "srrrrrrrrrrs", "ssyyyyyyyyss", "ssywwyywwyss", "ssywwyywwyss", "ssyyyyyyyyss", "ssyyyddyyyss", "ssyyyddyyyss", "gggggggggggg", "gggggggggggg" }),
                ("03_Cat", "고양이", "b#8fd0e8 o#f2913d w#ffffff k#2b2230 p#ff8fa3 g#6cc25a",
                    new[] { "bbbbbbbbbbbb", "bobbbbbbbbob", "boobbbbbboob", "boooooooooob", "boooooooooob", "bookwoowkoob", "bookkookkoob", "boooooooooob", "booooppoooob", "bowooooooowb", "bbooowwooobb", "bbbooooooobb", "gggggggggggg", "gggggggggggg" }),
                ("04_Balloon", "열기구", "s#7cc8f5 r#e8434f y#ffd34d l#5a4636 b#a8743f c#ffffff",
                    new[] { "ssssssssssss", "ssssrryyssss", "sssrryyrrsss", "ssrryyrryyss", "ssrryyrryyss", "ssrryyrryyss", "sssrryyrrsss", "ccssrryysscc", "cccssllssccc", "sssssllsssss", "sssssbbsssss", "ssssbbbbssss", "sssssssscccs", "sssssscccccc" }),
                ("05_Mushroom", "버섯 숲", "d#2f6b4f r#e5383b w#fff4e0 g#7fd35b",
                    new[] { "dddddddddddd", "ddddrrrrdddd", "dddrrwrrrddd", "ddrrrrrrwrdd", "drwrrrrrrrrd", "drrrrwrrrrrd", "dddwwwwwwddd", "ddddwwwwdddd", "ddddwwwwdddd", "ddddwwwwdddd", "dgddwwwwddgd", "gggdwwwwdggg", "gggggggggggg", "gggggggggggg" }),
            };
            var list = new PictureData[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                string path = $"{Root}/Data/Pictures/{defs[i].file}.asset";
                var a = AssetDatabase.LoadAssetAtPath<PictureData>(path);
                if (!a)
                {
                    a = ScriptableObject.CreateInstance<PictureData>();
                    a.title = defs[i].title;
                    foreach (var e in defs[i].pal.Split(' '))
                    {
                        ColorUtility.TryParseHtmlString(e.Substring(1), out var col);
                        a.palette.Add(new PictureData.PaletteEntry { key = e.Substring(0, 1), color = col });
                    }
                    a.rows = defs[i].rows;
                    AssetDatabase.CreateAsset(a, path);
                }
                list[i] = a;
            }
            return FieldPictures.Extend(list, Root + "/Data/Pictures");
        }

        static ToolData[] Tools()
        {
            var defs = new (string file, string name, string desc, ToolKind kind, double cost, double power, int unlock, string color, string sprite, float size)[]
            {
                ("01_Drop", "물방울", "튕기며 한 칸씩", ToolKind.Drop, 15, 1, 0, "#4aa3ff", "drop", .72f),
                ("02_Blot", "번짐", "맞은 칸 주변 3×3", ToolKind.Blot, 150, 2, 1, "#ff6fae", "blot", .85f),
                ("03_Seeker", "스포이트", "벽에서 빈 칸으로 유도", ToolKind.Seeker, 700, 5, 2, "#7bd88f", "pipette", .9f),
                ("04_Pierce", "스프레이", "칸을 뚫고 지나감", ToolKind.Pierce, 2500, 9, 3, "#ffb347", "spray", .8f),
            };
            var list = new ToolData[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string path = $"{Root}/Data/Tools/{d.file}.asset";
                var a = AssetDatabase.LoadAssetAtPath<ToolData>(path);
                if (!a)
                {
                    a = ScriptableObject.CreateInstance<ToolData>();
                    a.displayName = d.name; a.description = d.desc; a.kind = d.kind; a.baseCost = d.cost; a.basePower = d.power;
                    a.unlockPicture = d.unlock; a.spriteSize = d.size;
                    ColorUtility.TryParseHtmlString(d.color, out a.color);
                    a.sprite = ItemSprite(d.sprite);
                    AssetDatabase.CreateAsset(a, path);
                }
                list[i] = a;
            }
            return list;
        }

        static Drop DropPrefab()
        {
            string path = Root + "/Prefabs/Drop.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<Drop>(path);
            if (existing) return existing;
            string matPath = Root + "/Art/Trail.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(mat, matPath); }
            var go = new GameObject("Drop");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ItemSprite("drop"); sr.sortingOrder = 20;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = .18f; tr.widthMultiplier = .3f; tr.minVertexDistance = .03f;
            tr.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            tr.sharedMaterial = mat; tr.sortingOrder = 19;
            var d = go.AddComponent<Drop>();
            d.body = sr; d.trail = tr;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path).GetComponent<Drop>();
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------- 씬 ----------
        static GameObject Obj(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go;
        }

        internal static SpriteRenderer Quad(string name, Transform parent, Vector3 pos, Vector2 size, Color c, int order, Sprite s = null)
        {
            var go = Obj(name, parent, pos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s ? s : square; sr.color = c; sr.sortingOrder = order;
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            return sr;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static void BuildScene(UnityEngine.SceneManagement.Scene scene, PictureData[] pics, ToolData[] tools, Drop dropPrefab)
        {
            const int cols = 12, rows = 14;
            const float cs = .64f, boardY = 3.52f, bottom = -1.75f;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 9.6f; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#211a29");
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var world = Obj("World", null, Vector3.zero).transform;
            Quad("Workbench", world, new Vector3(0, -5f, 0), new Vector2(14, 8.5f), Hex("#2a2133"), -5);
            var board = Obj("Board", world, new Vector3(0, boardY, 0)).transform;
            Quad("FrameShadow", board, Vector3.zero, new Vector2(cols * cs + .46f, rows * cs + .46f), Hex("#8a6a32"), -1);
            Quad("Frame", board, Vector3.zero, new Vector2(cols * cs + .36f, rows * cs + .36f), Hex("#c9a15a"), 0);
            Quad("Backing", board, Vector3.zero, new Vector2(cols * cs + .06f, rows * cs + .06f), Hex("#3a2c22"), 1);
            var tileRoot = Obj("Tiles", board, Vector3.zero).transform;
            var tiles = new Tile[cols * rows];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i = r * cols + c;
                    var sr = Quad($"Tile_{r:00}_{c:00}", tileRoot, new Vector3((c - (cols - 1) / 2f) * cs, ((rows - 1) / 2f - r) * cs, 0), Vector2.one * cs * .9f, pics[0].ColorAt(c, r), 2);
                    var fill = Quad("Fill", sr.transform, Vector3.zero, Vector2.one, Color.white, 3);
                    fill.gameObject.SetActive(false);
                    var t = sr.gameObject.AddComponent<Tile>();
                    t.baseRenderer = sr; t.fillRenderer = fill; t.index = i;
                    tiles[i] = t;
                }
            var launcher = Quad("Launcher", world, new Vector3(0, bottom + .25f, 0), Vector2.one * .9f, Color.white, 5, ItemSprite("palette"));
            var drops = Obj("Drops", world, Vector3.zero).transform;
            var fx = Obj("Effects", world, Vector3.zero).transform;
            var bucket = Quad("BucketFx", fx, new Vector3(0, 12, 0), Vector2.one * 1.5f, Color.white, 40, ItemSprite("bucket"));
            bucket.gameObject.SetActive(false);
            var roller = Quad("RollerFx", fx, new Vector3(-8, 0, 0), Vector2.one * 1.7f, Color.white, 40, ItemSprite("roller"));
            roller.transform.rotation = Quaternion.Euler(0, 0, -45);
            roller.gameObject.SetActive(false);

            // ---------- UI ----------
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0;
            var canvas = canvasGo.transform;

            var hud = Rect("HUD", canvas, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(1080, 180));
            var moneyIcon = Img(TL("MoneyIcon", hud, 24, 18, 84, 84), Color.white, ItemSprite("paint"), false);
            moneyIcon.preserveAspect = true;
            var moneyText = Txt(hud, "MoneyText", 120, 22, 420, 76, "0", 58, Color.white, TextAnchor.MiddleLeft);
            var titleText = Txt(hud, "TitleText", 480, 30, 576, 56, "1번째 그림", 38, Hex("#e9def2"), TextAnchor.MiddleRight);
            var progBg = Img(TL("ProgressBar", hud, 24, 110, 1032, 24), Hex("#3d3149"), round, true);
            var fillRt = Rect("Fill", progBg.transform, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            var progFill = Img(fillRt, Hex("#ff6fae"), square, false);
            progFill.type = Image.Type.Filled; progFill.fillMethod = Image.FillMethod.Horizontal; progFill.fillAmount = 0;
            var percent = Txt(hud, "PercentText", 24, 140, 420, 38, "0% 칠함", 30, Hex("#cbbfd6"), TextAnchor.MiddleLeft);
            var time = Txt(hud, "TimeText", 460, 140, 596, 38, "0:00", 30, Hex("#ffe08a"), TextAnchor.MiddleRight);

            var combo = Txt(canvas, "ComboText", 0, 0, 420, 44, "콤보 ×3", ComboFontSize, Color.white, TextAnchor.MiddleRight);
            Anchor(combo.rectTransform, new Vector2(.5f, 0), new Vector2(1, .5f), ComboPosition);
            combo.gameObject.AddComponent<Outline>().effectColor = Hex("#1d1626");
            combo.gameObject.SetActive(false);
            var hint = Txt(canvas, "HintText", 0, 0, 1000, 64, "회색 칸을 눌러 직접 칠해 보세요", 38, Color.white, TextAnchor.MiddleCenter);
            Anchor(hint.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, .5f), new Vector2(0, 880));

            var finish = Rect("FinishPanel", canvas, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(0, -610), new Vector2(760, 300));
            Img(finish, new Color(.17f, .13f, .21f, .93f), round, true);
            Txt(finish, "Title", 0, 18, 760, 100, "완성!", 86, Hex("#ffe08a"), TextAnchor.MiddleCenter);
            var stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                stars[s] = Img(TL("Star" + (s + 1), finish, 220 + s * 120, 120, 100, 100), Color.white, ItemSprite("star"), false);
                stars[s].preserveAspect = true;
            }
            var bonus = Txt(finish, "Bonus", 0, 228, 760, 56, "완성 보너스 +0", 36, Hex("#d8cde2"), TextAnchor.MiddleCenter);
            finish.gameObject.SetActive(false);

            var panel = Rect("BottomPanel", canvas, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), Vector2.zero, new Vector2(1080, 790));
            Img(panel, Hex("#2b2236"), round, true);
            var bomb = Skill(panel, "BombSkill", 20, 20, "물감 폭탄", Hex("#e94b84"), ItemSprite("bucket"));
            var rollerBtn = Skill(panel, "RollerSkill", 420, 20, "롤러", Hex("#2f95e0"), ItemSprite("roller"));
            var speed = Btn(panel, "SpeedButton", 820, 20, 240, 62, Hex("#43364f"), "속도 ×1", 30, Color.white, out var speedLabel);
            var sound = Btn(panel, "SoundButton", 820, 88, 240, 62, Hex("#43364f"), "소리 켬", 30, Color.white, out var soundLabel);

            var cards = new ToolCardView[tools.Length];
            for (int i = 0; i < tools.Length; i++)
            {
                float x = 20 + (i % 2) * 530, y = 172 + (i / 2) * 192;
                var card = TL("ToolCard_" + tools[i].name, panel, x, y, 510, 182);
                Img(card, Hex("#3a2f46"), round, true);
                var v = card.gameObject.AddComponent<ToolCardView>();
                v.icon = Img(TL("Icon", card, 14, 12, 100, 100), Color.white, tools[i].sprite, false);
                v.icon.preserveAspect = true;
                v.nameText = Txt(card, "Name", 126, 8, 370, 52, tools[i].displayName, 42, Color.white, TextAnchor.MiddleLeft);
                v.statsText = Txt(card, "Stats", 126, 58, 370, 62, "×0 · 위력 1", 25, Hex("#d8cde2"), TextAnchor.UpperLeft);
                v.buyButton = Btn(card, "BuyButton", 14, 120, 236, 52, Hex("#6ccb45"), "구매", 30, Hex("#20311f"), out v.buyText);
                v.upgradeButton = Btn(card, "UpgradeButton", 260, 120, 236, 52, Hex("#3f8fe8"), "강화", 30, Color.white, out v.upgradeText);
                var lockRt = Rect("Lock", card, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
                Img(lockRt, new Color(.13f, .1f, .17f, .82f), round, true);
                v.lockText = Txt(lockRt, "LockText", 0, 0, 510, 182, "열림 조건", 32, Hex("#b3a8bf"), TextAnchor.MiddleCenter);
                v.lockOverlay = lockRt.gameObject;
                v.lockOverlay.SetActive(i > 0);
                cards[i] = v;
            }
            var brush = Btn(panel, "BrushButton", 20, 562, 510, 86, Hex("#f2b33d"), "붓 강화", 32, Hex("#3b2500"), out var brushLabel);
            var rankUp = Btn(panel, "RankUpButton", 550, 562, 510, 86, Hex("#8a4fe0"), "랭크업", 32, Color.white, out var rankUpLabel);
            var gal = TL("Gallery", panel, 20, 664, 1040, 104);
            Img(gal, Hex("#231b2c"), round, true);
            Txt(gal, "Label", 22, 0, 140, 104, "갤러리", 32, Hex("#d8cde2"), TextAnchor.MiddleLeft);
            var thumbs = TL("Thumbs", gal, 160, 17, 860, 70);
            var hl = thumbs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // ---------- 게임 ----------
            var game = new GameObject("Game").AddComponent<PaintGame>();
            game.pictures = pics; game.tools = tools;
            game.cam = cam; game.canvasScaler = scaler; game.board = board; game.tiles = tiles;
            game.launcher = launcher.transform; game.dropRoot = drops; game.dropPrefab = dropPrefab; game.fxRoot = fx;
            game.bucketFx = bucket; game.rollerFx = roller; game.particleSprite = circle; game.ringSprite = ring; game.font = font;
            game.cellSize = cs; game.fieldBottom = bottom; game.cols = cols; game.rows = rows;
            game.moneyText = moneyText; game.titleText = titleText; game.percentText = percent; game.timeText = time;
            game.comboText = combo; game.hintText = hint; game.progressFill = progFill;
            game.finishPanel = finish.gameObject; game.finishBonus = bonus; game.finishStars = stars;
            game.cards = cards; game.bombButton = bomb; game.rollerButton = rollerBtn;
            game.speedButton = speed; game.soundButton = sound; game.brushButton = brush; game.rankUpButton = rankUp;
            game.speedLabel = speedLabel; game.soundLabel = soundLabel; game.brushLabel = brushLabel; game.rankUpLabel = rankUpLabel;
            game.galleryRoot = thumbs;
            SceneUpgrader.AddMissing(game);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ---------- UI 도우미 ----------
        internal static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        internal static RectTransform TL(string name, Transform parent, float x, float y, float w, float h)
            => Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        internal const int ComboFontSize = 28;
        internal static readonly Vector2 ComboPosition = new Vector2(-90, 817);

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos;
        }

        internal static Image Img(RectTransform rt, Color c, Sprite s, bool sliced)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        internal static Text Txt(Transform parent, string name, float x, float y, float w, float h, string text, int size, Color c, TextAnchor a)
        {
            var rt = TL(name, parent, x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = c; t.alignment = a;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Min(size, 20); t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            return t;
        }

        internal static Button Btn(Transform parent, string name, float x, float y, float w, float h, Color bg, string label, int size, Color fg, out Text text)
        {
            var rt = TL(name, parent, x, y, w, h);
            var img = Img(rt, bg, round, true);
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            text = Txt(rt, "Label", 0, 0, w, h, label, size, fg, TextAnchor.MiddleCenter);
            return b;
        }

        static SkillButtonView Skill(Transform parent, string name, float x, float y, string label, Color bg, Sprite icon)
        {
            var b = Btn(parent, name, x, y, 380, 130, bg, "", 10, Color.white, out var unused);
            Object.DestroyImmediate(unused.gameObject);
            var v = b.gameObject.AddComponent<SkillButtonView>();
            v.button = b;
            var ic = Img(TL("Icon", b.transform, 14, 12, 106, 106), Color.white, icon, false);
            ic.preserveAspect = true;
            v.label = Txt(b.transform, "Label", 128, 14, 240, 58, label, 42, Color.white, TextAnchor.MiddleLeft);
            v.sub = Txt(b.transform, "Sub", 128, 72, 240, 44, "준비", 28, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            var cdRt = Rect("Cooldown", b.transform, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            v.cooldown = Img(cdRt, new Color(.08f, .05f, .1f, .72f), round, false);
            v.cooldown.type = Image.Type.Filled; v.cooldown.fillMethod = Image.FillMethod.Radial360; v.cooldown.fillAmount = 0;
            return v;
        }
    }
}
