using Shop.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shop.Game
{
    /// <summary>
    /// エンディング（SC-11、kihonsekkei.md 7.5、shousaisekkei.md 9.4）。最後の星に合わせた文章 → 結果発表 → もう一度 / タイトルへ。
    /// シーンが始まったときにスコア（総売上）を 1 回送る。失敗したら「送信できませんでした」と再送ボタン。
    /// 結果は SceneFlow.Last から受け取る。
    /// 仮の UI: IMGUI で描く。uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class EndingScreen : MonoBehaviour
    {
        const float Width = 460f, Height = 500f, StoryWidth = 640f;

        [Tooltip("IScoreSubmitter を実装したコンポーネント。なければ送らない")]
        [SerializeField] MonoBehaviour _submitter;

        enum SendState { NotSent, Sending, Sent, Failed, NoSubmitter }

        GameResult _result;
        GameConfig _config;
        SendState _send;
        bool _showResult;
        GUIStyle _title, _score, _story;

        void Start()
        {
            _result = SceneFlow.Last;
            _config = SceneFlow.LastConfig;
            if (_result != null) Send(_result);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || SceneFlow.Busy || _result == null || _showResult) return;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) _showResult = true;
        }

        void OnGUI()
        {
            if (_title == null)
            {
                _title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _score = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _score.normal.textColor = new Color(1f, 0.85f, 0.2f);
                _story = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            if (_result != null && _showResult) DrawResult(_result, _config);
            else DrawStory();
        }

        void DrawStory()
        {
            bool has = _result != null;
            GUILayout.BeginArea(new Rect((Screen.width - StoryWidth) / 2, Screen.height * 0.12f, StoryWidth, Screen.height * 0.8f));
            // 結果がないのは、エディタでこのシーンから始めたとき
            GUILayout.Label(has ? StoryText.Ending(_result.FinalStar, _config.MaxStar) : "まだ結果がありません（本編を最後まで遊ぶと出ます）", _story, GUILayout.Height(320));
            GUILayout.Space(12);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool next = GUILayout.Button(has ? "結果を見る（Enter）" : "タイトルへ", GUILayout.Width(220), GUILayout.Height(40));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (!next) return;
            if (has) _showResult = true;
            else SceneFlow.Go(SceneFlow.Title);
        }

        void DrawResult(GameResult r, GameConfig cfg)
        {
            var rect = new Rect((Screen.width - Width) / 2, (Screen.height - Height) / 2, Width, Height);
            GUILayout.BeginArea(rect, GUI.skin.window);
            GUILayout.Label("結果発表", _title, GUILayout.Height(40));
            GUILayout.Label("2 年間の総売上");
            GUILayout.Label($"{r.TotalSales:N0}G", _score, GUILayout.Height(48));
            GUILayout.Space(4);
            Row("最終の星", new string('★', r.FinalStar) + new string('☆', cfg.MaxStar - r.FinalStar) + $"（評判 {r.FinalReputation}）");
            for (int i = 1; i < r.StarReachedMonth.Count; i++)
                Row($"★{i + 1}", MonthText(r.StarReachedMonth[i], cfg.Time));
            foreach (var y in r.Years)
                Row($"{y.Year} 年目", $"売上 {y.Sales:N0}G　評判 +{y.RepGained}");
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label(SendText(), GUILayout.Width(300));
            if (_send == SendState.Failed && GUILayout.Button("再送")) Send(r);
            GUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            // 送信中にシーンを離れると通信が切れるので、終わるまで待つ（長くても 10 秒で失敗になる）
            GUI.enabled = _send != SendState.Sending;
            bool again = GUILayout.Button("もう一度", GUILayout.Height(36));
            bool title = GUILayout.Button("タイトルへ", GUILayout.Height(36));
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (again) SceneFlow.Go(SceneFlow.Game);
            else if (title) SceneFlow.Go(SceneFlow.Title);
        }

        /// <summary>星に上がった月（その星の客が来始める月）。25 か月目は最後の月末に上がったとき。</summary>
        static string MonthText(int month, TimeConfig time)
        {
            if (month == 0) return "届かなかった";
            if (month > time.TotalMonths) return "最後の月末に上がった";
            int year = (month - 1) / time.MonthsPerYear + 1;
            int m = (month - 1) % time.MonthsPerYear + 1;
            return $"{year} 年目 {m} 月から";
        }

        void Send(GameResult r)
        {
            if (!(_submitter is IScoreSubmitter submitter))
            {
                _send = SendState.NoSubmitter;
                return;
            }
            _send = SendState.Sending;
            submitter.Submit(r.TotalSales, ok => _send = ok ? SendState.Sent : SendState.Failed);
        }

        string SendText()
        {
            switch (_send)
            {
                case SendState.Sending: return "ランキングに送信中…";
                case SendState.Sent: return "ランキングに送信しました";
                case SendState.Failed: return "送信できませんでした";
                case SendState.NoSubmitter: return "（ランキングの送信はありません）";
                default: return "";
            }
        }

        static void Row(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(90));
            GUILayout.Label(value);
            GUILayout.EndHorizontal();
        }
    }
}
