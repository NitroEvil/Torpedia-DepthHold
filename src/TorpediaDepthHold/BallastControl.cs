namespace TorpediaDepthHold;

/// <summary>
/// How much water the ballast tanks should hold to bring a vessel to a depth and stop there. Weights are the game's
/// ballast weights, where more water sinks the vessel. Depths are in metres, positive downwards.
/// </summary>
internal static class BallastControl
{
    // The game pushes a vessel with 40 times its buoyancy imbalance against a linear drag of 5 in water, so it settles
    // at this many metres a second for each unit of imbalance per unit of mass.
    private const float _speedPerImbalance = 40f / 5f;

    // Speed asked for per metre of depth error, close to the set depth.
    private const float _speedPerMetre = 0.5f;

    // Below the 1.3 m/s at which the game counts a collision as an impact.
    private const float _maxSpeed = 1f;

    // The part of the pumps' speed that braking is planned on. The rest makes up for the delay between ticks.
    private const float _brakingShare = 0.7f;

    /// <summary>
    /// The water to hold on top of what floats the vessel level.
    /// </summary>
    /// <remarks>
    /// The vessel's speed follows the water in the tanks, which changes only as fast as the pumps run. The speed asked
    /// for is therefore never more than the pumps can take off again before the set depth, so the vessel does not
    /// overshoot and bob.
    /// </remarks>
    /// <param name="depthError">The set depth minus the current depth.</param>
    /// <param name="mass">The vessel's mass.</param>
    /// <param name="pumpRate">The water the working tanks can move per second.</param>
    /// <returns>The extra water, negative to rise.</returns>
    public static float Correction(float depthError, float mass, float pumpRate)
    {
        float distance = MathF.Abs(depthError);
        float braking = _brakingShare * pumpRate * _speedPerImbalance / mass;
        float brakingZone = braking / (_speedPerMetre * _speedPerMetre);
        float speed = distance <= brakingZone
            ? _speedPerMetre * distance
            : MathF.Sqrt(2f * braking * (distance - (brakingZone / 2f)));
        return MathF.CopySign(MathF.Min(speed, _maxSpeed), depthError) * mass / _speedPerImbalance;
    }

    /// <summary>
    /// The share of its capacity each working tank should hold, from -1 when empty to 1 when full.
    /// </summary>
    /// <param name="wantedWater">The water all tanks together should hold.</param>
    /// <param name="idleWater">The water in the tanks that are off, unpowered or worked by hand.</param>
    /// <param name="workingCapacity">The capacity of the working tanks. Must be positive.</param>
    /// <returns>The share.</returns>
    public static float TankShare(float wantedWater, float idleWater, float workingCapacity) =>
        Math.Clamp((wantedWater - idleWater) / workingCapacity, -1f, 1f);
}
