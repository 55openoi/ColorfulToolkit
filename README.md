# ColorfulToolkit

[English](README.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [Changelog](CHANGELOG.en.md)

> [!NOTE]
> **AI-Generated & Compatibility Notice**
> * This repository (including architecture, hardware bridge wrappers, troubleshooting fixes, and UI) was primarily **generated and written with AI assistance**. All non-Chinese localizations (**English / 日本語 / 한국어 / Русский**) and documentation translations were **generated with AI assistance**.
> * **Hardware Verification Scope**: This tool has **only been physically tested and verified on the `COLORFUL P16 23` laptop**. Other COLORFUL series and Clevo DCHU platforms have not been individually tested on real hardware—please test at your own discretion and review the disclaimer below carefully before use.

A lightweight, native-DPI, open-source laptop control utility inspired by [Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit), built for **COLORFUL gaming/creator laptops and Clevo DCHU platforms** as a clean replacement for OEM Control Center and `Fn hotkeys and OSD`.

![ColorfulToolkit Dashboard — Live Telemetry, Power, Graphics & Display](docs/dashboard-preview.jpg)

## 📑 Table of Contents
* [✨ Key Features](#-key-features)
* [📖 Page Guide & Important Notes](#-page-guide--important-notes)
* [📥 Installation & Build](#-installation--build)
* [📂 Project Structure](#-project-structure)
* [📄 License & Credits](#-license--credits)
* [⚠️ Disclaimer](#-disclaimer)

---

## ✨ Key Features

* **One-Click Installer & Smart Runtime/Driver Check (v1.2.0+)**
  * Setup wizard (`ColorfulToolkit-v*-Setup.exe`) with optional desktop shortcut, `--tray` startup task, and bundled legacy **`FnKey` (`v6.25.2.0`)** package (no Control Center GUI needed).
  * Automatically detects **`.NET 10.0 Desktop Runtime (x64)`**, **`PawnIO` kernel driver**, **`FnKey`**, and **`DCHU` service** (with live re-check), installing missing components on demand.
  * Includes **"Uninstall official Control Center GUI (keep DCHU service & drivers)"** to remove duplicate OEM UWP apps while preserving `CCDCHUService` / `InsydeDCHU.dll` so fan RPM, GPU MUX, and battery charge mode keep working.
* **Automatic Device Identification**
  * Detects laptop vendor, series, motherboard, BIOS, CPU platform (Intel / AMD), and GPUs via SMBIOS/WMI (`COLORFUL P16`, `P15 / X15 / X17`, `G15 / G16 / EVOL`, `MEOW`, and compatible Clevo ODMs).
* **Dashboard Live Telemetry (incl. CPU Core Voltage) & Resolution / Refresh Switching**
  * Live `CPU | GPU` telemetry card with configurable **polling interval** (`500 ms` / `1000 ms` / `1500 ms` / `3000 ms` / `5000 ms`), showing CPU utilization, clock, temperature, package power, **core voltage** (`MSR 0x198` / sensor fallback), and fan RPM.
  * Dynamically enumerates all 32-bit **display resolutions** and supported **refresh rates** (`60 / 120 / 144 / 165 / 240 Hz`, etc.), syncing refresh choices automatically when resolution changes.
* **Power Modes & Dual-Fan Curves**
  * Four Clevo EC performance modes (Quiet / Power Saving / Performance / Entertainment).
  * Auto / Max Fan / Interactive 3-point temperature-duty fan curve editor for CPU & GPU.
  * Battery conservation thresholds (custom Start/Stop % or quick 100% full charge).
* **GPU MUX, Zero-Wake dGPU Sleep & FPS Limiter**
  * Switches GPU MUX modes (Hybrid / Discrete Only / iGPU Only / Dynamic) with reboot prompt.
  * Zero-wake `D0 / D3` dGPU sleep state polling via `CfgMgr32` (`DEVPKEY_Device_PowerData`), device-node reset, zero-reboot dGPU disable/re-enable, and GPU-holding process inspector/terminator.
  * NVIDIA driver-level **NVAPI DRS Global Max FPS** limiter (WhisperMode-style power/heat reduction even when vBIOS locks NVML wattage).
* **CPU Power Limits & Windows Tuning**
  * HVCI-compatible `PawnIO` + signed `IntelMSR.bin` (`0x610` PL1/PL2/Tau read & write with BIOS lock detection).
  * Native `powrprof` turbo boost policy, max processor %, max frequency MHz, EPP, core parking toggle, HAGS, and Hypervisor switches.
* **Custom Global Hotkeys & Per-Control OSD Filters**
  * Click-through, non-activating Win11-style overlay (`WS_EX_TRANSPARENT | WS_EX_NOACTIVATE`) that never interrupts fullscreen games.
  * **Per-button OSD toggles**: individually enable/disable OSD popups for 14 categories (Performance Mode, Power/Clock Limit, GPU Controls, Fan Mode, Refresh Rate, Resolution, Keyboard Backlight, Charge Mode, Blue Light, Camera, Touchpad, AC/DC, Lock Keys, Automation), plus Select All / None.
  * **Interactive Hotkey Recorder & `Fn` Hotkeys**: Supports **`Fn + Esc`** (wake window), **`Fn + F1`** (toggle Touchpad), and **`Fn + F10`** (toggle Camera) out of the box with `FnKey v6.25.2.0`. Click any shortcut button in Settings to record custom modifier combinations (Ctrl / Alt / Shift / Win + key) with conflict checks, clear (`×` / `Backspace`), `Esc` cancel, and one-click Reset Defaults.
  * **Built-in Update Checker (v1.3.0+)**: Checks GitHub Releases once on startup (shows release notes only when a newer version is available), with manual check and one-click download & install in Settings.
* **Automation, Low-Overhead Tray Idle & CLI**
  * AC/DC power rules and per-game process automation (via native `CreateToolhelp32Snapshot`, idle-stopped when no rules are active) with automatic restore on exit.
  * Hiding to tray suspends page timers (`PagePollingGuard`), releases background sensor handles, enters Windows Efficiency Mode (`EcoQoS`), and trims working set (~`0%` idle CPU with steady memory).
  * CLI flags: `--tray`, `--mode quiet|powersaving|performance|entertainment`, `--gpu-pl <W>`, `--cpu-pl <PL1> <PL2>`, `--cpu-freq <MHz>`, `--refresh <Hz>`.

---

---

## 📖 Page Guide & Important Notes

### 1. Dashboard (Home)
* **Live Telemetry & Refresh Rate**: Displays CPU/GPU utilization, clocks, temperatures, power, **CPU core voltage**, and fan RPMs. Select the polling interval in the top-right (`1500 ms` default). In Hybrid mode, NVML polling pauses automatically when the dGPU is in `D3` sleep.
* **Display Settings**: Switch built-in display resolution and supported refresh rates directly on the Home page.
* **GPU Working Mode & dGPU Sleep/Disable**: Switching between Hybrid and Discrete Only requires a reboot. **Sleep / Disable dGPU only applies in Hybrid (MSHybrid) mode**—never disable the dGPU node in Discrete Only mode, or the built-in display will go black.

### 2. Power & Frequency
* **CPU PL1 / PL2 (`PawnIO` `MSR 0x610`)**: Safely reads/writes power limits even with Win11 HVCI enabled. If BIOS sets the Lock bit or you are on AMD Ryzen, use **Windows Processor Scheduling** below.
* **Windows Processor Scheduling**: Native `powrprof` controls (Turbo Boost mode, Max Processor State %, Max Frequency MHz cap, EPP) work across both Intel and AMD platforms.
* **NVIDIA FPS Cap (`NVAPI DRS`)**: Recommended when vBIOS locks `NVML` power limits; caps global FPS cleanly to cut heat and fan noise.

### 3. Fan & Curves
* Supports **Auto**, **Max Fan**, and **Custom** 3-point temperature curves for CPU & GPU. Clevo EC firmware enforces hardware safety overrides at high temperatures.

### 4. Keyboard & Battery
* Controls keyboard backlight brightness, effects, RGB presets, and sleep timer (depends on EC hardware), plus battery charge thresholds (`InsydeDCHU`) and quick hardware toggles (Camera, Fn Lock, Win Key, Win/Fn Swap).

### 5. Automation
* Auto-switches profiles on AC/DC power changes or when configured game/app processes start and exit.

### 6. Settings & OSD
* Replaces OEM `Fn hotkeys and OSD` with customizable per-action OSD filters, interactive global hotkey recording (`Fn + Esc` / `Fn + F1` / `Fn + F10` defaults, auto-reconnecting after sleep/unlock), startup update check, and HAGS / Hypervisor switches (reboot required).
* **Do Not Coexist with OEM Control Center GUI**: Use the installer's **"Uninstall official Control Center GUI (keep DCHU service & drivers)"** option or close OEM Control Center foreground apps—**never uninstall the full Control Center package from Windows Settings**, or `CCDCHUService` / `InsydeDCHU.dll` will be removed and fan RPM / GPU MUX / charge mode will stop working.
* **⚠️ Important — Do NOT Update `FnKey` via Microsoft Store**: Newer Store versions of `CLEVOCO.FnhotkeysandOSD` (e.g. `7.103.2.0`) bundle the `CC40.exe` Control Center GUI and tray icon back in. Keep the bundled legacy `FnKey v6.25.2.0` and disable automatic app updates in Microsoft Store.

---

## 📥 Installation & Build

### Option 1: One-Click Installer (Recommended)
1. Download the latest **`ColorfulToolkit-v*-Setup.exe`** (~`61 MB`, includes legacy `FnKey v6.25.2.0`) from [Releases](https://github.com/55openoi/ColorfulToolkit/releases).
2. The wizard checks **`.NET 10.0 Desktop Runtime (x64)`**, **`PawnIO`**, **`FnKey`**, and **`DCHU`** status automatically and installs missing components on demand.
3. Keep **"Uninstall official Control Center GUI (keep DCHU service & drivers)"** checked if you want to remove the OEM Control Center UI without breaking `CCDCHUService` / `InsydeDCHU.dll`, and **avoid updating `FnKey` via Microsoft Store**.

### Option 2: Portable / Build from Source
1. **OS**: Windows 10 / Windows 11 (x64), Administrator privileges required.
2. **OEM Services**: Keep Clevo `AcpiBridge` (`ACPI\CLV0001` / `CLV0002`), `InsydeDCHU.dll`, and `CCDCHUService` installed (do not uninstall the full OEM Control Center package from Windows Settings, as that removes `CCDCHUService`).
3. **Optional CPU MSR Driver**: [PawnIO](https://pawnio.eu/) (signed, HVCI-compatible) for Intel `MSR 0x610` power limits and `MSR 0x198` core voltage.
4. **SDK**: [.NET 10 SDK (Windows x64)](https://dotnet.microsoft.com/download/dotnet/10.0) (plus Inno Setup 7 for `.\installer\build-installer.ps1`).

```powershell
# Publish Release binaries to .\dist\
.\build.ps1

# Build lightweight online installer to .\installer\out\
.\installer\build-installer.ps1
```

---

## 📂 Project Structure

```text
ColorfulToolkit/
├── P16Toolkit.sln
├── build.ps1
├── installer/
│   ├── ColorfulToolkit.iss               # Inno Setup installer script (runtime check & legacy FnKey)
│   ├── build-installer.ps1               # Installer build script
│   └── licenses/                         # Translated MIT license files
├── CHANGELOG.md / CHANGELOG.en.md / CHANGELOG.ja.md / CHANGELOG.ko.md / CHANGELOG.ru.md
├── README.md / README.zh-CN.md / README.ja.md / README.ko.md / README.ru.md
├── docs/
│   └── dashboard-preview.jpg
└── src/
    └── P16Toolkit.App/
        ├── App.xaml(.cs)                 # Single-instance IPC, EcoQoS throttling, startup update check, CLI
        ├── app.manifest
        ├── P16Toolkit.App.csproj
        ├── Assets/                       # app.ico / app.png
        ├── Models/
        │   └── ToolkitConfig.cs          # App config, automation rules & hotkey models
        ├── Resources/
        │   └── Strings.*.xaml            # XAML dynamic resource dictionaries (5 languages)
        ├── Hardware/
        │   ├── DeviceModelService.cs     # SMBIOS / CPU / GPU detection & compatibility check
        │   ├── InsydeDchuBridge.cs       # Clevo InsydeDCHU wrapper
        │   ├── DgpuPowerManager.cs       # Zero-wake dGPU D0/D3 polling & sleep/disable
        │   ├── NvidiaNvmlBridge.cs       # NVML telemetry + NVAPI DRS FPS/power control
        │   ├── PawnIoMsrBridge.cs        # PawnIO IntelMSR 0x610 power limits & 0x198 voltage
        │   ├── WindowsPowerBridge.cs     # powrprof / HAGS / Hypervisor controls
        │   ├── DisplayAndSystemBridge.cs # Resolution/refresh switching, WMI, touchpad
        │   └── LibreMonitorService.cs    # LibreHardwareMonitorLib supplemental sensors
        ├── Services/
        │   ├── LocalizationService.cs    # Runtime localization engine
        │   ├── ToolkitRuntime.cs
        │   ├── OsdService.cs
        │   ├── HotkeyService.cs          # Global hotkeys & OutLog (Fn+Esc / F1 / F10) listener
        │   ├── AutomationService.cs
        │   ├── TrayService.cs
        │   ├── ConfigService.cs
        │   ├── UpdateService.cs          # GitHub Releases update checker & installer downloader
        │   └── CliHandler.cs
        └── Views/
            ├── MainWindow.xaml(.cs)
            ├── CompatibilityWindow.xaml(.cs) # Unsupported hardware prompt dialog
            ├── UpdateWindow.xaml(.cs)    # Release notes & update installer dialog
            ├── OsdWindow.xaml(.cs)
            └── Pages/                    # Dashboard / Power / Fan / Keyboard / Automation / Settings & PagePollingGuard
```

---

## 📄 License & Credits

Licensed under the [MIT License](LICENSE).

* UI Framework: [WPF-UI](https://github.com/lepoco/wpfui)
* Hardware Monitoring: [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
* Kernel Hardware Access: [PawnIO](https://pawnio.eu/) & [PawnIO.Modules](https://github.com/namazso/PawnIO.Modules)
* Clevo DCHU community research (such as [p15-control](https://github.com/yctfjsdjb/p15-control))

---

## ⚠️ Disclaimer

1. **AI Generation & AI Translation Notice**: Both source code and documentation in this repository were primarily authored with AI assistance; English, Japanese, Korean, and Russian translations are AI-translated and may contain minor wording inaccuracies.
2. **Verification Scope & Self-Testing Notice**: This utility has **only been verified on the `COLORFUL P16 23`**. While SMBIOS detection and generic Clevo DCHU / WMI support are included for other COLORFUL (`X15 / X17 / P15 / G15 / G16 / EVOL / MEOW`) and Clevo ODM laptops, other models have **not** been tested on physical hardware by the author—because EC commands, fan curves, and VBIOS behavior vary across models, **please test carefully at your own risk on other machines**.
3. **Hardware Risk ("AS IS")**: Provided as-is without warranty of any kind. Directly modifies OEM EC/DCHU interfaces, PawnIO MSR registers, NVML/NVAPI settings, device nodes, and Windows power/boot settings. Always verify thermal conditions and back up important data before making changes.
4. **No Affiliation**: Independent community open-source tool, not affiliated with or endorsed by COLORFUL, Clevo, NVIDIA, Intel, AMD, Microsoft, or the Lenovo Legion Toolkit authors.
