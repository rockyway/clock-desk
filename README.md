<p align="center">
  <img src="docs/design/logo.png" width="112" alt="ZoneFloat logo: a clock split into day and night">
</p>

<h1 align="center">ZoneFloat</h1>

<p align="center">
  Your team's local times in a small widget that floats on your Windows desktop.
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/screenshots/digital-light.png">
    <img src="docs/assets/screenshots/digital-dark.png" width="748" alt="Digital clocks for Saigon, Singapore, London, New York and San Francisco, each in its own color">
  </picture>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/screenshots/analog-aged-light.png">
    <img src="docs/assets/screenshots/analog-aged-dark.png" width="675" alt="Analog clocks with aged dials: Vintage, Antique, Scratched and Patina">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/rockyway/zonefloat/releases/latest/download/PMTLabs.ZoneFloat-win.msi"><b>Download for Windows</b></a>
  · 21 MB · keeps itself up to date
</p>

Is it too late to call London? Is it already tomorrow in Singapore? ZoneFloat keeps the answer on screen, above
your other windows, so you don't have to open a browser tab or count hours on your fingers.

## Add a city by typing its name

<img align="right" src="docs/assets/screenshots/add-clock-dark.png" width="330" alt="Typing san lists Santiago, San Antonio, San Diego and other cities with their current times">

Type a few letters and press Enter. You never need to know a UTC offset or a time zone name, and daylight saving
time is handled for you.

ZoneFloat knows almost 65,000 cities. It also understands countries ("japan"), older names ("saigon") and a city
with its region ("london canada"). The list is built in, so search works offline.

<br clear="right">

## See who is awake

A sun or moon on every clock tells you whether it's day or night there. Right-click the city you're in and choose
**I am here**. From then on the other clocks say "Yesterday" or "Tomorrow" compared with you, even when you work on a
remote PC that is set to another time zone.

## Make each clock easy to recognize

<p>
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/screenshots/analog-modern-light.png">
    <img src="docs/assets/screenshots/analog-modern-dark.png" width="707" alt="Analog clocks with Classic, Roman, Numerals, Minimal and Railway faces">
  </picture>
</p>

Switch between digital and analog with one click. Every city can have its own color and its own analog face, and
there are nine to choose from: Classic, Minimal, Numerals, Roman, Railway, Vintage, Antique, Scratched and Patina.
Each face is pale in the light theme and dark in the dark theme.

<p>
  <img src="docs/assets/screenshots/menu-faces-dark.png" height="400" alt="Menu showing all nine clock faces by day and by night">
  &nbsp;
  <img src="docs/assets/screenshots/digital-vertical-dark.png" height="400" alt="Five digital clocks stacked vertically">
  &nbsp;
  <img src="docs/assets/screenshots/settings-appearance-dark.png" height="400" alt="Appearance settings: style, layout, theme, font, size and opacity">
</p>

You can also line the clocks up in a row or a column, use a light or dark theme, change the font and size. If the clocks
don't fit across your screen, they wrap onto another row.

## Hear the hour

Turn on **Chime every hour** in Settings, under Behavior, or from the tray icon. ZoneFloat then plays the Westminster
melody and strikes the hour, like an old wall clock: three ping-pongs at three o'clock. It follows the city marked
**I am here**. Turn on **Also chime every quarter hour** for the shorter Westminster tune at a quarter past, half past
and a quarter to. It stays quiet from 22:00 to 07:00, unless you choose other hours.

In a meeting? While it plays, press **Ctrl+Alt+S** in any app, or the mute button on the widget. The next hour chimes as
usual.

## Keep it out of the way

<p>
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/screenshots/analog-simple-light.png">
    <img src="docs/assets/screenshots/analog-simple-dark.png" width="737" alt="Five analog clocks with only the city and its UTC offset below, such as Saigon (UTC+7)">
  </picture>
</p>

Show only the face and the city, with the UTC offset beside it if you like. Fade the background until the clocks sit
straight on your desktop, or make the whole widget see-through so you can read what's behind it. It turns solid again
when no window is behind it.

## Small and private

ZoneFloat is a native app. With a handful of clocks it shows about 5 to 10 MB in Task Manager and uses less than 1%
of one CPU core. It has no account, ads or tracking. Your settings stay in a file on your PC.

It goes online for one thing: asking GitHub for a new version when it starts and once a day. You can turn that off in
Settings, under Behavior.

## Get started

1. [Download the installer](https://github.com/rockyway/zonefloat/releases/latest/download/PMTLabs.ZoneFloat-win.msi) and open it. It installs
   ZoneFloat just for you, so you don't need administrator rights.
2. Start ZoneFloat from the Start menu.
3. Move the mouse over the widget and press **+** to add your first city.

The app is signed by PMT Labs LLC. It is built for 64-bit Windows 10 (22H2) and Windows 11, and so far it has only been tested on
Windows 11.

## Tips

- Drag the widget anywhere. It remembers the spot, and goes back there when a disconnected monitor returns.
- Hold Ctrl and turn the mouse wheel to resize it.
- Right-click a clock to change its city, color or face, or to move or remove it. You can rename it in Settings.
- Right-click and choose **Background** to fade or remove the panel behind the clocks. The other looks are in Settings,
  under Appearance.
- Closing the widget keeps it in the system tray. Click the tray icon, or run the app again, to bring it back.
- Turn off **Show seconds** to use even less CPU. The clocks then redraw once a minute instead of every second.
- New versions download in the background and install the next time ZoneFloat starts. To get one right away, click the
  arrow that appears on the widget's title bar.
- To have it ready when you sign in, turn on **Start with Windows** in Settings, under Behavior.

| Shortcut | Action |
|---|---|
| Ctrl+N | Add a clock |
| Ctrl+D | Switch between digital and analog |
| Ctrl+T | Always on top |
| Ctrl+M | Compact mode |
| Ctrl+, | Settings |
| Ctrl+Alt+S | Stop the chime that is playing |
| Esc | Close a dialog |

Shortcuts work after you click the widget. Ctrl+Alt+S works in any app, but only while a chime plays.

### Working over Remote Desktop

A full-screen Remote Desktop session can cover the widget on your own PC. Use a windowed session, or install
ZoneFloat on the remote PC too.

## Build it yourself

ZoneFloat is written in C# with .NET 10 and [Avalonia](https://avaloniaui.net), and compiled with Native AOT. See the
[development guide](docs/guides/development.md).

## License and credits

ZoneFloat is open source under the [MIT License](LICENSE).

City data © [GeoNames](https://www.geonames.org), used under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Libraries and their licenses are listed in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
