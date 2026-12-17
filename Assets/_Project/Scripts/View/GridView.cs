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
        [Tooltip("画面の左に配置モードのパネルがあるぶん、店を右に寄せる（ユニット）")]
        [SerializeField] float _leftMargin = 3f;

        int _builtStage;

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
            const float side = 0.3125f, top = 0.5f;   // 絵の幅（10 ドット、16 ドット）
            AddArea("Wall Left", "wall_side", _wall, new Vector2(-side, 0f), new Vector2(side, layout.Height));
            AddArea("Wall Right", "wall_side", _wall, new Vector2(layout.Width, 0f), new Vector2(side, layout.Height));
            AddArea("Wall Top", "wall_top", _wall, new Vector2(-side, layout.Height), new Vector2(layout.Width + side * 2f, top));
            AddArea("Road", "road", _road, new Vector2(layout.Entrance.X, -3f), new Vector2(1f, 3f));

            FitCamera(layout);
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

        void FitCamera(ShopLayout layout)
        {
            if (_camera == null) return;
            float s = TilePosition.TileSize;
            // 下に道の 2 マス、上と左右に 1 マスの余白
            float worldW = (layout.Width + 2 + _leftMargin) * s;
            float worldH = (layout.Height + 3) * s;
            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(worldH * 0.5f, worldW * 0.5f / _camera.aspect);
            var center = TilePosition.Origin + new Vector3(layout.Width * 0.5f - _leftMargin * 0.5f, layout.Height * 0.5f - 1f) * s;
            _camera.transform.position = new Vector3(center.x, center.y, -10f);
        }
    }
}
