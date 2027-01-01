# Changelog

[简体中文](CHANGELOG.md) | [English](CHANGELOG.en.md) | [日本語](CHANGELOG.ja.md) | [한국어](CHANGELOG.ko.md) | [Русский](CHANGELOG.ru.md) | [Back to README](README.md)

> [!NOTE]
> **AI-Generated & AI-Translated Notice**
> * This project and its release notes were primarily authored with **AI assistance**. **All non-Chinese localizations and documentation—including this English changelog (`CHANGELOG.en.md`), as well as Japanese, Korean, and Russian UI strings, READMEs, and changelogs—were translated with AI assistance** and may contain minor wording inaccuracies.
> * **Hardware Verification Scope**: Tested on physical hardware **only on `COLORFUL P16 23`**. Other COLORFUL and Clevo DCHU laptops have not been individually tested by the author; please verify on your own hardware at your own risk.

---

## v1.3.1 (2027-01-01)

### ⌨️ Touchpad / Camera Hotkeys & Bundled Legacy `FnKey`
* **Added Touchpad & Camera Hotkeys**: Default **`Fn + F1`** to toggle Touchpad and **`Fn + F10`** to toggle Camera (with OSD popups and custom keybind support).
* **Bundled Legacy `FnKey` (`v6.25.2.0`) in Installer**: Automatically detects `CLEVOCO.FnhotkeysandOSD` and installs the bundled legacy `FnKey` package on demand without installing the Control Center GUI, enabling `Fn + Esc` / `Fn + F1` / `Fn + F10` out of the box.
  * **⚠️ Note: Do NOT update `FnKey` (`CLEVOCO.FnhotkeysandOSD`) via Microsoft Store** (newer versions such as `7.103.2.0` bundle the `CC40.exe` Control Center GUI and tray icon back in; disabling Store auto-updates is recommended).

---

## v1.3.0 (2026-12-27)

### 🔧 Fixed `Fn + Esc` Hotkey Wakeup & Added Update Checker
* **Preserve `FnKey` (`CLEVOCO.FnhotkeysandOSD`)**: Removed `FnhotkeysandOSD` from the installer's "Uninstall official Control Center GUI" cleanup list so `OutLog` continues receiving `Fn + Esc` (`Arg001^149`) hardware events reliably.
* **Added Software Update Checker**:
  * Checks GitHub Releases once on startup (shows the update dialog with release notes only when a newer version is found; silent otherwise).
  * Added **Check Updates** button and **Check for updates on startup** toggle in Settings, supporting one-click download and silent installer launch.

---

## v1.2.1 (2026-12-19)

### ⚡ CPU Core Voltage Monitoring & Control Center GUI Cleanup
* **Added Live CPU Core Voltage Readout**: Added a Core Voltage row to the Dashboard CPU telemetry panel (reads Intel `MSR 0x198` `IA32_PERF_STATUS` via `PawnIO` with a `LibreHardwareMonitor` voltage sensor fallback).
* **Control Center GUI Removal Option in Installer**:
  * Added **DCHU service/driver status detection** to the setup wizard, plus an option to cleanly uninstall the official Control Center UWP GUI packages while **preserving `CCDCHUService` / `DCHUService` and `InsydeDCHU.dll` drivers**. This prevents users from accidentally removing DCHU dependencies when uninstalling Control Center manually (which would break fan RPM readings, GPU MUX switching, and battery charge mode).
* **Added "Reset to Default" for vBIOS Power / Clock Lock**: Added a **Reset to Default** button in the Power & Frequency GPU vBIOS card to unlock GPU clocks and restore the default NVML power limit and slider defaults in one click.

---

## v1.2.0 (2026-12-16)

