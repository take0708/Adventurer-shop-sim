using Shop.Core;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// タイトルの背景（SC-01）。本編と同じ GameSession と View で、棚のそろった ★5 の店に客が出入りする様子を流し続ける。
    /// 操作はできない。月末は止めずに続け、最後の月まで来たら初めからやり直す。
    /// </summary>
    public sealed class TitleBackdrop : MonoBehaviour, IGameEventHandler
    {
        /// <summary>始まった瞬間から客がいるように、見せる前に進めておく Tick。</summary>
        const int WarmUpTicks = 120;

        /// <summary>画面の真ん中は題名とボタンに隠れるので、棚は奥の列と左右に寄せる。</summary>
        static readonly (string Id, int X, int Y)[] Furniture =
        {
            ("plant", 0, 6), ("shelf_tool", 1, 6), ("shelf_tool", 2, 6), ("shelf_weapon", 3, 6), ("armor_stand", 4, 6),
            ("armor_stand", 5, 6), ("shelf_armor", 6, 6), ("shelf_armor", 7, 6), ("shelf_weapon", 8, 6), ("plant", 9, 6),
            ("shelf_weapon", 0, 4), ("shelf_tool", 1, 4), ("shelf_armor", 0, 2), ("bargain_table", 1, 2),
            ("rug", 4, 2), ("plant", 9, 3),
        };
        static readonly Tile CounterTile = new Tile(7, 3);

        [SerializeField] GameRunner _runner;
        [SerializeField] Camera _camera;

        GameSession _prepared;

        public void Handle(GameEvent e)
        {
            if (!(e is MonthEndedEvent)) return;
            ShowcaseShop.Restock(_runner.Session);
            _runner.Resume(PauseReason.Modal);
        }

        void Update()
        {
            if (_runner.Session == null) return;
            if (_runner.Session.IsEnded) _runner.StartNewGame(_runner.Seed + 1);
            if (_prepared == _runner.Session) return;
            _prepared = _runner.Session;
            Prepare(_prepared);
            for (int i = 0; i < WarmUpTicks; i++) _runner.Advance(TimeConfig.SecondsPerTick);
        }

        /// <summary>始まったばかりの session を、★5・いちばん広い・棚のそろった店にする。置けない物があれば false。</summary>
        public static bool Prepare(GameSession session)
        {
            ShowcaseShop.RaiseStars(session);
            return ShowcaseShop.Furnish(session, session.Config.MaxStage, CounterTile, Furniture);
        }

        /// <summary>店の外の余白が出ないように、奥の壁を画面の上端に、左右の壁を画面の端に合わせる。</summary>
        void LateUpdate()
        {
            if (_camera == null || _prepared == null) return;
            var layout = _prepared.Layout;
            const float side = 0.3125f, top = 0.5f, road = 3f;   // GridView の壁と道の大きさ
            float width = layout.Width + side * 2f;
            float height = layout.Height + top + road;
            float half = Mathf.Min(width * 0.5f / _camera.aspect, height * 0.5f);
            _camera.orthographic = true;
            _camera.orthographicSize = half * TilePosition.TileSize;
            var center = TilePosition.Origin + new Vector3(layout.Width * 0.5f, layout.Height + top - half) * TilePosition.TileSize;
            _camera.transform.position = new Vector3(center.x, center.y, -10f);
        }
    }
}
