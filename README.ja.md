# ColorfulToolkit

[English](README.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [更新履歴](CHANGELOG.ja.md)

> [!NOTE]
> **AI 生成・AI 翻訳・実機検証範囲に関するお知らせ**
> * 本リポジトリのコード、ハードウェア制御ラッパー、UI 設計は主に **AI アシスタントの支援により生成** されています。また、**本日本語ドキュメントおよび 英語・日本語・韓国語・ロシア語 UI ローカライズは AI による翻訳** です。
> * **実機検証範囲**：本ツールは **`COLORFUL P16 23` でのみ実機動作確認済み** です。その他の COLORFUL 製機種および Clevo DCHU 互換ノートPC については、汎用認識のみ対応しており実機での個別テストは行っておりません。**他機種ではご自身の責任で動作確認を行った上でご使用ください**。

[Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit) に着想を得た、軽量・高 DPI 対応のオープンソースハードウェア制御ツールです。**COLORFUL（七彩虹）製ノートPC および Clevo DCHU 対応機種** 向けに設計されており、純正 Control Center / `Fn hotkeys and OSD` の代替として動作します。

![ColorfulToolkit メイン画面 — ライブモニタリング・電源・GPU・ディスプレイ管理](docs/dashboard-preview.jpg)

## 📑 目次
* [✨ 主な機能](#-主な機能)
* [📖 各画面の説明と注意事項](#-各画面の説明と注意事項)
* [📥 インストールとビルド方法](#-インストールとビルド方法)
* [📂 ディレクトリ構成](#-ディレクトリ構成)
* [📄 ライセンスと謝辞](#-ライセンスと謝辞)
* [⚠️ 免責事項（Disclaimer）](#-免責事項disclaimer)

---

## ✨ 主な機能

* **ワンクリックインストーラー & ランタイム/DCHU 自動検出 (v1.2.0+)**
  * セットアップウィザード（`ColorfulToolkit-v*-Setup.exe`、旧版 `FnKey v6.25.2.0` 同梱）を提供。ショートカット作成、`--tray` 自動起動設定に対応しています。
  * **`.NET 10.0 Desktop Runtime (x64)`**、**`PawnIO`**、**`FnKey`**、**`DCHU` サービス**の導入状況を自動検出し（再検出対応）、不足コンポーネントを選択導入できます。
  * **「公式 Control Center GUI を削除する（DCHU サービス・ドライバーは保持）」** オプションを搭載し、純正の重複画面を除去しつつ `CCDCHUService` / `InsydeDCHU.dll` を安全に温存します。
* **自動機種判別**
  * SMBIOS / WMI からメーカー・機種・マザーボード・BIOS・CPU（Intel / AMD）・GPU を自動検出（`COLORFUL P16`、将星 `P15 / X15 / X17`、隠星 `G15 / G16 / EVOL`、`MEOW`、Clevo 互換プラットフォーム）。
* **ホーム画面ライブモニタリング（CPU コア電圧含む）＆ 解像度 / リフレッシュレート切替**
  * 上部 `CPU | GPU` パネルの **更新間隔**（`500 ms` / `1000 ms` / `1500 ms` / `3000 ms` / `5000 ms`）を選択可能。CPU 使用率・クロック・温度・電力・**コア電圧**（`MSR 0x198` / センサー）およびファン回転数をリアルタイム表示します。
  * ディスプレイがサポートする全32ビット **画面解像度** と **リフレッシュレート**（`60 / 120 / 144 / 165 / 240 Hz` 等）を動的に列挙し、解像度変更時に選択可能な Hz リストも自動更新します。
* **電源モード & デュアルファンカーブ**
  * Clevo EC 4段階パフォーマンスモード（静音 / 省電力 / パフォーマンス / エンタメ）。
  * 自動制御 / 最大風速 / CPU・GPU 独立 3点ドラッグ式カスタムファンカーブ。
  * バッテリー充電保護しきい値（開始 / 停止 %、100% 満充電ボタン）。
* **GPU MUX 切替 & dGPU ゼロウェイク休止管理**
  * ハイブリッド / dGPU 直結 / iGPU 専用 / Dynamic の切替（再起動確認ダイアログ付き）。
  * `CfgMgr32`（`DEVPKEY_Device_PowerData`）を用いたウェイクアップなしでの `D0 / D3` 監視、デバイスノードリセット休止、再起動不要の dGPU 無効化・復帰、占有プロセスの確認・終了に対応。
  * NVIDIA ドライバレベル **NVAPI DRS 最大 FPS 上限** により、vBIOS で電力制限がロックされているノートでも確実に発熱・消費電力を抑制。
* **CPU 電力制御 & Windows 最適化**
  * Windows 11 HVCI 対応の署名済み `PawnIO` + `IntelMSR.bin` による `0x610` PL1 / PL2 / Tau 設定と BIOS ロック検出。
  * Windows ネイティブ `powrprof` によるブースト設定、最大CPU状態 %、最大周波数 MHz、EPP、コアパーキング解除、HAGS / Hypervisor 切替。
* **カスタムグローバルホットキー & 項目別 OSD フィルタ**
  * フルスクリーンゲームを邪魔しない非アクティブ・クリック透過の Win11 風 OSD オーバーレイ（`WS_EX_TRANSPARENT | WS_EX_NOACTIVATE`）。
  * **項目別 OSD 設定**：14種類の操作ごとに OSD 表示の ON / OFF を個別に選択可能（全選択 / 全解除ボタン付き）。
  * **ホットキー録音 & `Fn` ショートカット**：既定で **`Fn + Esc`**（画面表示）、**`Fn + F1`**（タッチパッド切替）、**`Fn + F10`**（カメラ切替）に対応。設定画面から任意キーへ録音変更できます。
  * **アップデート確認機能（v1.3.0+）**：起動時に 1 回自動確認し、新バージョンがある場合のみ更新内容ダイアログを表示。設定画面からワンクリック更新も可能です。
* **自動連携・省電力トレイ待機・CLI**
  * AC / バッテリー切替時の自動プロファイル適用、ゲーム/アプリ起動中の自動適用＆終了時復元（未設定時はスキャン停止、有効時はネイティブ `CreateToolhelp32Snapshot` を使用）。
  * トレイ格納時はページタイマー停止・センサーハンドル解放・Windows 効率モード（EcoQoS）移行とメモリ整理を行い、待機 CPU 約 `0%` を維持します。
  * CLI オプション：`--tray`、`--mode quiet|powersaving|performance|entertainment`、`--gpu-pl <W>`、`--cpu-pl <PL1> <PL2>`、`--cpu-freq <MHz>`、`--refresh <Hz>`。

---

## 📖 各画面の説明と注意事項

### 1. ダッシュボード（ホーム）
* **ライブモニタリング & 更新間隔**：CPU / GPU 使用率、クロック、温度、電力、**CPU コア電圧**、ファン回転数を表示し、右上で更新間隔を選択できます（既定 `1500 ms`）。ハイブリッドモード時に dGPU が `D3` 休止中の場合は NVML ポーリングを自動停止します。
* **ディスプレイ設定**：ホーム画面から内蔵ディスプレイの解像度とリフレッシュレートを直接切り替えられます。
* **GPU 動作モード & dGPU 休止/無効化**：ハイブリッドと dGPU 直結の切り替えには再起動が必要です。**dGPU 休止・無効化はハイブリッド（MSHybrid）モード専用**です。dGPU 直結モード中に無効化すると画面が映らなくなるためご注意ください。

### 2. 電力とクロック
* **CPU PL1 / PL2（`PawnIO` `MSR 0x610`）**：Win11 HVCI 有効環境でも安全に電力制限を読み書きできます。BIOS で Lock ビットが有効な場合や AMD Ryzen 環境では下部の **Windows プロセッサースケジューリング** をご使用ください。
* **Windows プロセッサースケジューリング**：Intel / AMD 共通の `powrprof` 制御（ブーストモード、最大プロセッサ状態 %、最大周波数上限 MHz、EPP）を提供します。
* **NVIDIA FPS 上限（`NVAPI DRS`）**：vBIOS で `NVML` 電力制限がロックされている環境でも、グローバル FPS 上限により発熱とファン騒音を効果的に抑えられます。

### 3. ファンとカーブ
* CPU / GPU それぞれ **自動制御**・**最大風速**・**カスタム 3 点温度カーブ** に対応しています。高温時は Clevo EC 側の安全保護制御が優先されます。

### 4. キーボードとバッテリー
* キーボードバックライトの輝度・発光パターン・RGB プリセット・自動消灯タイマー、バッテリー充電保護しきい値（`InsydeDCHU`）、ハードウェアトグル（カメラ、Fn ロック、Win キー、Win/Fn 入替）を設定できます。

### 5. 自動連携
* AC / バッテリー切替や指定ゲーム・アプリの起動/終了に合わせてプロファイルを自動適用・復元します。

### 6. 設定と OSD
* 純正 `Fn hotkeys and OSD` に代わる項目別 OSD フィルタ、グローバルホットキー録音（既定 `Fn + Esc`、スリープ復帰・ロック解除後も自動再接続）、HAGS / Hypervisor 切替（再起動で反映）を搭載しています。
* **純正 Control Center GUI との競合回避**：インストーラーの **「公式 Control Center GUI を削除する（DCHU サービス・ドライバーは保持）」** を使うか、純正アプリの常駐を終了してください。**Windows 設定から Control Center を丸ごとアンインストールすると `CCDCHUService` / `InsydeDCHU.dll` も消え、ファン回転数表示や GPU / 充電モードが利用できなくなるためご注意ください。**
* **⚠️ 重要：Microsoft Store で `FnKey` を更新しないでください**：新版（`7.103.2.0` 等）では `CC40.exe` 画面とトレイアイコンが再同梱されます。同梱の旧版 `FnKey v6.25.2.0` を維持するため、Microsoft Store のアプリ自動更新をオフにすることを推奨します。

---

## 📥 インストールとビルド方法

### 方法 1：ワンクリックインストーラー（推奨）
1. [Releases](https://github.com/55openoi/ColorfulToolkit/releases) から最新の **`ColorfulToolkit-v*-Setup.exe`**（約 `61 MB`、旧版 `FnKey v6.25.2.0` 同梱）をダウンロードします。
2. **`.NET 10.0 Desktop Runtime (x64)`**・**`PawnIO`**・**`FnKey`**・**`DCHU`** が自動検出され、不足項目のみ選択導入できます。
3. **「公式 Control Center GUI を削除する（DCHU サービス・ドライバーは保持）」** にチェックを入れたまま進めることで下層サービスを壊さず競合画面のみを除去できます（Microsoft Store での `FnKey` 自動更新はオフ推奨）。

### 方法 2：ポータブル版 / ソースからビルド
1. **OS**：Windows 10 / Windows 11 (x64)、管理者権限が必要。
2. **純正ドライバ**：Clevo `AcpiBridge`（`ACPI\CLV0001` / `CLV0002`）、`InsydeDCHU.dll`、`CCDCHUService` が必要です（Windows 設定から Control Center を丸ごとアンインストールすると DCHU も消えるためご注意ください）。
3. **任意ドライバ**：Intel `MSR 0x610`（電力）と `0x198`（電圧）操作には署名済み [PawnIO](https://pawnio.eu/)（HVCI 対応）が必要です。
4. **SDK**：[.NET 10 SDK (Windows x64)](https://dotnet.microsoft.com/download/dotnet/10.0)（インストーラー再ビルド時は Inno Setup 7 も必要）。

```powershell
# リポジトリルートで Release ビルドを .\dist\ へ出力
.\build.ps1

# インストーラーを .\installer\out\ へビルド
.\installer\build-installer.ps1
```

---

## 📂 ディレクトリ構成

```text
ColorfulToolkit/
├── P16Toolkit.sln
├── build.ps1
├── installer/
│   ├── ColorfulToolkit.iss               # Inno Setup インストーラー定義（ランタイム検出・旧版 FnKey 同梱）
│   ├── build-installer.ps1               # インストーラー生成スクリプト
│   └── licenses/                         # 多言語 MIT ライセンスファイル
├── CHANGELOG.md / CHANGELOG.en.md / CHANGELOG.ja.md / CHANGELOG.ko.md / CHANGELOG.ru.md
├── README.md / README.zh-CN.md / README.ja.md / README.ko.md / README.ru.md
├── docs/
│   └── dashboard-preview.jpg
└── src/
    └── P16Toolkit.App/
        ├── App.xaml(.cs)                 # 単一インスタンス IPC・EcoQoS・起動時更新確認・CLI
        ├── app.manifest
        ├── P16Toolkit.App.csproj
        ├── Assets/                       # app.ico / app.png
        ├── Models/
        │   └── ToolkitConfig.cs          # 設定・自動連携・ホットキーモデル
        ├── Resources/
        │   └── Strings.*.xaml            # XAML 動的リソース辞書（5言語）
        ├── Hardware/
        │   ├── DeviceModelService.cs     # SMBIOS / CPU / GPU 機種識別
        │   ├── InsydeDchuBridge.cs       # Clevo InsydeDCHU ラッパー
        │   ├── DgpuPowerManager.cs       # dGPU D0/D3 ゼロウェイク監視・休止/無効化
        │   ├── NvidiaNvmlBridge.cs       # NVML 監視 + NVAPI DRS FPS/電力制御
        │   ├── PawnIoMsrBridge.cs        # PawnIO IntelMSR 0x610 電力制限 & 0x198 電圧
        │   ├── WindowsPowerBridge.cs     # powrprof / HAGS / Hypervisor 制御
        │   ├── DisplayAndSystemBridge.cs # 解像度/リフレッシュレート・WMI・タッチパッド
        │   └── LibreMonitorService.cs    # LibreHardwareMonitorLib 補助センサー
        ├── Services/
        │   ├── LocalizationService.cs    # ランタイム多言語エンジン
        │   ├── ToolkitRuntime.cs
        │   ├── OsdService.cs
        │   ├── HotkeyService.cs          # グローバルホットキー & OutLog (Fn+Esc / F1 / F10) 監視
        │   ├── AutomationService.cs
        │   ├── TrayService.cs
        │   ├── ConfigService.cs
        │   ├── UpdateService.cs          # GitHub Releases 更新確認・ダウンロード
        │   └── CliHandler.cs
        └── Views/
            ├── MainWindow.xaml(.cs)
            ├── CompatibilityWindow.xaml(.cs) # 非互換機種確認ダイアログ
            ├── UpdateWindow.xaml(.cs)    # 更新内容・インストールダイアログ
            ├── OsdWindow.xaml(.cs)
            └── Pages/                    # ダッシュボード / 電力 / ファン / キーボード / 自動化 / 設定 & PagePollingGuard
```

---

## 📄 ライセンスと謝辞

本プロジェクトは [MIT License](LICENSE) の下で公開されています。

* UI フレームワーク：[WPF-UI](https://github.com/lepoco/wpfui)
* ハードウェア監視：[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
* カーネル空間ハードウェアアクセス：[PawnIO](https://pawnio.eu/) & [PawnIO.Modules](https://github.com/namazso/PawnIO.Modules)
* Clevo DCHU 互換プロトコル調査（[p15-control](https://github.com/yctfjsdjb/p15-control) 等）

---

## ⚠️ 免責事項（Disclaimer）

1. **AI 生成・翻訳に関する注記**：本リポジトリのコードおよびドキュメントは主に AI アシスタントの支援により生成されており、日本語を含む非中国語リソースは AI 翻訳のため一部不自然な表現を含む場合があります。
2. **実機検証範囲と自己責任について**：実機動作確認は **`COLORFUL P16 23` のみ** で実施しています。その他の COLORFUL 製ノートPC（将星 `X15 / X17 / P15`、隠星 `G15 / G16 / EVOL`、`MEOW` 等）および Clevo ODM 機種でも汎用識別・通信には対応していますが未検証のため、**他機種では必ずご自身の責任で動作確認の上ご使用ください**。
3. **ハードウェア操作リスク（無保証）**：本ソフトウェアは「現状のまま（AS IS）」提供され、いかなる保証もありません。EC/DCHU、PawnIO MSR、NVML/NVAPI、デバイスノード、電源・ブート設定を直接操作するため、不適切な設定による発熱・ブルースクリーン・画面ブラックアウト・データ損失等について作者は責任を負いません。事前に重要データのバックアップを行ってください。
4. **非公式ツールについて**：本ツールは独立したコミュニティ製のオープンソースプロジェクトであり、COLORFUL、Clevo、NVIDIA、Intel、AMD、Microsoft、および Lenovo Legion Toolkit 開発元とは無関係です。