### 📦 New Graphical Installer & Hotkey Wakeup Fix
* **Upgraded from Portable Zip to One-Click Installer**: Replaced manual archive extraction with a lightweight ~`6.9 MB` setup wizard featuring Start Menu / optional desktop shortcuts and one-click `--tray` startup setup.
* **Runtime Detection & On-Demand Install**: Automatically detects installed **`.NET 10.0 Desktop Runtime (x64)`** and **`PawnIO` driver** versions (with live re-check), downloading and silently installing only selected missing runtimes.
* **Fixed Unresponsive Hotkey Activation & Stability Bugs**:
  * Upgraded `Fn + Esc` listening to recover automatically after sleep/resume and session unlock, and hardened foreground window activation so hotkeys reliably summon ColorfulToolkit to the front.
  * Fixed a cross-thread `DashboardPage` exception and a tray-hide race condition.
* **Hardware Compatibility Prompt**: Warns on non-COLORFUL / non-Clevo PCs without `InsydeDCHU`, with options to continue, remember preference, or exit.

---

## v1.1.3 (2026-12-08)

### 🚀 CPU Max Frequency Cap & UI Improvements
* **Fixed Windows `PROCFREQMAX` GUIDs**: Fixed typoed GUIDs in `WindowsPowerBridge` so frequency caps properly apply across `PROCFREQMAX` (P-Core/Global), `PROCFREQMAX1` (E-Core), and `PROCFREQMAX2` (AC/DC) with immediate scheme reactivation, active-plan verification, and safe fallback on non-hybrid CPUs.
* **Power & Clocks UX Upgrade**:
  * Expanded `Max Frequency Cap` to **`Unlimited` + `0.8 ~ 6.0 GHz`**, unified slider, header telemetry, OSD, and Dashboard tooltip displays in **`GHz`**, and widened label columns to prevent text clipping.
  * Added quick presets (`2.3 / 3.0 / 3.5 / 4.0 GHz` / `Off`) and a standalone **Apply Freq** button.
* **Automation, CLI & Version**: Added **Max CPU Freq (MHz)** to AC/DC profiles and process rules (with restore on exit), added CLI `--cpu-freq <MHz>`, and bumped version to `v1.1.3`.

---

## v1.1.2 (2026-12-07)

### ⚡ Background CPU & Memory Optimization
* **Tray Suspension & Windows Efficiency Mode (`EcoQoS`)**:
  * When launched silently with `--tray`, minimized to tray, or closed to tray (`App` / `MainWindow` / `ToolkitRuntime`), automatically enables `IsBackgroundSuspended` and switches the process into Windows Efficiency Mode via `SetProcessInformation(ProcessPowerThrottlingClass)`. Releases `LibreHardwareMonitor` and `NVML` handles and performs a two-pass Working Set trim after in-flight polling settles.
  * Automatically exits Efficiency Mode and resumes monitoring when the main window is restored from the tray or via `Fn + Esc`.
* **Eliminated Orphaned Page Timers & Window/Event Leaks**:
  * Added `PagePollingGuard` to coordinate `DispatcherTimer` lifecycles across `DashboardPage`, `FanControlPage`, and `PowerControlPage`, fixing race conditions where navigating away or hiding the window mid-poll left timers ticking in the background.
  * Detached page subscriptions to static events (`StateChanged`, `HotkeysChanged`, `LanguageChanged`, `HostDeactivating`) and cleared `RootNav` navigation caches on window hide/close so closed `MainWindow` instances are promptly reclaimed by the garbage collector.
* **Event-Driven Lock-Key Hook Replacing 160 ms Polling**:
  * Removed the `160 ms` `GetKeyState` polling timer in `HotkeyService`; replaced it with an on-demand `WH_KEYBOARD_LL` low-level keyboard hook that is installed only when both OSD and Caps/Num Lock OSD notifications are enabled, reacting strictly to `Caps Lock` / `Num Lock` key events with zero periodic wakeups.
