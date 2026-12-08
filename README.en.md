# ColorfulToolkit

[简体中文](README.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [Changelog](CHANGELOG.en.md)

> [!NOTE]
> **AI-Generated & Compatibility Notice**
> * This repository (including architecture, hardware bridge wrappers, troubleshooting fixes, and UI) was primarily **generated and written with AI assistance**. All non-Chinese localizations (**English / 日本語 / 한국어 / Русский**) and documentation translations were **generated with AI assistance**.
> * **Hardware Verification Scope**: This tool has **only been physically tested and verified on the `COLORFUL P16 23` laptop**. Other COLORFUL series and Clevo DCHU platforms have not been individually tested on real hardware—please test at your own discretion and review the disclaimer below carefully before use.

A lightweight, native-DPI, open-source laptop control utility inspired by [Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit), built for **COLORFUL gaming/creator laptops and Clevo DCHU platforms** as a clean replacement for OEM Control Center and `Fn hotkeys and OSD`.

![ColorfulToolkit Dashboard — Live Telemetry, Power, Graphics & Display](docs/dashboard-preview.jpg)

---

## ✨ Key Features

* **Automatic Device Identification & 5-Language UI**
  * Detects laptop vendor, series, motherboard, BIOS, CPU platform (Intel / AMD), and GPUs via SMBIOS/WMI (`COLORFUL P16`, `P15 / X15 / X17`, `G15 / G16 / EVOL`, `MEOW`, and compatible Clevo ODMs).
  * Instant runtime switching across **简体中文**, **English**, **日本語**, **한국어**, and **Русский** (or `Auto` following OS UI language).
* **Dashboard Live Telemetry & Resolution / Refresh Switching**
  * Live `CPU | GPU` telemetry card with configurable **polling interval** (`500 ms` / `1000 ms` / `1500 ms` / `3000 ms` / `5000 ms`).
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
  * **Interactive Hotkey Recorder & `Fn + Esc` Quick Show**: Press `Fn + Esc` by default to wake/show the `ColorfulToolkit` window (customizable like any other hotkey). Click any shortcut button in Settings to record custom modifier combinations (Ctrl / Alt / Shift / Win + key, or `Fn + Esc`) with conflict checks, clear (`×` / `Backspace`), `Esc` cancel, and one-click Reset Defaults; Settings also shows the current version and GitHub link.
* **Automation, Low-Overhead Tray Idle & CLI**
  * AC/DC power rules and per-game process automation (via native `CreateToolhelp32Snapshot`, idle-stopped when no rules are active) with automatic restore on exit.
  * Hiding to tray suspends page timers (`PagePollingGuard`), releases background sensor handles, enters Windows Efficiency Mode (`EcoQoS`), and trims working set (~`0%` idle CPU with steady memory).
  * CLI flags: `--tray`, `--mode quiet|powersaving|performance|entertainment`, `--gpu-pl <W>`, `--cpu-pl <PL1> <PL2>`, `--cpu-freq <MHz>`, `--refresh <Hz>`.

---

## 💻 Requirements & Build

1. **OS**: Windows 10 / Windows 11 (x64), Administrator privileges required.
2. **OEM Services**: Keep Clevo `AcpiBridge` (`ACPI\CLV0001` / `CLV0002`) and `CCDCHUService` drivers installed; do not run OEM Control Center or `Fn hotkeys and OSD` simultaneously.
3. **Optional CPU MSR Driver**: [PawnIO](https://pawnio.eu/) (signed, HVCI-compatible) for Intel MSR `0x610`.
4. **SDK**: [.NET 10 SDK (Windows x64)](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
# Publish Release binaries to .\dist\
.\build.ps1
```

---

## 📄 License & Disclaimer

Licensed under the [MIT License](LICENSE).

1. **AI Generation & AI Translation Notice**: Both source code and documentation in this repository were primarily authored with AI assistance; English, Japanese, Korean, and Russian translations are AI-translated and may contain minor wording inaccuracies.
2. **Verification Scope & Self-Testing Notice**: This utility has **only been verified on the `COLORFUL P16 23`**. While SMBIOS detection and generic Clevo DCHU / WMI support are included for other COLORFUL (`X15 / X17 / P15 / G15 / G16 / EVOL / MEOW`) and Clevo ODM laptops, other models have **not** been tested on physical hardware by the author—because EC commands, fan curves, and VBIOS behavior vary across models, **please test carefully at your own risk on other machines**.
3. **Hardware Risk ("AS IS")**: Provided as-is without warranty of any kind. Directly modifies OEM EC/DCHU interfaces, PawnIO MSR registers, NVML/NVAPI settings, device nodes, and Windows power/boot settings. Always verify thermal conditions and back up important data before making changes.
4. **No Affiliation**: Independent community open-source tool, not affiliated with or endorsed by COLORFUL, Clevo, NVIDIA, Intel, AMD, Microsoft, or the Lenovo Legion Toolkit authors.
