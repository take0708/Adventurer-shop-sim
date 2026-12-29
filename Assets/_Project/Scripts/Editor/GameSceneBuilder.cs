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

            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildSettings();
            Debug.Log($"Game シーンを作りました: {ScenePath}");
        }

        /// <summary>Title シーン（SC-01）。ビルドの最初のシーン。</summary>
        [MenuItem("Shop/Build Title Scene")]
        public static void BuildTitle() =>
            BuildScreen(TitleScenePath, "Title", new Color(0.22f, 0.3f, 0.22f), go => go.AddComponent<TitleScreen>());

        /// <summary>Opening シーン（SC-12）。</summary>
        [MenuItem("Shop/Build Opening Scene")]
        public static void BuildOpening() =>
            BuildScreen(OpeningScenePath, "Opening", new Color(0.12f, 0.14f, 0.2f), go => go.AddComponent<OpeningScreen>());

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
