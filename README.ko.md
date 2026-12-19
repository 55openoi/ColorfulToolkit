# ColorfulToolkit

[简体中文](README.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [변경 내역](CHANGELOG.ko.md)

> [!NOTE]
> **AI 생성 · AI 번역 및 실기 검증 범위 안내**
> * 본 저장소의 소스 코드, 하드웨어 제어 래퍼 및 UI는 주로 **AI의 도움을 받아 작성 및 생성**되었습니다. **영어·일본어·한국어·러시아어 UI와 문서는 AI 자동 번역**으로 제공됩니다.
> * **하드웨어 검증 범위**: 본 도구는 현재 **`COLORFUL P16 23` 모델에서만 실기 테스트 및 검증이 완료**되었습니다. 다른 COLORFUL 시리즈 및 Clevo DCHU 호환 노트북은 범용 인터페이스 지원만 포함되어 있으며 개발자가 직접 실기 테스트를 진행하지 않았습니다. **타 기종에서는 사용자 본인의 책임하에 충분히 테스트한 후 사용하시기 바랍니다.**

[Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit)에서 영감을 받아 **COLORFUL(칠무지개) 게이밍 노트북 및 Clevo DCHU 플랫폼**을 위해 제작된 가볍고 고해상도(High-DPI)를 지원하는 오픈소스 하드웨어 제어 유틸리티입니다. 순정 Control Center 및 `Fn hotkeys and OSD`를 대체합니다.

![ColorfulToolkit 대시보드 미리보기 — 실시간 모니터링, 전원, 그래픽 및 디스플레이 제어](docs/dashboard-preview.jpg)

## 📑 목차
* [✨ 주요 기능](#-주요-기능)
* [📥 설치 및 빌드](#-설치-및-빌드)
* [📄 라이선스 및 면책 조항](#-라이선스-및-면책-조항)

---

## ✨ 주요 기능

* **원클릭 설치 마법사 및 런타임/DCHU 자동 감지 (v1.2.0+)**
  * 약 `6.9 MB` 경량 설치 프로그램(`ColorfulToolkit-v*-Setup.exe`)을 제공하며, 바로 가기 및 `--tray` 시작 프로그램 등록을 지원합니다.
  * **`.NET 10.0 Desktop Runtime (x64)`**, **`PawnIO` 드라이버**, **`DCHU` 서비스** 상태를 자동 감지(다시 검사 지원)하고, 누락된 런타임만 온라인으로 다운로드해 자동 설치합니다.
  * **「공식 Control Center GUI 제거 (DCHU 서비스 및 드라이버 유지)」** 옵션을 통해 중복 UI만 정리하고 `CCDCHUService` / `InsydeDCHU.dll`은 그대로 보존하여 팬 속도·GPU 모드·충전 모드가 비활성화되는 문제를 예방합니다.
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
  * **기본 `Fn + Esc` 빠른 창 열기**: Clevo DCHU `OutLog`(`Arg001^149`) 이벤트를 통해 노트북 순정 Control Center 키(`Fn + Esc`)로 즉시 창을 호출하며, 설정 화면에서 다른 조합 키로 자유롭게 변경 가능.
  * **항목별 OSD 표시 필터**: 14가지 작업별 OSD 표시 여부 개별 설정 지원.
* **자동화, 트레이 절전 최적화 및 CLI**
  * 전원(AC/배터리) 전환 및 게임/프로세스 실행 감지에 따른 자동 프로필 전환·복원.
  * 트레이 최소화 시 페이지 타이머 완전 정지 및 Windows 효율성 모드(EcoQoS) 자동 진입으로 백그라운드 CPU `~0%` 유지.
  * CLI 옵션: `--tray`, `--mode quiet|powersaving|performance|entertainment`, `--gpu-pl <W>`, `--cpu-pl <PL1> <PL2>`, `--cpu-freq <MHz>`, `--refresh <Hz>`.

---

## 📥 설치 및 빌드

### 방법 1: 원클릭 설치 마법사 (권장)
1. [Releases](https://github.com/55openoi/ColorfulToolkit/releases)에서 최신 **`ColorfulToolkit-v*-Setup.exe`**(약 `6.9 MB`)를 다운로드합니다.
2. 설치 마법사가 **`.NET 10.0 Desktop Runtime (x64)`**, **`PawnIO`**, **`DCHU`** 상태를 자동 검사하며 누락된 항목만 선택해 설치합니다.
3. 공식 Control Center가 설치되어 있다면 **「공식 Control Center GUI 제거 (DCHU 서비스 및 드라이버 유지)」** 체크를 유지하여 기반 드라이버 손실 없이 UI만 안전하게 정리할 수 있습니다.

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

## 📄 라이선스 및 면책 조항

본 프로젝트는 [MIT License](LICENSE)를 따릅니다.

1. **AI 생성 및 번역 고지**: 코드와 문서는 주로 AI 지원으로 작성되었으며, 영어·일본어·한국어·러시아어 UI와 문서는 AI 번역 결과물입니다.
2. **검증 범위 및 자체 테스트 안내**: **`COLORFUL P16 23`** 외 기종은 실기 테스트가 이루어지지 않았으므로 타 기종 사용 시 모든 위험은 사용자 본인이 부담합니다.
3. **무보증 ("AS IS")**: EC / DCHU, MSR, NVML / NVAPI 및 Windows 전원/레지스트리를 직접 제어하므로 열 관리 및 데이터 백업에 유의하시기 바랍니다.
4. **비제휴 선언**: 본 도구는 독립 오픈소스 프로젝트이며 COLORFUL, Clevo, NVIDIA, Intel, AMD, Microsoft 또는 Lenovo Legion Toolkit 개발자와 공식적인 관련이 없습니다.
