namespace TorpediaDepthHold;

/// <summary>
/// What the pointer did to the dial in one frame.
/// </summary>
/// <param name="Pressed">The button went down on the dial in this frame.</param>
/// <param name="Down">That press is still held.</param>
/// <param name="OnRim">The pointer is on the rim.</param>
/// <param name="Angle">Where the pointer is around the dial, in radians clockwise.</param>
/// <param name="Wheel">Wheel notches while over the dial, positive for up.</param>
/// <param name="Coarse">Whether a notch counts for ten.</param>
/// <param name="Cancel">The dial was right-clicked.</param>
internal readonly record struct DialInput(bool Pressed, bool Down, bool OnRim, float Angle, float Wheel, bool Coarse, bool Cancel);

/// <summary>
/// The input of the set depth dial. Dragging the rim turns it, clockwise for deeper, and sets on release. A click arms
/// it for the wheel, and the next one sets. A right-click, or leaving it armed and idle, cancels.
/// </summary>
internal sealed class DepthDial
{
    /// <summary>
    /// The depth in one turn of the dial.
    /// </summary>
    public const float MetresPerTurn = 100f;

    // The metres the rim has to turn before a press is a drag, so that a click which slips a little stays a click.
    private const float _slip = 1.5f;

    private const float _idleLimit = 5f;

    private const int _coarseStep = 10;

    private const float _clickInterval = 1f / 12f;

    private bool _armed;

    private bool _pressed;

    // The press began on the rim.
    private bool _gripped;

    private bool _dragging;

    private float _angle;

    private float _idle;

    // Parts of a metre turned by dragging, and parts of a notch from a wheel without notches.
    private float _turned;

    private float _sinceClick = _clickInterval;

    /// <summary>
    /// The depth on the dial: the depth being chosen while <see cref="Turning"/>, otherwise the one in use.
    /// </summary>
    public int Value { get; private set; }

    /// <summary>
    /// The dial shows a depth that is not set yet.
    /// </summary>
    public bool Turning => _armed || _dragging;

    /// <summary>
    /// The rim is held, from the press to the release.
    /// </summary>
    public bool Gripped => _pressed && _gripped;

    /// <summary>
    /// The value moved in the last update and its click is due.
    /// </summary>
    public bool Clicked { get; private set; }

    /// <summary>
    /// Applies one frame of input.
    /// </summary>
    /// <param name="input">The frame's input.</param>
    /// <param name="current">The depth in use, which the dial starts from and returns to when cancelled.</param>
    /// <param name="max">The deepest depth allowed.</param>
    /// <param name="seconds">The frame's real time.</param>
    /// <returns>Whether <see cref="Value"/> was set in this frame.</returns>
    public bool Update(in DialInput input, int current, int max, float seconds)
    {
        _sinceClick += seconds;
        Clicked = false;
        if (input.Cancel)
        {
            _pressed = false;
            Reset();
        }
        if (!Turning)
        {
            Value = Math.Clamp(current, 0, max);
        }
        int before = Value;
        bool set = false;
        if (input.Pressed)
        {
            _pressed = true;
            _gripped = input.OnRim;
            _angle = input.Angle;
            _turned = 0f;
        }
        if (_pressed)
        {
            _idle = 0f;
            if (input.Down)
            {
                Drag(input.Angle);
            }
            else
            {
                _pressed = false;
                set = Turning;
                Reset();
                _armed = !set;
            }
        }
        else if (_armed)
        {
            Scroll(input, seconds);
        }
        Value = Math.Clamp(Value, 0, max);
        if (Value != before && _sinceClick >= _clickInterval)
        {
            Clicked = true;
            _sinceClick = 0f;
        }
        return set;
    }

    private void Drag(float angle)
    {
        if (!_gripped)
        {
            return;
        }
        // The shorter way round, so that the angle may wrap.
        _turned += MathF.IEEERemainder(angle - _angle, MathF.Tau) * MetresPerTurn / MathF.Tau;
        _angle = angle;
        _dragging |= MathF.Abs(_turned) >= _slip;
        if (_dragging)
        {
            int metres = (int)_turned;
            _turned -= metres;
            Value += metres;
        }
    }

    private void Scroll(in DialInput input, float seconds)
    {
        _turned += input.Wheel;
        int notches = (int)_turned;
        _turned -= notches;
        Value += input.Coarse ? notches * _coarseStep : notches;
        _idle = input.Wheel == 0f ? _idle + seconds : 0f;
        if (_idle >= _idleLimit)
        {
            Reset();
        }
    }

    private void Reset()
    {
        _armed = false;
        _dragging = false;
        _turned = 0f;
        _idle = 0f;
    }
}
