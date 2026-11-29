using NUnit.Framework;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Unit")]
    public class MatchSettlementTests
    {
        [TestCase(1000, 200, 100, 0, 2, 1, 100, 366)]
        [TestCase(1000, 0, 100, 1, 1, 0, 100, 450)]
        [TestCase(50, 0, 100, 0, 1, 1, 100, 0)]
        [TestCase(1000, 200, 100, 0, 0, 2, 200, 0)]
        [TestCase(1000, 0, 100, 0, 0, 0, 0, 0)]
        public void SettlementIncludesLeftBehindPlayersAndNeverPaysNegativeShare(
            int cargo, int reward, int ransomPerPlayer, int free, int aboard, int captured, int expectedRansom, int expectedShare)
        {
            var share = MatchSettlementRules.CalculateShare(cargo, reward, ransomPerPlayer, free, aboard, captured, out var ransom);
            Assert.That(ransom, Is.EqualTo(expectedRansom));
            Assert.That(share, Is.EqualTo(expectedShare));
        }
    }
}
