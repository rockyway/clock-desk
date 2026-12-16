# ZoneFloat artwork

The logo is a clock showing 9:00, split into day (amber) and night (indigo), because the app shows both at once. The indigo ring runs all the way round so the outline stays visible on a light taskbar. At 9:00 both hands are exactly vertical or horizontal, which keeps them sharp at 16 px.

`python tools/build_icon.py` (needs Pillow) writes `src/ZoneFloat/Assets/zonefloat.ico`, `logo.svg` and `logo.png`. Each icon size has its own measurements in `SPECS`. Edit those rather than the output files.

| Logo colour | Hex |
|---|---|
| Night | `#4659C2` |
| Day | `#FFB73D` |
| Minute hand | `#232B5C` |
| Hour hand | `#FFFFFF` |

## Widget colours

These are in `src/ZoneFloat/UI/Theme.cs`. The ratio is the contrast against Back; keep Text, Muted and Accent at 4.5:1 or more.

| | Dark | Ratio | Light | Ratio |
|---|---|---|---|---|
| Back | `#171A24` | | `#F8F9FC` | |
| Line | `#333A4F` | | `#CFD5E3` | |
| Text | `#F1F3F9` | 15.7 | `#1A1F33` | 15.5 |
| Muted | `#A0A9BF` | 7.4 | `#59627A` | 5.8 |
| Accent | `#FFB73D` | 10.0 | `#8F4E00` | 6.1 |

## Clock face

Day (06:00 to 18:00) is a pale face with a sun; night is an indigo face with a moon, so the difference does not depend on colour alone. The faces look the same in both themes. Minute marks appear once the face is at least 128 px across. Colours are flat, with no shadows, blur or animation, to keep repaints small over Remote Desktop.
