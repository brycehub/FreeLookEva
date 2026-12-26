# FreeLookEva

Go outside in Kerbal Space Program without letting go of [FreeIva](https://github.com/FirstPersonKSP/FreeIva)'s controls.

> **FreeLookEva doesn't work together with ThroughTheEyes.** Both put the camera in the kerbal's head on EVA, so you can only use one of them. Remove the `ThroughTheEyes` folder from `GameData` first. If it's still there, FreeLookEva stays off and tells you when the game starts.

- **Straight through the hatch.** Get up, open the hatch with F, and you're outside in first person. In space you keep looking the same way, and on a landed ship you face the ladder. F on the hatch brings you back in, standing behind it.
- **The same keys.** Mouse, WASD, Shift and Ctrl, Q and E work outside like they do inside: walking, hopping on the Mun, ladders and flying.
- **You're in the suit.** The helmet frames your view, and looking down you see your own hands, body and boots. Get knocked over and you tumble along.
- **SAS and RCS for a kerbal.** With SAS on, the jetpack stops you from spinning and keeps you facing where you look. Moving is up to you: let go of the keys and you coast.

![Floating above the clouds in first person](docs/orbit.jpg)

| | |
|---|---|
| ![Looking out through the helmet at the space center](docs/helmet.jpg) | ![Looking down at your own hands and boots on a ladder](docs/ladder.jpg) |

It goes well with [FreeBuildIVA](https://github.com/brycehub/FreeBuildIVA), which lets you build the inside of your ships. Neither needs the other.

## Dependencies

FreeLookEva doesn't work without these. They aren't in the download, so get them first:

| Mod | Tested with | |
|---|---|---|
| **FreeIva** | 0.2.20.2 | [Download](https://github.com/FirstPersonKSP/FreeIva/releases) |
| **Harmony 2** | 2.2.1.0 | [Download](https://github.com/KSPModdingLibs/HarmonyKSP/releases) |

With [CKAN](https://github.com/KSP-CKAN/CKAN), install FreeIva and Harmony 2.

## Doesn't work with

- **ThroughTheEyes**: it does first person EVA too.
- **FreeBuildEVA up to 0.2.2**: it's this same mod under its old name.

With either of them installed, FreeLookEva stays off.

## Install

You need KSP 1.12 and the dependencies above.

1. If you have ThroughTheEyes, remove its folder from `GameData`.
2. Download the zip from [Releases](../../releases).
3. Put the `FreeLookEva` folder from its `GameData` into your game's `GameData`.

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

Hit something too hard and the kerbal is knocked out, like always in KSP. Press any key for moving to come round.

Works with blackrack's volumetric clouds, Scatterer, Deferred and TUFX.

`Settings.cfg` has a few options, like starting every EVA in first person, or leaving out the helmet, the body or the tumbling.

Found something broken? [Open an issue](../../issues) with a picture and your `KSP.log`.

## Building it yourself

```bash
KSP="/path/to/Kerbal Space Program" ./build.sh
```

Needs Mono's C# compiler. The finished mod ends up in `build/GameData`.

## License

GPL v2, like FreeIva.
