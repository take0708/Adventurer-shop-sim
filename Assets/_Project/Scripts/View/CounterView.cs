using System.Collections.Generic;
using Shop.Core;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// 会計の進み具合のバーをカウンターの手前に出す（shousaisekkei.md 11.3）。
    /// 店主は 1 人なので、最初に置いたカウンターの奥に立たせる。
    /// </summary>
    public sealed class CounterView : MonoBehaviour, IGameEventHandler
    {
        [SerializeField] GameRunner _runner;
        [SerializeField] Color _bar = new Color(1f, 0.9f, 0.3f);

        SpriteRenderer _keeper;
        readonly Dictionary<int, SpriteRenderer> _bars = new Dictionary<int, SpriteRenderer>();

        public void Handle(GameEvent e)
        {
            if (e is SessionStartedEvent || e is LayoutChangedEvent) Rebuild();
        }

        void Rebuild()
        {
            foreach (var b in _bars.Values) Destroy(b.gameObject);
            _bars.Clear();
            foreach (var c in _runner.Session.Counters)
            {
                var bar = PlaceholderSprite.Create(transform, $"Checkout #{c.FixtureId}", _bar, 4);
                bar.enabled = false;
                _bars[c.FixtureId] = bar;
            }
            PlaceKeeper();
        }

        void PlaceKeeper()
        {
            var sprite = _runner.Database.Shopkeeper;
            if (_keeper == null)
            {
                _keeper = PlaceholderSprite.Create(transform, "Shopkeeper", Color.white, 2);
                _keeper.transform.localScale = Vector3.one * TilePosition.TileSize;
            }
            var counters = _runner.Session.Counters;
            _keeper.enabled = sprite != null && counters.Count > 0;
            if (!_keeper.enabled) return;
            _keeper.sprite = sprite;
            var f = counters[0].Fixture;
            // 配置物と同じ sortingOrder で、自分のカウンターより後ろ、1 つ奥のマスの物より前
            _keeper.transform.position = TilePosition.ToWorld(f.Origin, f.Def.Width, f.Def.Height)
                + Vector3.up * 0.6f * TilePosition.TileSize + Vector3.forward * FixtureView.DepthOf(f.Origin.Y + 0.5f);
        }

        void Update()
        {
            var session = _runner.Session;
            if (session == null) return;
            int total = session.Config.Balance.CheckoutTicks;
            foreach (var c in session.Counters)
            {
                if (!_bars.TryGetValue(c.FixtureId, out var bar)) continue;
                bar.enabled = c.Serving != null;
                if (!bar.enabled) continue;
                float p = 1f - (float)c.Remaining / total;
                var o = c.Fixture.Origin;
                float s = TilePosition.TileSize;
                bar.transform.position = TilePosition.Origin + new Vector3(o.X + p, o.Y + 0.06f) * s;
                bar.transform.localScale = new Vector3(2f * p, 0.12f, 1f) * s;
            }
        }
    }
}
