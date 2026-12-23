using Torpedia;

namespace TorpediaDepthHold;

/// <summary>
/// While engaged, on and powered, sets the targets of the vessel's powered ballast tanks to reach and keep
/// <see cref="SetDepth"/>, with or without a helmsman. Manual ballast and dive orders put it on standby (see
/// <see cref="HelmOrdersPutHoldOnStandby"/>). Off, unpowered or on standby it leaves the tanks at their last target.
/// </summary>
public sealed class DepthHoldUnit : PoweredDevice
{
    // The four drums of the dial's counter.
    private const int _deepestReading = 9999;

    // The change in wanted water worth pumping for, so the tanks and the unit rest once the vessel is on depth.
    private const float _retargetWater = 0.25f;

    private const float _noSetDepth = -1f;

    private const int _engagedState = 1;

    private const int _overriddenState = 2;

    public DepthHoldUnit(DepthHoldUnitDef def)
        : base(def)
    {
    }

    /// <summary>
    /// The depth to hold in metres, or null until the dial is first set. Kept while on standby.
    /// </summary>
    public int? SetDepth { get; private set; }

    /// <summary>
    /// False on standby.
    /// </summary>
    public bool Engaged { get; private set; }

    /// <summary>
    /// The dial may be set past the depth the hull is rated for.
    /// </summary>
    public bool RatingOverridden { get; private set; }

    /// <summary>
    /// The deepest depth that can be set: what the hull is rated for, unless overridden.
    /// </summary>
    public int MaxDepth => RatingOverridden ? _deepestReading : (int)MathF.Min(Parent!.HullRatedDepth, _deepestReading);

    /// <summary>
    /// The vessel's unit, or null when it has none.
    /// </summary>
    public static DepthHoldUnit? FittedTo(GridBase? vessel)
    {
        if (vessel is null || !vessel)
        {
            return null;
        }
        foreach (Device device in vessel.Devices)
        {
            if (device is DepthHoldUnit { IsDestroying: false } unit)
            {
                return unit;
            }
        }
        return null;
    }

    public void Engage(int depth)
    {
        SetDepth = depth;
        Engaged = true;
    }

    public void StandBy() => Engaged = false;

    /// <summary>
    /// Lifts the limit of the hull's rated depth, or restores it and brings a deeper set depth back to it.
    /// </summary>
    public void OverrideRating(bool isOverridden)
    {
        RatingOverridden = isOverridden;
        if (!isOverridden && SetDepth > MaxDepth)
        {
            SetDepth = MaxDepth;
        }
    }

    public override bool OnDeviceTick()
    {
        bool running = base.OnDeviceTick();
        bool correcting = running && IsOnAndPowered && Engaged && SetDepth is { } depth && Parent is Submarine vessel && Hold(vessel, depth);
        PowerDueToDeviceBeingUsed = correcting ? PeakDrawFromUse : 0f;
        return running;
    }

    /// <summary>
    /// Mods cannot add save data types, so the unit is saved as the game's ballast tank data: the set depth as the
    /// target water weight, and the engaged state (1) plus the override (2) as the current water weight.
    /// </summary>
    public override ThingData SerializeSave(bool onlyMakeDataObject = false)
    {
        ThingData savedData = new BuoyancyTankData();
        if (!onlyMakeDataObject)
        {
            InitialiseSaveData(ref savedData);
        }
        return savedData;
    }

    public override void DeserializeSave(ThingData saveData)
    {
        base.DeserializeSave(saveData);
        if (saveData is BuoyancyTankData data)
        {
            SetDepth = data.TargetWaterWeight >= 0f ? (int)data.TargetWaterWeight : null;
            int state = (int)data.CurrentWaterWeight;
            Engaged = (state & _engagedState) != 0;
            RatingOverridden = (state & _overriddenState) != 0;
        }
    }

    protected override void InitialiseSaveData(ref ThingData savedData)
    {
        base.InitialiseSaveData(ref savedData);
        if (savedData is BuoyancyTankData data)
        {
            data.TargetWaterWeight = SetDepth ?? _noSetDepth;
            data.CurrentWaterWeight = (Engaged ? _engagedState : 0) + (RatingOverridden ? _overriddenState : 0);
        }
    }

    /// <summary>
    /// Aims the working tanks at the water that takes the vessel to <paramref name="depth"/>.
    /// </summary>
    /// <returns>Whether the tanks still have water to move.</returns>
    private static bool Hold(Submarine vessel, int depth)
    {
        if (vessel == GameManager.PlayerSubmarine && GameManager.IsDocked)
        {
            return false;
        }
        float capacity = 0f;
        float slowestFill = float.MaxValue;
        float target = 0f;
        float idleWater = 0f;
        float unmoved = 0f;
        foreach (BuoyancyTank tank in vessel.BuoyancyTanks)
        {
            if (!IsWorking(tank))
            {
                idleWater += tank.CurrentWaterWeight;
                continue;
            }
            capacity += tank.MaxDisplacement;
            slowestFill = MathF.Min(slowestFill, tank.PumpSpeed / tank.MaxDisplacement);
            target += tank.TargetWaterWeight;
            unmoved += MathF.Abs(tank.TargetWaterWeight - tank.CurrentWaterWeight);
        }
        if (capacity <= 0f)
        {
            return false;
        }
        // Each tank takes the same share of its capacity, so together they are only as quick as the slowest to fill.
        float correction = BallastControl.Correction(depth - vessel.Depth, vessel.Mass, slowestFill * capacity);
        float share = BallastControl.TankShare(vessel.GetNeutralBallastWeight() + correction, idleWater, capacity);
        if (MathF.Abs((share * capacity) - target) <= _retargetWater)
        {
            return unmoved > _retargetWater;
        }
        foreach (BuoyancyTank tank in vessel.BuoyancyTanks)
        {
            if (IsWorking(tank))
            {
                tank.TargetWaterWeight = share * tank.MaxDisplacement;
            }
        }
        return true;
    }

    // A tank worked by hand goes where its operator pumps it, so its water counts as fixed.
    private static bool IsWorking(BuoyancyTank tank) => tank.IsOnAndPowered && !tank.IsOperated;
}
