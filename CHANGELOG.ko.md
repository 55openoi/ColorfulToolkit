# 변경 내역 (Changelog)

[简体中文](CHANGELOG.md) | [English](CHANGELOG.en.md) | [日本語](CHANGELOG.ja.md) | [한국어](CHANGELOG.ko.md) | [Русский](CHANGELOG.ru.md) | [README로 돌아가기](README.ko.md)

> [!NOTE]
> **AI 생성 · AI 번역 및 실기 검증 범위 안내**
> * 본 프로젝트와 변경 내역은 주로 **AI의 지원을 받아 작성 및 정리**되었습니다. **본 한국어 문서(`CHANGELOG.ko.md`)를 포함한 영어·일본어·한국어·러시아어 UI 사전, README 및 변경 내역은 모두 AI 자동 번역으로 생성**되었으며, 세부 표현은 소스 코드 및 간체 중국어 원문을 기준으로 합니다.
> * **하드웨어 검증 범위**: 본 유틸리티는 **`COLORFUL P16 23` 모델에서만 실기 테스트가 완료**되었습니다. 다른 COLORFUL 및 Clevo DCHU 호환 노트북은 개발자가 직접 실기 테스트를 진행하지 않았으므로 사용자 본인의 책임하에 테스트 후 사용하시기 바랍니다.

---

## v1.3.1 (2027-01-01)

### ⌨️ 터치패드 / 카메라 단축키 추가 및 구버전 `FnKey` 내장
* **터치패드 및 카메라 단축키 추가**: 기본 **`Fn + F1`**(터치패드 전환)과 **`Fn + F10`**(카메라 전환) 단축키를 추가했습니다(OSD 알림 및 키 재지정 지원).
* **설치 프로그램에 구버전 `FnKey`(`v6.25.2.0`) 내장**: `CLEVOCO.FnhotkeysandOSD` 미설치 시 선택 설치할 수 있어 Control Center GUI 없이도 `Fn + Esc` / `Fn + F1` / `Fn + F10`을 바로 사용할 수 있습니다.
  * **⚠️ 주의: Microsoft Store를 통해 `FnKey`(`CLEVOCO.FnhotkeysandOSD`)를 최신 버전(`7.103.2.0` 등)으로 업데이트하지 마세요.** 최신 버전에는 `CC40.exe` 그래픽 인터페이스와 트레이 아이콘이 다시 포함되어 충돌이 발생하므로 Store 자동 업데이트를 끄는 것을 권장합니다.

---

## v1.3.0 (2026-12-27)

### 🔧 `Fn + Esc` 복원 및 업데이트 확인 기능 추가
* **`FnKey`(`CLEVOCO.FnhotkeysandOSD`) 유지**: 설치 마법사의 공식 Control Center GUI 제거 목록에서 `FnhotkeysandOSD`를 제외하여 `OutLog`가 `Fn + Esc`(`Arg001^149`) 이벤트를 계속 수신할 수 있도록 수정했습니다.
* **버전 업데이트 확인 및 원클릭 설치 추가**:
  * 시작 시 1회 자동 확인을 수행해 새 버전이 있을 때만 변경 내역 팝업을 표시합니다(설정에서 켜기/끄기 가능).
  * 설정 화면에 **「업데이트 확인」** 버튼을 추가하여 최신 설치 파일 다운로드 및 자동 업그레이드를 지원합니다.

---

## v1.2.1 (2026-12-19)

### ⚡ CPU 코어 전압 모니터링 및 Control Center GUI 정리 기능
* **CPU 코어 전압 실시간 표시 추가**: 대시보드 CPU 모니터링 패널에 코어 전압 항목을 추가했습니다(`PawnIO`를 통해 Intel `MSR 0x198` `IA32_PERF_STATUS`를 읽으며, 미지원 환경에서는 `LibreHardwareMonitor` 전압 센서로 대체됩니다).
* **설치 마법사에 공식 Control Center GUI 제거 옵션 추가**:
  * 설치 마법사에 **DCHU 서비스·드라이버 감지 표시**를 추가하고, 공식 Control Center UWP 그래픽 인터페이스만 제거하면서 **`CCDCHUService` / `DCHUService` 및 `InsydeDCHU.dll` 드라이버는 그대로 유지**하는 옵션을 제공합니다. 사용자가 제어 센터를 직접 삭제할 때 DCHU 기반 서비스까지 함께 지워져 팬 속도·GPU 모드·충전 모드가 비활성화되는 문제를 방지합니다.
* **vBIOS 전력 / 코어 클럭 잠금에 「기본값 복원」 버튼 추가**: 「전력 및 주파수」 페이지의 GPU vBIOS 카드에 **기본값 복원** 버튼을 추가하여 원클릭으로 GPU 클럭 잠금 해제 및 기본 NVML 전력 상한과 슬라이더 기본값을 복구할 수 있습니다.

---

## v1.2.0 (2026-12-16)

