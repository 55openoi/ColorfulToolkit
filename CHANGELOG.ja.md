# 更新履歴

[简体中文](CHANGELOG.md) | [English](CHANGELOG.en.md) | [日本語](CHANGELOG.ja.md) | [한국어](CHANGELOG.ko.md) | [Русский](CHANGELOG.ru.md) | [README に戻る](README.ja.md)

> [!NOTE]
> **AI 生成・AI 翻訳・実機検証範囲に関するお知らせ**
> * 本プロジェクトおよび本更新履歴は主に **AI アシスタントの支援により生成・整理** されています。**本日本語版（`CHANGELOG.ja.md`）および英語・日本語・韓国語・ロシア語の UI ローカライズ・README・更新履歴ドキュメントはすべて AI による翻訳** です。表現に細かな不自然さがある場合は簡体字中国語版およびソースコードをご参照ください。
> * **実機検証範囲**：本ツールは **`COLORFUL P16 23` でのみ実機動作確認済み** です。他の COLORFUL 機種や Clevo DCHU 互換ノート PC では作者による実機テストを行っていないため、ご自身の責任で動作確認の上ご使用ください。

---

## v1.2.1 (2026-12-19)

### ⚡ CPU コア電圧表示 & Control Center GUI クリーンアップ機能
* **CPU コア電圧のリアルタイム表示を追加**：ダッシュボードの CPU モニターにコア電圧項目を追加しました（`PawnIO` 経由で Intel `MSR 0x198` `IA32_PERF_STATUS` を読み取り、他環境では `LibreHardwareMonitor` 電圧センサーへフォールバックします）。
* **インストーラーに公式 Control Center GUI 削除オプションを追加**：
  * セットアップウィザードに **DCHU 下層サービス・ドライバーの検出表示** を追加し、公式 Control Center の UWP グラフィック画面のみをアンインストールして **`CCDCHUService` / `DCHUService` と `InsydeDCHU.dll` ドライバーは保持する** オプションを実装しました。手動アンインストール時に DCHU 基盤ごと削除されてファン回転数表示や GPU / 充電モードが無効化される問題を防ぎます。

---

## v1.2.0 (2026-12-16)

### 📦 インストーラー形式への刷新＆ホットキー呼び出し修正
* **解凍方式からワンクリックインストーラーへ進化**：従来の手動解凍に代わり約 `6.9 MB` の軽量セットアップウィザードを採用。スタートメニュー／デスクトップショートカット作成や `--tray` 自動起動をまとめて設定できます。
* **ランタイム検出＆オンデマンド導入**：**`.NET 10.0 Desktop Runtime (x64)`** と **`PawnIO` ドライバー**の導入状況とバージョンを自動検出し（再検出対応）、不足していて選択された項目のみオンラインで自動導入します。
* **ホットキー呼び出し無反応などの不具合を修正**：
  * `Fn + Esc` の監視を刷新してスリープ復帰やロック解除後も自動再接続するようにし、前面表示・フォーカス取得を強化してウィンドウが背後に隠れたり反応しない問題を解消しました（`DashboardPage` の別スレッド例外とトレイ競合も修正）。
* **非互換デバイスの起動時確認**：COLORFUL / Clevo 以外かつ `InsydeDCHU` 未検出の環境では互換性確認ダイアログ（「再表示しない」「続行」「終了」）を表示します。

---

## v1.1.3 (2026-12-08)

### 🚀 CPU 最大周波数上限の実装・UI 改善
* **Windows `PROCFREQMAX` GUID 修正**：`WindowsPowerBridge` の GUID 誤記を修正し、`PROCFREQMAX`（P コア/全体）・`PROCFREQMAX1`（E コア）・`PROCFREQMAX2` の AC/DC 設定へ確実に反映・即座に再有効化できるようになりました（非ハイブリッド CPU 互換）。
* **「電力とクロック」画面の改善**：
  * `最大周波数上限` スライダーを **`無制限` + `0.8 ~ 6.0 GHz`** へ拡張し、スライダー値・ヘッダー状態・OSD・ダッシュボードツールチップを **`GHz` 表記** に統一して文字切れを解消しました。
  * プリセット（`2.3 / 3.0 / 3.5 / 4.0 GHz` / `無制限`）と単独の **上限を適用** ボタンを追加しました。
* **自動化・CLI・バージョン更新**：AC/DC プロファイルとプロセスルールに **CPU 最大周波数 (MHz)**（終了時復元対応）を追加、CLI オプション `--cpu-freq <MHz>` を追加し、バージョンを `v1.1.3` に更新しました。

---

## v1.1.2 (2026-12-07)

### ⚡ バックグラウンド CPU / メモリ消費の徹底最適化
* **トレイ格納時の一時停止と Windows 効率モード（EcoQoS）**：
  * `--tray` でのサイレント起動、最小化、またはメインウィンドウをトレイへ閉じた際（`App` / `MainWindow` / `ToolkitRuntime`）、自動的に `IsBackgroundSuspended` を有効化し `SetProcessInformation(ProcessPowerThrottlingClass)` により Windows 効率モードへ移行します。あわせて `LibreHardwareMonitor` と `NVML` のバックグラウンドハンドルを解放し、実行中の処理完了後に 2 段階の Working Set メモリ整理を行います。
  * トレイまたは `Fn + Esc` から再表示した際は即座に効率モードと休止状態を解除し、ライブ監視を再開します。
