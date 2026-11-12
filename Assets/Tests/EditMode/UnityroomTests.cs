using NUnit.Framework;
using Shop.Game;

namespace Shop.Tests.EditMode
{
    /// <summary>unityroom のスコア送信の署名（shousaisekkei.md 11.7）。</summary>
    public class UnityroomTests
    {
        // unityroom-client-library のテスト（HmacTest.cs）と同じキー
        const string Key = "lXrUx6mFYIiaAOErV9qBF697sgH44+Sy+7dJN03hN/egrnOs97c8D/tAEpP4LGqq/nK5IXypReR227qyiYUjqg==";

        [Test]
        public void Hmac_MatchesLibraryVector()
        {
            Assert.That(UnityroomScoreSubmitter.Hmac("abc", Key),
                Is.EqualTo("f5107be800b7fd02d38f4cd638745941b545554e9f45faa9c25628e998a7fbe7"));
        }

        [Test]
        public void Sign_UsesMethodPathTimeAndScore()
        {
            // 期待値は Python の hmac で別に計算した
            string path = UnityroomScoreSubmitter.ScorePath(1);
            Assert.That(path, Is.EqualTo("/gameplay_api/v1/scoreboards/1/scores"));
            Assert.That(UnityroomScoreSubmitter.Sign(path, "1700000000", "65583", Key),
                Is.EqualTo("38c8ca907a4c8597fb5571ebca641a1deb9b942e3a1467669963e1ddf4d20c9e"));
        }
    }
}
