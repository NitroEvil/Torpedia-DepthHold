using Brutal.ImGuiApi;
using Brutal.Numerics;
using Torpedia;
using Torpedia.Ui;

namespace TorpediaDepthHold;

/// <summary>
/// The set depth dial, drawn as the fourth gauge of the Ballast Tanks window while the player's vessel has a
/// <see cref="DepthHoldUnit"/>, and the marker for the set depth on that window's depth gauge.
/// </summary>
internal static class DepthHoldGauge
{
    public const int Dials = 4;

    private const float _canvas = 600f;

    private const float _middle = 300f;

    // The part of the dial that is dragged, from here to its edge. The rim as drawn is too thin to catch.
    private const float _gripRadius = 200f;

    private const int _marks = 20;

    private const int _ridges = 40;

    private const int _drums = 4;

    private static readonly GameString _caption = GameString.GetOrCreate("DepthHold.Caption", "Depth Hold");

    private static readonly GameString _setting = GameString.GetOrCreate("DepthHold.Setting", "Set");

    private static readonly GameString _holding = GameString.GetOrCreate("DepthHold.Holding", "Hold");

    private static readonly GameString _standby = GameString.GetOrCreate("DepthHold.Standby", "Standby");

    private static readonly GameString _noPower = GameString.GetOrCreate("DepthHold.NoPower", "No power");

    private static readonly GameString _docked = GameString.GetOrCreate("DepthHold.Docked", "Docked");

    private static readonly GameString _limit = GameString.GetOrCreate("DepthHold.Limit", "Max {0}");

    private static readonly GameString _override = GameString.GetOrCreate("DepthHold.Override", "Override");

    private static readonly GameString _limitTip = GameString.GetOrCreate("DepthHold.LimitTip", "The dial stops at the depth the hull is rated for. Click to override.");

    private static readonly GameString _overrideTip = GameString.GetOrCreate("DepthHold.OverrideTip", "The dial can go deeper than the hull is rated for. Click to bring the limit back.");

    // The override button, a lit window in the upper face, on the canvas around the dial's centre.
    private static readonly float2 _buttonAt = new(0f, -108f);

    private static readonly float2 _buttonSize = new(236f, 78f);

    private static DepthDial _dial = new();

    private static DepthHoldUnit? _unit;

    // Turns the hand, rim and digits to the dial's value.
    private static HelmDialsUi.DialCalm _calm;

    private static int _drawnFrame;

    private static int _wheelFrame = int.MinValue;

    /// <summary>
    /// The mouse wheel turned the dial in the last frame drawn, so it must not scroll anything else.
    /// </summary>
    public static bool HasWheel => ImGui.GetFrameCount() - _wheelFrame <= 1;

    /// <summary>
    /// The word on the dial's face. An engaged unit does not work the tanks of a docked vessel, so it reads as docked
    /// there and not as holding.
    /// </summary>
    public static GameString State(bool isTurning, bool isPowered, bool isEngaged, bool isDocked) =>
        isTurning ? _setting : !isPowered ? _noPower : !isEngaged ? _standby : isDocked ? _docked : _holding;

    /// <summary>
    /// The depth on a dial that is not being turned: the set depth while engaged, otherwise the vessel's own depth, so
    /// that setting the dial as it stands holds the vessel where it is.
    /// </summary>
    public static int Resting(bool isEngaged, int? setDepth, float depth) =>
        isEngaged && setDepth is { } set ? set : (int)MathF.Round(depth);

