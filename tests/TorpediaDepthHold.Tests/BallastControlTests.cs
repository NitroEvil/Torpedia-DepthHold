namespace TorpediaDepthHold.Tests;

public sealed class BallastControlTests
{
    [Test]
    [Arguments(100f, 1)]
    [Arguments(0.2f, 1)]
    [Arguments(0f, 0)]
    [Arguments(-0.2f, -1)]
    [Arguments(-100f, -1)]
    public async Task Correction_takes_on_water_to_sink_and_sheds_it_to_rise(float depthError, int expectedSign)
    {
        float correction = BallastControl.Correction(depthError, mass: 300f, pumpRate: 10f);

        await Assert.That(MathF.Sign(correction)).IsEqualTo(expectedSign);
    }

    [Test]
    public async Task Correction_is_capped_at_the_water_for_one_metre_a_second()
    {
        float near = BallastControl.Correction(100f, mass: 300f, pumpRate: 10f);
        float far = BallastControl.Correction(1000f, mass: 300f, pumpRate: 10f);

        await Assert.That(far).IsEqualTo(near);
        await Assert.That(far).IsEqualTo(300f * 5f / 40f).Within(0.01f);
    }

    [Test]
    public async Task TankShare_leaves_the_water_in_idle_tanks_to_the_working_ones()
    {
        // 60 wanted with 80 stuck in idle tanks: the working tanks have to be 20 lighter than neutral.
        await Assert.That(BallastControl.TankShare(wantedWater: 60f, idleWater: 80f, workingCapacity: 100f)).IsEqualTo(-0.2f).Within(0.0001f);
        await Assert.That(BallastControl.TankShare(wantedWater: 60f, idleWater: -500f, workingCapacity: 100f)).IsEqualTo(1f);
    }

    [Test]
    [Arguments(82f, 5f, 25f)]
    [Arguments(300f, 10f, 27f)]
    [Arguments(300f, 48f, 54f)]
    [Arguments(1500f, 24f, 54f)]
    public async Task Vessel_returns_after_an_airlock_floods_without_overshooting(float mass, float pumpRate, float floodWater)
    {
        // The airlock floods in a second, faster than the pumps can shed the same water.
        (float end, float highest, float deepest) = Simulate(50f, 50f, mass, pumpRate, second => floodWater * MathF.Min(1f, second));

        await Assert.That(end).IsEqualTo(50f).Within(0.05f);
        await Assert.That(highest).IsGreaterThan(49.9f);
        await Assert.That(deepest).IsGreaterThan(50f);
    }

    [Test]
    [Arguments(300f, 10f)]
    [Arguments(1500f, 5f)]
    public async Task Vessel_goes_to_a_new_set_depth_without_overshooting(float mass, float pumpRate)
    {
        (float end, _, float deepest) = Simulate(50f, 90f, mass, pumpRate, _ => 0f);

        await Assert.That(end).IsEqualTo(90f).Within(0.05f);
        await Assert.That(deepest).IsLessThan(90.1f);
    }

    /// <summary>
    /// Five minutes of the game's vessel and tanks: 0.1 second ticks, 0.02 second physics steps, and a push of 40
    /// times the imbalance against a drag of 5.
    /// </summary>
    private static (float End, float Highest, float Deepest) Simulate(float depth, float setDepth, float mass, float pumpRate, Func<float, float> floodedAt)
    {
        float speed = 0f;
        float tankWater = 0f;
        float highest = depth;
        float deepest = depth;
        for (int tick = 0; tick < 3000; tick++)
        {
            float flooded = floodedAt(tick * 0.1f);
            float target = -flooded + BallastControl.Correction(setDepth - depth, mass, pumpRate);
            float move = pumpRate * 0.1f;
            tankWater += Math.Clamp(target - tankWater, -move, move);
            for (int step = 0; step < 5; step++)
            {
                speed = (speed + ((tankWater + flooded) * 40f / mass * 0.02f)) / (1f + (5f * 0.02f));
                depth += speed * 0.02f;
            }
            highest = MathF.Min(highest, depth);
            deepest = MathF.Max(deepest, depth);
        }
        return (depth, highest, deepest);
    }
}
