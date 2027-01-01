# 更新日志

[简体中文](CHANGELOG.md) | [English](CHANGELOG.en.md) | [日本語](CHANGELOG.ja.md) | [한국어](CHANGELOG.ko.md) | [Русский](CHANGELOG.ru.md) | [返回项目说明](README.zh-CN.md)

> [!NOTE]
> **AI 生成、AI 翻译与实机验证声明**
> * 本项目及更新日志内容主要由 **AI 辅助生成与整理**；**英语（`CHANGELOG.en.md`）、日语（`CHANGELOG.ja.md`）、韩语（`CHANGELOG.ko.md`）与俄语（`CHANGELOG.ru.md`）更新日志以及对应多语言界面和 README 文档均由 AI 辅助翻译生成**，细节表述如存在细微偏差请以实际代码与简体中文版本为准。
> * **实机验证范围**：本工具目前仅在 **`COLORFUL P16 23`** 机型上完成实机验证；其他七彩虹及蓝天（Clevo）DCHU 机型未经过作者逐一实机测试，使用前请自行测试并自担风险。

---

## v1.3.1 (2027-01-01)

### ⌨️ 新增触控板 / 摄像头快捷键 & 安装包内置旧版 `FnKey`
* **新增触控板与摄像头快捷键**：默认使用 **`Fn + F1`** 开关触控板、**`Fn + F10`** 开关摄像头（均支持 OSD 提示与自定义改绑）。
* **安装向导内置旧版 `FnKey` 组件（`v6.25.2.0`）**：自动检测本机 `CLEVOCO.FnhotkeysandOSD` 状态，缺失时可直接在安装向导中一键安装内置旧版 `FnKey`（无需完整安装官方 Control Center），开箱即可使用 `Fn + Esc` / `Fn + F1` / `Fn + F10` 快捷键。
  * **⚠️ 注意：请勿通过 Microsoft Store 将 `FnKey`（`CLEVOCO.FnhotkeysandOSD`）升级到新版（如 `7.103.2.0`）**，新版会将 `CC40.exe` 控制中心界面和托盘图标重新打包进来导致界面冲突（建议在微软商店中关闭应用自动更新）。

---

## v1.3.0 (2026-12-27)

### 🔧 修复 `Fn + Esc` 失效问题 & 新增版本更新检查
* **保留 `FnKey`（`CLEVOCO.FnhotkeysandOSD`）转发组件**：修复安装向导中“卸载官方 Control Center 图形界面”任务会误删 `FnhotkeysandOSD` 的问题，确保 `OutLog` 能持续接收 `Fn + Esc`（`Arg001^149`）硬件唤醒事件，避免快捷键呼出失效。
* **新增软件版本检查与一键更新**：
  * 支持 **启动时静默检查一次**（仅当发现新版本时弹出更新日志与下载弹窗，无新版本时不打扰；可在设置页开关）。
  * 在设置页新增 **“检查更新”** 按钮与 **“启动时自动检查更新”** 开关，支持直接下载新版 `Setup.exe` 并自动启动安装程序覆盖升级。

---

## v1.2.1 (2026-12-19)

### ⚡ CPU 核心电压监控 & 安装向导兼容性优化
* **新增 CPU 核心电压实时显示**：在主页实时状态面板的 CPU 区域新增核心电压读数（通过 `PawnIO` 读取 Intel `MSR 0x198` `IA32_PERF_STATUS` 计算实时电压，并在其他平台回退读取硬件传感器电压）。
* **安装向导新增官方 Control Center 图形界面清理选项**：
  * 安装向导新增 **DCHU 底层状态检测**，并可在检测到官方 Control Center 时一键卸载其 UWP 图形界面包（消除重复界面与后台占用），同时**完整保留 `DCHUService` / `CCDCHUService` 底层服务与 `InsydeDCHU.dll` 驱动**，避免因用户手动卸载控制中心而误删底层服务，导致风扇转速归零、显卡模式与充电模式变灰的问题。
* **底层 vBIOS 瓦数 / 核心锁频新增“恢复默认”按钮**：在“功耗与频率”页面的显卡底层控制卡片中新增 **恢复默认**，支持一键解锁 GPU 核心锁频并恢复出厂默认功耗上限与滑块默认值。

---

## v1.2.0 (2026-12-16)

