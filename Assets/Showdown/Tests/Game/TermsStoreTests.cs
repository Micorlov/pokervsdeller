#nullable enable
using NUnit.Framework;
using Showdown.Game;

namespace Showdown.Tests.Game
{
    [TestFixture]
    public class TermsStoreTests
    {
        [Test]
        public void Asks_until_accepted_and_never_again()
        {
            var storage = new MemoryKeyValueStore();
            Assert.IsFalse(TermsStore.IsAccepted(storage));

            TermsStore.Accept(storage);

            Assert.IsTrue(TermsStore.IsAccepted(storage));
        }
    }
}
