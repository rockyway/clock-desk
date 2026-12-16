# New Chat

*Exported 12/15/2026 9:05 PM*

---

## Assistant — 12/15/2026 8:48 PM

# Product Requirements Document — ZoneFloat

## 1. Overview

**ZoneFloat** is a lightweight, floating Windows desktop widget that displays multiple international clocks simultaneously. It provides an always-visible view of configured time zones through a minimalist digital or traditional analog clock interface.

### Problem

Professionals working across multiple countries and remote desktop sessions frequently need to check local times in different locations. Switching between clock applications, browser tabs, and manual time conversions interrupts productivity.

### Target Users

- Software engineers and IT professionals managing remote computers.
- Professionals collaborating across international time zones.
- Remote workers and distributed teams.
- Users who frequently switch between Remote Desktop (RDP) sessions.

---

## 2. Functional Requirements

### 2.1 Core Features

| ID | Feature | Description | Priority |
|---|---|---|---|
| FR-01 | Multiple clocks | Display multiple configured time zones simultaneously. | Must |
| FR-02 | Floating widget | Allow the widget to float above other desktop applications. | Must |
| FR-03 | Always on top | Enable or disable always-on-top behavior. | Must |
| FR-04 | City search | Search for a city and automatically resolve its time zone. | Must |
| FR-05 | Digital clock | Display time using a clear, monospaced font. | Must |
| FR-06 | Analog clock | Display traditional clock faces with hour, minute, and second hands. | Must |
| FR-07 | Display switching | Switch between digital and analog modes without restarting. | Must |
| FR-08 | Settings persistence | Automatically save and restore all user preferences. | Must |
| FR-09 | Clock management | Add, remove, rename, and reorder clocks. | Must |
| FR-10 | Daylight saving | Automatically adjust for daylight saving time (DST). | Must |
| FR-11 | System tray | Minimize to the Windows notification area. | Must |
| FR-12 | Date difference | Indicate yesterday, today, or tomorrow relative to the computer's local date. | Must |
| FR-13 | Theme | Support light, dark, and system themes. | Should |
| FR-14 | Start with Windows | Optionally launch automatically when signing in. | Should |
| FR-15 | Transparency | Allow adjustable widget opacity. | Should |
| FR-16 | Layout | Support horizontal and vertical clock arrangements. | Should |
| FR-17 | Multi-monitor | Remember widget position across multiple displays. | Should |

### 2.2 Digital Clock Interface

The default interface should be compact, borderless, and visually unobtrusive.

```text
┌──────────────────────────────────────────────────┐
│  ● ZoneFloat                         ＋  ⚙  ─  × │
├──────────────────────────────────────────────────┤
│                                                  │
│  Singapore        London           New York      │
│  22:35:08         15:35:08         10:35:08      │
│  UTC+08:00        UTC+01:00        UTC-04:00     │
│  Wed, 15 Jul      Wed, 15 Jul      Wed, 15 Jul   │
│                                                  │
└──────────────────────────────────────────────────┘
```

**Display options:**

- Monospaced font, preferably Cascadia Mono or Consolas.
- 12-hour or 24-hour format.
- Optional seconds.
- Optional date.
- Optional UTC offset.
- Adjustable font size.
- Custom clock labels.
- Compact mode with minimal decorations.
- Visual indication of previous or next calendar day.

### 2.3 Analog Clock Interface

```text
┌──────────────────────────────────────────────────┐
│  ● ZoneFloat                         ＋  ⚙  ─  × │
├──────────────────────────────────────────────────┤
│                                                  │
│      ◷                ◷                ◷         │
│                                                  │
│   Singapore         London          New York     │
│   10:35 PM          03:35 PM        10:35 AM     │
│                                                  │
└──────────────────────────────────────────────────┘
```

- Traditional circular clock faces.
- Clearly distinguishable hour and minute hands.
- Optional second hand.
- City label beneath each clock.
- AM/PM indicator to distinguish day and night.
- Optional digital time beneath the clock.
- One-click switching between analog and digital modes.

### 2.4 Add Time Zone

Users should not need to understand technical time zone identifiers or UTC offsets.