### 📦 升级为安装向导 & 快捷键唤醒修复
* **从解压即用升级为一键安装向导**：告别繁琐的手动解压与目录整理，现已提供约 `6.9 MB` 的图形化安装程序，支持一键完成安装、自动创建开始菜单与可选桌面快捷方式，并可直接勾选配置开机托盘自启。
* **运行库检测与按需安装**：安装向导可自动检测本机 **`.NET 10.0 桌面运行库 (x64)`** 与 **`PawnIO` 驱动** 状态及版本（支持手动重新检测），仅在缺失且勾选时按需在线下载并静默安装，兼顾轻量体积与开箱即用。
* **修复快捷键呼出无响应等稳定性问题**：
  * 升级 `Fn + Esc` 硬件事件监听机制，支持休眠唤醒与锁屏解锁后自动重连及遗漏补发；同时修复热键唤醒时的效能模式延迟与窗口前置焦点问题，解决偶发快捷键无反应或窗口被压在后台的情况。
  * 修复部分硬件状态回调引起的跨线程访问异常，提升后台常驻稳定性。
* **非兼容设备启动提示**：在非 COLORFUL / Clevo 且无 `InsydeDCHU` 接口设备上启动时弹出兼容性确认提示，支持“不再提示”或继续运行。

---

## v1.1.3 (2026-12-08)

### 🚀 CPU 最高频率限制与界面优化
* **修复 Windows `PROCFREQMAX` 电源设置 GUID**：修正 `WindowsPowerBridge` 中 `ProcMaxFreq` / `ProcMaxFreq1` 的 GUID 错误，现已正确写入 `PROCFREQMAX`（P 核/全局）、`PROCFREQMAX1`（E 核）与 `PROCFREQMAX2` 的 AC/DC 配置并立即重激活电源方案生效；同时优化写入校验并兼容非混合架构 CPU。
* **「功耗与频率」页面体验升级**：
  * `最高频率封顶` 滑块范围扩至 **`不限制` + `0.8 ~ 6.0 GHz`**，并将滑块数值、卡片实时读数（如 `实时 2.30 GHz · 封顶 ≤ 3.0 GHz`）、OSD 与首页悬停提示统一为 `GHz` 显示，加宽文本列避免裁切。
  * 新增 `2.3 / 3.0 / 3.5 / 4.0 GHz` / `不限` 一键预设与独立 **应用限频** 按钮。
* **自动化联动、CLI 与版本更新**：AC/DC 策略及进程联动规则新增 **CPU 频率上限 (MHz)** 配置与退出还原，CLI 新增 `--cpu-freq <MHz>`，应用与清单版本更新为 `v1.1.3`。

---

## v1.1.2 (2026-12-07)

### ⚡ 后台 CPU 与内存占用深度优化
* **托盘驻留挂起与 Windows 效能模式（EcoQoS）**：
  * 当以 `--tray` 静默启动、最小化到托盘或关闭主窗口隐藏至托盘时（`App` / `MainWindow` / `ToolkitRuntime`），自动启用 `IsBackgroundSuspended` 并调用 `SetProcessInformation(ProcessPowerThrottlingClass)` 开启 Windows 效能模式；同时释放 `LibreHardwareMonitor` 与 `NVML` 后台句柄，并在采样收尾后执行两阶段 Working Set 内存整理。
  * 从托盘或 `Fn + Esc` 再次呼出主窗口时自动解除效能模式与挂起状态，恢复实时监控。
* **修复隐藏/关闭主窗口后的“僵尸”轮询与事件泄漏**：
  * 新增 `PagePollingGuard`，统一管控 `DashboardPage`、`FanControlPage`、`PowerControlPage` 的 `DispatcherTimer` 生命周期，修复“页面尚在异步采样即切页或隐藏窗口导致定时器在后台继续空转”的竞态问题。
  * 在主窗口隐藏或关闭时，主动解除页面对静态事件（`StateChanged`、`HotkeysChanged`、`LanguageChanged`、`HostDeactivating`）的订阅并清理 `RootNav` 菜单缓存，确保关闭后的 `MainWindow` 实例可被 GC 及时回收。
* **Caps / Num Lock OSD 改用按需系统钩子（零定时唤醒）**：
  * `HotkeyService` 移除原有的每 `160 ms` 轮询 `GetKeyState` 定时器，改为仅在开启 OSD 与大小写/数字锁提醒时挂载底层键盘钩子 `WH_KEYBOARD_LL`，只在按下/松开 `Caps Lock` 或 `Num Lock` 时按需触发检测。
