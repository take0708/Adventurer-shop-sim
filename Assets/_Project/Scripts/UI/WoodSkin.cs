using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// 木の板のボタンと羊皮紙（Sprites/UI）の IMGUI の見た目。Title と Opening で使う。
    /// 絵がなければ既定の見た目になる。OnGUI の中で作る。
    /// </summary>
    public sealed class WoodSkin
    {
        /// <summary>伸ばさずに残す枠の幅（tools/make_sprites.py の UI の 5 ドット x 3 倍）。</summary>
        const int Border = 15;
        public static readonly Color Edge = new Color(0.17f, 0.11f, 0.18f);

        readonly Texture2D[] _art;
        readonly GUIStyle _startText, _startEdge, _text, _textEdge, _start, _button;

        /// <summary>木の枠の板。</summary>
        public GUIStyle Panel { get; }
        /// <summary>羊皮紙。文字は濃い色。</summary>
        public GUIStyle Paper { get; }

        public WoodSkin(Texture2D[] art)
        {
            _art = art;
            _startText = TextStyle(26, new Color(1f, 0.95f, 0.75f));
            _startEdge = TextStyle(26, Edge);
            _text = TextStyle(17, new Color(1f, 0.93f, 0.78f));
            _textEdge = TextStyle(17, Edge);
            _start = ButtonStyle("start");
            _button = ButtonStyle("button");
            Panel = Framed("panel", new GUIStyle(GUI.skin.box));
            Panel.padding = new RectOffset(24, 24, 24, 24);
            Paper = Framed("paper", new GUIStyle(GUI.skin.box));
            Paper.padding = new RectOffset(14, 14, 10, 12);
            Paper.alignment = TextAnchor.UpperLeft;
            Paper.wordWrap = true;
            if (Art("paper") != null) Paper.normal.textColor = Edge;
        }

        /// <summary>茶色の木の板のボタン。</summary>
        public bool Button(string label, float height) => Button(label, _button, _text, _textEdge, height);
        /// <summary>緑の板の、いちばん目立つボタン。</summary>
        public bool StartButton(string label, float height) => Button(label, _start, _startText, _startEdge, height);
        /// <summary>緑の板に、ふつうの大きさの文字。</summary>
        public bool NextButton(string label, float height) => Button(label, _start, _text, _textEdge, height);

        public static GUIStyle TextStyle(int size, Color color)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            // 重ねて描くだけの文字なので、マウスを乗せても色を変えない
            s.normal.textColor = s.hover.textColor = color;
            return s;
        }

        /// <summary>name、name_hover、name_down の絵のボタン。</summary>
        GUIStyle ButtonStyle(string name)
        {
            var s = Framed(name, new GUIStyle(GUI.skin.button));
            if (Art(name) == null) return s;
            s.hover.background = Art(name + "_hover");
            s.active.background = Art(name + "_down");
            return s;
        }

        GUIStyle Framed(string name, GUIStyle style)
        {
            var art = Art(name);
            if (art == null) return style;
            style.normal.background = art;
            style.border = new RectOffset(Border, Border, Border, Border);
            style.overflow = new RectOffset();
            return style;
        }

        Texture2D Art(string name)
        {
            foreach (var t in _art) if (t != null && t.name == name) return t;
            return null;
        }

        /// <summary>板の絵のボタン。文字は縁取って重ね、押している間は板と一緒に下げる。</summary>
        static bool Button(string label, GUIStyle style, GUIStyle text, GUIStyle edge, float height)
        {
            var rect = GUILayoutUtility.GetRect(0f, height, GUILayout.ExpandWidth(true));
            bool clicked = GUI.Button(rect, GUIContent.none, style);
            bool down = GUIUtility.hotControl != 0 && rect.Contains(Event.current.mousePosition);
            rect.y += down ? 1f : -2f;
            DrawEdged(rect, label, text, edge, 2);
            return clicked;
        }

        /// <summary>にぎやかな背景でも読めるように、まわりを濃い色で縁取った文字。</summary>
        public static void DrawEdged(Rect rect, string label, GUIStyle text, GUIStyle edge, int width)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int y = -width; y <= width; y += width)
                for (int x = -width; x <= width; x += width)
                    if (x != 0 || y != 0) GUI.Label(new Rect(rect.x + x, rect.y + y, rect.width, rect.height), label, edge);
            GUI.Label(rect, label, text);
        }
    }
}
