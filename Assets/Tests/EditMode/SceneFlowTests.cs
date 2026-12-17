using System.IO;
using System.Linq;
using NUnit.Framework;
using Shop.Game;
using UnityEditor;

namespace Shop.Tests.EditMode
{
    /// <summary>シーンのつなぎ（SceneFlow）と、オープニング・エンディングの文章（StoryText）。</summary>
    public class SceneFlowTests
    {
        [Test]
        public void BuildSettings_HasAllScenesInOrder()
        {
            var names = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path));
            Assert.That(names, Is.EqualTo(new[] { SceneFlow.Title, SceneFlow.Opening, SceneFlow.Game, SceneFlow.Ending }));
        }

        [Test]
        public void StoryText_HasOpeningAndEveryEnding()
        {
            Assert.That(StoryText.Opening, Is.Not.Empty.And.All.Not.Empty);
            for (int star = 1; star <= 5; star++) Assert.That(StoryText.Ending(star, 5), Is.Not.Empty);
            Assert.That(StoryText.Ending(5, 5), Is.Not.EqualTo(StoryText.Ending(4, 5)));
        }
    }
}
