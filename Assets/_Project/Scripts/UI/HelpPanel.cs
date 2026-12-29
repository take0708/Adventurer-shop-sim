using Shop.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shop.Game
{
    /// <summary>
    /// ヘルプ（遊び方と操作）。右上の HUD の「ヘルプ」で開く。開いている間は時間を止める（Help）。
    /// ページはタブで切り替える。閉じる / Esc で閉じる。
    /// 拡張・行商人・月末などのダイアログが出ている間は開けない（配置モードと仕入れの間は開ける）。
    /// 開いている間は、ほかのパネルを隠す（各パネルが AnyOpen を見る）。
    /// 仮の UI: IMGUI で描く。日本語フォントを決めたら uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class HelpPanel : MonoBehaviour, IGameEventHandler
    {
        const float MaxWidth = 600f, MaxHeight = 460f;

        static readonly string[] Tabs = { "遊び方", "棚と仕入れ", "配置と拡張", "お客さん", "行商人・操作" };

        // 文言は仮（T-13 と一緒に見直す）
        static readonly string[][] Pages =
        {
            new[]
            {
                "冒険者向けのお店を 2 年間営業します。スコアは 2 年間の総売上です。",
                "棚に品を並べると、お客さんが買いに来ます。売れるとお金と評判が増えます。",
                "稼いだお金で品を仕入れ、棚や飾りを増やし、店を広げていこう。",
                "月末に、その月の収支が出ます。評判がたまっていれば★が上がります。",
            },
            new[]
            {
                "棚は武器・防具・道具の 3 種類。棚をクリックすると、並べる品を選べます。",
                "下の「仕入れ」で問屋から品を買います。買った品は倉庫に入り、店員が棚に並べます。",
                "売値は定価で決まっています。",
                "棚が空のままだと、欲しい品が買えずにお客さんが不満を持って帰ります。",
            },
            new[]
            {
                "下の「配置」で、棚・カウンター・飾りを置けます。配置の間は時間が止まります。",
                "置いた物をクリックすると、移動・撤去できます。撤去すると代金は全額戻ります。",
                "右クリックか Esc で、選んでいる物を外せます。",
                "カウンターは会計の場所です。お客さんが多いと行列ができ、待ちきれずに帰ってしまいます。",
                "観葉植物・絨毯・甲冑の飾りは店の雰囲気を上げ、来るお客さんが増えます。",
                "下の「拡張」で店を広げると、置ける棚とカウンターが増えます。",
            },
            new[]
            {
                "お客さんの吹き出しで、気持ちがわかります。",
                "欲しい品が買えると満足して、評判が上がります。",
                "品切れ・予算オーバー・行列で帰ると、評判が下がります。",
                "★が上がると、新しい品と、新しいお客さんが来るようになります。★は下がりません。",
            },
            new[]
            {
                "行商人がときどき来ます。下の「行商人」ボタンから、限定品を買えます。",
                "限定品は特売台（1 台まで）にだけ並べられます。",
                "右上の || で時間を止める、▶ で普通の速さ、▶▶ で 2 倍速です。",
                "拡張・行商人の画面は Esc / Enter でも閉じられます。",
                "右下の「タイトルへ」で、途中でやめてタイトルに戻れます。進みは保存されません。",
            },
        };

        [SerializeField] GameRunner _runner;
        [SerializeField] ExpandPanel _expand;
        [SerializeField] MerchantPanel _merchant;
        [SerializeField] ModalQueue _modal;
        [SerializeField] TitleConfirmPanel _titleConfirm;

        int _page;
        Vector2 _scroll;
        GUIStyle _text;

        public bool IsOpen { get; private set; }

        /// <summary>開いているヘルプがあるか。配置モードの Esc（選択を外す）と取り合わないために使う。</summary>
        public static bool AnyOpen { get; private set; }

        /// <summary>今ヘルプを開けるか。ほかのダイアログが出ている間は開けない。</summary>
        public bool CanOpen =>
            _runner.Session != null && !_runner.Session.IsEnded && !_expand.IsOpen && !_merchant.IsOpen && !_titleConfirm.IsOpen && !_modal.IsShowing;

        public void Open()
        {
            if (!CanOpen) return;
            IsOpen = AnyOpen = true;
            _scroll = Vector2.zero;
            _runner.Pause(PauseReason.Help);
        }

        public void Close()
        {
            IsOpen = AnyOpen = false;
            _runner.Resume(PauseReason.Help);
        }

        public void Handle(GameEvent e)
        {
            if (e is SessionStartedEvent) Close();
        }

        void OnDisable() => AnyOpen = false;

        void Update()
        {
            if (!IsOpen) return;
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) Close();
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            _text ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            // ほかのパネル（HUD・配置・仕入れ・ヒントなど）は、開いている間は描かない（AnyOpen を見ている）
            ModalQueue.DimBackground();

            float w = Mathf.Min(MaxWidth, Screen.width - 32), h = Mathf.Min(MaxHeight, Screen.height - 32);
            var rect = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
            GUILayout.BeginArea(rect, GUI.skin.window);
            GUILayout.Label("ヘルプ（見ている間は時間が止まっています）");
            int page = GUILayout.Toolbar(_page, Tabs, GUILayout.Height(30));
            if (page != _page) { _page = page; _scroll = Vector2.zero; }
            GUILayout.Space(6);
            _scroll = GUILayout.BeginScrollView(_scroll);
            // 折り返しの幅を決めておく（スクロールビューの中では自動の幅が広すぎて、右がはみ出る）
            float textWidth = w - GUI.skin.window.padding.horizontal - 24;
            foreach (var line in Pages[_page])
            {
                GUILayout.Label("・" + line, _text, GUILayout.Width(textWidth));
                GUILayout.Space(2);
            }
            GUILayout.EndScrollView();
            bool close = GUILayout.Button("閉じる（Esc）", GUILayout.Height(32));
            GUILayout.EndArea();
            if (close) Close();
        }
    }
}
