using NUnit.Framework;
using Shop.Core;
using Shop.Game;

namespace Shop.Tests.EditMode
{
    /// <summary>どのイベントでどの効果音が鳴るか。</summary>
    public class ShopAudioTests
    {
        [Test]
        public void Checkout_PlaysPurchase()
        {
            Assert.That(ShopAudio.SoundFor(new CheckoutDoneEvent(1, 1, 1, 100)), Is.EqualTo(ShopSound.Purchase));
            Assert.That(ShopAudio.SoundFor(new CheckoutDoneEvent(1, 1, 1, 0)), Is.EqualTo(ShopSound.None));
        }

        [TestCase(CustomerResult.None, ShopSound.NothingFound)]
        [TestCase(CustomerResult.Full, ShopSound.None)]
        [TestCase(CustomerResult.Partial, ShopSound.None)]
        [TestCase(CustomerResult.QueueLeft, ShopSound.None)]
        public void Leaving_PlaysOnlyWhenNothingFound(CustomerResult result, ShopSound expected)
        {
            Assert.That(ShopAudio.SoundFor(new CustomerLeftEvent(1, 1, result, new ItemDef[0])), Is.EqualTo(expected));
        }
    }
}
