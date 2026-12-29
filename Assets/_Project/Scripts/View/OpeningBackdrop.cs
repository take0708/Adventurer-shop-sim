using System.Collections;
using Shop.Core;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// オープニングの背景（SC-12）。本編と同じ GameSession と View で、始めたばかりの店 → 少し育った店 → 街いちばんの店を組み立て、
    /// それぞれを 1 枚の静止画に撮って、ページに合わせて重ねていく。2 枚目からは「これからの夢」なので、少しセピアにする。
    /// </summary>
    public sealed class OpeningBackdrop : MonoBehaviour
    {
        public const int SceneCount = 3;
        /// <summary>しょんぼりした客のいない、絵になる瞬間で止まる種。</summary>
        static readonly ulong[] Seeds = { 7, 40, 7 };
        const int MaxWidth = 1920;
        /// <summary>客が集まるのを待つ Tick の上限。</summary>
        const int MaxWaitTicks = 600;

        static readonly (string Id, int X, int Y)[] Growing =
        {
            ("shelf_weapon", 1, 5), ("shelf_armor", 3, 5), ("shelf_tool", 5, 5), ("shelf_tool", 6, 5), ("plant", 7, 5), ("plant", 0, 2),
        };
        static readonly (string Id, int X, int Y)[] Grown =
        {
            ("shelf_weapon", 0, 6), ("shelf_weapon", 1, 6), ("plant", 2, 6), ("shelf_armor", 3, 6), ("shelf_armor", 4, 6),
            ("armor_stand", 5, 6), ("shelf_tool", 6, 6), ("shelf_tool", 7, 6), ("plant", 8, 6), ("bargain_table", 9, 6),
            ("shelf_weapon", 3, 4), ("shelf_armor", 4, 4), ("shelf_tool", 5, 4), ("armor_stand", 0, 3),
            ("rug", 3, 1), ("plant", 0, 0), ("plant", 9, 0),
        };

        [SerializeField] GameRunner _runner;
        [SerializeField] EventRouter _router;
        [SerializeField] CustomerView _customers;
        [SerializeField] Camera _camera;
        [Tooltip("2 枚目からのセピアの濃さ。0 で元の色、1 で完全なセピア")]
        [SerializeField, Range(0f, 1f)] float _sepia = 0.6f;
        [SerializeField] float _fadeSeconds = 0.8f;

        readonly Texture2D[] _pictures = new Texture2D[SceneCount];
        readonly float[] _alpha = new float[SceneCount];
        int _page;

        /// <summary>画面の下で文章に隠れる高さ（ピクセル）。店はその上に収める。</summary>
        public float BottomInset { get; set; }

        /// <summary>page 枚目までを順に重ねて見せる。用意した枚数を超えたら最後の絵のまま。</summary>
        public void Show(int page) => _page = Mathf.Min(page, SceneCount - 1);

        IEnumerator Start()
        {
            // GameRunner.Start が作る店のあとで組み立てる
            yield return null;
            for (int i = 0; i < SceneCount; i++)
            {
                _runner.StartNewGame(Seeds[i]);
                _runner.Pause(PauseReason.Modal);
                Prepare(_runner.Session, i);
                GatherCustomers(i);
                // 前の店の物が消え、レジのバーなどが今の店に合うまで 1 フレーム待つ
                yield return null;
                _pictures[i] = Capture(i == 0 ? 0f : _sepia);
            }
            // 撮り終えたら、絵の後ろで店を描き続けない
            _runner.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            foreach (var p in _pictures) if (p != null) Destroy(p);
        }

        /// <summary>始まったばかりの session を、scene 枚目の店にする。置けない物があれば false。</summary>
        public static bool Prepare(GameSession session, int scene)
        {
            if (scene == 0) return true;
            if (scene == 1) return ShowcaseShop.Furnish(session, 2, new Tile(5, 2), Growing);
            ShowcaseShop.RaiseStars(session);
            return ShowcaseShop.Furnish(session, session.Config.MaxStage, new Tile(7, 2), Grown);
        }

        /// <summary>見せたい人数が店の中にそろうまで進める。1 枚目はだれもいない。</summary>
        void GatherCustomers(int scene)
        {
            var session = _runner.Session;
            int want = scene == 0 ? 0 : scene == 1 ? 3 : 14;
            _router.Dispatch(session.DrainEvents());
            for (int i = 0; i < MaxWaitTicks && CountInside(session) < want; i++)
            {
                session.Tick();
                _router.Dispatch(session.DrainEvents());
                _customers.Advance(TimeConfig.SecondsPerTick);
            }
        }

        static int CountInside(GameSession session)
        {
            int n = 0;
            foreach (var c in session.Customers)
                if (c.State != CustomerState.Entering && c.State != CustomerState.Leaving && c.State != CustomerState.Gone) n++;
            return n;
        }

        Texture2D Capture(float sepia)
        {
            float shrink = Mathf.Min(1f, (float)MaxWidth / Screen.width);
            int w = Mathf.Max(1, Mathf.RoundToInt(Screen.width * shrink)), h = Mathf.Max(1, Mathf.RoundToInt(Screen.height * shrink));
            var rt = RenderTexture.GetTemporary(w, h, 24);
            _camera.targetTexture = rt;
            FitCamera((float)w / h);
            _camera.Render();
            _camera.targetTexture = null;

            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Opening Backdrop", wrapMode = TextureWrapMode.Clamp };
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);

            var pixels = picture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Sepia(pixels[i], sepia);
            picture.SetPixels32(pixels);
            picture.Apply(false, true);
            return picture;
        }

        static Color32 Sepia(Color32 c, float amount)
        {
            float gray = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return new Color32(
                (byte)Mathf.Min(255f, Mathf.Lerp(c.r, gray * 1.15f + 12f, amount)),
                (byte)Mathf.Min(255f, Mathf.Lerp(c.g, gray * 0.98f + 6f, amount)),
                (byte)Mathf.Min(255f, Mathf.Lerp(c.b, gray * 0.74f, amount)), 255);
        }

        /// <summary>店が育つのがわかるように、どの絵も同じ大きさで写す。いちばん広い店が文章の上に収まる大きさにする。</summary>
        void FitCamera(float aspect)
        {
            const float side = 0.3125f, top = 0.5f, margin = 0.4f;   // GridView の壁の大きさ
            var config = _runner.Session.Config;
            var largest = config.SizeOf(config.MaxStage);
            float open = Mathf.Clamp(1f - BottomInset / Screen.height, 0.3f, 1f);
            float height = Mathf.Max((largest.Height + top + margin * 2f) / open, (largest.Width + (side + margin) * 2f) / aspect);

            var layout = _runner.Session.Layout;
            // 文章に隠れない部分の真ん中に、店の真ん中を合わせる
            float y = (layout.Height + top) * 0.5f - height * (1f - open) * 0.5f;
            _camera.orthographic = true;
            _camera.orthographicSize = height * 0.5f * TilePosition.TileSize;
            var center = TilePosition.Origin + new Vector3(layout.Width * 0.5f, y) * TilePosition.TileSize;
            _camera.transform.position = new Vector3(center.x, center.y, -10f);
        }

        void Update()
        {
            // 読み込みの直後は 1 フレームが長いので、1 回で進む量を抑える
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / _fadeSeconds;
            for (int i = 0; i <= _page; i++)
            {
                if (_pictures[i] == null) break;
                _alpha[i] = i == 0 ? 1f : Mathf.Min(1f, _alpha[i] + step);
            }
        }

        /// <summary>画面いっぱいに描く。OnGUI のいちばん初めに呼ぶ。</summary>
        public void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            // 撮っている間の店を見せない
            GUI.DrawTexture(screen, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, Color.black, 0f, 0f);
            for (int i = 0; i < SceneCount; i++)
                if (_pictures[i] != null && _alpha[i] > 0f)
                    GUI.DrawTexture(screen, _pictures[i], ScaleMode.ScaleAndCrop, true, 0f, new Color(1f, 1f, 1f, _alpha[i]), 0f, 0f);
        }
    }
}
