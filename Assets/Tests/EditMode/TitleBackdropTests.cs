using System.Linq;
using NUnit.Framework;
using Shop.Core;
using Shop.Data;
using Shop.Game;
using UnityEditor;

namespace Shop.Tests.EditMode
{
    /// <summary>タイトルの背景の店（TitleBackdrop）。データを変えたときに、置けない棚や売れない店になっていないか。</summary>
    public class TitleBackdropTests
    {
        [Test]
        public void Prepare_BuildsBusyShop()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabase.DefaultPath);
            var s = new GameSession(ConfigBuilder.Build(db), 1);
            Assert.That(TitleBackdrop.Prepare(s), Is.True, "置けない物がある");
            Assert.That(s.State.Star, Is.EqualTo(s.Config.MaxStar));
            Assert.That(s.Shelves.All(x => x.Item != null), Is.True);

            int before = s.State.TotalSales;
            do s.Tick(); while (!s.MonthEndedThisTick);
            Assert.That(s.State.TotalSales, Is.GreaterThan(before));
        }
    }
}
