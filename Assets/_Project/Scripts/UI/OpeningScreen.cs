using UnityEngine;
using UnityEngine.InputSystem;

namespace Shop.Game
{
    /// <summary>
    /// オープニング（SC-12）。文章（StoryText.Opening）を 1 ページずつ出して、本編へ進む。
    /// 次へ / Enter / Space で進み、スキップ / Esc で本編へ。
    /// 背景の店は OpeningBackdrop が用意し、文章は画面の下の羊皮紙に載せる。
    /// 仮の UI: IMGUI で描く。uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class OpeningScreen : MonoBehaviour
    {
        const float MaxWidth = 900f, Height = 184f, Margin = 16f;

        [SerializeField] OpeningBackdrop _backdrop;
        [Tooltip("ボタンなどの絵（Sprites/UI）。メニュー Shop/Assign UI Art で登録する")]
        [SerializeField] Texture2D[] _art = new Texture2D[0];

        int _page;
        GUIStyle _text, _count;
        WoodSkin _skin;

        void Awake()
        {
            if (_backdrop != null) _backdrop.BottomInset = Height + Margin * 2f;
        }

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
            if (_page < StoryText.Opening.Length - 1)
            {
                _page++;
                if (_backdrop != null) _backdrop.Show(_page);
            }
            else SceneFlow.Go(SceneFlow.Game);
        }

        void OnGUI()
        {
            if (_skin == null)
            {
                _skin = new WoodSkin(_art);
                _text = WoodSkin.TextStyle(22, _skin.Paper.normal.textColor);
                _text.wordWrap = true;
                _count = WoodSkin.TextStyle(15, _skin.Paper.normal.textColor);
            }
            if (_backdrop != null) _backdrop.Draw();
            bool last = _page >= StoryText.Opening.Length - 1;

            float w = Mathf.Min(MaxWidth, Screen.width - Margin * 2f);
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2, Screen.height - Height - Margin, w, Height), _skin.Paper);
            GUILayout.Label(StoryText.Opening[_page], _text, GUILayout.ExpandHeight(true));
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(200));
            bool skip = _skin.Button("スキップ（Esc）", 45f);
            GUILayout.EndVertical();
            GUILayout.Label($"{_page + 1} / {StoryText.Opening.Length}", _count, GUILayout.ExpandWidth(true), GUILayout.Height(45f));
            GUILayout.BeginVertical(GUILayout.Width(200));
            bool next = _skin.NextButton(last ? "店を開く（Enter）" : "次へ（Enter）", 45f);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (skip) SceneFlow.Go(SceneFlow.Game);
            else if (next) Next();
        }
    }
}
