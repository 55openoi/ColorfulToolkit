# ColorfulToolkit

[English](README.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [更新日志](CHANGELOG.md)

> [!NOTE]
> **AI 生成与兼容性声明 / AI-Generated & Compatibility Notice**
> * 本项目（含架构设计、硬件接口封装、故障排查修复与界面重构）主要由 **AI 辅助生成与代码编写**；软件的 **英语（English）、日语（日本語）、韩语（한국어）与俄语（Русский）界面及对应语言 README 文档均由 AI 辅助翻译生成**。
> * **实机验证范围**：本工具目前仅在 **COLORFUL P16 23（将星/隐星系列）** 机型上完成实机验证通过；其他七彩虹机型及蓝天（Clevo）DCHU 模具机器虽提供了兼容识别与协议适配，但**均未经实机逐一验证，请自行测试**并在确认稳定后再做日常使用，使用前请务必阅读下方注意事项与免责声明。

轻量、高颜值、原生高 DPI 的开源笔记本硬件控制工具箱，灵感源自 [Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit)，专为 **七彩虹（COLORFUL）游戏本及蓝天（Clevo）DCHU 硬件接口机型** 打造，可用于完整替代原厂 Control Center / `Fn hotkeys and OSD`。

![ColorfulToolkit 界面预览 — 实时监控、性能模式、显卡控制与显示设置](docs/dashboard-preview.jpg)

## 📑 目录
* [✨ 核心功能总览](#-核心功能总览)
* [📖 各页面功能说明与注意事项](#-各页面功能说明与注意事项)
* [📥 安装与使用](#-安装与使用)
* [📂 目录结构](#-目录结构)
* [📄 开源协议与致谢](#-开源协议与致谢)
* [⚠️ 免责声明（Disclaimer）](#-免责声明disclaimer)

---

## ✨ 核心功能总览

* **一键安装向导 & 运行库/驱动智能检测（v1.2.0+）**
  * 提供图形化安装程序（`ColorfulToolkit-v*-Setup.exe`，内置旧版 `FnKey v6.25.2.0`），支持一键创建快捷方式与 `--tray` 开机后台托盘自启。
  * 自动检测本机 **`.NET 10.0 桌面运行库 (x64)`**、**`PawnIO` 内核驱动**、**`FnKey`** 与 **`DCHU` 底层服务**（支持手动重新检测），按需安装缺失组件。
  * 内置 **“卸载官方 Control Center 图形界面（保留 DCHU 底层服务与驱动）”** 一键清理选项，消除双界面与后台占用，同时避免手动卸载官方控制中心误删 `CCDCHUService` / `InsydeDCHU.dll` 导致风扇转速归零、显卡模式/充电模式变灰。
* **自动机型识别**
  * 通过 SMBIOS / WMI 自动识别品牌、机型（如 `COLORFUL P16 23`、将星 `P15 / X15 / X17`、隐星 `G15 / G16 / EVOL`、橘宝 `MEOW` 及蓝天公模机）、主板、BIOS 与处理器平台（自适应 Intel / AMD 核显与 CPU）。
* **首页实时监控（含 CPU 核心电压）与分辨率 / 刷新率切换**
  * 顶部 `CPU | GPU` 实时状态面板支持 **自定义采样刷新频率**（`500 ms` / `1000 ms` / `1500 ms` / `3000 ms` / `5000 ms`），实时展示 CPU 利用率、核心频率、温度、封装功耗、**核心电压**（Intel `MSR 0x198` `IA32_PERF_STATUS` / 硬件传感器）与风扇转速。
  * 动态枚举显示器支持的全部 **屏幕分辨率**（32 位色彩模式）与对应 **刷新率**（支持 `60 / 120 / 144 / 165 / 240 Hz` 等面板），切换分辨率时自动联动同步可用刷新率列表。
* **电源模式与风扇曲线**
  * 蓝天 EC 四档硬件性能模式（安静 / 省电 / 性能 / 娱乐）。
  * 风扇自动 / 全速强冷 / 交互拖拽式 CPU & GPU 双风扇 3 点温控曲线。
  * 充电阈值保护（起充 / 停充百分比，或一键充满 100%）。
* **显卡控制与独立显卡休眠**
  * 显卡工作模式切换（混合输出 / 独显直连 / 纯核显 / Dynamic），切换后自动弹窗询问是否立即重启。
  * 混合模式下支持 **无唤醒读取独显 `D0 / D3` 状态**（通过 `CfgMgr32` 查询 `DEVPKEY_Device_PowerData`，独显休眠时不轮询 NVML），并支持 **重置设备节点强制休眠**、**停用/免重启恢复独显** 及 **查看/终止占用独显的进程**。
  * 支持 NVIDIA 驱动级 **NVAPI DRS 全局最大帧率封顶**（WhisperMode 原理，绕过笔记本 vBIOS 瓦数锁直接降低功耗与发热）及驱动电源管理模式。
* **处理器功耗与系统调优**
  * 兼容 Win11 内存完整性（HVCI）的 `PawnIO` + 签名版 `IntelMSR.bin`（`0x610` PL1 / PL2 / Tau 读写与 Lock 位检测）。
  * Windows 原生 `powrprof` 睿频模式（关闭/分级睿频）、最大处理器状态 %、最高频率封顶 MHz、EPP 能效偏好、核心休眠唤醒、HAGS 与 Hypervisor 开关。
* **自定义全局热键 & 按项控制独立屏幕 OSD**
  * 仿 Win11 音量条风格的无焦点鼠标穿透悬浮窗（`WS_EX_TRANSPARENT | WS_EX_NOACTIVATE`），支持高 DPI，不打断或最小化全屏游戏。
  * **自定义按钮 OSD 触发项**：支持独立开关全部 14 类操作提示（性能模式、功耗/锁频、显卡限帧/开关、风扇模式、刷新率、分辨率、键盘背光、充电模式、护眼蓝光、摄像头、触控板、电源插拔、大小写/数字锁、自动化联动），支持全选/全不选。
  * **全局快捷键点击录制（含 `Fn + Esc / F1 / F10`）**：默认支持 **`Fn + Esc`** 快速呼出主窗口（休眠唤醒与锁屏解锁后自动重连）、**`Fn + F1`** 开关触控板、**`Fn + F10`** 开关摄像头，也可在设置页点击任意快捷键按钮录制自定义组合键（Ctrl / Alt / Shift / Win + 按键），支持冲突检查、单独清除与恢复默认。
  * **软件版本检查与一键更新（v1.3.0+）**：支持启动时静默检查 GitHub Releases（仅在发现新版本时弹窗展示更新日志），并在设置页提供手动检查、开关与一键下载覆盖安装。
* **自动化联动 & CLI**
  * 插电 / 离电自动切换完整硬件与功耗方案；游戏/软件进程触发与退出自动还原。
  * 命令行参数：`--tray`、`--mode quiet|powersaving|performance|entertainment`、`--gpu-pl <W>`、`--cpu-pl <PL1> <PL2>`、`--cpu-freq <MHz>`、`--refresh <Hz>`。

---

## 📖 各页面功能说明与注意事项

为保持软件界面简洁直观，各子页面仅保留核心操作控件，以下为详细功能说明与重要注意事项：

### 1. 仪表盘（首页）
* **实时监控栏 & 刷新频率**：展示 CPU / GPU 利用率、频率、温度、功耗、**CPU 核心电压**与风扇转速。可在面板右上角下拉选择采样间隔（默认 `1500 ms`）。混合模式下若检测到独显处于 `D3` 休眠状态，程序会自动暂停 NVML 轮询以避免频繁唤醒独显耗电。
* **显示设置（分辨率与刷新率）**：可直接在首页切换内置显示器分辨率与当前分辨率下支持的刷新率，切换分辨率后会自动同步刷新可用 Hz 列表。
* **电源与图形控制**：
  * **显卡工作模式切换**：混合模式与独显直连互切后必须重启电脑生效，确认后程序会弹出“立即重启 / 稍后重启”提示框。
  * **独立显卡休眠与停用**：**仅在混合模式（MSHybrid）下生效**。当独显直连（Discrete Only）开启时切勿停用独显节点，否则会导致内置屏幕黑屏。点击“强制休眠”或“停用独显”前，建议先关闭仍在调用独显的视频播放器、设计软件或游戏，避免正在使用 GPU 的进程崩溃。

### 2. 功耗与频率
* **CPU PL1 / PL2（PawnIO `MSR 0x610`）**：
  * 依赖已安装的签名版 `PawnIO` 驱动，可在开启 Windows 11 内存完整性（HVCI）的情况下安全读写功耗墙。
  * 部分主板 BIOS 会置位 `MSR 0x610` 的 **Lock 位**（开机即锁定），或者主机搭载的是 **AMD Ryzen 平台**，此时无法通过 Intel MSR 修改功耗墙，请使用下方的 **Windows 处理器调度**。
* **Windows 处理器调度（通用方案）**：
  * 基于系统原生 `powrprof` 接口，支持全部 Intel / AMD 机型：可通过关闭或切换“睿频模式”、限制“最大处理器状态 %”、“最高频率封顶 (MHz)”及提高“EPP 能效偏好”有效控制笔记本发热与噪音。
* **NVIDIA 驱动限功耗（NVAPI DRS）与底层 NVML**：
  * 多数 RTX 40 系列等移动版笔记本显卡在 vBIOS / 驱动层锁死了 `NVML` 功率墙接口（调用时会返回 `error=3` Not Supported）。此时推荐使用 **驱动级全局最大帧率封顶**（WhisperMode 原理，例如限 60/90/120 FPS，设为 `0` 表示不限制），可立竿见影地降低高负载功耗与风扇噪音。
  * 若当前处于纯核显或独显已休眠/停用状态，底层 NVML 与 NVAPI 调节将无法直接生效。

### 3. 风扇与曲线
* 提供 **自动温控**、**全速强冷** 与 **自定义曲线** 三种蓝天 EC 控制模式，支持分别拖动 CPU / GPU 的 3 个温度控制点。
* **注意事项**：蓝天 EC 固件通常存在低温保护或高温强制接管机制，当核心温度超过安全阈值时，EC 会无视自定义低转速曲线强制拉高风扇转速以保障硬件安全；若想还原默认策略，切换回“自动温控”即可。

### 4. 键盘与电池
* **键盘背光**：支持亮度档位、灯效模式（常亮单色 / 呼吸渐变 / 七彩循环 / 波浪流光）、RGB 色彩预设与滑块微调，以及定时熄灯控制（实际生效效果取决于机型所搭载的单色或 RGB EC 接口）。
* **电池与充电保护**：若主板 EC 支持 `InsydeDCHU` 充电阈值接口，可设定自定义起充 / 停充阈值以延缓电池老化，或一键设置充满 100%。
* **快捷硬件开关**：提供摄像头、Fn 功能锁、允许 Win 键、Win 与 Fn 互换开关（按实际机型 EC 支持情况生效；触控板总开关位于首页“摄像头与触控板”卡片）。

### 5. 自动化联动
* **插电 / 离电方案**：当电源适配器接入或拔出时，自动切换设定的性能模式、CPU PL1/PL2、GPU 瓦数及屏幕刷新率方案。
* **游戏 / 进程触发规则**：按逗号分隔填写进程名并设定开启后的 CPU PL1/PL2、GPU 瓦数与刷新率；勾选“退出还原”后，相关进程结束时自动恢复。

### 6. 设置与 OSD
* **独立屏幕 OSD 与自定义触发项**：取代原厂 `Fn hotkeys and OSD`。总开关开启后，可通过“自定义按钮 OSD 弹出项”单独决定哪些操作弹出悬浮提示。
* **全局快捷键录制与 `Fn + Esc` 快速呼出**：支持通过 `Fn + Esc` 快速唤出主窗口（也可改绑为任意修饰键组合）；点击热键按钮后直接按下想要的新组合键（需包含 Ctrl / Alt / Shift / Win 中的至少一个修饰键，或按下 `Fn + Esc`）；按 `Esc` 取消录制，按 `Backspace` / `Delete` 或点击 `×` 清空热键，点击“恢复默认”可重置回 `Fn + Esc` 及 `Ctrl + Alt + F1 ~ F5`。
* **系统调度高级开关（HAGS / Hypervisor）**：更改“硬件加速 GPU 计划 (HAGS)”或“Hypervisor 启动类型”会写入系统图形注册表或 BCD 启动配置，**重启电脑后方可生效**。
* **程序运行环境注意事项**：
  1. **避免与原厂 Control Center 前台冲突**：建议使用安装向导内置的 **“卸载官方 Control Center 图形界面（保留 DCHU 底层服务与驱动）”** 选项清理官方 UWP 界面，或彻底关闭原厂 Control Center 3.0 与自带控制中心进程；**切勿直接从系统设置整包卸载 Control Center**，否则会连带删除 `CCDCHUService` 与 `InsydeDCHU.dll` 导致风扇读数归零、显卡模式及充电模式变灰。
  2. **⚠️ 请勿通过 Microsoft Store 升级新版 `FnKey`**：安装向导已内置无控制中心界面的旧版 `FnKey`（`v6.25.2.0`）。如果通过微软商店将其自动更新到新版（如 `7.103.2.0`），新版会把 `CC40.exe` 控制中心界面与托盘图标重新打包进来造成冲突，**建议在 Microsoft Store 设置中关闭“应用更新”**。
  2. **管理员权限与开机自启**：因涉及底层内核/驱动与设备节点操作，软件默认请求 UAC 管理员权限；开启“开机自启”会在 Windows 任务计划程序中创建高权限静默启动项，启动后直接驻留系统托盘（`--tray`）。
  3. **单实例唤醒**：若后台已在托盘运行，再次双击桌面图标会通过当前用户的本地命名管道直接唤醒已有主窗口，无需手动结束进程。
  4. **托盘低占用后台优化**：最小化/关闭隐藏至托盘后自动停止页面轮询定时器、释放监控句柄并进入 Windows 效能模式（EcoQoS），按需挂载按键钩子并在无启用进程规则时停用扫描，维持后台 CPU 近乎 `0%` 且内存稳定。

---

## 📥 安装与使用

### 方式一：一键安装向导（推荐）
1. 前往 [GitHub Releases](https://github.com/55openoi/ColorfulToolkit/releases) 下载最新 **`ColorfulToolkit-v*-Setup.exe`**（约 `61 MB`，已内置旧版 `FnKey v6.25.2.0`）。
2. 运行安装向导，向导会自动检测本机 **`.NET 10.0 桌面运行库 (x64)`**、**`PawnIO` 驱动**、**`FnKey`** 与 **`DCHU` 底层服务**；缺失组件可直接勾选安装。
3. 若本机装有官方 Control Center，建议保持勾选 **“卸载官方 Control Center 图形界面（保留 DCHU 底层服务与驱动）”**；同时注意 **不要通过微软商店升级 `FnKey`**。

### 方式二：便携版 / 从源码编译

1. **操作系统**：Windows 10 / Windows 11 (x64)，需管理员权限运行；
2. **蓝天底层服务**：设备需保留原厂底层驱动 `AcpiBridge`（`ACPI\CLV0001` / `CLV0002`）、`InsydeDCHU.dll` 及 `CCDCHUService`（若之前整包卸载了官方控制中心，请先从七彩虹官网补装对应 Control Center 驱动包）；
3. **可选内核驱动（CPU `MSR 0x610` 功耗与 `0x198` 电压读取）**：安装带数字签名的 [PawnIO](https://pawnio.eu/)（兼容 Win11 内存完整性 / HVCI）；
4. **开发编译工具**：[.NET 10 SDK (Windows x64)](https://dotnet.microsoft.com/download/dotnet/10.0) 与 [Inno Setup 7](https://jrsoftware.org/isinfo.php)（如需重新编译安装包）。

```powershell
# 在仓库根目录执行 Release 发布（输出到 .\dist\）
.\build.ps1

# 编译轻量一键安装程序（输出到 .\installer\out\）
.\installer\build-installer.ps1
```

如果本地 `src/P16Toolkit.App/Native/` 下尚未放置厂商原生 DLL，`build.ps1` 会自动尝试从本机 `ControlCenter` / `WindowsApps\Colorful*` 及 `C:\Program Files\PawnIO\PawnIOLib.dll` 位置收集所需文件。

---

## 📂 目录结构

```text
ColorfulToolkit/
├── P16Toolkit.sln
├── build.ps1
├── installer/
│   ├── ColorfulToolkit.iss               # Inno Setup 安装向导脚本（含运行库检测与旧版 FnKey）
│   ├── build-installer.ps1               # 安装包发布脚本
│   └── licenses/                         # 多语言 MIT 许可协议
├── CHANGELOG.md / CHANGELOG.en.md / CHANGELOG.ja.md / CHANGELOG.ko.md / CHANGELOG.ru.md
├── README.md / README.zh-CN.md / README.ja.md / README.ko.md / README.ru.md
├── docs/
│   └── dashboard-preview.jpg
└── src/
    └── P16Toolkit.App/
        ├── App.xaml(.cs)                 # 命名管道单实例唤醒、效能模式节流、启动更新检查、CLI
        ├── app.manifest
        ├── P16Toolkit.App.csproj
        ├── Assets/                       # app.ico / app.png
        ├── Models/
        │   └── ToolkitConfig.cs          # 应用配置、自动化规则与快捷键模型
        ├── Resources/
        │   └── Strings.*.xaml            # XAML 动态资源字典（5 种语言）
        ├── Hardware/
        │   ├── DeviceModelService.cs     # SMBIOS / CPU / GPU 机型识别与兼容探测
        │   ├── InsydeDchuBridge.cs       # 蓝天 InsydeDCHU 接口封装
        │   ├── DgpuPowerManager.cs       # 独显 D0/D3 无唤醒检测与休眠/停用管理
        │   ├── NvidiaNvmlBridge.cs       # NVML 遥测 + NVAPI DRS 帧率/电源策略控制
        │   ├── PawnIoMsrBridge.cs        # PawnIO IntelMSR 0x610 功耗墙与 0x198 电压桥接
        │   ├── WindowsPowerBridge.cs     # powrprof / HAGS / Hypervisor 调度
        │   ├── DisplayAndSystemBridge.cs # 分辨率/刷新率枚举切换 / WMI / 触控板
        │   └── LibreMonitorService.cs    # LibreHardwareMonitorLib 补充传感器
        ├── Services/
        │   ├── LocalizationService.cs    # 运行时本地化引擎
        │   ├── ToolkitRuntime.cs
        │   ├── OsdService.cs
        │   ├── HotkeyService.cs          # 全局热键与 OutLog (Fn+Esc / F1 / F10) 监听
        │   ├── AutomationService.cs
        │   ├── TrayService.cs
        │   ├── ConfigService.cs
        │   ├── UpdateService.cs          # GitHub Releases 版本检查与安装程序下载
        │   └── CliHandler.cs
        └── Views/
            ├── MainWindow.xaml(.cs)
            ├── CompatibilityWindow.xaml(.cs) # 非兼容设备启动提示对话框
            ├── UpdateWindow.xaml(.cs)    # 新版本更新日志与下载安装对话框
            ├── OsdWindow.xaml(.cs)
            └── Pages/                    # 仪表盘 / 功耗 / 风扇 / 键盘设备 / 自动化 / 设置 & PagePollingGuard
```

---

## 📄 开源协议与致谢

本项目采用 [MIT License](LICENSE) 开源协议。

* UI 框架：[WPF-UI](https://github.com/lepoco/wpfui)
* 硬件监控：[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
* 内核硬件安全访问：[PawnIO](https://pawnio.eu/) & [PawnIO.Modules](https://github.com/namazso/PawnIO.Modules)
* Clevo DCHU 协议参考社区开源研究（如 [p15-control](https://github.com/yctfjsdjb/p15-control)）

---

## ⚠️ 免责声明（Disclaimer）

1. **AI 辅助生成与翻译声明**：本仓库代码、文档与重构方案主要由 **AI（人工智能编程助手）生成与编写**；英语（English）、日语（日本語）、韩语（한국어）及俄语（Русский）UI 与文档由 **AI 自动翻译**。尽管作者尽可能进行了测试和校验，仍不能保证所有硬件型号、BIOS 版本或操作系统更新下的绝对兼容性与零缺陷。
2. **实机兼容范围与自行测试声明**：本工具目前**仅在 `COLORFUL P16 23` 机型上通过实机验证**。其余七彩虹（如将星 `X15 / X17 / P15`、隐星 `G15 / G16 / EVOL`、橘宝 `MEOW`、源系列）及其他蓝天（Clevo）公模机型虽然做了通用接口与 SMBIOS 识别适配，但由于各型号 EC 指令定义、供电设计及显卡 VBIOS 存在差异，均未经开发者实机验证，**如在其他机型上使用，请用户自行充分测试并承担兼容风险**。
3. **硬件操作风险自担**：本软件按 **“原样”（AS IS）** 提供，不附带任何明示或暗示的担保（包括但不限于适销性、特定用途适用性及无故障运行）。软件会直接调用厂商硬件抽象层（InsydeDCHU）、底层驱动接口（PawnIO `MSR` / `NVML` / `NVAPI` / `CfgMgr32`）、Windows 电源配置与系统注册表/启动项。
4. **发热、黑屏与损坏风险**：不恰当的参数设置（例如过高的功耗墙解锁、强制压低高负载下的风扇转速、在非混合模式下强行停用独立显卡、或与原厂控制中心混用）可能导致设备过热降频、系统蓝屏（BSOD）、画面黑屏无输出、正在运行的游戏/设计软件崩溃、未保存数据丢失，甚至在极端情况下造成电池或硬件寿命受损。**请在调节前确认自身散热与供电条件，并随时备份重要数据。**
5. **无关联与责任豁免**：本项目为独立开源工具，与 **七彩虹（COLORFUL）**、**蓝天（Clevo）**、**NVIDIA**、**Intel**、**AMD**、**Microsoft** 或 **Lenovo Legion Toolkit** 原作者无任何官方隶属、合作、授权或背书关系。在任何情况下，项目作者及贡献者均不对因使用或无法使用本软件而导致的任何直接、间接、偶然、特殊或后果性损害承担任何法律或赔偿责任。
