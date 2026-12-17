using Shop.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shop.Game
{
    /// <summary>
    /// シーンの切り替え（kihonsekkei.md 3.1）。暗くしてから読み込み、明るく戻す。
    /// Title → Opening → Game → Ending →（もう一度: Game / タイトルへ: Title）。
    /// 本編の結果は Last に置いて Ending へ渡す。
    /// </summary>
    public static class SceneFlow
    {
        public const string Title = "Title", Opening = "Opening", Game = "Game", Ending = "Ending";

        static SceneFader _fader;

        /// <summary>いちばん新しい結果。本編を最後まで遊んでいなければ null。</summary>
        public static GameResult Last { get; private set; }
        /// <summary>Last を出した本編の設定（星の最大、月の数え方に使う）。</summary>
        public static GameConfig LastConfig { get; private set; }
        /// <summary>切り替えを始めてから読み込みが終わるまで。この間の操作は受けない。</summary>
        public static bool Busy => _fader != null && _fader.IsLeaving;

        public static void Go(string scene)
        {
            if (Busy) return;
            if (_fader == null)
            {
                var go = new GameObject("SceneFader");
                Object.DontDestroyOnLoad(go);
                _fader = go.AddComponent<SceneFader>();
            }
            _fader.Leave(scene);
        }

        public static void GoToEnding(GameResult result, GameConfig config)
        {
            if (Busy) return;
            Last = result;
            LastConfig = config;
            Go(Ending);
        }
    }

    /// <summary>画面全体を黒で覆って、シーンの切り替えをつなぐ。SceneFlow が作り、シーンをまたいで残る。</summary>
    public sealed class SceneFader : MonoBehaviour
    {
        const float Seconds = 0.35f;
        /// <summary>読み込みの直後は 1 フレームが長いので、1 回で進む量を抑える。</summary>
        const float MaxStep = 0.05f;

        string _next;
        float _alpha;
        bool _loading;

        public bool IsLeaving => _next != null;

        public void Leave(string scene) => _next = scene;

        void Update()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep) / Seconds;
            _alpha = Mathf.Clamp01(_alpha + (IsLeaving ? step : -step));
            if (!IsLeaving || _loading || _alpha < 1f) return;
            _loading = true;
            SceneManager.LoadScene(_next);
        }

        void OnEnable() => SceneManager.sceneLoaded += OnLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnLoaded;

        /// <summary>
        /// 読み込みは次のフレームで終わる。それまで IsLeaving を残さないと、前のシーンがもう一度切り替えを始めて、
        /// エンディングが 2 回読み込まれる（スコアも 2 回送られる）。
        /// </summary>
        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            _next = null;
            _loading = false;
        }

        void OnGUI()
        {
            if (_alpha <= 0f) return;
            GUI.depth = -100;   // どの画面より手前
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, _alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
