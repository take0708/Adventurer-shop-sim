using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// タイトル（SC-01、kihonsekkei.md 3 章）。スタート（オープニングへ）、音量 ON/OFF、クレジット。
    /// ゲームの名前は仮（T-10 で決める）。背景の店は TitleBackdrop が描き、ここでは文字が読めるように少し暗くする。
    /// 仮の UI: IMGUI で描く。日本語フォントを決めたら uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        const string SoundKey = "Shop.SoundOn";

        [SerializeField] string _title = "お店シミュ(仮)Ver0.0000...1!";

        [Tooltip("背景の店に重ねる色")]
        [SerializeField] Color _shade = new Color(0.08f, 0.05f, 0.1f, 0.4f);
        [Tooltip("ボタンなどの絵（Sprites/UI）。メニュー Shop/Assign UI Art で登録する")]
        [SerializeField] Texture2D[] _art = new Texture2D[0];

        bool _credits;
        GUIStyle _big, _bigEdge;
        WoodSkin _skin;

        void Awake()
        {
            AudioListener.volume = SoundOn ? 1f : 0f;
        }

        static bool SoundOn
        {
            get
            {
                try { return PlayerPrefs.GetInt(SoundKey, 1) == 1; }
                catch { return true; }
            }
            set
            {
                try { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
                catch { /* 保存できなくても続ける */ }
                AudioListener.volume = value ? 1f : 0f;
            }
        }

        void OnGUI()
        {
            if (_skin == null)
            {
                _skin = new WoodSkin(_art);
                _big = WoodSkin.TextStyle(52, new Color(1f, 0.9f, 0.6f));
                _bigEdge = WoodSkin.TextStyle(52, WoodSkin.Edge);
            }
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, _shade, 0f, 0f);
            float w = Mathf.Min(Screen.width, 900f);
            var rect = new Rect((Screen.width - w) / 2, Screen.height * 0.18f, w, Screen.height * 0.8f);
            GUILayout.BeginArea(rect);
            WoodSkin.DrawEdged(GUILayoutUtility.GetRect(w, 90f), _title, _big, _bigEdge, 3);
            GUILayout.Space(24);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.BeginVertical(_skin.Panel, GUILayout.Width(400));
            bool start = _skin.StartButton("スタート", 66f);
            GUILayout.Space(8);
            bool sound = SoundOn;
            if (_skin.Button(sound ? "音: ON" : "音: OFF", 45f)) SoundOn = !sound;
            GUILayout.Space(4);
            if (_skin.Button(_credits ? "クレジットを閉じる" : "クレジット", 45f)) _credits = !_credits;
            if (_credits)
            {
                GUILayout.Space(6);
                GUILayout.Label("企画・制作: （未定）\n素材: （未定）\nフォント: M PLUS Rounded 1c（SIL Open Font License 1.1）\nMade with Unity", _skin.Paper);
            }
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (start) SceneFlow.Go(SceneFlow.Opening);
        }
    }
}
