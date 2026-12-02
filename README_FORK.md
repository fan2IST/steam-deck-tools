# Steam Deck Tools — bug-fix fork

> **This is not a redistribution or a rewrite.** It is `ayufan/steam-deck-tools`
> 0.7.4 with a handful of defects fixed. Upstream is unchanged apart from the
> patches listed below. If you are looking for the original project, the
> features, or support, go to
> [ayufan/steam-deck-tools](https://github.com/ayufan/steam-deck-tools).

A private fork created to track and fix concrete bugs found on a Steam Deck LCD
(Jupiter, BIOS `F7A0133`) running Windows 11 23H2. Each change below started as
an observed symptom, not as a feature request.

---

## Patches

### 1. Trigger axes saturate in X360 mode

**Symptom** — in X360 mode the analog triggers jumped: a few millimetres of
travel drove them to full, so they felt twitchy and unusable for racing or
precision aiming.

**Cause** — `X360Profile` assigned the raw Valve trigger axis straight onto
`Xbox360Slider`:

```csharp
context.X360[Xbox360Slider.LeftTrigger]  = context.Steam.LeftTrigger;
context.X360[Xbox360Slider.RightTrigger] = context.Steam.RightTrigger;
```

The trigger axis is a signed 16-bit value carrying a resting bias; the slider is
a byte. Assigning one to the other saturates the byte almost immediately. The
stick axes right above it were already normalised through
`GetValue(Settings.Default.JoystickDeadzone)` — the triggers simply were not.

**Fix** — added `SteamAxis.GetTriggerValue(deadzone)`, which subtracts a resting
deadzone and rescales the remaining travel onto `0..255`, and exposed the
deadzone as `Settings.Default.TriggerDeadzone` (default `2000`, adjustable in the
UI).

---

### 2. Keyboard/mouse events leak through while emulating a controller

**Symptom** — with the controller mapped to an Xbox 360 pad, button presses also
arrived as keyboard strokes. In-game text fields opened, and system shortcuts
fired, from the controller alone.

**Cause** — the Steam Deck controller firmware has its own input emulation
("Lizard mode"). It runs *inside the controller*, and while it is active the
device emits keyboard and mouse reports on its own HID interfaces — the ones
Windows binds to natively. Switching a profile to "emulate an Xbox pad" only
stops the software path; unless the firmware is told to stop, the same button
press reaches the game twice:

```
button -> firmware
        ├─ MI_00 (kbdhid)  -> real keyboard event -> OS / game
        └─ MI_02 (vendor)  -> SteamController -> ViGEm -> virtual X360
```

Upstream does disable it (`LizardButtons = false` in the emulating profiles),
but three things defeat that:

- `DesktopProfile` deliberately turns Lizard **on** when it cannot acquire a
  secure input context (`// Enable emergency Lizard`). Correct for the desktop,
  but the flag then stays on.
- `SteamController.BeforeUpdate()` resets `LizardButtons = true` every frame and
  relies on the selected profile to set it back, so whichever profile ran last
  wins.
- The disable report is only re-sent on change or every 250 ms — long enough for
  the first frames after a mode switch to leak a key press.

**Fix** — added `LizardGuard`, which records what the firmware was actually told,
and `SteamController.ForceLizardOff()`, which sends the disable reports
immediately when an emulating profile takes over instead of waiting for the next
refresh tick.

---

### 3. Fan control silently never worked (driver never loaded)

**Symptom** — `FanControl` reported no temperature and no RPM, with no error.

**Cause** — `FanControl.sys` and `PerformanceOverlay.sys` ship as **the same
file** (CrystalMark WinRing0, identical SHA-256). Both register the globally
unique device object `\Device\WinRing0_1_2_0`, so only the first one to load can
succeed; the second fails with `STATUS_OBJECT_NAME_COLLISION` (183).
`PerformanceOverlay` was registered as `start=auto` and won the race at boot
every time, so `R0FanControl` never loaded.

**Fix** — operational, not source: register `R0FanControl` as `start=auto` so it
claims the device name first, and disable the auto-updater so it does not
restore the old service layout.

---

### 4. UI: flat theme and Simplified Chinese

Cosmetic, but the reason this fork exists in daily use. Stock WinForms chrome
looks dated next to Steam, and the interface rendered Chinese as tofu boxes on a
machine without the legacy font fallback.

- `Themes` — Windows 11 neutral palette (light/dark), flat menu and toolstrip
  renderers, CJK-capable font stack (`Microsoft YaHei UI` first, probed for
  availability).
- `Localization` — in-memory key/translation table with English fallback, so a
  missing entry degrades to English rather than to an empty label. Culture comes
  from the OS UI language; `SDK_FORCE_LANG` overrides it.
- `PropertyLocalizer` — a type description provider that renames PropertyGrid
  captions and categories without annotating every model class, so upstream
  properties keep working and unknown names stay visible in English.
- `ValueLocalizer` — a converter wrapper so enum and boolean values render in
  Chinese too.

---

## Building

```powershell
dotnet build --configuration Release --output build-Release `
  "/property:Version=0.7.4-fork1" `
  "/property:ExtraDefineConstants=PRODUCTION_BUILD"
```

Requires the .NET 6 SDK. Without `-p:Version` the binaries report `1.0.0.0`
instead of the release version.

Deploy by copying `build-Release\*` over the install directory, then restart the
four processes in this order: `FanControl`, `PowerControl`, `SteamController`,
`PerformanceOverlay`.

---

## Known non-issues

Device Manager reports three devices in an error state on a Steam Deck:

```
ACPI\VLV0100    VLV0100  Problem 28 (driver not installed)
ACPI\PRP0001\0  PRP0001  Problem 28
ACPI\PRP0001\1  PRP0001  Problem 28
```

**These have no Windows driver, and Valve has never published one.** `VLV0100`
is the ACPI power/fan interface that only SteamOS drives (via
`jupiter-fan-control.py`); `PRP0001` is the generic ACPI container SteamOS uses
to attach I2C sensors. Nothing on Windows uses either. They do not affect games,
audio, Wi-Fi, Bluetooth or controls — `FanControl` reads the ACPI registers
directly through its own kernel driver instead.

This was verified rather than assumed: all 28 third-party INF packages were
scanned for `VLV0100`/`PRP0001`, Windows Update's driver catalogue was queried
after unblocking driver updates, and the public driver-mirror projects were
checked. None of them provide a driver for these IDs.

---

## Upstream and licence

All original code, documentation and design are by
[ayufan](https://github.com/ayufan) and the `steam-deck-tools` contributors.

Licensed **CC-BY-NC-SA 4.0**, same as upstream. This fork does not change the
licence and does not grant commercial rights.

Do not report issues caused by these patches upstream. If a problem also occurs
on an unmodified 0.7.4 build, it belongs upstream; if it only happens here, it is
mine.
