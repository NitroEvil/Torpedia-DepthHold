namespace TorpediaDepthHold.Tests;

public sealed class DepthDialTests
{
    private const float _frame = 1f / 60f;

    private const int _current = 50;

    private const int _max = 120;

    private static readonly DialInput _nothing = new(Pressed: false, Down: false, OnRim: false, Angle: 0f, Wheel: 0f, Coarse: false, Cancel: false);

    private readonly DepthDial _dial = new();

    private int _set = _current;

    private int _clicks;

    // Where the pointer is around the dial, clockwise.
    private float _angle;

    [Test]
    [Arguments(false, 0.1f)]
    [Arguments(false, 3f)]
    [Arguments(true, 0.1f)]
    [Arguments(true, 3f)]
    public async Task Click_of_any_length_arms_without_moving_the_value(bool onRim, float seconds)
    {
        Click(seconds, onRim);

        await Assert.That(_dial.Turning).IsTrue();
        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_set).IsEqualTo(_current);
    }

    [Test]
    public async Task Armed_dial_scrolls_by_one_or_ten_and_sets_on_the_next_click()
    {
        Click();
        Frame(_nothing with { Wheel = 1f });
        Frame(_nothing with { Wheel = 2f, Coarse = true });
        Frame(_nothing with { Wheel = -3f });
        await Assert.That(_dial.Value).IsEqualTo(68);
        await Assert.That(_set).IsEqualTo(_current);

        Click();

        await Assert.That(_set).IsEqualTo(68);
        await Assert.That(_dial.Turning).IsFalse();
    }

    [Test]
    public async Task Wheel_does_nothing_until_armed()
    {
        Frame(_nothing with { Wheel = 5f });

        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_dial.Turning).IsFalse();
    }

    [Test]
    public async Task Part_notches_add_up()
    {
        Click();
        for (int i = 0; i < 4; i++)
        {
            Frame(_nothing with { Wheel = 0.25f });
        }

        await Assert.That(_dial.Value).IsEqualTo(_current + 1);
    }

    [Test]
    [Arguments(30, 80)]
    [Arguments(-30, 20)]
    public async Task Dragging_the_rim_clockwise_goes_deeper_and_sets_on_release(int metres, int expected)
    {
        Grab();
        Drag(metres);
        await Assert.That(_dial.Value).IsEqualTo(expected);
        await Assert.That(_dial.Turning).IsTrue();
        await Assert.That(_set).IsEqualTo(_current);

        Frame(_nothing);

        await Assert.That(_set).IsEqualTo(expected);
        await Assert.That(_dial.Turning).IsFalse();
    }

    [Test]
    public async Task Drag_goes_on_past_a_full_turn()
    {
        Grab();
        Drag(70f);
        Frame(_nothing);
        Grab();
        Drag(-115f);
        Frame(_nothing);

        await Assert.That(_set).IsEqualTo(5);
    }

    [Test]
    public async Task Drag_crosses_the_seam_of_the_pointer_angle()
    {
        // The angle of the pointer jumps from half a turn to minus half a turn at the left of the dial.
        Grab(MathF.PI - 0.1f);
        Drag(10f);
        Frame(_nothing);

        await Assert.That(_set).IsEqualTo(_current + 10);
    }

    [Test]
    public async Task Press_off_the_rim_does_not_turn()
    {
        Frame(_nothing with { Pressed = true, Down = true, Angle = _angle });
        Drag(30f);

        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_dial.Turning).IsFalse();
    }

    [Test]
    public async Task Small_slip_during_a_click_on_the_rim_does_not_turn()
    {
        Grab();
        Drag(1.2f);
        Frame(_nothing);

        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_set).IsEqualTo(_current);
    }

    [Test]
    public async Task Armed_dial_can_be_dragged_and_sets_on_release()
    {
        Click();
        Frame(_nothing with { Wheel = 5f });
        Grab();
        Drag(10f);
        Frame(_nothing);

        await Assert.That(_set).IsEqualTo(_current + 15);
        await Assert.That(_dial.Turning).IsFalse();
    }

    [Test]
    public async Task Value_stays_between_the_surface_and_the_rated_depth()
    {
        Grab();
        Drag(200f);
        await Assert.That(_dial.Value).IsEqualTo(_max);

        // Turning back moves it within a metre, however far past the limit the pointer went.
        Drag(-10f);
        await Assert.That(_dial.Value).IsBetween(_max - 10, _max - 9);

        Drag(-300f);
        Frame(_nothing);
        await Assert.That(_set).IsEqualTo(0);
    }

    [Test]
    public async Task Right_click_cancels_an_armed_dial()
    {
        Click();
        Frame(_nothing with { Wheel = 7f });

        Frame(_nothing with { Cancel = true });

        await Assert.That(_dial.Turning).IsFalse();
        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_set).IsEqualTo(_current);
    }

    [Test]
    public async Task Right_click_cancels_a_drag_and_its_release_neither_sets_nor_arms()
    {
        Grab();
        Drag(20f);

        Frame(_nothing with { Down = true, Angle = _angle, Cancel = true });
        Drag(10f);
        Frame(_nothing);

        await Assert.That(_dial.Turning).IsFalse();
        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_set).IsEqualTo(_current);
    }

    [Test]
    public async Task Five_seconds_without_the_wheel_cancel()
    {
        Click();
        Frames(_nothing, 4.5f);
        Frame(_nothing with { Wheel = 1f });
        Frames(_nothing, 4.5f);
        await Assert.That(_dial.Turning).IsTrue();

        Frames(_nothing, 0.6f);

        await Assert.That(_dial.Turning).IsFalse();
        Frame(_nothing);
        await Assert.That(_dial.Value).IsEqualTo(_current);
        await Assert.That(_set).IsEqualTo(_current);
    }

    [Test]
    public async Task Clicks_once_a_metre_and_at_most_twelve_times_a_second()
    {
        Click();
        await Assert.That(_clicks).IsEqualTo(0);

        Frame(_nothing with { Wheel = 1f });
        await Assert.That(_clicks).IsEqualTo(1);

        for (int i = 0; i < 60; i++)
        {
            Frame(_nothing with { Wheel = 1f });
        }
        await Assert.That(_clicks).IsBetween(11, 13);
    }

    private void Click(float seconds = 0.1f, bool onRim = false)
    {
        Frame(_nothing with { Pressed = true, Down = true, OnRim = onRim, Angle = _angle });
        Frames(_nothing with { Down = true, OnRim = onRim, Angle = _angle }, seconds);
        Frame(_nothing);
    }

    private void Grab(float angle = 0f)
    {
        _angle = angle;
        Frame(_nothing with { Pressed = true, Down = true, OnRim = true, Angle = angle });
    }

    /// <summary>
    /// Moves the held pointer around the dial by the angle of some metres, a little over half a metre a frame.
    /// </summary>
    private void Drag(float metres)
    {
        // The extra hundredth keeps rounding from leaving the last whole metre unfinished.
        float turn = (metres + (MathF.Sign(metres) * 0.01f)) * MathF.Tau / DepthDial.MetresPerTurn;
        int frames = (int)MathF.Ceiling(MathF.Abs(metres) / 0.6f);
        for (int i = 0; i < frames; i++)
        {
            _angle = MathF.IEEERemainder(_angle + (turn / frames), MathF.Tau);
            Frame(_nothing with { Down = true, Angle = _angle });
        }
    }

    private void Frames(DialInput input, float seconds)
    {
        for (float time = 0f; time < seconds; time += _frame)
        {
            Frame(input);
        }
    }

    private void Frame(DialInput input)
    {
        if (_dial.Update(in input, _set, _max, _frame))
        {
            _set = _dial.Value;
        }
        _clicks += _dial.Clicked ? 1 : 0;
    }
}
