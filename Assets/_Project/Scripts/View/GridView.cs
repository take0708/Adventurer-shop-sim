using Shop.Core;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>床のマス、壁、入口、街からの道（shousaisekkei.md 11.3）。絵がなければ色つきの四角。</summary>
    public sealed class GridView : MonoBehaviour, IGameEventHandler
    {
        [SerializeField] GameRunner _runner;
        [SerializeField] Camera _camera;
        [SerializeField] Color _floorA = new Color(0.86f, 0.78f, 0.62f);
        [SerializeField] Color _floorB = new Color(0.82f, 0.73f, 0.57f);
        [SerializeField] Color _wall = new Color(0.4f, 0.3f, 0.22f);
        [SerializeField] Color _entrance = new Color(0.95f, 0.9f, 0.55f);
        [SerializeField] Color _road = new Color(0.6f, 0.6f, 0.55f);

        const float SideWall = 0.3125f;
        const float PanelGap = 8f;

        int _builtStage;
        (int Stage, int Width, int Height, bool Placing) _fitted;

        public void Handle(GameEvent e)
        {
            if (e is SessionStartedEvent || e is ShopExpandedEvent) Rebuild();
        }

        void Rebuild()
        {
            var layout = _runner.Session.Layout;
            if (_builtStage == layout.Stage && transform.childCount > 0) return;
            _builtStage = layout.Stage;

            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);

            for (int y = 0; y < layout.Height; y++)
                for (int x = 0; x < layout.Width; x++)
                {
                    var t = new Tile(x, y);
                    bool even = (x + y) % 2 == 0;
                    if (t == layout.Entrance) AddArea($"Floor {t}", "entrance", _entrance, new Vector2(x, y), Vector2.one);
                    else AddArea($"Floor {t}", even ? "floor_a" : "floor_b", even ? _floorA : _floorB, new Vector2(x, y), Vector2.one);
                }

            // 壁（左・右・上）。入口のある下は開けて、入口の下に道を描く
            const float side = SideWall, top = 0.5f;   // 絵の幅（10 ドット、16 ドット）
            AddArea("Wall Left", "wall_side", _wall, new Vector2(-side, 0f), new Vector2(side, layout.Height));
            AddArea("Wall Right", "wall_side", _wall, new Vector2(layout.Width, 0f), new Vector2(side, layout.Height));
            AddArea("Wall Top", "wall_top", _wall, new Vector2(-side, layout.Height), new Vector2(layout.Width + side * 2f, top));
            AddArea("Road", "road", _road, new Vector2(layout.Entrance.X, -3f), new Vector2(1f, 3f));

        }

        /// <summary>店の広さ、画面の大きさ、配置モードの開け閉めが変わったらカメラを合わせ直す。</summary>
        void LateUpdate()
        {
            if (_camera == null || _builtStage == 0) return;
            var now = (_builtStage, _camera.pixelWidth, _camera.pixelHeight, _runner.IsPausedBy(PauseReason.Placement));
            if (now == _fitted) return;
            _fitted = now;
            FitCamera(_runner.Session.Layout, now.Item4);
        }

        /// <summary>左下 min、大きさ size（マス単位）の場所に絵を敷き詰める。絵がなければ色で塗る。</summary>
        void AddArea(string name, string spriteName, Color color, Vector2 min, Vector2 size)
        {
            var sprite = _runner.Database.ViewSpriteOf(spriteName);
            var sr = PlaceholderSprite.Create(transform, name, sprite != null ? Color.white : color, 0);
            sr.transform.position = TilePosition.Origin + (Vector3)(min + size * 0.5f) * TilePosition.TileSize;
            if (sprite == null)
            {
                sr.transform.localScale = new Vector3(size.x, size.y, 1f) * TilePosition.TileSize;
                return;
            }
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.transform.localScale = Vector3.one * TilePosition.TileSize;
        }

        /// <summary>
        /// 店を画面の左右の真ん中に置く。配置モードのパネルに店の左の壁が隠れるときだけ、隠れる分を右へずらす。
        /// </summary>
        void FitCamera(ShopLayout layout, bool placing)
        {
            float s = TilePosition.TileSize;
            // 下に道の 2 マス、上と左右に 1 マスの余白
            float worldW = (layout.Width + 2) * s;
            float worldH = (layout.Height + 3) * s;
            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(worldH * 0.5f, worldW * 0.5f / _camera.aspect);

            float shift = 0f;
            if (placing)
            {
                float unitsPerPixel = _camera.orthographicSize * 2f / _camera.pixelHeight;
                float screenW = _camera.pixelWidth * unitsPerPixel;
                float margin = (screenW - (layout.Width + SideWall * 2f) * s) * 0.5f;
                float panel = (8f + PlacementMode.PanelWidth + PanelGap) * unitsPerPixel;
                // 右の壁が画面の外に出るほどはずらさない
                shift = Mathf.Clamp(panel - margin, 0f, Mathf.Max(0f, margin));
            }
            var center = TilePosition.Origin + new Vector3(layout.Width * 0.5f, layout.Height * 0.5f - 1f) * s;
            _camera.transform.position = new Vector3(center.x - shift, center.y, -10f);
        }
    }
}
