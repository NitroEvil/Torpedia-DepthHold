using System.Reflection;
using Brutal.Numerics;
using HarmonyLib;
using Torpedia;
using Torpedia.Ui;

namespace TorpediaDepthHold;

/// <summary>
/// Makes room for the set depth dial in the Ballast Tanks window while the player's vessel has a unit.
/// </summary>
[HarmonyPatch(typeof(HudWindow), "DesignSize", MethodType.Getter)]
internal static class RoomForDepthHoldDial
{
    private static void Postfix(HudWindow __instance, ref float2 __result)
    {
        if (__instance is BallastTanksWindow && DepthHoldUnit.FittedTo(GameManager.PlayerSubmarine) is not null)
        {
            __result.X = HelmDialsUi.WindowWidth(DepthHoldGauge.Dials, 0f);
        }
    }
}

[HarmonyPatch(typeof(BallastTanksWindow), "DrawBody")]
internal static class DepthHoldDialInBallastWindow
{
    private static void Postfix()
    {
        if (DepthHoldUnit.FittedTo(GameManager.PlayerSubmarine) is { } unit)
        {
            DepthHoldGauge.Draw(unit);
        }
    }
}

/// <summary>
/// The game scrolls a side dock by the wheel over any window in it, whatever that window does with the wheel.
/// </summary>
[HarmonyPatch(typeof(HudDocks), "ScrollByWheel")]
internal static class DialKeepsWheelFromDock
{
    private static bool Prefix() => !DepthHoldGauge.HasWheel;
}

/// <summary>
/// The helm's ballast keys go through ChangeBallast, and its crash dive, emergency blow and neutral buoyancy orders,
/// from keys or its menu, through ReceiveBridgeOrder.
/// </summary>
[HarmonyPatch]
internal static class HelmOrdersPutHoldOnStandby
{
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(Submarine), "ChangeBallast"),
        AccessTools.Method(typeof(Submarine), nameof(Submarine.ReceiveBridgeOrder)),
    ];

    private static void Prefix(Submarine __instance) => DepthHoldUnit.FittedTo(__instance)?.StandBy();
}

/// <summary>
/// The dive keys. The game asks for the diving planes' power at every step with a helmsman, with no direction when
/// neither key is down.
/// </summary>
[HarmonyPatch(typeof(Submarine), "GetTotalDivePower")]
internal static class DiveKeysPutHoldOnStandby
{
    private static void Prefix(Submarine __instance, float diveDirection)
    {
        if (diveDirection != 0f)
        {
            DepthHoldUnit.FittedTo(__instance)?.StandBy();
        }
    }
}
