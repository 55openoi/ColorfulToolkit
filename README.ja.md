# ColorfulToolkit

[简体中文](README.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | [更新履歴](CHANGELOG.ja.md)

> [!NOTE]
> **AI 生成・AI 翻訳・実機検証範囲に関するお知らせ**
> * 本リポジトリのコード、ハードウェア制御ラッパー、UI 設計は主に **AI アシスタントの支援により生成** されています。また、**本日本語ドキュメントおよび 英語・日本語・韓国語・ロシア語 UI ローカライズは AI による翻訳** です。
> * **実機検証範囲**：本ツールは **`COLORFUL P16 23` でのみ実機動作確認済み** です。その他の COLORFUL 製機種および Clevo DCHU 互換ノートPC については、汎用認識のみ対応しており実機での個別テストは行っておりません。**他機種ではご自身の責任で動作確認を行った上でご使用ください**。

[Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit) に着想を得た、軽量・高 DPI 対応のオープンソースハードウェア制御ツールです。**COLORFUL（七彩虹）製ノートPC および Clevo DCHU 対応機種** 向けに設計されており、純正 Control Center / `Fn hotkeys and OSD` の代替として動作します。

![ColorfulToolkit メイン画面 — ライブモニタリング・電源・GPU・ディスプレイ管理](docs/dashboard-preview.jpg)

## 📑 目次
* [✨ 主な機能](#-主な機能)
* [📥 インストールとビルド方法](#-インストールとビルド方法)
* [📄 ライセンスと免責事項](#-ライセンスと免責事項)

---

## ✨ 主な機能

* **ワンクリックインストーラー & ランタイム/DCHU 自動検出 (v1.2.0+)**
  * 約 `6.9 MB` の軽量セットアップウィザード（`ColorfulToolkit-v*-Setup.exe`）を提供。ショートカット作成および `--tray` 自動起動設定に対応しています。
  * **`.NET 10.0 Desktop Runtime (x64)`**、**`PawnIO`**、**`DCHU` サービス**の導入状況を自動検出し（再検出対応）、不足している必須ランタイムのみオンデマンドで取得・インストールします。
  * **「公式 Control Center GUI を削除する（DCHU サービス・ドライバーは保持）」** オプションを搭載し、純正の重複画面を除去しつつ `CCDCHUService` / `InsydeDCHU.dll` を安全に温存します（手動アンインストールによるファン回転数ゼロ・GPU/充電モード無効化を防止）。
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
  * **ホットキー録音 & `Fn + Esc` クイック表示**：既定で **`Fn + Esc`** により `ColorfulToolkit` を素早く前面表示でき、他のホットキーと同様に任意キーへ変更可能です。設定画面のボタンをクリックして修飾キー（Ctrl / Alt / Shift / Win）＋キーや `Fn + Esc` を録音でき、重複検出・クリア（`×` / `Backspace`）・`Esc` キャンセル・既定値リセット、さらに設定画面でのバージョン・GitHub 情報表示に対応。
* **自動連携・省電力トレイ待機・CLI**
  * AC / バッテリー切替時の自動プロファイル適用、ゲーム/アプリ起動中の自動適用＆終了時復元（未設定時はスキャン停止、有効時はネイティブ `CreateToolhelp32Snapshot` を使用）。
  * トレイ格納時はページタイマー停止・センサーハンドル解放・Windows 効率モード（EcoQoS）移行とメモリ整理を行い、待機 CPU 約 `0%` を維持します。
  * CLI オプション：`--tray`、`--mode quiet|powersaving|performance|entertainment`、`--gpu-pl <W>`、`--cpu-pl <PL1> <PL2>`、`--cpu-freq <MHz>`、`--refresh <Hz>`。

---

## 📥 インストールとビルド方法

### 方法 1：ワンクリックインストーラー（推奨）
1. [Releases](https://github.com/55openoi/ColorfulToolkit/releases) から最新の **`ColorfulToolkit-v*-Setup.exe`**（約 `6.9 MB`）をダウンロードします。
2. **`.NET 10.0 Desktop Runtime (x64)`**・**`PawnIO`**・**`DCHU`** が自動検出され、不足ランタイムのみ選択してオンライン導入できます。
3. 公式 Control Center 導入済みの場合は、**「公式 Control Center GUI を削除する（DCHU サービス・ドライバーは保持）」** にチェックを入れたまま進めることで、下層サービスを壊さず競合画面のみを除去できます。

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

## 📄 ライセンスと免責事項

本プロジェクトは [MIT License](LICENSE) で公開されています。

1. **AI 生成・AI 翻訳の明記**：コード・ドキュメントは主に AI 支援で生成され、英語・日本語・韓国語・ロシア語 UI・ドキュメントは AI により翻訳されています。
2. **実機検証範囲と自己責任テスト**：本ソフトウェアが実機で検証されているのは **`COLORFUL P16 23` モデルのみ** です。他の COLORFUL シリーズ（`X15 / X17 / P15 / G15 / G16 / EVOL / MEOW` 等）や他社 Clevo OEM 機種では EC 仕様・VBIOS・電源制御が異なる場合があり、作者による実機テストは行われていません。**対象外機種での動作はユーザーご自身でテスト・検証してください**。
3. **無保証（AS IS）**：本ソフトウェアは「現状のまま」提供され、明示・黙示を問わず一切の保証を行いません。EC / DCHU・MSR・NVML / NVAPI・デバイスノード・レジストリを直接操作するため、温度管理やデータバックアップはご自身の責任で実施してください。
4. **非提携声明**：独立したオープンソースツールであり、COLORFUL・Clevo・NVIDIA・Intel・AMD・Microsoft・Lenovo Legion Toolkit 開発元とは公式な関連・承認関係にありません。
