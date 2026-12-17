using UnityEngine;
using UnityEngine.InputSystem;

namespace Shop.Game
{
    /// <summary>
    /// オープニング（SC-12）。文章（StoryText.Opening）を 1 ページずつ出して、本編へ進む。
    /// 次へ / Enter / Space で進み、スキップ / Esc で本編へ。
    /// 仮の UI: IMGUI で描く。uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class OpeningScreen : MonoBehaviour
    {
        const float Width = 640f;

        int _page;
        GUIStyle _text, _count;

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || SceneFlow.Busy) return;
            if (k.escapeKey.wasPressedThisFrame) SceneFlow.Go(SceneFlow.Game);
            else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Next();
        }

        void Next()
        {
            if (SceneFlow.Busy) return;
            if (_page < StoryText.Opening.Length - 1) _page++;
            else SceneFlow.Go(SceneFlow.Game);
        }

        void OnGUI()
        {
            if (_text == null)
            {
                _text = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _count = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            }
            bool last = _page >= StoryText.Opening.Length - 1;

            GUILayout.BeginArea(new Rect((Screen.width - Width) / 2, Screen.height * 0.2f, Width, Screen.height * 0.7f));
            GUILayout.Label(StoryText.Opening[_page], _text, GUILayout.Height(200));
            GUILayout.Label($"{_page + 1} / {StoryText.Opening.Length}", _count);
            GUILayout.Space(12);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool skip = GUILayout.Button("スキップ（Esc）", GUILayout.Width(150), GUILayout.Height(40));
            GUILayout.Space(12);
            bool next = GUILayout.Button(last ? "店を開く（Enter）" : "次へ（Enter）", GUILayout.Width(200), GUILayout.Height(40));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (skip) SceneFlow.Go(SceneFlow.Game);
            else if (next) Next();
        }
    }
}
