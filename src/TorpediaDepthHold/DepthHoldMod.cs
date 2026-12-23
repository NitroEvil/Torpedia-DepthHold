using TorpediaML;

namespace TorpediaDepthHold;

public sealed class DepthHoldMod : ITorpediaMod
{
    public void OnLoad(ModContext context)
    {
        context.RegisterDefTag("DepthHoldUnit", typeof(DepthHoldUnitDef));
        context.Harmony.PatchAll(typeof(DepthHoldMod).Assembly);
    }
}