* **进程自动化改用 Win32 原生快照与按需启停**：
  * `AutomationService` 在未配置任何启用的进程联动规则时完全停止后台检测定时器；启用规则时改用 `CreateToolhelp32Snapshot` / `Process32FirstW` / `Process32NextW` 原生快照（`4 s` 周期）取代 `Process.GetProcesses()`，消除周期性大量托管 `Process` 对象与句柄分配，并在保存/删除规则后立即刷新监控状态。
* **硬件桥接 WMI 释放与轻量读取**：
  * 为 `DgpuPowerManager` 中的 `ManagementObject` 补齐 `using` 显式释放，并对未命中 GPU 时的全量枚举增加 30 秒节流；
  * `DisplayAndSystemBridge.ReadBattery(includeWmiDetails: false)` 在首页高频刷新路径改用零分配 `GetSystemPowerStatus`（`WindowsPowerBridge.GetQuickBatteryStatus`），仅在“键盘与设备”页按需查询 WMI 电池健康详情，同时为分辨率列表增加 10 秒缓存；
  * `LibreMonitorService.Sample(allowOpen: false)` 避免在后台挂起态意外重新打开硬件句柄。
* **本地压测结果**：在 3 轮窗口开关压测与 8 秒后台静置观测中，所有关闭的 `MainWindow` 实例均可被 GC 正常回收，后台静置 8 秒累计 CPU 时间约 `0.0312 s`（接近 `0%`），私有内存不再持续增长（`-88 KB / 8s` 稳态）。

### 🌐 新增韩语与俄语多语言支持
* 新增 **韩语（`한국어` / `ko-KR`）** 与 **俄语（`Русский` / `ru-RU`）** 完整本地化（UI 与文档由 AI 辅助翻译生成）：
  * 新增 `Strings.ko-KR.xaml` 与 `Strings.ru-RU.xaml`（各 225 项界面键）以及 `LocalizationService` 运行时字典 `KoStrings` 与 `RuStrings`（各 364 项文本），并与中/英/日严格对齐。
  * 支持 `跟随系统 (Auto)` 自动识别韩语与俄语系统环境，并在「设置与 OSD -> 界面语言」中实时热切换（同步更新托盘菜单）。
  * 更新多语言文档，新增 [README.ko.md](README.ko.md)、[README.ru.md](README.ru.md) 与多语言更新日志。

---

## v1.1.1 (2026-12-07)
* **应用正式更名为 `ColorfulToolkit`**：统一可执行文件、窗口标题、托盘提示、开机计划任务、单实例命名管道与配置目录（`%LOCALAPPDATA%\ColorfulToolkit`，自动迁移旧版 `P16Toolkit` 配置）。
* **修复 NVIDIA NVML 启动与唤醒崩溃**：加固 `NvidiaNvmlBridge` 与 `DgpuPowerManager` 原生调用异常保护，修复混显休眠或部分 VBIOS 调用 `nvmlDeviceGetMaxClockInfo` 等接口触发的崩溃退出。
* **默认 `Fn + Esc` 快速呼出主界面（支持自定义）**：通过监听 Clevo DCHU `OutLog` (`Arg001^149`) 默认支持原厂 **`Fn + Esc`** 快速呼出窗口，并支持在设置页自由改绑或清空。
* **设置界面优化与关于卡片**：修复快捷键长文本裁剪问题与录制事件，新增版本与 GitHub 仓库信息卡片。

---

## v1.1.0 (2026-12-06)
* 新增全局快捷键录制（含 `Ctrl+Alt+F1~F5` 预设与冲突检查）、分辨率动态枚举与联动刷新率切换、14 项独立 OSD 过滤开关、首页自定义刷新间隔（`500 ms` ~ `5000 ms`）及中/英/日三语切换（英语与日语界面及文档由 AI 辅助翻译生成）。

---

## v1.0.0 (2026-12-06)
* 初始版本发布：支持 Clevo DCHU 性能模式/双风扇 3 点曲线/充电阈值/键盘背光、独显零唤醒休眠、NVAPI DRS 帧率上限、PawnIO Intel `MSR 0x610` 功耗调节、Win11 `powrprof` 调度及自动化/CLI。
