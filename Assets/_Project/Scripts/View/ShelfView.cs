using System.Collections.Generic;
using Shop.Core;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// 棚に並んでいる数の表示（shousaisekkei.md 11.3）。商品のアイコンを並ぶ数だけ台の上に出す（絵がなければ色の四角）。
    /// 商品を設定したのに 0 個なら、棚を暗くして空を見せる。
    /// </summary>
    public sealed class ShelfView : MonoBehaviour, IGameEventHandler
    {
        [SerializeField] GameRunner _runner;
        [SerializeField] Color _emptyShade = new Color(0f, 0f, 0f, 0.45f);

        // 陳列台の絵の天板（商品を並べる所）。マスの中心からの位置と大きさ
        static readonly Vector3 TopCenter = new Vector3(0f, 0.14f);
        static readonly Vector3 TopSize = new Vector3(0.82f, 0.5f, 1f);

        readonly Dictionary<int, Transform> _roots = new Dictionary<int, Transform>();

        public void Handle(GameEvent e)
        {
            switch (e)
            {
                case SessionStartedEvent _:
                case LayoutChangedEvent _:
                    RebuildAll();
                    break;
                case ShelfChangedEvent c:
                    Rebuild(_runner.Session.ShelfById(c.FixtureId));
                    break;
            }
        }

        void RebuildAll()
        {
            foreach (var r in _roots.Values) Destroy(r.gameObject);
            _roots.Clear();
            foreach (var s in _runner.Session.Shelves) Rebuild(s);
        }

        void Rebuild(Shelf shelf)
        {
            if (shelf == null) return;
            if (_roots.TryGetValue(shelf.FixtureId, out var old)) Destroy(old.gameObject);

            var root = new GameObject($"Shelf #{shelf.FixtureId}").transform;
            root.SetParent(transform, false);
            root.position = TilePosition.ToWorld(shelf.Fixture.Origin);
            _roots[shelf.FixtureId] = root;
            if (shelf.Item == null) return;

            if (shelf.Displayed == 0)
            {
                var shade = PlaceholderSprite.Create(root, "Empty", _emptyShade, 3);
                shade.transform.localPosition = TopCenter * TilePosition.TileSize;
                shade.transform.localScale = TopSize * TilePosition.TileSize;
                return;
            }

            // 奥と手前の 2 段に並べる（2 個までの台は 1 段）。位置は並ぶ最大数で決め、減っても残りは動かさない
            var icon = _runner.Database.IconOf(shelf.Item.Id);
            int max = Mathf.Max(shelf.Def.DisplayMax, shelf.Displayed);
            int lines = max > 2 ? 2 : 1;
            int cols = Mathf.CeilToInt(max / (float)lines);
            float stepX = TopSize.x / cols;
            float size = Mathf.Min(stepX * 1.25f, lines == 1 ? 0.5f : 0.4f);
            for (int i = 0; i < shelf.Displayed; i++)
            {
                int col = i % cols, line = i / cols;
                var pip = PlaceholderSprite.Create(root, $"Item {i}", icon != null ? Color.white : ItemColor.Of(shelf.Item), 3);
                if (icon != null) pip.sprite = icon;
                float y = lines == 1 ? 0f : 0.12f - line * 0.2f;
                // 手前の段を前に描く
                pip.transform.localPosition = (TopCenter + new Vector3((col - (cols - 1) * 0.5f) * stepX, y, -0.001f * i)) * TilePosition.TileSize;
                pip.transform.localScale = Vector3.one * size * TilePosition.TileSize;
            }
        }
    }

    /// <summary>絵のない商品の仮の色。</summary>
    public static class ItemColor
    {
        public static Color Of(ItemDef item)
        {
            if (item == null) return Color.white;
            if (item.IsRare) return new Color(1f, 0.85f, 0.2f);
            // ID から色相を決める（同じ品はいつも同じ色）
            int h = 0;
            foreach (char ch in item.Id) h = h * 31 + ch;
            float hue = (h & 0xffff) / 65535f;
            return Color.HSVToRGB(hue, 0.55f, 0.95f);
        }
    }
}