```text
┌────────────────────────────────────────────┐
│  Add Clock                              ×  │
├────────────────────────────────────────────┤
│  🔍  lon                                   │
├────────────────────────────────────────────┤
│  London, United Kingdom          15:35     │
│  London, Ontario, Canada         10:35     │
│  London, Kentucky, USA           10:35     │
│  Long Beach, California, USA     07:35     │
├────────────────────────────────────────────┤
│  Display name: London                      │
│                                            │
│                        Cancel   Add Clock  │
└────────────────────────────────────────────┘
```

Search requirements:

- Search by city, country, region, or time zone identifier.
- Display results as the user types.
- Support partial and case-insensitive matching.
- Display country and region to distinguish duplicate city names.
- Show current local time in search results.
- Support keyboard navigation and selection.
- Operate offline without external API calls.
- Allow multiple cities sharing the same time zone.

### 2.5 Input, Processing and Output

| Category | Requirements |
|---|---|
| **Input** | City search queries, selected time zones, custom labels, display preferences and widget position. |
| **Processing** | Resolve cities to time zones, convert current UTC time, calculate DST and date differences, and refresh clock displays. |
| **Output** | A continuously updated floating widget displaying accurate local times for configured locations. |
| **Storage** | Local JSON settings file containing clock configurations and application preferences. |

### 2.6 User Stories

1. As a remote engineer, I want to see multiple international clocks simultaneously so that I can coordinate activities across countries.
2. As a user, I want to search by city name so that I do not need to know time zone identifiers.
3. As an RDP user, I want the widget to stay above other windows so that I can check international times without switching applications.
4. As a user, I want to switch between digital and analog clocks so that I can choose my preferred display.
5. As a frequent user, I want my settings restored automatically so that I do not need to reconfigure the widget after restarting.

---

## 3. Technical Approach

### 3.1 Recommended Technology Stack

| Component | Technology |
|---|---|
| Language | C# |
| Runtime | .NET 10 |
| UI framework | Avalonia UI, .NET 10 and Native AOT-compatible release |
| Compilation | Native AOT |
| Platforms | Windows 11 and Windows 10 22H2 |
| Architecture | Windows x64, optional ARM64 |
| Time zone conversion | .NET `TimeZoneInfo` |
| City database | Embedded GeoNames city dataset with time zone mappings |
| Settings | JSON using System.Text.Json |
| Clock rendering | Avalonia vector graphics |
| Distribution | Self-contained portable application |
| Network dependency | None |

### 3.2 Technology Requirements

- Publish using **.NET 10 Native AOT**.
- No separately installed .NET runtime required.
- Use Native AOT-compatible dependencies.
- Support application trimming.
- Avoid dependencies requiring runtime code generation.
- Resolve Native AOT and trimming compatibility warnings before release.
- Use Windows time zone rules for accurate DST calculations.
- Include an offline city database with at least 30,000 searchable cities.
- Include required third-party data and library license notices.

### 3.3 Application Components

| Component | Responsibility |
|---|---|
| Clock Widget | Display clocks and handle widget interactions. |
| Time Zone Service | Calculate local times, offsets, DST and date differences. |
| City Search | Search embedded city and time zone data. |
| Settings Manager | Save, restore and validate user preferences. |
| Windows Integration | Manage system tray, startup, positioning and always-on-top behavior. |
| Clock Renderer | Render digital and analog clock displays. |

### 3.4 Settings Persistence

Settings location:

```text
%LOCALAPPDATA%\ZoneFloat\settings.json
```

Persist the following:

- Configured cities and time zone identifiers.
- Custom clock labels.
- Clock ordering.
- Digital or analog display mode.
- Window position and dimensions.
- Always-on-top preference.
- Theme and opacity.
- Font family and size.
- Time and date formats.
- Seconds visibility.
- Layout orientation.
- Startup preferences.

Settings must be saved automatically when changed.

---

## 4. Usage Flow

### 4.1 First Launch

1. User downloads and launches `ZoneFloat.exe`.
2. The widget opens with the computer's local time zone.
3. User clicks **+ Add Clock**.
4. User searches for a city, such as `Singapore`.
5. User selects the appropriate search result.
6. The clock appears immediately.
7. User repeats the process for additional cities.
8. Settings are automatically saved.

### 4.2 Daily Usage

