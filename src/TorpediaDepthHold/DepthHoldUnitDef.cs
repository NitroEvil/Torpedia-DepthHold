using Torpedia;

namespace TorpediaDepthHold;

/// <summary>
/// The XML tag &lt;DepthHoldUnit&gt;: a powered device that keeps its vessel at a set depth, one to a vessel.
/// </summary>
public sealed class DepthHoldUnitDef : PoweredDeviceDef
{
    public override Thing ToInstance() => new DepthHoldUnit(this);

    public override void Normalize()
    {
        base.Normalize();
        CheckActivePowerUsage();
    }

    /// <summary>
    /// Refuses a second unit, counting one that is ordered but not built yet.
    /// </summary>
    public override BuildResult CanBuild(GridBase gridBase)
    {
        if (DepthHoldUnit.FittedTo(gridBase) is not null || gridBase.Blueprints.Any(blueprint => blueprint.BuiltDef is DepthHoldUnitDef))
        {
            return BuildResult.Fail(GameStrings.FailOnlyOneThingCanExist.AsString(DisplayName));
        }
        return base.CanBuild(gridBase);
    }
}
