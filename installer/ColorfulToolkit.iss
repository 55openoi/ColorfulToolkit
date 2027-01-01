; ColorfulToolkit Lightweight Online Installer (Inno Setup 7 Unicode)
; Bundles ColorfulToolkit (~6 MB) + detects/selects & downloads missing runtimes on demand.

#ifndef AppVersion
  #define AppVersion "1.3.1"
#endif

#ifndef StageDir
  #define StageDir "stage"
#endif

#ifndef OutDir
  #define OutDir "out"
#endif

#define AppName "ColorfulToolkit"
#define AppPublisher "ColorfulToolkit Contributors"
#define AppURL "https://github.com/55openoi/ColorfulToolkit"
#define AppExeName "ColorfulToolkit.exe"
#define DotNetInstaller "windowsdesktop-runtime-10.0-win-x64.exe"
#define PawnIoInstaller "PawnIO_setup.exe"
#define DotNetUrl "https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe"
#define PawnIoUrl "https://github.com/namazso/PawnIO.Setup/releases/latest/download/PawnIO_setup.exe"

[Setup]
AppId={{8F7B2E1A-5C6D-4A9E-8F10-3D4C5E6F7A89}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
AppUpdatesURL={#AppURL}/releases
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
AllowNoIcons=yes
OutputDir={#OutDir}
OutputBaseFilename=ColorfulToolkit-v{#AppVersion}-Setup
SetupIconFile=..\src\P16Toolkit.App\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern dynamic
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
ShowLanguageDialog=yes
UsePreviousLanguage=no
AppMutex=Local\ColorfulToolkit_SingleInstance_v1
CloseApplications=force
RestartApplications=no
MinVersion=10.0.17763

[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"; LicenseFile: "licenses\LICENSE.zh-CN.txt"
Name: "english"; MessagesFile: "compiler:Default.isl"; LicenseFile: "..\LICENSE"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"; LicenseFile: "licenses\LICENSE.ja-JP.txt"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"; LicenseFile: "licenses\LICENSE.ko-KR.txt"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"; LicenseFile: "licenses\LICENSE.ru-RU.txt"

[CustomMessages]
; --- Simplified Chinese ---
chinesesimp.TypeStandard=标准安装（推荐：主程序 + 仅下载缺失运行库）
chinesesimp.TypeMinimal=仅安装 ColorfulToolkit 主程序
chinesesimp.TypeFull=完整安装（联网下载全部选中运行库）
chinesesimp.TypeCustom=自定义选择运行库
chinesesimp.CompMain=ColorfulToolkit 主程序 (v{#AppVersion})
chinesesimp.CompDotNet=.NET 10.0 桌面运行库 (x64)
chinesesimp.CompPawnIo=PawnIO 内核驱动 (CPU PL1/PL2 功耗限制支持)
chinesesimp.CompFnKey=旧版 FnKey 热键组件 (v6.25.2.0 · Fn+Esc/F1/F10 支持)
chinesesimp.StatusInstalledFmt= [已安装 v%s]
chinesesimp.StatusInstalled= [已安装]
chinesesimp.StatusMissingDotNet= [未检测到 · 勾选后在线下载 ~57 MB]
chinesesimp.StatusMissingPawnIo= [未检测到 · 勾选后在线下载 ~3.3 MB]
chinesesimp.StatusMissingFnKey= [未检测到 · 内置安装]
chinesesimp.EnvSummaryFmt=本机运行库检测：.NET 10.0 (%s)  |  PawnIO (%s)  |  DCHU (%s)
chinesesimp.EnvOk=已安装
chinesesimp.EnvMissing=未安装
chinesesimp.BtnRecheck=重新检测运行库(&R)
chinesesimp.DownloadTitle=正在下载所选运行库
chinesesimp.DownloadDesc=正在从官方源获取选中的运行库安装包，请稍候...
chinesesimp.DownloadFailPrompt=运行库下载失败：%s%n%n是否跳过下载并仅安装 ColorfulToolkit 主程序？%n（选择“是”跳过运行库继续安装，“否”返回上一步重试）
chinesesimp.TaskDesktop=创建桌面快捷方式(&D)
chinesesimp.TaskAutoStart=开机自动后台启动并最小化到托盘(&A)
chinesesimp.TaskGroupOptimize=兼容性与冲突清理:
chinesesimp.TaskRemoveCcGui=卸载官方 Control Center 图形界面（保留 DCHU 底层服务与驱动）(&C)
chinesesimp.RemovingCcGui=正在清理官方 Control Center 图形界面（保留 DCHU 底层服务）...
chinesesimp.InstallingDotNet=正在安装 .NET 10.0 桌面运行库 (x64)，请稍候...
chinesesimp.InstallingPawnIo=正在安装 PawnIO 内核驱动...
chinesesimp.InstallingFnKey=正在安装旧版 FnKey 热键组件 (v6.25.2.0)...
chinesesimp.CreatingAutoStart=正在配置开机自启任务...
chinesesimp.LaunchApp=运行 {#AppName}

; --- English ---
english.TypeStandard=Standard installation (Recommended: App + missing runtimes)
english.TypeMinimal=ColorfulToolkit application only
english.TypeFull=Full installation (download & install all runtimes)
english.TypeCustom=Custom runtime selection
english.CompMain=ColorfulToolkit Application (v{#AppVersion})
english.CompDotNet=.NET 10.0 Desktop Runtime (x64)
english.CompPawnIo=PawnIO Kernel Driver (CPU PL1/PL2 MSR support)
english.CompFnKey=Legacy FnKey Hotkey Component (v6.25.2.0 · Fn+Esc/F1/F10)
english.StatusInstalledFmt= [Installed v%s]
english.StatusInstalled= [Installed]
english.StatusMissingDotNet= [Not found - downloads ~57 MB]
english.StatusMissingPawnIo= [Not found - downloads ~3.3 MB]
english.StatusMissingFnKey= [Not found - bundled]
english.EnvSummaryFmt=Runtime Check: .NET 10.0 (%s)  |  PawnIO (%s)  |  DCHU (%s)
english.EnvOk=Installed
english.EnvMissing=Missing
english.BtnRecheck=&Re-check Runtimes
english.DownloadTitle=Downloading Selected Runtimes
english.DownloadDesc=Downloading the selected runtime installers from official sources, please wait...
english.DownloadFailPrompt=Runtime download failed: %s%n%nSkip downloading runtimes and continue installing ColorfulToolkit?%n(Click Yes to skip runtimes, or No to go back and retry)
english.TaskDesktop=Create a &desktop shortcut
english.TaskAutoStart=Launch minimized to system tray at Windows &startup
english.TaskGroupOptimize=Compatibility & Cleanup:
english.TaskRemoveCcGui=Uninstall official &Control Center GUI (keep DCHU service & drivers)
english.RemovingCcGui=Removing official Control Center GUI (preserving DCHU service)...
english.InstallingDotNet=Installing .NET 10.0 Desktop Runtime (x64), please wait...
english.InstallingPawnIo=Installing PawnIO Kernel Driver...
english.InstallingFnKey=Installing Legacy FnKey Component (v6.25.2.0)...
english.CreatingAutoStart=Configuring startup task...
english.LaunchApp=Launch {#AppName}

; --- Japanese ---
japanese.TypeStandard=標準インストール（推奨：本体＋不足ランタイムをオンライン導入）
japanese.TypeMinimal=ColorfulToolkit 本体のみインストール
japanese.TypeFull=フルインストール（すべてのランタイムをダウンロード）
japanese.TypeCustom=カスタム選択
japanese.CompMain=ColorfulToolkit 本体 (v{#AppVersion})
japanese.CompDotNet=.NET 10.0 デスクトップ ランタイム (x64)
japanese.CompPawnIo=PawnIO カーネルドライバー (CPU PL1/PL2 制御用)
japanese.CompFnKey=旧版 FnKey ホットキーコンポーネント (v6.25.2.0 · Fn+Esc/F1/F10)
japanese.StatusInstalledFmt= [導入済み v%s]
japanese.StatusInstalled= [導入済み]
japanese.StatusMissingDotNet= [未検出 · オンライン取得 ~57 MB]
japanese.StatusMissingPawnIo= [未検出 · オンライン取得 ~3.3 MB]
japanese.StatusMissingFnKey= [未検出 · 同梱インストール]
japanese.EnvSummaryFmt=環境検出：.NET 10.0 (%s)  |  PawnIO (%s)  |  DCHU (%s)
japanese.EnvOk=導入済み
japanese.EnvMissing=未検出
japanese.BtnRecheck=再検出(&R)
japanese.DownloadTitle=ランタイムをダウンロード中
japanese.DownloadDesc=選択されたランタイムを公式配布元から取得しています...
japanese.DownloadFailPrompt=ダウンロードに失敗しました：%s%n%nランタイムをスキップして本体のみインストールしますか？%n（「はい」でスキップして続行、「いいえ」で戻って再試行）
japanese.TaskDesktop=デスクトップにアイコンを作成する(&D)
japanese.TaskAutoStart=Windows 起動時にトレイへ最小化して自動起動する(&A)
japanese.TaskGroupOptimize=互換性とクリーンアップ:
japanese.TaskRemoveCcGui=公式 Control Center GUI を削除する（DCHU サービス・ドライバーは保持）(&C)
japanese.RemovingCcGui=公式 Control Center GUI を削除しています（DCHU サービスは保持）...
japanese.InstallingDotNet=.NET 10.0 デスクトップ ランタイム (x64) をインストールしています...
japanese.InstallingPawnIo=PawnIO カーネルドライバーをインストールしています...
japanese.InstallingFnKey=旧版 FnKey (v6.25.2.0) をインストールしています...
japanese.CreatingAutoStart=スタートアップタスクを設定しています...
japanese.LaunchApp={#AppName} を実行する

; --- Korean ---
korean.TypeStandard=표준 설치 (권장: 프로그램 + 누락 런타임 온라인 설치)
korean.TypeMinimal=ColorfulToolkit 본체만 설치
korean.TypeFull=전체 설치 (모든 런타임 다운로드 및 설치)
korean.TypeCustom=사용자 지정 런타임 선택
korean.CompMain=ColorfulToolkit 본체 (v{#AppVersion})
korean.CompDotNet=.NET 10.0 데스크톱 런타임 (x64)
korean.CompPawnIo=PawnIO 커널 드라이버 (CPU PL1/PL2 제어용)
korean.CompFnKey=구버전 FnKey 단축키 구성 요소 (v6.25.2.0 · Fn+Esc/F1/F10)
korean.StatusInstalledFmt= [설치됨 v%s]
korean.StatusInstalled= [설치됨]
korean.StatusMissingDotNet= [미설치 · 온라인 다운로드 ~57 MB]
korean.StatusMissingPawnIo= [미설치 · 온라인 다운로드 ~3.3 MB]
korean.StatusMissingFnKey= [미설치 · 내장 설치]
korean.EnvSummaryFmt=런타임 검사: .NET 10.0 (%s)  |  PawnIO (%s)  |  DCHU (%s)
korean.EnvOk=설치됨
korean.EnvMissing=미설치
korean.BtnRecheck=다시 검사(&R)
korean.DownloadTitle=선택한 런타임 다운로드 중
korean.DownloadDesc=공식 배포처에서 선택한 런타임 설치 파일을 다운로드하고 있습니다...
korean.DownloadFailPrompt=런타임 다운로드 실패: %s%n%n런타임 설치를 건너뛰고 본체만 설치하시겠습니까?%n('예'를 누르면 건너뛰고 계속, '아니오'를 누르면 돌아가 다시 시도합니다)
korean.TaskDesktop=바탕 화면에 바로 가기 만들기(&D)
korean.TaskAutoStart=Windows 시작 시 트레이로 자동 실행(&A)
korean.TaskGroupOptimize=호환성 및 정리:
korean.TaskRemoveCcGui=공식 Control Center GUI 제거 (DCHU 서비스 및 드라이버 유지)(&C)
korean.RemovingCcGui=공식 Control Center GUI를 제거하는 중입니다 (DCHU 서비스 유지)...
korean.InstallingDotNet=.NET 10.0 데스크톱 런타임 (x64)을 설치하는 중입니다...
korean.InstallingPawnIo=PawnIO 커널 드라이버를 설치하는 중입니다...
korean.InstallingFnKey=구버전 FnKey (v6.25.2.0)를 설치하는 중입니다...
korean.CreatingAutoStart=시작 프로그램 작업을 구성하는 중입니다...
korean.LaunchApp={#AppName} 실행

; --- Russian ---
russian.TypeStandard=Стандартная установка (Рекомендуется: ПО + загрузка недостающих библиотек)
russian.TypeMinimal=Только приложение ColorfulToolkit
russian.TypeFull=Полная установка (скачать и установить все компоненты)
russian.TypeCustom=Выборочная установка библиотек
russian.CompMain=Приложение ColorfulToolkit (v{#AppVersion})
russian.CompDotNet=Среда выполнения .NET 10.0 Desktop Runtime (x64)
russian.CompPawnIo=Драйвер ядра PawnIO (для лимитов CPU PL1/PL2)
russian.CompFnKey=Компонент горячих клавиш FnKey (v6.25.2.0 · Fn+Esc/F1/F10)
russian.StatusInstalledFmt= [Установлено v%s]
russian.StatusInstalled= [Установлено]
russian.StatusMissingDotNet= [Не найдено · загрузка ~57 МБ]
russian.StatusMissingPawnIo= [Не найдено · загрузка ~3.3 МБ]
russian.StatusMissingFnKey= [Не найдено · встроенная установка]
russian.EnvSummaryFmt=Среда: .NET 10.0 (%s)  |  PawnIO (%s)  |  DCHU (%s)
russian.EnvOk=Установлено
russian.EnvMissing=Отсутствует
russian.BtnRecheck=&Проверить снова
russian.DownloadTitle=Загрузка выбранных библиотек
russian.DownloadDesc=Загрузка установочных пакетов с официальных серверов, подождите...
russian.DownloadFailPrompt=Ошибка загрузки: %s%n%nПропустить загрузку библиотек и установить только приложение?%n(«Да» — продолжить без них, «Нет» — вернуться и повторить)
russian.TaskDesktop=Создать значок на &рабочем столе
russian.TaskAutoStart=Запускать свёрнутым в трей при входе в &Windows
russian.TaskGroupOptimize=Совместимость и очистка:
russian.TaskRemoveCcGui=Удалить интерфейс Control Center (сохранить службу и драйверы &DCHU)
russian.RemovingCcGui=Удаление интерфейса Control Center (служба DCHU сохраняется)...
russian.InstallingDotNet=Установка .NET 10.0 Desktop Runtime (x64), подождите...
russian.InstallingPawnIo=Установка драйвера PawnIO...
russian.InstallingFnKey=Установка компонента FnKey (v6.25.2.0)...
russian.CreatingAutoStart=Настройка автозапуска...
russian.LaunchApp=Запустить {#AppName}

[Types]
Name: "standard"; Description: "{cm:TypeStandard}"
Name: "minimal"; Description: "{cm:TypeMinimal}"
Name: "full"; Description: "{cm:TypeFull}"
Name: "custom"; Description: "{cm:TypeCustom}"; Flags: iscustom

[Components]
Name: "app"; Description: "{cm:CompMain}"; Types: standard minimal full custom; Flags: fixed
Name: "dotnet10"; Description: "{cm:CompDotNet}"; Types: full
Name: "pawnio"; Description: "{cm:CompPawnIo}"; Types: full
#ifexist "fnkey\FnKey.appxbundle"
Name: "fnkey"; Description: "{cm:CompFnKey}"; Types: full
#endif

[Tasks]
Name: "desktopicon"; Description: "{cm:TaskDesktop}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "{cm:TaskAutoStart}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "removeccgui"; Description: "{cm:TaskRemoveCcGui}"; GroupDescription: "{cm:TaskGroupOptimize}"; Check: IsControlCenterPresent

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Components: app
#ifexist "fnkey\FnKey.appxbundle"
Source: "fnkey\FnKey.appxbundle"; DestDir: "{tmp}\fnkey"; Flags: ignoreversion; Components: fnkey
#endif
#ifexist "fnkey\FnKey_License1.xml"
Source: "fnkey\FnKey_License1.xml"; DestDir: "{tmp}\fnkey"; Flags: ignoreversion; Components: fnkey
#endif

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{tmp}\{#DotNetInstaller}"; Parameters: "/install /passive /norestart"; StatusMsg: "{cm:InstallingDotNet}"; Components: dotnet10; Check: ShouldRunTempFile('{#DotNetInstaller}'); Flags: waituntilterminated
Filename: "{tmp}\{#PawnIoInstaller}"; Parameters: "-install -silent"; StatusMsg: "{cm:InstallingPawnIo}"; Components: pawnio; Check: ShouldRunTempFile('{#PawnIoInstaller}'); Flags: waituntilterminated
#ifexist "fnkey\FnKey.appxbundle"
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""Stop-Process -Name FnKey,CC40,LoadUI -Force -ErrorAction SilentlyContinue; Get-AppxPackage -AllUsers *CLEVOCO.FnhotkeysandOSD* | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue; Get-AppxProvisionedPackage -Online | Where-Object {{ $_.PackageName -match 'CLEVOCO\.FnhotkeysandOSD' } | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Out-Null; dism.exe /Online /Add-ProvisionedAppxPackage /PackagePath:'{tmp}\fnkey\FnKey.appxbundle' /LicensePath:'{tmp}\fnkey\FnKey_License1.xml' /Region:'all' | Out-Null; Add-AppxPackage -Path '{tmp}\fnkey\FnKey.appxbundle' -ErrorAction SilentlyContinue"""; StatusMsg: "{cm:InstallingFnKey}"; Components: fnkey; Flags: runhidden waituntilterminated
#endif
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""$exe='{app}\{#AppExeName}'; $act=New-ScheduledTaskAction -Execute $exe -Argument '--tray'; $trg=New-ScheduledTaskTrigger -AtLogOn; $pri=New-ScheduledTaskPrincipal -UserId ([System.Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Highest; $set=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero); Register-ScheduledTask -TaskName 'ColorfulToolkitAutoStart' -Action $act -Trigger $trg -Principal $pri -Settings $set -Force | Out-Null"""; StatusMsg: "{cm:CreatingAutoStart}"; Tasks: autostart; Flags: runhidden waituntilterminated
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""$guiProcs=@('ControlCenter','FanSpeedSetting','BatteryUtility','EnergySave','Flexikey','GPUOverclocking','CPU_OC','Keyboard'); foreach($p in $guiProcs){{ Get-Process -Name $p -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue }; $pat='^CLEVOCO\.(ControlCenter3\.0|FanSpeedSetting|BatteryUtility|EnergySave|Flexikey|GPUOverclocking|CPU_OC|Keyboard)_'; Get-AppxPackage -AllUsers | Where-Object {{ $_.PackageFamilyName -match $pat } | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue; Get-AppxProvisionedPackage -Online | Where-Object {{ $_.PackageName -match 'CLEVOCO\.(ControlCenter3\.0|FanSpeedSetting|BatteryUtility|EnergySave|Flexikey|GPUOverclocking|CPU_OC|Keyboard)' } | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Out-Null; foreach($svc in @('CCDCHUService','DCHUService')){{ if(Get-Service $svc -ErrorAction SilentlyContinue){{ Set-Service $svc -StartupType Automatic -ErrorAction SilentlyContinue; Start-Service $svc -ErrorAction SilentlyContinue } }"""; StatusMsg: "{cm:RemovingCcGui}"; Tasks: removeccgui; Flags: runhidden waituntilterminated
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""ColorfulToolkitAutoStart"" /F"; Flags: runhidden; RunOnceId: "DeleteAutoStartTask"
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""P16ToolkitAutoStart"" /F"; Flags: runhidden; RunOnceId: "DeleteLegacyAutoStartTask"

[Code]
var
  DotNet10Installed: Boolean;
  DotNet10Version: String;
  PawnIoInstalled: Boolean;
  PawnIoVersion: String;
  FnKeyInstalled: Boolean;
  FnKeyVersion: String;
  DchuInstalled: Boolean;
  OrigTypesComboChange: TNotifyEvent;
  DownloadPage: TDownloadWizardPage;
  RuntimeStatusLabel: TNewStaticText;
  RecheckButton: TNewButton;

function CompareVersionSimple(const A, B: String): Integer;
begin
  Result := CompareStr(A, B);
end;

function DetectDotNet10(var Ver: String): Boolean;
var
  Names: TArrayOfString;
  I: Integer;
  RegPath, DirPath, Candidate: String;
  FindRec: TFindRec;
begin
  Result := False;
  Ver := '';

  RegPath := 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App';
  if RegGetValueNames(HKLM64, RegPath, Names) then
  begin
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      if (Pos('10.', Names[I]) = 1) and ((Ver = '') or (CompareVersionSimple(Names[I], Ver) > 0)) then
      begin
        Ver := Names[I];
        Result := True;
      end;
    end;
  end;

  if not Result then
  begin
    RegPath := 'SOFTWARE\WOW6432Node\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App';
    if RegGetValueNames(HKLM32, RegPath, Names) then
    begin
      for I := 0 to GetArrayLength(Names) - 1 do
      begin
        if (Pos('10.', Names[I]) = 1) and ((Ver = '') or (CompareVersionSimple(Names[I], Ver) > 0)) then
        begin
          Ver := Names[I];
          Result := True;
        end;
      end;
    end;
  end;

  DirPath := ExpandConstant('{pf64}\dotnet\shared\Microsoft.WindowsDesktop.App');
  if FindFirst(DirPath + '\10.*', FindRec) then
  begin
    try
      repeat
        if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0 then
        begin
          Candidate := FindRec.Name;
          if FileExists(DirPath + '\' + Candidate + '\WindowsBase.dll') then
          begin
            if (Ver = '') or (CompareVersionSimple(Candidate, Ver) > 0) then
            begin
              Ver := Candidate;
              Result := True;
            end;
          end;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

function DetectPawnIo(var Ver: String): Boolean;
var
  RegKey, DllPath: String;
begin
  Result := False;
  Ver := '';

  RegKey := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO';
  if RegKeyExists(HKLM64, RegKey) then
  begin
    RegQueryStringValue(HKLM64, RegKey, 'DisplayVersion', Ver);
    Result := True;
    Exit;
  end;
  if RegKeyExists(HKLM32, RegKey) then
  begin
    RegQueryStringValue(HKLM32, RegKey, 'DisplayVersion', Ver);
    Result := True;
    Exit;
  end;

  DllPath := ExpandConstant('{pf64}\PawnIO\PawnIOLib.dll');
  if FileExists(DllPath) then
  begin
    GetVersionNumbersString(DllPath, Ver);
    Result := True;
    Exit;
  end;

  if RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\PawnIO') then
  begin
    Result := True;
    Exit;
  end;
end;

function DetectDchuService(): Boolean;
begin
  Result := FileExists(ExpandConstant('{pf32}\ControlCenter\DCHU\InsydeDCHU.dll'))
    or RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\CCDCHUService')
    or RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\DCHUService');
end;

function DetectFnKey(var Ver: String): Boolean;
var
  FindRec: TFindRec;
  AppsDir, Name, Rest: String;
  P: Integer;
begin
  Result := False;
  Ver := '';
  AppsDir := ExpandConstant('{pf64}\WindowsApps');
  if FindFirst(AppsDir + '\CLEVOCO.FnhotkeysandOSD_*', FindRec) then
  begin
    try
      repeat
        if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0 then
        begin
          Name := FindRec.Name;
          P := Pos('_', Name);
          if P > 0 then
          begin
            Rest := Copy(Name, P + 1, Length(Name));
            P := Pos('_', Rest);
            if P > 0 then
              Ver := Copy(Rest, 1, P - 1);
          end;
          Result := True;
          Break;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

function IsControlCenterPresent(): Boolean;
begin
  Result := DirExists(ExpandConstant('{pf32}\ControlCenter'))
    or RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\CCDCHUService')
    or RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\DCHUService');
end;

procedure ApplyStandardRuntimeSelection();
begin
  if WizardForm.ComponentsList.Items.Count >= 3 then
  begin
    WizardForm.ComponentsList.Checked[1] := not DotNet10Installed;
    WizardForm.ComponentsList.Checked[2] := not PawnIoInstalled;
  end;
  if WizardForm.ComponentsList.Items.Count >= 4 then
  begin
    WizardForm.ComponentsList.Checked[3] := not FnKeyInstalled;
  end;
end;

procedure RefreshRuntimeDetectionUI(const UpdateChecks: Boolean);
var
  DotNetBadge, PawnBadge, FnKeyBadge, DotNetStateText, PawnStateText, DchuStateText: String;
begin
  DotNet10Installed := DetectDotNet10(DotNet10Version);
  PawnIoInstalled := DetectPawnIo(PawnIoVersion);
  FnKeyInstalled := DetectFnKey(FnKeyVersion);
  DchuInstalled := DetectDchuService();

  if DotNet10Installed then
  begin
    if DotNet10Version <> '' then
      DotNetBadge := Format(CustomMessage('StatusInstalledFmt'), [DotNet10Version])
    else
      DotNetBadge := CustomMessage('StatusInstalled');
    if DotNet10Version <> '' then
      DotNetStateText := CustomMessage('EnvOk') + ' v' + DotNet10Version
    else
      DotNetStateText := CustomMessage('EnvOk');
  end
  else
  begin
    DotNetBadge := CustomMessage('StatusMissingDotNet');
    DotNetStateText := CustomMessage('EnvMissing');
  end;

  if PawnIoInstalled then
  begin
    if PawnIoVersion <> '' then
      PawnBadge := Format(CustomMessage('StatusInstalledFmt'), [PawnIoVersion])
    else
      PawnBadge := CustomMessage('StatusInstalled');
    if PawnIoVersion <> '' then
      PawnStateText := CustomMessage('EnvOk') + ' v' + PawnIoVersion
    else
      PawnStateText := CustomMessage('EnvOk');
  end
  else
  begin
    PawnBadge := CustomMessage('StatusMissingPawnIo');
    PawnStateText := CustomMessage('EnvMissing');
  end;

  if FnKeyInstalled then
  begin
    if FnKeyVersion <> '' then
      FnKeyBadge := Format(CustomMessage('StatusInstalledFmt'), [FnKeyVersion])
    else
      FnKeyBadge := CustomMessage('StatusInstalled');
  end
  else
    FnKeyBadge := CustomMessage('StatusMissingFnKey');

  if DchuInstalled then
    DchuStateText := CustomMessage('EnvOk')
  else
    DchuStateText := CustomMessage('EnvMissing');

  if WizardForm.ComponentsList.Items.Count >= 3 then
  begin
    WizardForm.ComponentsList.ItemCaption[1] := CustomMessage('CompDotNet') + DotNetBadge;
    WizardForm.ComponentsList.ItemCaption[2] := CustomMessage('CompPawnIo') + PawnBadge;
  end;
  if WizardForm.ComponentsList.Items.Count >= 4 then
  begin
    WizardForm.ComponentsList.ItemCaption[3] := CustomMessage('CompFnKey') + FnKeyBadge;
  end;

  if RuntimeStatusLabel <> nil then
    RuntimeStatusLabel.Caption := Format(CustomMessage('EnvSummaryFmt'), [DotNetStateText, PawnStateText, DchuStateText]);

  if UpdateChecks and (WizardForm.TypesCombo.ItemIndex = 0) then
    ApplyStandardRuntimeSelection();
end;

procedure OnRecheckClick(Sender: TObject);
begin
  RefreshRuntimeDetectionUI(True);
end;

procedure OnTypesComboChange(Sender: TObject);
begin
  if OrigTypesComboChange <> nil then
    OrigTypesComboChange(Sender);
  if WizardForm.TypesCombo.ItemIndex = 0 then
    ApplyStandardRuntimeSelection();
end;

function ShouldRunTempFile(const FileName: String): Boolean;
begin
  Result := FileExists(ExpandConstant('{tmp}\') + FileName);
end;

procedure InitializeWizard();
begin
  DownloadPage := CreateDownloadPage(CustomMessage('DownloadTitle'), CustomMessage('DownloadDesc'), nil);
  DownloadPage.ShowBaseNameInsteadOfUrl := True;

  RuntimeStatusLabel := TNewStaticText.Create(WizardForm.SelectComponentsPage);
  RuntimeStatusLabel.Parent := WizardForm.SelectComponentsPage;
  RuntimeStatusLabel.Left := WizardForm.ComponentsList.Left;
  RuntimeStatusLabel.Top := WizardForm.ComponentsList.Top + WizardForm.ComponentsList.Height + ScaleY(8);
  RuntimeStatusLabel.Width := WizardForm.ComponentsList.Width - ScaleX(126);
  RuntimeStatusLabel.Height := ScaleY(30);
  RuntimeStatusLabel.AutoSize := False;
  RuntimeStatusLabel.WordWrap := True;
  RuntimeStatusLabel.Font.Style := [fsBold];
  RuntimeStatusLabel.Anchors := [akLeft, akTop, akRight];

  RecheckButton := TNewButton.Create(WizardForm.SelectComponentsPage);
  RecheckButton.Parent := WizardForm.SelectComponentsPage;
  RecheckButton.Left := WizardForm.ComponentsList.Left + WizardForm.ComponentsList.Width - ScaleX(118);
  RecheckButton.Top := RuntimeStatusLabel.Top - ScaleY(2);
  RecheckButton.Width := ScaleX(118);
  RecheckButton.Height := ScaleY(26);
  RecheckButton.Caption := CustomMessage('BtnRecheck');
  RecheckButton.Anchors := [akTop, akRight];
  RecheckButton.OnClick := @OnRecheckClick;

  WizardForm.ComponentsList.Height := WizardForm.ComponentsList.Height - ScaleY(36);
  RuntimeStatusLabel.Top := WizardForm.ComponentsList.Top + WizardForm.ComponentsList.Height + ScaleY(8);
  RecheckButton.Top := RuntimeStatusLabel.Top - ScaleY(2);

  RefreshRuntimeDetectionUI(True);
  OrigTypesComboChange := WizardForm.TypesCombo.OnChange;
  WizardForm.TypesCombo.OnChange := @OnTypesComboChange;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  ErrorMsg: String;
  NeedDotNet, NeedPawnIo: Boolean;
begin
  Result := True;
  if CurPageID <> wpReady then
    Exit;

  NeedDotNet := WizardIsComponentSelected('dotnet10');
  NeedPawnIo := WizardIsComponentSelected('pawnio');
  if (not NeedDotNet) and (not NeedPawnIo) then
    Exit;

  DownloadPage.Clear;
  if NeedDotNet then
    DownloadPage.Add('{#DotNetUrl}', '{#DotNetInstaller}', '');
  if NeedPawnIo then
    DownloadPage.Add('{#PawnIoUrl}', '{#PawnIoInstaller}', '');

  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
      Result := True;
    except
      if DownloadPage.AbortedByUser then
      begin
        Result := False;
      end
      else
      begin
        ErrorMsg := Format('%s: %s', [DownloadPage.LastBaseNameOrUrl, GetExceptionMessage]);
        Result := (SuppressibleMsgBox(Format(CustomMessage('DownloadFailPrompt'), [ErrorMsg]), mbError, MB_YESNO, IDNO) = IDYES);
      end;
    end;
  finally
    DownloadPage.Hide;
  end;
end;
