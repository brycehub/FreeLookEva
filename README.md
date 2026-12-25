# FreeBuildEVA

Go outside in Kerbal Space Program without letting go of [FreeIva](https://github.com/FirstPersonKSP/FreeIva)'s controls.

- **Straight through the hatch.** Get up, open the hatch with F, and you're outside in first person, still looking the same way. F on the hatch brings you back in, standing behind it.
- **The same keys.** Mouse, WASD, Shift and Ctrl, Q and E work outside like they do inside: walking, hopping on the Mun, ladders and flying.
- **SAS and RCS for a kerbal.** With SAS on, the jetpack stops you from spinning and keeps you facing where you look. Moving is up to you: let go of the keys and you coast.

It's KSP's own EVA underneath, so the jetpack has its normal strength and uses its normal fuel.

## Dependencies

| Mod | Tested with | |
|---|---|---|
| **FreeIva** | 0.2.20.2 | [Download](https://github.com/FirstPersonKSP/FreeIva/releases) |
| **Harmony 2** | 2.2.1.0 | [Download](https://github.com/KSPModdingLibs/HarmonyKSP/releases) |

ThroughTheEyes does first person EVA too. With both installed, FreeBuildEVA stays off.

## Install

You need KSP 1.12 and the dependencies above. Put the `FreeBuildEVA` folder into your game's `GameData`.

## Controls

The keys are FreeIva's. If you changed them in `FreeIva/settings.cfg`, they're changed out here too.

| | |
|---|---|
| Right-click | look around with the mouse, on or off. On a part: its menu |
| W A S D | walk, fly, climb |
| Shift, Ctrl | up and down when flying and on ladders. On the ground Shift runs, or lifts off with the jetpack out |
| Q, E | roll, in space |
| Space | jump, or let go of a ladder |
| F | hatch, ladder |
| Y | sit down in an outside seat |
| R | jetpack (RCS) |
| T | SAS |
| C | outside view and back |
| Mouse wheel | zoom |

SAS needs the jetpack out, and costs a little of its fuel. With SAS off you keep spinning until you do something about it. In the outside view everything is KSP's own.

Works with blackrack's volumetric clouds and Scatterer.

`Settings.cfg` has a few options, like starting every EVA in first person, or hiding the crosshair.

## License

GPL v2, like FreeIva.
