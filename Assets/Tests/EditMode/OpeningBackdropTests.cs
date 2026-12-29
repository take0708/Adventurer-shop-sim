using System.Linq;
using NUnit.Framework;
using Shop.Core;
using Shop.Data;
using Shop.Game;
using UnityEditor;

namespace Shop.Tests.EditMode
{
    /// <summary>オープニングの背景の店（OpeningBackdrop）。ページが進むほど店が育つか。</summary>
    public class OpeningBackdropTests
    {
        [Test]
        public void Prepare_ShopGrowsEachScene()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabase.DefaultPath);
            int stage = 0, shelves = -1;
            for (int i = 0; i < OpeningBackdrop.SceneCount; i++)
            {
                var s = new GameSession(ConfigBuilder.Build(db), 1);
                Assert.That(OpeningBackdrop.Prepare(s, i), Is.True, $"{i + 1} 枚目に置けない物がある");
                Assert.That(s.Layout.Stage, Is.GreaterThan(stage));
                Assert.That(s.Shelves.Count, Is.GreaterThan(shelves));
                Assert.That(s.Shelves.All(x => x.Item != null), Is.True);
                stage = s.Layout.Stage;
                shelves = s.Shelves.Count;
            }
        }
    }
}
