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

## Settings window

The tabs sit in the title bar, as in Chrome, and the active tab is the same colour as the page below it. A choice of up to three options is a segmented control and longer lists are dropdowns. The code is in `TitleBarTabs.cs` and `Segments.cs`.

| | Dark | Light |
|---|---|---|
| Title bar strip | `#2A3044` | `#DDE3F0` |
| Hover | `#3A425B` | `#CBD4E7` |
| Selected, with white text | `#5468D4` | `#4659C2` |
| Selected and hovered | `#4C5FC9` | `#3D4FB3` |

Selected is also the accent of the standard controls, so sliders and checkboxes match. The keyboard focus ring uses Accent.

## Clock colours

A clock can have its own colour, from `ClockColor` in `Theme.cs`. Settings store the name, so names must not change. Each shade has a contrast of at least 4.5:1 against Back in its theme.

| Name | Dark theme | Ratio | Light theme | Ratio |
|---|---|---|---|---|
| Red | `#FF6B6B` | 6.3 | `#C41E24` | 5.6 |
| Orange | `#FF9A4D` | 8.3 | `#A84600` | 5.6 |
| Yellow | `#F5DC4E` | 12.6 | `#756200` | 5.7 |
| Green | `#7BD66A` | 9.7 | `#2A7A1C` | 5.1 |
| Teal | `#3CD3C4` | 9.4 | `#00736C` | 5.4 |
| Blue | `#6CB0FF` | 7.7 | `#1B5FC4` | 5.7 |
| Purple | `#BA9CFF` | 7.7 | `#6F3CC8` | 6.3 |
| Pink | `#FF8ACB` | 8.1 | `#B8207C` | 5.6 |

On an analog face the colour is used for the second hand only, so each face keeps its own rim. When only the face and city are shown, the city name takes the colour too. The second hand takes the light-theme shade on a day face and the dark-theme shade on a night face, whatever the widget's theme, so it always shows up.

## Clock faces

| Style | Look |
|---|---|
| Classic | Bar marks, double at 12 |
| Minimal | One mark at 12, slim hands |
| Numerals | 1 to 12 in the app's own font |
| Roman | Roman numerals on parchment or plum, leaf-shaped hands |
| Railway | Heavy blocks and square-ended hands |
| Vintage | Yellowed or sun-browned dial with round numbers at the quarters, water marks and age spots |
| Antique | Cracked enamel in a brass case, with Roman numerals, a minute track and ringed hands |
| Scratched | Brushed steel with scuffs, gouges and flaking markers |
| Patina | Copper or dark bronze with studs, and green oxidation around the edge |

In every style, day (06:00 to 18:00) is a pale face with a sun and night is a dark face with a moon, so the difference does not depend on colour alone. The sun or moon sits above 6 o'clock and slides aside, just far enough, when the hour or minute hand would cover it. Faces look the same in both themes. Classic, Numerals, Antique and Scratched add minute marks once the face is at least 128 px across. Colours are flat, with no shadows, blur or animation, to keep repaints small over Remote Desktop. The shapes for a style are built the first time a clock uses it and then shared.

The wear on the last four styles is drawn as shapes, not images, so it is sharp at any size. It is random but uses fixed seeds, so it never changes between repaints. Each colour of wear is one shape and one draw call. Wear always goes beneath the hands, and cracks and scratches stay thin and away from the centre so that none can be mistaken for a hand.