1. Launch ZoneFloat manually or through Windows startup.
2. Previously configured clocks and widget position are restored.
3. Drag the widget to the preferred desktop position.
4. Enable always-on-top if required.
5. Switch between digital and analog display modes.
6. Minimize to the system tray when not needed.

### 4.3 Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl + N` | Add clock |
| `Ctrl + ,` | Open settings |
| `Ctrl + T` | Toggle always on top |
| `Ctrl + D` | Switch digital/analog mode |
| `Ctrl + M` | Toggle compact mode |
| `Esc` | Close active dialog |

Shortcuts apply when the application has focus.

### 4.4 Default Configuration

| Setting | Default |
|---|---|
| Display mode | Digital |
| Font | Cascadia Mono, fallback Consolas |
| Time format | 24-hour |
| Show seconds | Yes |
| Show date | Yes |
| Show UTC offset | Yes |
| Theme | Dark |
| Always on top | Enabled |
| Opacity | 100% |
| Layout | Horizontal |
| Start with Windows | Disabled |
| Close behavior | Minimize to system tray |

---

## 5. Requirements & Constraints

### 5.1 Performance Targets

| Metric | Target |
|---|---|
| Cold startup | Under 2 seconds |
| Idle CPU usage | Below 1% with 10 digital clocks |
| Memory usage | Below 100 MB with 10 clocks |
| City search response | Under 100 ms |
| Clock accuracy | Within 1 second of system time |
| Supported clocks | At least 24 simultaneously |
| Distribution size | Target below 60 MB compressed |
| Settings load time | Under 100 ms |

Performance targets apply to a typical modern Windows computer with an SSD and at least 8 GB of RAM.

### 5.2 Remote Desktop Compatibility

- Support operation inside Windows Remote Desktop sessions.
- Support operation on the local desktop alongside windowed RDP clients.
- Remain functional when hardware graphics acceleration is unavailable.
- Support DPI scaling from 100% to 250%.
- Recalculate widget positioning after resolution changes and RDP reconnection.
- Refresh clocks immediately after sleep, hibernation, or session reconnection.
- Avoid continuous animations that increase remote desktop bandwidth.

Always-on-top behavior applies within the current Windows desktop session. Visibility above exclusive full-screen applications, secure desktops or separate remote sessions is not guaranteed.

### 5.3 Error Handling

| Scenario | Expected Behavior |
|---|---|
| Corrupted settings file | Preserve a backup and restore default settings. |
| Invalid time zone | Mark the affected clock and allow the user to replace it. |
| City not found | Display a helpful message and offer time zone search. |
| Monitor disconnected | Move the widget to a visible position on an available monitor. |
| Unsupported font | Fall back to an available monospaced font. |
| System time changed | Refresh all clocks automatically. |
| Settings cannot be saved | Notify the user without interrupting clock operation. |
| Application already running | Bring the existing widget into view. |
| No internet connection | Continue operating normally. |

### 5.4 Privacy and Security

- No user account required.
- No administrator privileges required.
- No telemetry or analytics.
- No external API dependency.
- No collection of personal or location information.
- All settings stored locally.

### 5.5 Out of Scope — Initial Release

- Meeting scheduling.
- Calendar integration.
- Alarms and reminders.
- Weather information.
- Cloud synchronization.
- Mobile applications.
- Automatic geographic location detection.

---

## 6. Success Criteria

| ID | Acceptance Criteria |
|---|---|
| SC-01 | A user can add a clock by searching for a city in fewer than 10 seconds without knowing its UTC offset or time zone identifier. |
| SC-02 | The application displays at least 24 simultaneous clocks accurately, correctly handles DST transitions and fractional UTC offsets, and switches between digital and analog modes without restarting. |
| SC-03 | The application launches as a self-contained .NET 10 Native AOT Windows application, restores all saved settings after restart, and meets the defined startup and idle resource targets. |

### Release Deliverables

- `ZoneFloat.exe` — Windows x64 Native AOT executable.
- `ZoneFloat-win-x64.zip` — Portable distribution including any required native dependencies.
- Complete .NET 10 source code.
- Embedded offline city database.
- Application and system tray icons.
- Native AOT build and publishing instructions.
- README with installation and usage instructions.
- Third-party license notices.
