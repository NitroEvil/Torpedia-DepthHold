namespace TorpediaDepthHold.Tests;

public sealed class DepthHoldGaugeTests
{
    [Test]
    public async Task Engaged_unit_reads_docked_and_not_hold_while_the_vessel_is_docked()
    {
        string docked = DepthHoldGauge.State(isTurning: false, isPowered: true, isEngaged: true, isDocked: true).DisplayString;
        string atSea = DepthHoldGauge.State(isTurning: false, isPowered: true, isEngaged: true, isDocked: false).DisplayString;

        await Assert.That(docked).IsEqualTo("Docked");
        await Assert.That(atSea).IsEqualTo("Hold");
    }

    [Test]
    public async Task Unit_on_standby_reads_standby_while_the_vessel_is_docked()
    {
        string state = DepthHoldGauge.State(isTurning: false, isPowered: true, isEngaged: false, isDocked: true).DisplayString;

        await Assert.That(state).IsEqualTo("Standby");
    }

    [Test]
    public async Task Dial_at_rest_reads_the_set_depth_while_engaged_and_the_vessels_depth_on_standby()
    {
        await Assert.That(DepthHoldGauge.Resting(isEngaged: true, setDepth: 20, depth: 9.6f)).IsEqualTo(20);
        await Assert.That(DepthHoldGauge.Resting(isEngaged: false, setDepth: 20, depth: 9.6f)).IsEqualTo(10);
        await Assert.That(DepthHoldGauge.Resting(isEngaged: false, setDepth: null, depth: 9.6f)).IsEqualTo(10);
    }
}