    public static void Draw(DepthHoldUnit unit)
    {
        float scale = UiMetrics.UiScale;
        float2 window = ImGui.GetWindowPos();
        HelmDialsUi.DialCellLayout cell = HelmDialsUi.Cell(window, Dials - 1, scale);
        int frame = ImGui.GetFrameCount();
        if ((object)unit != _unit || frame - _drawnFrame > 1)
        {
            _dial = new DepthDial();
            _calm = default;
            _unit = unit;
        }
        _drawnFrame = frame;

        // A docked unit does not work the tanks, so its dial and button take no input there.
        ImGui.BeginDisabled(GameManager.IsDocked);

        // Before the dial, so that a click on the button does not also turn the dial under it.
        bool isOnButton = TakeOverride(unit, cell);
        bool isRimLit = TakeInput(unit, cell, isOnButton);
        ImGui.EndDisabled();

        bool isHolding = unit.Engaged && unit.IsOnAndPowered && !GameManager.IsDocked;
        DialPaint gauge = DialPaint.Current;
        uint faded = ImGuiHelper.LerpColor(gauge.Face, gauge.Paint, 0.45f);
        DialPaint paint = _dial.Turning ? gauge with { Paint = HudTokens.SemAmber, Glow = HudTokens.SemAmber }
            : isHolding ? gauge
            : gauge with { Paint = faded, Glow = faded };
        GameString state = State(_dial.Turning, unit.IsOnAndPowered, unit.Engaged, GameManager.IsDocked);

        _calm.Depth(_dial.Value, GameTime.UnscaledDeltaTime);
        ImDrawListPtr draw = ImGui.GetWindowDrawList();
        DrawDial(draw, cell, paint, _calm.DepthReading, state.DisplayString, unit, isOnButton, isRimLit);
        HelmDialsUi.Caption(draw, in cell, _caption.DisplayString);
        if (_dial.Turning || unit.Engaged)
        {
            HelmDialsUi.DialCellLayout depth = HelmDialsUi.Cell(window, 0, scale);
            uint ink = _dial.Turning ? HudTokens.SemAmber : isHolding ? HudTokens.BallastNeutral : ImGuiHelper.WithAlpha(HudTokens.BallastNeutral, 0.45f);
            DrawMarker(new GaugeDial(draw, depth.Centre, depth.Diameter / _canvas), gauge, HelmDialsUi.DepthLongHandAngle(_calm.DepthReading), ink);
        }
    }

    /// <summary>
    /// Feeds the pointer to the dial and sets the unit when the dial is set.
    /// </summary>
    /// <returns>Whether the pointer is on the rim or drags it.</returns>
    private static bool TakeInput(DepthHoldUnit unit, in HelmDialsUi.DialCellLayout cell, bool isOnButton)
    {
        ImGui.SetCursorScreenPos(cell.Centre - new float2(cell.Diameter * 0.5f));
        ImGui.InvisibleButton("##depthHoldDial"u8, new float2(cell.Diameter));
        bool isHovered = isOnButton || ImGui.IsItemHovered();
        float2 pointer = ImGui.GetMousePos() - cell.Centre;
        float distance = pointer.Length() * _canvas / cell.Diameter;
        bool isOnRim = isHovered && distance is >= _gripRadius and <= _middle;
        bool isRightClicked = isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right);

