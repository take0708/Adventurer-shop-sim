using System.Collections.Generic;
using Shop.Core;

namespace Shop.Game
{
    /// <summary>背景に見せるための、家具と品のそろった店を組み立てる（TitleBackdrop と OpeningBackdrop で使う）。</summary>
    public static class ShowcaseShop
    {
        const int StockPerItem = 300;

        /// <summary>session を広さ stage まで広げ、最初のカウンターを動かし、家具を置いて品を並べる。置けない物があれば false。</summary>
        public static bool Furnish(GameSession session, int stage, Tile counter, (string Id, int X, int Y)[] furniture)
        {
            bool ok = true;
            session.DebugAddMoney(1000000);
            while (session.Layout.Stage < stage) ok &= session.ExpandShop().Ok;
            ok &= session.MoveFixture(session.Counters[0].FixtureId, counter).Ok;
            foreach (var (id, x, y) in furniture)
                foreach (var def in session.Config.Fixtures)
                    if (def.Id == id) ok &= session.PlaceFixture(def, new Tile(x, y)).Ok;

            Restock(session);
            // 同じ種類の棚には、違う品を順に並べる
            var next = new Dictionary<ItemCategory, int>();
            foreach (var shelf in session.Shelves)
            {
                var items = new List<ItemDef>();
                foreach (var item in session.Config.Items)
                {
                    bool fits = shelf.IsBargainTable ? item.IsRare : !item.IsRare && item.Category == shelf.Def.ShelfCategory;
                    if (fits && item.UnlockStar <= session.State.Star) items.Add(item);
                }
                next.TryGetValue(shelf.Def.ShelfCategory, out int n);
                next[shelf.Def.ShelfCategory] = n + 1;
                ok &= session.AssignShelf(shelf.FixtureId, items[n % items.Count]).Ok;
            }
            return ok;
        }

        /// <summary>星は月末にしか上がらないので、最初の 1 か月を進めて ★5 にする。その間のイベントは捨てる。</summary>
        public static void RaiseStars(GameSession session)
        {
            session.DebugAddReputation(100000);
            do session.Tick(); while (!session.MonthEndedThisTick);
            session.DrainEvents();
        }

        public static void Restock(GameSession session)
        {
            foreach (var item in session.Config.Items)
                session.DebugAddStock(item, StockPerItem - session.Warehouse.Count(item));
        }
    }
}