### 📦 설치 마법사 전환 및 단축키 호출 버그 수정
* **압축 해제 방식에서 원클릭 설치 마법사로 개선**: 번거로운 수동 압축 해제 대신 약 `6.9 MB`의 경량 설치 프로그램을 제공하며, 바로 가기 생성과 `--tray` 시작 프로그램 등록을 한 번에 설정할 수 있습니다.
* **런타임 실시간 감지 및 선택 설치**: **`.NET 10.0 Desktop Runtime (x64)`** 및 **`PawnIO` 드라이버** 설치 버전을 자동 감지하며(다시 검사 지원), 누락되어 선택된 항목만 온라인으로 다운로드해 자동 설치합니다.
* **단축키 호출 무반응 등 안정성 수정**:
  * `Fn + Esc` 감지를 개선해 절전 복귀·잠금 해제 후에도 자동 재연결되도록 하고, 창 전면 활성화 로직을 보강해 단축키가 먹통이 되거나 창이 뒤로 숨는 문제를 해결했습니다(`DashboardPage` 스레드 예외 및 트레이 경합 포함).
* **호환성 안내 대화상자**: 비 COLORFUL / Clevo 및 `InsydeDCHU` 미지원 기기에서 실행 시 "다시 표시 안 함" 또는 계속 진행을 선택할 수 있는 안내 창을 표시합니다.

---

## v1.1.3 (2026-12-08)

### 🚀 CPU 최대 주파수 제한 및 UI 개선
* **Windows `PROCFREQMAX` GUID 수정**: `WindowsPowerBridge`의 GUID 오타를 수정해 `PROCFREQMAX`(P-코어/전체), `PROCFREQMAX1`(E-코어), `PROCFREQMAX2`의 AC/DC 설정이 정상 기록되고 활성 전원 옵션에 즉시 반영되도록 개선했습니다(비하이브리드 CPU 호환).
* **전력 및 클럭 화면 개선**:
  * `최대 주파수 제한` 슬라이더를 **`제한 없음` + `0.8 ~ 6.0 GHz`**로 확장하고 슬라이더·헤더 상태·OSD·대시보드 툴팁을 모두 **`GHz` 단위**로 통일했으며 텍스트 잘림을 방지했습니다.
  * 빠른 프리셋(`2.3 / 3.0 / 3.5 / 4.0 GHz` / `끄기`)과 개별 **주파수 적용** 버튼을 추가했습니다.
* **자동화, CLI 및 버전 업데이트**: AC/배터리 및 프로세스 규칙에 **CPU 최대 주파수 (MHz)** 설정 및 종료 복원을 추가하고 `--cpu-freq <MHz>` CLI 플래그를 도입했으며 버전을 `v1.1.3`으로 업데이트했습니다.

---

## v1.1.2 (2026-12-07)

### ⚡ 백그라운드 CPU 및 메모리 사용량 최적화
* **트레이 대기 자동 절전 및 Windows 효율성 모드(`EcoQoS`)**:
  * `--tray` 무음 실행, 창 최소화 또는 트레이로 닫기 시(`App` / `MainWindow` / `ToolkitRuntime`) 자동으로 `IsBackgroundSuspended`를 활성화하고 `SetProcessInformation(ProcessPowerThrottlingClass)`를 통해 Windows 효율성 모드로 전환합니다. 동시에 `LibreHardwareMonitor` 및 `NVML` 핸들을 해제하고 진행 중이던 샘플링 정리 후 2단계 Working Set 메모리 정리를 수행합니다.
  * 트레이 또는 `Fn + Esc`로 주 창을 다시 열면 즉시 효율성 모드와 절전 상태를 해제하고 실시간 모니터링을 재개합니다.
* **숨김/종료 후 좀비 타이머 및 이벤트 메모리 누수 해결**:
  * `PagePollingGuard`를 도입하여 `DashboardPage`, `FanControlPage`, `PowerControlPage`의 `DispatcherTimer` 생명주기를 통합 관리함으로써 비동기 로딩 완료 전 페이지를 전환하거나 창을 숨길 때 백그라운드에서 타이머가 계속 동작하던 문제를 수정했습니다.
  * 창 숨김/종료 시 각 페이지의 정적 이벤트(`StateChanged`, `HotkeysChanged`, `LanguageChanged`, `HostDeactivating`) 구독을 해제하고 `RootNav` 탐색 캐시를 비워, 닫힌 `MainWindow` 인스턴스가 GC에 의해 정상 회수되도록 개선했습니다.
* **160 ms 타이머 폴링을 온디맨드 키보드 훅으로 교체**:
  * `HotkeyService`에서 `160 ms`마다 `GetKeyState`를 조회하던 타이머를 제거하고, OSD 및 Caps/Num Lock 알림이 켜져 있을 때만 `WH_KEYBOARD_LL` 로우레벨 키보드 훅을 등록하여 실제 키 입력 시에만 동작하도록 변경했습니다(대기 중 주기적 깨움 없음).