* **Zero-Allocation Process Snapshots & On-Demand Rule Monitoring**:
  * `AutomationService` now stops its background scan timer completely when no process automation rules are enabled. When rules are active (`4 s` interval), replaced `Process.GetProcesses()` with native Win32 `CreateToolhelp32Snapshot` / `Process32FirstW` / `Process32NextW`, eliminating periodic managed `Process` object and handle allocations and refreshing monitor state immediately when rules are saved or deleted.
* **Hardware Bridge WMI Disposal & Lightweight Reads**:
  * Added explicit `using` disposal for `ManagementObject` instances in `DgpuPowerManager` and added a 30-second throttle when repeated GPU discovery misses;
  * Switched high-frequency dashboard battery polling (`DisplayAndSystemBridge.ReadBattery(includeWmiDetails: false)`) to zero-allocation `GetSystemPowerStatus` (`WindowsPowerBridge.GetQuickBatteryStatus`), deferring WMI battery health queries to `KeyboardDevicePage`, and added a 10-second cache for display resolution enumeration;
  * Guarded `LibreMonitorService.Sample(allowOpen: false)` against reopening hardware handles while suspended.
* **Local Soak Test Results**: Across 3 open/close window cycles and an 8-second background idle observation, all closed `MainWindow` instances were collected by GC, background CPU usage measured ~`0.0312 s` over 8 s (`~0%` CPU), and private memory remained steady (`-88 KB / 8s`).

### 🌐 Korean & Russian Localization
* Added full **Korean (`한국어` / `ko-KR`)** and **Russian (`Русский` / `ru-RU`)** localization (**UI strings and documentation translated with AI assistance**):
  * Added `Strings.ko-KR.xaml` and `Strings.ru-RU.xaml` (225 XAML keys each) plus `LocalizationService` runtime dictionaries `KoStrings` and `RuStrings` (364 entries each), verified in strict parity with Chinese, English, and Japanese.
  * Added `ko-KR` / `ru-RU` OS locale detection for `Auto` mode and instant runtime switching in `Settings & OSD -> UI Language` (updating tray menus immediately).
  * Updated multilingual documentation and added [README.ko.md](README.ko.md), [README.ru.md](README.ru.md), and translated changelogs.

---

## v1.1.1 (2026-12-07)
* **Renamed to `ColorfulToolkit`**: Unified executable (`ColorfulToolkit.exe`), window title, tray tooltip, startup scheduled task, single-instance named pipe, and data folder (`%LOCALAPPDATA%\ColorfulToolkit`, with automatic migration from legacy `P16Toolkit` configs).
* **Fixed NVIDIA NVML Startup & Wake Crash**: Hardened native exception guards in `NvidiaNvmlBridge` and `DgpuPowerManager` when the dGPU sleeps in hybrid mode or a mobile VBIOS rejects calls such as `nvmlDeviceGetMaxClockInfo`.
* **Default `Fn + Esc` Quick Show Hotkey (Customizable)**: Listens to Clevo DCHU `OutLog` (`Arg001^149`) so pressing hardware **`Fn + Esc`** quickly brings up the window by default, customizable or clearable in Settings.
* **Settings UI Fixes & About Card**: Fixed right-edge clipping on long hotkey labels, wired `PreviewKeyDown` recording, and added a Version & GitHub info card.

---

## v1.1.0 (2026-12-06)
* Added global hotkey recording (`Ctrl+Alt+F1~F5` presets & conflict checks), dynamic resolution enumeration with synced refresh rates, 14 per-control OSD filters, configurable dashboard polling interval (`500 ms` ~ `5000 ms`), and runtime Chinese/English/Japanese switching (English & Japanese UI/docs AI-translated).

---

## v1.0.0 (2026-12-06)
* Initial release: Clevo DCHU performance modes, dual-fan 3-point curves, battery charge thresholds, keyboard backlight, zero-wake dGPU sleep management, NVAPI DRS FPS limit, PawnIO Intel `MSR 0x610` power caps, Windows `powrprof` tuning, automation rules, and CLI support.
