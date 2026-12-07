using System.Linq;
using NUnit.Framework;
using Shop.Core;
using Shop.Game;

namespace Shop.Tests.EditMode
{
    /// <summary>最初の数か月のヒント（TipAdvisor）。当てはまった最初の 1 つを返す。</summary>
    public class TipTests
    {
        static GameSession NewSession() => new GameSession(TestConfig.Step1(), 1);

        static int Place(GameSession s, string fixture, int x, int y)
        {
            Assert.That(s.PlaceFixture(s.Config.FixtureById(fixture), new Tile(x, y)).Ok, Is.True);
            return s.Layout.Fixtures.Last().Id;
        }

        [Test]
        public void Placement_NoShelves_TellsHowToPlace()
        {
            Assert.That(TipAdvisor.Next(NewSession(), true, false, false, 0), Does.Contain("床をクリック"));
        }

        [Test]
        public void Placement_FreeShelvesLeft_CountsThem()
        {
            var s = NewSession();
            Place(s, "shelf_weapon", 1, 2);
            Assert.That(TipAdvisor.Next(s, true, false, false, 0), Does.Contain("あと 2 台"));
        }

        [Test]
        public void Placement_ThenAssign_ThenBuy_ThenDone()
        {
            var s = NewSession();
            int a = Place(s, "shelf_tool", 0, 2);
            int b = Place(s, "shelf_weapon", 1, 2);
            int c = Place(s, "shelf_armor", 2, 2);
            Assert.That(TipAdvisor.Next(s, true, false, false, 0), Does.Contain("並べる品を選ぼう"));

            s.AssignShelf(a, s.Config.ItemById("potion"));
            s.AssignShelf(b, s.Config.ItemById("copper_sword"));
            s.AssignShelf(c, s.Config.ItemById("cloth_armor"));
            Assert.That(TipAdvisor.Next(s, true, false, false, 0), Does.Contain("仕入れ（問屋）"));

            foreach (var id in new[] { "potion", "copper_sword", "cloth_armor" })
                Assert.That(s.BuyFromWholesaler(s.Config.ItemById(id), 1).Ok, Is.True);
            Assert.That(TipAdvisor.Next(s, true, false, false, 0), Does.Contain("完了"));
        }

        [Test]
        public void Wholesaler_NamesTheItemToBuy()
        {
            var s = NewSession();
            int a = Place(s, "shelf_tool", 0, 2);
            s.AssignShelf(a, s.Config.ItemById("potion"));
            string potion = s.Config.ItemById("potion").Name;
            Assert.That(TipAdvisor.Next(s, false, true, false, 0), Does.Contain(potion).And.Contain("購入"));
        }

        [Test]
        public void Playing_EmptyShelf_ThenPaused_ThenGeneral()
        {
            var s = NewSession();
            int a = Place(s, "shelf_tool", 0, 2);
            s.AssignShelf(a, s.Config.ItemById("potion"));
            Assert.That(TipAdvisor.Next(s, false, false, true, 0), Does.Contain("空です"));

            s.BuyFromWholesaler(s.Config.ItemById("potion"), 1);
            Assert.That(TipAdvisor.Next(s, false, false, true, 0), Does.Contain("止まっています"));

            string first = TipAdvisor.Next(s, false, false, false, 0);
            Assert.That(TipAdvisor.Next(s, false, false, false, 1), Is.Not.EqualTo(first));
            Assert.That(TipAdvisor.Next(s, false, false, false, 4), Is.EqualTo(first));
            Assert.That(TipAdvisor.Next(s, false, false, false, -4), Is.EqualTo(first));
        }
    }
}