* **非表示/終了後のゾンビタイマーおよびイベントリークを修正**：
  * 新規 `PagePollingGuard` を導入し、`DashboardPage`・`FanControlPage`・`PowerControlPage` の `DispatcherTimer` ライフサイクルを一元管理することで、非同期サンプリング完了前にページ切替やウィンドウ非表示を行った際もバックグラウンドでタイマーが回り続ける競合を解消しました。
  * ウィンドウ非表示・クローズ時に各ページの静的イベント（`StateChanged`・`HotkeysChanged`・`LanguageChanged`・`HostDeactivating`）購読を解除し、`RootNav` キャッシュを解放することで、閉じられた `MainWindow` インスタンスが確実に GC 回収されるようにしました。
* **160 ms 定期ポーリングを廃止しオンデマンドフック化（ウェイクアップゼロ）**：
  * `HotkeyService` で `160 ms` ごとに `GetKeyState` を監視していたタイマーを削除し、OSD と Caps / Num Lock 通知が有効な場合のみ低レベルキーボードフック `WH_KEYBOARD_LL` を接続して該当キー操作時のみ反応するイベント駆動方式へ変更しました。
* **プロセス監視の Win32 ネイティブ化と条件付き自動停止**：
  * `AutomationService` は有効なプロセス連携ルールが 1 件もない場合、バックグラウンド監視タイマーを完全に停止します。ルール有効時（`4 s` 間隔）も `Process.GetProcesses()` ではなくネイティブ API `CreateToolhelp32Snapshot` / `Process32FirstW` / `Process32NextW` を使用してマネージド `Process` オブジェクトとハンドルの周期的確保をなくし、ルール保存・削除時に即座に監視状態を更新します。
* **WMI オブジェクト解放修正と軽量状態取得**：
  * `DgpuPowerManager` の `ManagementObject` に明示的な `using` 解放を追加し、GPU 未検出時の再列挙に 30 秒のスロットリングを設定しました。
  * ホーム画面の高頻度バッテリー更新（`DisplayAndSystemBridge.ReadBattery(includeWmiDetails: false)`）を割り当てゼロの `GetSystemPowerStatus`（`WindowsPowerBridge.GetQuickBatteryStatus`）へ切り替え、WMI バッテリー詳細取得は「キーボード＆デバイス」画面のみに限定し、ディスプレイ解像度一覧に 10 秒キャッシュを追加しました。
  * `LibreMonitorService.Sample(allowOpen: false)` によりバックグラウンド停止中に誤ってハードウェアハンドルを開き直さないよう保護しました。
* **ローカル負荷検証結果**：ウィンドウ開閉 3 サイクルおよび 8 秒間のバックグラウンド待機計測において、閉じたすべての `MainWindow` インスタンスが GC により回収され、8 秒間の待機 CPU 時間は約 `0.0312 s`（ほぼ `0%`）、プライベートメモリも増加せず安定（`-88 KB / 8s`）することを確認しました。

### 🌐 韓国語（`한국어`）・ロシア語（`Русский`）に対応
* **韓国語（`ko-KR`）** と **ロシア語（`ru-RU`）** の完全ローカライズを追加（**UI およびドキュメントは AI 翻訳**）：
  * `Strings.ko-KR.xaml` / `Strings.ru-RU.xaml`（各 225 キー）と `LocalizationService` ランタイム辞書 `KoStrings` / `RuStrings`（各 364 項目）を追加し、中・英・日を含む全 5 言語でキー整合性を検証済みです。
  * `Auto`（システム言語に合わせる）での `ko-KR` / `ru-RU` 自動判定と「設定と OSD -> 表示言語」からのリアルタイム切り替え（トレイメニュー連動）に対応しました。
  * [README.ko.md](README.ko.md)・[README.ru.md](README.ru.md) および各国語更新履歴を追加・更新しました。

---

## v1.1.1 (2026-12-07)
* **アプリ名を `ColorfulToolkit` へ統一**：実行ファイル・タイトル・トレイ・自動起動タスク・単一インスタンスパイプ・設定フォルダ（`%LOCALAPPDATA%\ColorfulToolkit`、旧 `P16Toolkit` 設定を自動移行）を統一。
* **NVIDIA NVML 起動/復帰クラッシュ修正**：ハイブリッド休止中や一部 VBIOS 非対応環境（`nvmlDeviceGetMaxClockInfo` 等）での例外ガードを強化。
* **既定 `Fn + Esc` クイック表示ホットキー（カスタマイズ可）**：Clevo DCHU `OutLog`（`Arg001^149`）経由で既定の **`Fn + Esc`** からウィンドウを前面表示可能にし、設定画面での再割り当てに対応。
* **設定画面とバージョン情報カード**：長いホットキーラベルの見切れ修正、キー録音修正、バージョン・GitHub リンクカードを追加。

---

## v1.1.0 (2026-12-06)
* カスタムグローバルホットキー録音、画面解像度連動リフレッシュレート切替、14 種項目別 OSD フィルタ、ホーム更新間隔設定（`500 ms` ~ `5000 ms`）、日・英・中 3 言語切替（英・日は AI 翻訳）を追加。

---

## v1.0.0 (2026-12-06)
* 初回リリース：Clevo DCHU パフォーマンスモード、デュアルファン 3 点カーブ、充電しきい値、キーボードバックライト、dGPU ゼロウェイク管理、NVAPI DRS FPS 上限、PawnIO Intel `MSR 0x610` 電力制御、Windows `powrprof` 調整、自動連携、CLI に対応。
