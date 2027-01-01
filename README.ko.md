# ColorfulToolkit

[English](README.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [변경 내역](CHANGELOG.ko.md)

> [!NOTE]
> **AI 생성 · AI 번역 및 실기 검증 범위 안내**
> * 본 저장소의 소스 코드, 하드웨어 제어 래퍼 및 UI는 주로 **AI의 도움을 받아 작성 및 생성**되었습니다. **영어·일본어·한국어·러시아어 UI와 문서는 AI 자동 번역**으로 제공됩니다.
> * **하드웨어 검증 범위**: 본 도구는 현재 **`COLORFUL P16 23` 모델에서만 실기 테스트 및 검증이 완료**되었습니다. 다른 COLORFUL 시리즈 및 Clevo DCHU 호환 노트북은 범용 인터페이스 지원만 포함되어 있으며 개발자가 직접 실기 테스트를 진행하지 않았습니다. **타 기종에서는 사용자 본인의 책임하에 충분히 테스트한 후 사용하시기 바랍니다.**

[Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit)에서 영감을 받아 **COLORFUL(칠무지개) 게이밍 노트북 및 Clevo DCHU 플랫폼**을 위해 제작된 가볍고 고해상도(High-DPI)를 지원하는 오픈소스 하드웨어 제어 유틸리티입니다. 순정 Control Center 및 `Fn hotkeys and OSD`를 대체합니다.

![ColorfulToolkit 대시보드 미리보기 — 실시간 모니터링, 전원, 그래픽 및 디스플레이 제어](docs/dashboard-preview.jpg)

## 📑 목차
* [✨ 주요 기능](#-주요-기능)
* [📖 페이지별 기능 안내 및 주의사항](#-페이지별-기능-안내-및-주의사항)
* [📥 설치 및 빌드](#-설치-및-빌드)
* [📂 디렉터리 구조](#-디렉터리-구조)
* [📄 라이선스 및 감사](#-라이선스-및-감사)
* [⚠️ 면책 조항 (Disclaimer)](#-면책-조항-disclaimer)

---

## ✨ 주요 기능

* **원클릭 설치 마법사 및 런타임/DCHU 자동 감지 (v1.2.0+)**
  * 설치 마법사(`ColorfulToolkit-v*-Setup.exe`, 구버전 `FnKey v6.25.2.0` 내장)를 제공하며 바로 가기 및 `--tray` 시작 프로그램 등록을 지원합니다.
  * **`.NET 10.0 Desktop Runtime (x64)`**, **`PawnIO`**, **`FnKey`**, **`DCHU` 서비스** 상태를 자동 감지(다시 검사 지원)하고 누락된 구성 요소만 선택 설치합니다.
  * **「공식 Control Center GUI 제거 (DCHU 서비스 및 드라이버 유지)」** 옵션을 통해 중복 UI만 정리하고 `CCDCHUService` / `InsydeDCHU.dll`은 그대로 보존합니다.
* **자동 기종 감지**
  * SMBIOS / WMI를 통해 제조사, 모델명, 메인보드, BIOS, CPU(Intel / AMD), GPU 자동 인식(`COLORFUL P16`, `P15 / X15 / X17`, `G15 / G16 / EVOL`, `MEOW` 및 Clevo ODM).
* **대시보드 실시간 모니터링(CPU 코어 전압 포함) 및 해상도 / 주사율 전환**
  * 상단 `CPU | GPU` 상태 카드의 폴링 주기를 **500 ms ~ 5000 ms** 범위에서 선택 가능하며, CPU 사용률·클럭·온도·전력·**코어 전압**(`MSR 0x198` / 센서) 및 팬 속도를 표시합니다.
  * 디스플레이가 지원하는 모든 32비트 **화면 해상도** 및 **주사율**(`60 / 120 / 144 / 165 / 240 Hz` 등)을 동적으로 나열하며 해상도 변경 시 주사율 목록을 자동 동기화합니다.
* **성능 모드 및 듀얼 팬 온도 곡선**
  * Clevo EC 4단계 성능 모드(조용함 / 절전 / 성능 / 엔터테인먼트).
  * 자동 제어 / 최대 속도 / CPU · GPU 3포인트 드래그 방식 팬 곡선 편집기.
  * 배터리 보호 충전 임계값(시작/중지 % 설정 및 100% 완충 버튼).
* **GPU MUX 전환, 무각성(Zero-Wake) dGPU 절전 및 드라이버 FPS 상한**
  * 하이브리드 / dGPU 직결 / 내장 GPU 전용 전환(재부팅 안내 포함).
  * `CfgMgr32`(`DEVPKEY_Device_PowerData`)로 dGPU를 깨우지 않고 `D0 / D3` 상태 확인, 장치 노드 재설정 절전, 재부팅 없는 dGPU 비활성화/활성화 및 GPU 점유 프로세스 확인/종료 지원.
  * vBIOS 전력 제한을 우회하여 발열과 소비 전력을 효과적으로 낮추는 NVIDIA **NVAPI DRS 전역 최대 FPS 제한**.
* **CPU 전력 제한 및 Windows 스케줄링 튜닝**
  * Win11 메모리 무결성(HVCI)과 호환되는 서명된 `PawnIO` + `IntelMSR.bin`(`0x610` PL1 / PL2 / Tau 읽기·쓰기 및 BIOS 잠금 감지).
  * Windows 기본 `powrprof` 터보 부스트 정책, 최대 CPU 상태 %, 최대 주파수 MHz, EPP, 코어 파킹 해제, HAGS 및 Hypervisor 제어.
* **맞춤형 전역 단축키(`Fn + Esc` 빠른 실행 포함) 및 항목별 OSD**
  * 전체 화면 게임을 방해하지 않는 클릭 통과형 Win11 스타일 오버레이(`WS_EX_TRANSPARENT | WS_EX_NOACTIVATE`).
  * **기본 `Fn` 단축키 및 녹음**: 기본 **`Fn + Esc`**(창 호출), **`Fn + F1`**(터치패드 전환), **`Fn + F10`**(카메라 전환)을 지원하며 설정에서 원하는 조합 키로 변경할 수 있습니다.
  * **업데이트 확인 및 원클릭 설치 (v1.3.0+)**: 시작 시 1회 자동 확인(새 버전 발견 시에만 알림) 및 설정 화면 수동 확인·자동 설치를 지원합니다.
  * **항목별 OSD 표시 필터**: 14가지 작업별 OSD 표시 여부 개별 설정 지원.
* **자동화, 트레이 절전 최적화 및 CLI**
  * 전원(AC/배터리) 전환 및 게임/프로세스 실행 감지에 따른 자동 프로필 전환·복원.
  * 트레이 최소화 시 페이지 타이머 완전 정지 및 Windows 효율성 모드(EcoQoS) 자동 진입으로 백그라운드 CPU `~0%` 유지.
  * CLI 옵션: `--tray`, `--mode quiet|powersaving|performance|entertainment`, `--gpu-pl <W>`, `--cpu-pl <PL1> <PL2>`, `--cpu-freq <MHz>`, `--refresh <Hz>`.

---

## 📖 페이지별 기능 안내 및 주의사항

### 1. 대시보드 (홈)
* **실시간 모니터링 및 주기**: CPU / GPU 사용률, 클럭, 온도, 전력, **CPU 코어 전압**, 팬 속도를 표시하며 우측 상단에서 폴링 주기를 조절할 수 있습니다(기본 `1500 ms`). 하이브리드 모드에서 dGPU가 `D3` 절전 상태일 때는 NVML 폴링을 자동 일시 중지합니다.
* **디스플레이 설정**: 홈 화면에서 내장 디스플레이 해상도와 지원 주사율을 즉시 전환할 수 있습니다.
* **GPU 동작 모드 및 dGPU 절전/비활성화**: 하이브리드와 dGPU 직결 전환 후에는 재부팅이 필요합니다. **dGPU 절전/비활성화는 하이브리드(MSHybrid) 모드에서만 사용하세요.** dGPU 직결 모드에서 비활성화하면 화면이 검은색으로 변할 수 있습니다.

### 2. 전력 및 주파수
* **CPU PL1 / PL2 (`PawnIO` `MSR 0x610`)**: Win11 HVCI가 켜진 상태에서도 안전하게 전력 제한을 읽고 씁니다. BIOS에서 Lock 비트가 설정되었거나 AMD Ryzen 플랫폼인 경우 아래 **Windows 프로세서 스케줄링**을 사용하세요.
* **Windows 프로세서 스케줄링**: Intel / AMD 모두 지원하는 `powrprof` 제어(터보 부스트, 최대 CPU 상태 %, 최대 주파수 제한 MHz, EPP)를 제공합니다.
* **NVIDIA FPS 제한 (`NVAPI DRS`)**: vBIOS에서 `NVML` 전력 제한이 잠긴 노트북에서도 전역 FPS 상한으로 발열과 팬 소음을 효과적으로 낮출 수 있습니다.

### 3. 팬 및 곡선
* CPU / GPU 각각 **자동 제어**, **최대 속도**, **사용자 지정 3포인트 온도 곡선**을 지원하며, 고온에서는 Clevo EC 안전 보호 로직이 우선 동작합니다.

### 4. 키보드 및 배터리
* 키보드 백라이트 밝기·효과·RGB 프리셋·자동 소등 타이머, 배터리 충전 보호 임계값(`InsydeDCHU`), 하드웨어 스위치(카메라, Fn 잠금, Win 키, Win/Fn 전환)를 제어합니다.

### 5. 자동화
* AC / 배터리 전원 전환 또는 게임·앱 실행/종료 시 프로필을 자동으로 전환하고 복원합니다.

### 6. 설정 및 OSD
* 순정 `Fn hotkeys and OSD`를 대체하는 항목별 OSD 필터, 전역 단축키 녹음(기본 `Fn + Esc`, 절전 복귀·잠금 해제 후 자동 재연결), HAGS / Hypervisor 전환(재부팅 필요)을 지원합니다.
* **순정 Control Center GUI 충돌 방지**: 설치 마법사의 **「공식 Control Center GUI 제거 (DCHU 서비스 및 드라이버 유지)」** 옵션을 사용하거나 순정 앱을 완전히 종료하세요. **Windows 설정에서 Control Center를 통째로 제거하면 `CCDCHUService` / `InsydeDCHU.dll`도 함께 삭제되어 팬 속도, GPU 모드, 충전 모드가 비활성화됩니다.**
* **⚠️ 중요 — Microsoft Store에서 `FnKey`를 업데이트하지 마세요**: 최신 버전(`7.103.2.0` 등)에는 `CC40.exe` GUI와 트레이 아이콘이 다시 포함됩니다. 내장된 구버전 `FnKey v6.25.2.0`을 유지하려면 Microsoft Store 자동 업데이트를 끄는 것을 권장합니다.

---

## 📥 설치 및 빌드

### 방법 1: 원클릭 설치 마법사 (권장)
1. [Releases](https://github.com/55openoi/ColorfulToolkit/releases)에서 최신 **`ColorfulToolkit-v*-Setup.exe`**(약 `61 MB`, 구버전 `FnKey v6.25.2.0` 내장)를 다운로드합니다.
2. 설치 마법사가 **`.NET 10.0 Desktop Runtime (x64)`**, **`PawnIO`**, **`FnKey`**, **`DCHU`** 상태를 자동 검사하며 누락된 항목만 선택해 설치합니다.
3. **「공식 Control Center GUI 제거 (DCHU 서비스 및 드라이버 유지)」** 체크를 유지하여 기반 드라이버 손실 없이 UI만 안전하게 정리할 수 있습니다(Store `FnKey` 자동 업데이트 해제 권장).

### 방법 2: 무설치 포터블 / 소스 빌드
1. **OS**: Windows 10 / Windows 11 (x64), 관리자 권한 필요.
2. **제조사 드라이버**: Clevo `AcpiBridge`(`ACPI\CLV0001` / `CLV0002`), `InsydeDCHU.dll`, `CCDCHUService`가 설치되어 있어야 합니다(Windows 설정에서 Control Center를 통째로 제거하면 DCHU 서비스도 삭제되므로 주의하세요).
3. **선택 드라이버(CPU MSR)**: Intel `MSR 0x610` 전력 및 `0x198` 전압 읽기에는 서명된 [PawnIO](https://pawnio.eu/)(HVCI 호환)가 필요합니다.
4. **SDK**: [.NET 10 SDK (Windows x64)](https://dotnet.microsoft.com/download/dotnet/10.0) (설치 파일 빌드 시 Inno Setup 7 필요).

```powershell
# .\dist\ 로 Release 빌드 생성
.\build.ps1

# .\installer\out\ 로 설치 마법사 빌드
.\installer\build-installer.ps1
```

---

## 📂 디렉터리 구조

```text
ColorfulToolkit/
├── P16Toolkit.sln
├── build.ps1
├── installer/
│   ├── ColorfulToolkit.iss               # Inno Setup 설치 마법사 스크립트(런타임 검사 및 구버전 FnKey 포함)
│   ├── build-installer.ps1               # 설치 파일 빌드 스크립트
│   └── licenses/                         # 다국어 MIT 라이선스 파일
├── CHANGELOG.md / CHANGELOG.en.md / CHANGELOG.ja.md / CHANGELOG.ko.md / CHANGELOG.ru.md
├── README.md / README.zh-CN.md / README.ja.md / README.ko.md / README.ru.md
├── docs/
│   └── dashboard-preview.jpg
└── src/
    └── P16Toolkit.App/
        ├── App.xaml(.cs)                 # 단일 인스턴스 IPC, EcoQoS 절전, 시작 업데이트 확인, CLI
        ├── app.manifest
        ├── P16Toolkit.App.csproj
        ├── Assets/                       # app.ico / app.png
        ├── Models/
        │   └── ToolkitConfig.cs          # 설정, 자동화 규칙 및 단축키 모델
        ├── Resources/
        │   └── Strings.*.xaml            # XAML 동적 리소스 사전(5개 언어)
        ├── Hardware/
        │   ├── DeviceModelService.cs     # SMBIOS / CPU / GPU 모델 감지
        │   ├── InsydeDchuBridge.cs       # Clevo InsydeDCHU 래퍼
        │   ├── DgpuPowerManager.cs       # 무각성 dGPU D0/D3 모니터링 및 절전/비활성화
        │   ├── NvidiaNvmlBridge.cs       # NVML 텔레메트리 + NVAPI DRS FPS/전력 제어
        │   ├── PawnIoMsrBridge.cs        # PawnIO IntelMSR 0x610 전력 제한 및 0x198 전압
        │   ├── WindowsPowerBridge.cs     # powrprof / HAGS / Hypervisor 제어
        │   ├── DisplayAndSystemBridge.cs # 해상도/주사율 전환, WMI, 터치패드
        │   └── LibreMonitorService.cs    # LibreHardwareMonitorLib 보조 센서
        ├── Services/
        │   ├── LocalizationService.cs    # 런타임 다국어 엔진
        │   ├── ToolkitRuntime.cs
        │   ├── OsdService.cs
        │   ├── HotkeyService.cs          # 전역 단축키 및 OutLog (Fn+Esc / F1 / F10) 감지
        │   ├── AutomationService.cs
        │   ├── TrayService.cs
        │   ├── ConfigService.cs
        │   ├── UpdateService.cs          # GitHub Releases 업데이트 확인 및 다운로드
        │   └── CliHandler.cs
        └── Views/
            ├── MainWindow.xaml(.cs)
            ├── CompatibilityWindow.xaml(.cs) # 호환성 안내 대화상자
            ├── UpdateWindow.xaml(.cs)    # 업데이트 내역 및 설치 대화상자
            ├── OsdWindow.xaml(.cs)
            └── Pages/                    # 대시보드 / 전력 / 팬 / 키보드 / 자동화 / 설정 & PagePollingGuard
```

---

## 📄 라이선스 및 감사

본 프로젝트는 [MIT License](LICENSE)를 따릅니다.

* UI 프레임워크: [WPF-UI](https://github.com/lepoco/wpfui)
* 하드웨어 모니터링: [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
* 커널 하드웨어 접근: [PawnIO](https://pawnio.eu/) & [PawnIO.Modules](https://github.com/namazso/PawnIO.Modules)
* Clevo DCHU 오픈소스 연구 참고([p15-control](https://github.com/yctfjsdjb/p15-control) 등)

---

## ⚠️ 면책 조항 (Disclaimer)

1. **AI 생성 및 번역 안내**: 본 저장소의 코드와 문서는 주로 AI의 도움을 받아 작성되었으며, 한국어를 포함한 비중국어 번역은 AI 자동 번역으로 일부 어색한 표현이 포함될 수 있습니다.
2. **실기 검증 범위 및 자체 테스트 안내**: 본 프로그램은 **`COLORFUL P16 23` 모델에서만 실기 테스트가 완료**되었습니다. 다른 COLORFUL(`X15 / X17 / P15 / G15 / G16 / EVOL / MEOW`) 및 Clevo ODM 기종은 범용 호환 코드만 포함되어 있으므로 **타 기종에서는 사용자 본인의 책임하에 충분히 테스트한 후 사용하시기 바랍니다**.
3. **하드웨어 조작 위험("AS IS")**: 본 소프트웨어는 어떠한 보증 없이 "있는 그대로" 제공됩니다. EC/DCHU, PawnIO MSR, NVML/NVAPI, 장치 노드 및 전원/부팅 설정을 직접 수정하므로 과열, 블루스크린(BSOD), 화면 무출력, 데이터 손실 등에 대해 개발자는 책임지지 않습니다. 작업 전 중요 데이터를 백업하세요.
4. **비공식 오픈소스 안내**: 본 도구는 독립적인 커뮤니티 오픈소스 프로젝트이며 COLORFUL, Clevo, NVIDIA, Intel, AMD, Microsoft 또는 Lenovo Legion Toolkit 제작자와 무관합니다.