        // A right-click drops a depth being chosen. With none, it puts a holding unit on standby.
        if (isRightClicked && !_dial.Turning && unit.Engaged)
        {
            unit.StandBy();
            UiSounds.PlayWindowSound(open: false);
        }
        ImGuiIOPtr io = ImGui.GetIO();
        DialInput input = new(
            Pressed: ImGui.IsItemActivated(),
            Down: ImGui.IsItemActive(),
            OnRim: isOnRim,
            Angle: MathF.Atan2(pointer.Y, pointer.X),
            Wheel: isHovered ? io.MouseWheel : 0f,
            Coarse: io.KeyShift,
            Cancel: isRightClicked);
        int current = Resting(unit.Engaged, unit.SetDepth, unit.Parent!.Depth);
        if (_dial.Update(in input, current, unit.MaxDepth, GameTime.UnscaledDeltaTime))
        {
            unit.Engage(_dial.Value);
        }
        if (_dial.Clicked)
        {
            UiSounds.PlayWindowSound(open: true);
        }
        if (isHovered && _dial.Turning)
        {
            _wheelFrame = ImGui.GetFrameCount();
        }
        return isOnRim || _dial.Gripped;
    }

    private static void DrawDial(ImDrawListPtr draw, in HelmDialsUi.DialCellLayout cell, in DialPaint paint, float reading, string state, DepthHoldUnit unit, bool isOnButton, bool isRimLit)
    {
        float scale = cell.Diameter / _canvas;
        float angle = HelmDialsUi.DepthLongHandAngle(reading);
        GaugeDial dial = new(draw, cell.Centre, scale);
        dial.Face(in paint);
        dial.Rail(in paint, 0f, MathF.Tau);
        for (int i = 0; i < _marks; i++)
        {
            dial.Mark(in paint, HelmDialsUi.DepthLongHandAngle(i * DepthDial.MetresPerTurn / _marks), major: i % 2 == 0);
        }
        dial.Word(in paint, _middle, 364f, state);
        Span<DialCounterPart> digits = stackalloc DialCounterPart[_drums];
        for (int i = 0; i < _drums; i++)
        {
            float place = HelmDialsUi.Odometer(reading, _drums - 1 - i);
            int digit = (int)place;
            float roll = place - digit;
            digits[i] = new DialCounterPart(DialPartKind.Drum, 9f, CounterWidgets.CounterKind.DialDrum, CounterWidgets.Move(digit, roll > 0f ? digit + 1 : digit, 10, roll));
        }
        dial.DrumCounter(in paint, new float2(0f, 24f), digits, default);
        dial.Hand(in paint, angle, DialHand.Lance);
        dial.Hub(in paint);
        DrawOverride(draw, dial, scale, unit, isOnButton);
        dial.Case(in paint);
        for (int i = 0; i < _ridges; i++)
        {
            dial.Tick(angle + (i * MathF.Tau / _ridges), 292f, 276f, 9f, i == 0 ? paint.Paint : isRimLit ? ImGuiHelper.LerpColor(paint.CaseDark, paint.CaseLight, 0.3f) : paint.CaseDark);
        }
        dial.Glass(in paint);
    }

    /// <summary>
    /// The override button switches the limit of the hull's rated depth off and on.
    /// </summary>
    /// <returns>Whether the pointer is on the button.</returns>
    private static bool TakeOverride(DepthHoldUnit unit, in HelmDialsUi.DialCellLayout cell)
    {
        float scale = cell.Diameter / _canvas;
        ImGui.SetCursorScreenPos(cell.Centre + ((_buttonAt - (_buttonSize * 0.5f)) * scale));
        if (ImGui.InvisibleButton("##depthHoldOverride"u8, _buttonSize * scale))
        {
            unit.OverrideRating(!unit.RatingOverridden);
            UiSounds.PlayWindowSound(open: true);
        }
        if (!ImGui.IsItemHovered())
        {
            return false;
        }
        TooltipWidgets.Tooltip((unit.RatingOverridden ? _overrideTip : _limitTip).DisplayString);
        return true;
    }

    /// <summary>
    /// The button reads the limit in force, or lights up red while it is overridden. It is dim while the vessel is
    /// docked.
    /// </summary>
    private static void DrawOverride(ImDrawListPtr draw, in GaugeDial dial, float scale, DepthHoldUnit unit, bool isOnButton)
    {
        DialPaint gauge = DialPaint.Current;
        float2 from = dial.Centre + ((_buttonAt - (_buttonSize * 0.5f)) * scale);
        float2 to = from + (_buttonSize * scale);
        float round = 14f * scale;
        bool isDocked = GameManager.IsDocked;
        uint fill = unit.RatingOverridden ? ImGuiHelper.LerpColor(gauge.Face, HudTokens.SemRed, isDocked ? 0.35f : 0.75f) : gauge.Face;
        uint ink = isDocked ? ImGuiHelper.LerpColor(gauge.Face, gauge.Paint, 0.45f) : unit.RatingOverridden ? 0xFFFFFFFF : gauge.Paint;
        draw.AddRectFilled(from, to, fill | 0xFF000000u, round);
        draw.AddRect(from, to, isOnButton ? ink : gauge.CaseLight, round, ImDrawFlags.None, 6f * scale);
        string text = unit.RatingOverridden ? _override.DisplayString : string.Format(_limit.DisplayString, unit.MaxDepth);
        dial.Word(_middle + _buttonAt.X, _middle + _buttonAt.Y, text, ink, 0u, 8.5f);
    }

    private static void DrawMarker(in GaugeDial depth, in DialPaint paint, float angle, uint ink)
    {
        depth.Wedge(angle, 218f, 250f, 4f, 48f, ImGuiHelper.WithAlpha(paint.Shadow | 0xFF000000u, 0.9f));
        depth.Wedge(angle, 224f, 248f, 4f, 36f, ink);
    }
}
