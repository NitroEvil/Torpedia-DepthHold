# Torpedia Depth Hold

Autopilot mod for Torpedia. A device that works the ballast tanks to keep the vessel at a depth you set, so
cycling the airlock no longer leaves it sinking or rising.

## Depth Hold Unit

- Takes one tile and costs 3 steel, 2 electronics and 2 wire. One per vessel, connected to power by cable.
- Draws 5 power while on depth and 20 while it is moving water.
- Works with or without someone at the helm, on every ballast tank that is on and powered.
- An airlock can flood faster than the pumps can answer, so expect a dip and a return, not a frozen vessel. More or
  better ballast tanks shorten it.
- Any ballast, crash dive, emergency blow or dive order from the helm puts it on standby. Set the dial to
  resume.
- Switched off or without power it leaves the tanks as they are.
- It does not work the tanks while the vessel is docked at a port. The dial reads **Docked** there and cannot be set,
  nor the override changed, and the unit takes up its set depth again on leaving.

## The dial

The Ballast Tanks window gains a **Depth Hold** dial while a unit is fitted, and its depth gauge gains a marker at the
set depth while the unit holds.

- **Drag the rim** clockwise to go deeper or anticlockwise to go shallower, 100 m a turn. It sets when you let go, and
  needs no mouse wheel.
- **Click**, then scroll 1 m a notch, or 10 m with Shift, and click again to set.
- **Double-click** to hold the current depth. On standby the dial follows the vessel's depth, so it sets where you are.
- **Right-click** to cancel. A dial left alone for 5 seconds cancels too. A right-click on a dial that holds puts the
  unit on standby.

The dial is amber while turning, lit while holding, and dim on standby, while docked or without power. It stops at the
depth the hull is rated for, set by its weakest piece.

The button in the top of the dial shows that limit, such as **Max 60**. Click it for a red **Override**, which lets the
dial go deeper. The hull can leak past its rating. Click it again to bring the limit back, and a deeper setting with it.

## Requirements

This is a code mod, so it needs the [TorpediaML](https://github.com/TorpediaML/TorpediaML) mod loader. Install
TorpediaML 0.6.0 or later first and start the game with `TorpediaML.exe`. Started through `Torpedia.exe`
alone, the game cannot load this mod.

## Install

1. Download `depthhold-<version>.zip` from the
   [releases page](https://github.com/NitroEvil/Torpedia-DepthHold/releases).
2. Extract the `DepthHold` folder into `Documents\My Games\Torpedia\Mods`, not the game folder. Create the `Mods`
   folder if it is not there. The result must be `Documents\My Games\Torpedia\Mods\DepthHold\mod.toml`.
3. Start the game with `TorpediaML.exe` and enable Torpedia Depth Hold in the mod list.

## Licence

[MIT](LICENSE)
