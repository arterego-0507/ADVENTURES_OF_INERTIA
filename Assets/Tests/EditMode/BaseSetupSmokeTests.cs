using NUnit.Framework;
using AdventuresOfInertia.Core;

namespace AdventuresOfInertia.Tests.EditMode
{
    public class BaseSetupSmokeTests
    {
        [Test]
        public void GameConstants_MatchApprovedPhase1Spec()
        {
            Assert.AreEqual(4, GameConstants.PlayerMaxHits);
            Assert.AreEqual(4.5f, GameConstants.ColossusHeightScale);
            Assert.AreEqual(5f, GameConstants.RoarWindowSeconds);
            Assert.AreEqual(90f, GameConstants.TargetEncounterSeconds);
        }
    }
}
