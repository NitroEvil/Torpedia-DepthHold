using Torpedia;

namespace TorpediaDepthHold.Tests;

public sealed class DepthHoldUnitTests
{
    [Test]
    public async Task Standby_keeps_the_set_depth_until_the_dial_is_set_again()
    {
        DepthHoldUnit unit = new(new DepthHoldUnitDef());
        unit.Engage(80);

        unit.StandBy();
        await Assert.That(unit.Engaged).IsFalse();
        await Assert.That(unit.SetDepth).IsEqualTo(80);

        unit.Engage(80);
        await Assert.That(unit.Engaged).IsTrue();
    }

    [Test]
    public async Task Override_lifts_the_limit_of_the_dial()
    {
        DepthHoldUnit unit = new(new DepthHoldUnitDef());

        unit.OverrideRating(true);

        await Assert.That(unit.MaxDepth).IsEqualTo(9999);
    }
}