* **프로세스 자동화 Win32 네이티브 스냅샷 전환 및 조건부 중지**:
  * `AutomationService`는 활성화된 프로세스 규칙이 없을 때 스캔 타이머를 완전히 정지합니다. 규칙이 활성화된 경우(`4 s` 주기) `Process.GetProcesses()` 대신 네이티브 `CreateToolhelp32Snapshot` / `Process32FirstW` / `Process32NextW`를 사용하여 매 주기 대량의 관리되는 `Process` 객체 및 핸들 할당을 제거했고, 규칙 저장/삭제 즉시 감시 상태를 반영합니다.
* **하드웨어 브리지 WMI 객체 해제 수정 및 경량 조회**:
  * `DgpuPowerManager`의 `ManagementObject`에 `using` 명시적 해제를 추가하고 GPU 미탐지 시 반복 WMI 열거를 30초 간격으로 제한했습니다.
  * 대시보드 고빈도 배터리 조회(`DisplayAndSystemBridge.ReadBattery(includeWmiDetails: false)`)를 할당 없는 `GetSystemPowerStatus`(`WindowsPowerBridge.GetQuickBatteryStatus`) 경로로 전환하고 WMI 상세 조회는 ‘키보드 및 장치’ 페이지로 한정했으며, 해상도 목록에 10초 캐시를 적용했습니다.
  * `LibreMonitorService.Sample(allowOpen: false)`를 통해 백그라운드 일시 중지 상태에서 하드웨어 핸들이 다시 열리지 않도록 방지했습니다.
* **로컬 테스트 결과**: 창 열기/닫기 3회 반복 및 8초 백그라운드 유휴 테스트에서 닫힌 모든 `MainWindow` 인스턴스가 GC에 의해 회수되었으며, 8초 누적 CPU 시간 약 `0.0312 s`(약 `0%` CPU), 전용 메모리(`-88 KB / 8s`)로 안정 유지됨을 확인했습니다.

### 🌐 한국어(`한국어`) 및 러시아어(`Русский`) 다국어 정식 지원
* **한국어(`ko-KR`)** 및 **러시아어(`ru-RU`)** 전체 로컬라이제이션 추가(**UI 및 문서는 AI 번역으로 생성**):
  * `Strings.ko-KR.xaml` / `Strings.ru-RU.xaml`(각 225개 UI 키) 및 `LocalizationService` 런타임 사전 `KoStrings` / `RuStrings`(각 364개 항목)를 추가하여 기존 중·영·일 사전과 100% 일치 검증을 마쳤습니다.
  * `시스템 언어 따라가기(Auto)`에서 한국어·러시아어 OS 자동 감지 및 ‘설정 및 OSD -> 표시 언어’ 실시간 전환(트레이 메뉴 즉시 반영)을 지원합니다.
  * [README.ko.md](README.ko.md), [README.ru.md](README.ru.md) 및 다국어 변경 내역을 추가/업데이트했습니다.

---

## v1.1.1 (2026-12-07)
* **`ColorfulToolkit`으로 정식 명칭 통합**: 실행 파일(`ColorfulToolkit.exe`), 창 제목, 트레이 아이콘, 시작 작업 스케줄러, 단일 인스턴스 파이프 및 설정 디렉터리(`%LOCALAPPDATA%\ColorfulToolkit`, 기존 `P16Toolkit` 설정 자동 마이그레이션)를 통합했습니다.
* **NVIDIA NVML 시작 및 절전 복귀 크래시 수정**: 하이브리드 dGPU 절전 중이거나 `nvmlDeviceGetMaxClockInfo` 등을 지원하지 않는 VBIOS 환경에서의 네이티브 예외 보호를 강화했습니다.
* **기본 `Fn + Esc` 빠른 창 열기 단축키(사용자 지정 가능)**: Clevo DCHU `OutLog`(`Arg001^149`) 이벤트를 수신하여 **`Fn + Esc`** 로 창을 즉시 불러올 수 있으며, 설정에서 자유롭게 변경/해제할 수 있습니다.
* **설정 UI 수정 및 버전 정보 카드**: 긴 단축키 레이블 잘림 및 키 녹화 문제를 수정하고 버전·GitHub 저장소 정보 카드를 추가했습니다.

---

## v1.1.0 (2026-12-06)
* 전역 단축키 녹화(`Ctrl+Alt+F1~F5` 기본값 및 충돌 검사), 동적 해상도 및 주사율 연동 전환, 14개 항목별 OSD 필터, 대시보드 새로 고침 간격(`500 ms` ~ `5000 ms`) 및 중/영/일 3개 언어 전환(영/일은 AI 번역)을 추가했습니다.

---

## v1.0.0 (2026-12-06)
* 최초 릴리스: Clevo DCHU 성능 모드, 듀얼 팬 3포인트 곡선, 배터리 충전 임계값, 키보드 백라이트, 무각성 dGPU 절전 제어, NVAPI DRS FPS 제한, PawnIO Intel `MSR 0x610` 전력 제한, Windows `powrprof` 튜닝, 자동화 및 CLI 지원.
