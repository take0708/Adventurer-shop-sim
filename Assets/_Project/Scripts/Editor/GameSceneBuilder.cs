using System.Collections.Generic;
using Shop.Data;
using Shop.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shop.Editor
{
    /// <summary>
    /// Title・Opening・Game・Ending の各シーンを組み立てる（kousei.md 2 章のシーン）。カメラ、GameRunner、EventRouter、View、配置モードを置いてつなぐ。
    /// 作り直すと手で足した物は消えるので、シーンを手で触り始めたら使わない。
    /// </summary>
    public static class GameSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        const string OpeningScenePath = "Assets/_Project/Scenes/Opening.unity";
        const string EndingScenePath = "Assets/_Project/Scenes/Ending.unity";
        const string FontPath = "Assets/_Project/Fonts/MPLUSRounded1c-Regular.ttf";

        [MenuItem("Shop/Build Game Scene")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabase.DefaultPath) == null) Step1DataCreator.Create();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene で読み込み済みのアセットが外れることがあるので、シーンを作ったあとで読む
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabase.DefaultPath);
            var comments = Step1DataCreator.CreateCommentTable();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.55f, 0.36f);
            camGo.transform.position = new Vector3(0, 0, -10);

            var game = new GameObject("Game");
            var runner = game.AddComponent<GameRunner>();
            var router = game.AddComponent<EventRouter>();

            var grid = new GameObject("Grid").AddComponent<GridView>();
            var fixtures = new GameObject("Fixtures").AddComponent<FixtureView>();
            var shelves = new GameObject("Shelves").AddComponent<ShelfView>();
            var counters = new GameObject("Counters").AddComponent<CounterView>();
            var customers = new GameObject("Customers").AddComponent<CustomerView>();
            var merchantView = new GameObject("Merchant").AddComponent<MerchantView>();
            var floating = new GameObject("FloatingText").AddComponent<FloatingText>();
            var bubbles = new GameObject("CommentBubbles").AddComponent<CommentBubbles>();
            var placement = new GameObject("PlacementMode").AddComponent<PlacementMode>();
            var ui = new GameObject("UI");
            var hud = ui.AddComponent<Hud>();
            var menu = ui.AddComponent<BottomMenu>();
            var wholesaler = ui.AddComponent<WholesalerPanel>();
            var shelfPanel = ui.AddComponent<ShelfAssignPanel>();
            var expand = ui.AddComponent<ExpandPanel>();
            var merchantPanel = ui.AddComponent<MerchantPanel>();
            var modal = ui.AddComponent<ModalQueue>();
            var font = ui.AddComponent<ImGuiFont>();
            var tips = ui.AddComponent<TipsPanel>();
            var help = ui.AddComponent<HelpPanel>();
            var titleConfirm = ui.AddComponent<TitleConfirmPanel>();

            Set(runner, "_database", db);
            Set(runner, "_router", router);
            Set(grid, "_runner", runner);
            Set(grid, "_camera", cam);
            Set(fixtures, "_runner", runner);
            Set(shelves, "_runner", runner);
            Set(counters, "_runner", runner);
            Set(customers, "_runner", runner);
            Set(merchantView, "_runner", runner);
            Set(merchantView, "_camera", cam);
            Set(merchantView, "_panel", merchantPanel);
            Set(merchantView, "_placement", placement);
            Set(floating, "_runner", runner);
            Set(floating, "_camera", cam);
            Set(bubbles, "_table", comments);
            Set(bubbles, "_customers", customers);
            Set(bubbles, "_camera", cam);
            Set(placement, "_runner", runner);
            Set(placement, "_camera", cam);
            Set(placement, "_wholesaler", wholesaler);
            Set(hud, "_runner", runner);
            Set(hud, "_help", help);
            Set(menu, "_runner", runner);
            Set(menu, "_placement", placement);
            Set(menu, "_wholesaler", wholesaler);
            Set(menu, "_expand", expand);
            Set(menu, "_merchant", merchantPanel);
            Set(menu, "_modal", modal);
            Set(expand, "_runner", runner);
            Set(merchantPanel, "_runner", runner);
            Set(wholesaler, "_runner", runner);
            Set(shelfPanel, "_runner", runner);
            Set(shelfPanel, "_camera", cam);
            Set(shelfPanel, "_placement", placement);
            Set(modal, "_runner", runner);
            Set(font, "_font", AssetDatabase.LoadAssetAtPath<Font>(FontPath));
            Set(tips, "_runner", runner);
            Set(tips, "_camera", cam);
            Set(tips, "_placement", placement);
            Set(tips, "_wholesaler", wholesaler);
            Set(tips, "_shelfPanel", shelfPanel);
            Set(tips, "_expand", expand);
            Set(tips, "_merchant", merchantPanel);
            Set(tips, "_modal", modal);
            Set(help, "_runner", runner);
            Set(help, "_expand", expand);
            Set(help, "_merchant", merchantPanel);
            Set(help, "_modal", modal);
            Set(help, "_titleConfirm", titleConfirm);
            Set(menu, "_titleConfirm", titleConfirm);
            Set(tips, "_titleConfirm", titleConfirm);
            Set(titleConfirm, "_runner", runner);
            // 描き直しの順: 床 → 配置物 → 棚の中身 → カウンター → 客 → 行商人 → 文字 → 配置モード → パネル → 月末などのダイアログ
            SetList(router, "_handlers", new List<Object> { grid, fixtures, shelves, counters, customers, merchantView, floating, bubbles, placement, wholesaler, shelfPanel, expand, merchantPanel, modal, help, titleConfirm });
            AddShopAudio();
            AddMusic("bgm_shop");

            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildSettings();
            Debug.Log($"Game シーンを作りました: {ScenePath}");
        }

        /// <summary>開いている Game シーンに、効果音（ShopAudio）を足す（あれば作り直す）。保存はしない。</summary>
        [MenuItem("Shop/Add Shop Audio")]
        public static void AddShopAudio()
        {
            var gameGo = GameObject.Find("Game");
            var router = gameGo != null ? gameGo.GetComponent<EventRouter>() : null;
            if (router == null)
            {
                Debug.LogError("Game シーンを開いてから実行する");
                return;
            }
            var old = Object.FindAnyObjectByType<ShopAudio>();
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var audio = new GameObject("Audio").AddComponent<ShopAudio>();
            Set(audio, "_purchase", LoadClip("se_purchase"));
            Set(audio, "_nothingFound", LoadClip("se_nothing_found"));

            var handlers = new List<Object>();
            var p = new SerializedObject(router).FindProperty("_handlers");
            for (int i = 0; i < p.arraySize; i++)
            {
                var h = p.GetArrayElementAtIndex(i).objectReferenceValue;
                if (h != null) handlers.Add(h);
            }
            handlers.Add(audio);
            SetList(router, "_handlers", handlers);
            EditorSceneManager.MarkSceneDirty(router.gameObject.scene);
        }

        /// <summary>開いているシーンに、そのシーンの BGM（SceneMusic）を足す（あれば作り直す）。保存はしない。</summary>
        [MenuItem("Shop/Add Scene Music")]
        public static void AddSceneMusic()
        {
            switch (EditorSceneManager.GetActiveScene().name)
            {
                // タイトルとオープニングは同じ曲にして、途切れずに続ける
                case SceneFlow.Title:
                case SceneFlow.Opening: AddMusic("bgm_title"); break;
                case SceneFlow.Game: AddMusic("bgm_shop"); break;
                case SceneFlow.Ending: AddMusic("bgm_ending"); break;
                default: Debug.LogError("Title・Opening・Game・Ending のどれかを開いてから実行する"); break;
            }
        }

        static void AddMusic(string clip)
        {
            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var old = Object.FindAnyObjectByType<SceneMusic>();
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var music = new GameObject("Music").AddComponent<SceneMusic>();
            var audio = LoadClip(clip);
            Set(music, "_clip", audio);
            // 1 周の長さは取り込んだ音から決める（WebGL では圧縮の余白が付き、実行中の clip.length は少し長くなる）
            var so = new SerializedObject(music);
            so.FindProperty("_loopSeconds").floatValue = MusicPlayer.LoopSecondsOf(audio);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(music.gameObject.scene);
        }

        static AudioClip LoadClip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/{name}.wav");
            if (clip == null) Debug.LogError($"音がない: {name}.wav（tools/make_audio.py で作る）");
            return clip;
        }

        /// <summary>Title シーン（SC-01）。ビルドの最初のシーン。</summary>
        [MenuItem("Shop/Build Title Scene")]
        public static void BuildTitle() =>
            BuildScreen(TitleScenePath, "Title", new Color(0.36f, 0.55f, 0.36f), go =>
            {
                go.AddComponent<TitleScreen>();
                AssignUiArt();
                AddTitleBackdrop();
            });

        /// <summary>開いている Title か Opening のシーンに、ボタンなどの絵（Sprites/UI）を登録する。保存はしない。</summary>
        [MenuItem("Shop/Assign UI Art")]
        public static void AssignUiArt()
        {
            MonoBehaviour screen = Object.FindAnyObjectByType<TitleScreen>();
            if (screen == null) screen = Object.FindAnyObjectByType<OpeningScreen>();
            if (screen == null)
            {
                Debug.LogError("Title か Opening のシーンを開いてから実行する");
                return;
            }
            var art = new List<Object>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Sprites/UI" }))
                art.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)));
            art.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            SetList(screen, "_art", art);
            EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
        }

        /// <summary>開いている Title シーンに、背景の店を足す（あれば作り直す）。保存はしない。</summary>
        [MenuItem("Shop/Add Title Backdrop")]
        public static void AddTitleBackdrop()
        {
            var screen = Object.FindAnyObjectByType<TitleScreen>();
            var cam = Object.FindAnyObjectByType<Camera>();
            if (screen == null || cam == null)
            {
                Debug.LogError("Title シーンを開いてから実行する");
                return;
            }
            var old = Object.FindAnyObjectByType<TitleBackdrop>();
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("Backdrop");
            var backdrop = root.AddComponent<TitleBackdrop>();
            var runner = AddShop(root, backdrop);
            Set(backdrop, "_runner", runner);
            Set(backdrop, "_camera", cam);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        /// <summary>開いている Opening シーンに、背景の店を足す（あれば作り直す）。保存はしない。</summary>
        [MenuItem("Shop/Add Opening Backdrop")]
        public static void AddOpeningBackdrop()
        {
            var screen = Object.FindAnyObjectByType<OpeningScreen>();
            var cam = Object.FindAnyObjectByType<Camera>();
            if (screen == null || cam == null)
            {
                Debug.LogError("Opening シーンを開いてから実行する");
                return;
            }
            var old = Object.FindAnyObjectByType<OpeningBackdrop>();
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("Backdrop");
            var backdrop = root.AddComponent<OpeningBackdrop>();
            // 撮り終えたら店だけを止めるので、店は子に分ける
            var shop = new GameObject("Shop");
            shop.transform.SetParent(root.transform, false);
            var runner = AddShop(shop, null);
            Set(backdrop, "_runner", runner);
            Set(backdrop, "_router", shop.GetComponent<EventRouter>());
            Set(backdrop, "_customers", shop.GetComponentInChildren<CustomerView>());
            Set(backdrop, "_camera", cam);
            Set(screen, "_backdrop", backdrop);
            cam.backgroundColor = new Color(0.36f, 0.55f, 0.36f);   // 本編の店の外と同じ色
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        /// <summary>root に、見せるだけの店（GameRunner、EventRouter、View）を足す。last は View のあとにイベントを受ける物。</summary>
        static GameRunner AddShop(GameObject root, MonoBehaviour last)
        {
            var runner = root.AddComponent<GameRunner>();
            var router = root.AddComponent<EventRouter>();
            var views = new List<Object>
            {
                AddView<GridView>(root, "Grid", runner), AddView<FixtureView>(root, "Fixtures", runner),
                AddView<ShelfView>(root, "Shelves", runner), AddView<CounterView>(root, "Counters", runner),
                AddView<CustomerView>(root, "Customers", runner),
            };
            if (last != null) views.Add(last);
            Set(runner, "_database", AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabase.DefaultPath));
            Set(runner, "_router", router);
            SetList(router, "_handlers", views);
            return runner;
        }

        static T AddView<T>(GameObject root, string name, GameRunner runner) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var view = go.AddComponent<T>();
            Set(view, "_runner", runner);
            return view;
        }

        /// <summary>Opening シーン（SC-12）。</summary>
        [MenuItem("Shop/Build Opening Scene")]
        public static void BuildOpening() =>
            BuildScreen(OpeningScenePath, "Opening", new Color(0.36f, 0.55f, 0.36f), go =>
            {
                go.AddComponent<OpeningScreen>();
                AssignUiArt();
                AddOpeningBackdrop();
            });

        /// <summary>Ending シーン（SC-11）。スコアの送信もここ。</summary>
        [MenuItem("Shop/Build Ending Scene")]
        public static void BuildEnding() =>
            BuildScreen(EndingScenePath, "Ending", new Color(0.24f, 0.17f, 0.14f), go =>
            {
                var submitter = go.AddComponent<UnityroomScoreSubmitter>();
                Set(go.AddComponent<EndingScreen>(), "_submitter", submitter);
            });

        /// <summary>カメラと 1 つの画面だけのシーンを作る。</summary>
        static void BuildScreen(string path, string name, Color background, System.Action<GameObject> addScreen)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            camGo.transform.position = new Vector3(0, 0, -10);
            var screen = new GameObject(name);
            addScreen(screen);
            AddMusic(name == SceneFlow.Ending ? "bgm_ending" : "bgm_title");
            Set(screen.AddComponent<ImGuiFont>(), "_font", AssetDatabase.LoadAssetAtPath<Font>(FontPath));

            EditorSceneManager.SaveScene(scene, path);
            UpdateBuildSettings();
            Debug.Log($"{name} シーンを作りました: {path}");
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetList(Object target, string field, List<Object> values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>ビルドのシーン一覧を、Title → Opening → Game → Ending の順にする（まだ作っていないものは飛ばす）。</summary>
        static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var path in new[] { TitleScenePath, OpeningScenePath, ScenePath, EndingScenePath })
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
