# ADV ウィンドウの見た目カスタム Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task（subagent-driven-development は使わない）。実装完了後は code-review スキルでレビューする。 Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** CRC 3D 3 の ADV メッセージウィンドウを、下部グラデーション帯＋縁取り白文字の見た目に変える BepInEx 5 プラグインを作る。

**Architecture:** Harmony で `AdvSystem.MessageDisplayClassicStyle` の `Awake` に Postfix を当て、対象ウィンドウに `AdvWindowStyler` を付ける。`AdvWindowStyler` が元の値を覚えて uGUI 要素を書き換え、設定変更時に再適用、無効化時に復元する。色と帯の濃さはゲーム側が上書きするので、その箇所もパッチする。

**Tech Stack:** C#（netstandard2.1）、BepInEx 5.4.21、HarmonyX（BepInEx 同梱の `0Harmony.dll`）、Unity 2022.3.62 uGUI / TextMeshPro（ゲームの `Unity.TextMeshPro.dll`・`UnityEngine.UI.dll` を参照）。

**Spec:** `docs/superpowers/specs/2026-11-29-adv-window-custom-design.md`

## Global Constraints

- 対象は型がちょうど `AdvSystem.MessageDisplayClassicStyle` のインスタンスだけ。派生クラス（`CharaSpeechWindow`、`MessageDisplayNewStyle`）には何もしない。全パッチで `__instance.GetType() == typeof(MessageDisplayClassicStyle)` を確認する。
- レイアウト値は Canvas 基準解像度 1920×1080 の単位。
- コードコメントとログ文言は日本語。関数内コメントは「採らなかった案とその理由」だけ。
- ゲーム由来の DLL は成果物に含めない（参照はすべて `Private=false`）。
- 設定の既定値は Spec の表のとおり。
- git worktree は使わない。GitHub への公開は行わない。
- ビルドは `dotnet build -c Debug -p:GameDir="D:\CRC 3D 3"`。ゲーム起動中は plugins への配備コピーが失敗しうるので、配備は `-p:Deploy=true` を付けたときだけ行う。

## Review Focus

テストプロジェクトは作らない（Spec の「確認方法」）。以下は Task 4 の実機確認で見る。

0. cfg ファイルを保存したら、ゲームを再起動せずに見た目が変わること。
1. ウィンドウを非表示→再表示したとき（右クリック）、帯の濃さが元の不透明な値に戻らないこと。
2. 話者が変わったとき・コンフィグで話者色を変えたとき、`UseTalkerColor=false` なら白のままであること。
3. `Enabled=false` に切り替えたら元の見た目（枠・位置・色・フォントサイズ・マテリアル）へ完全に戻ること。
4. 名前が空のメッセージ（地の文）で名前が出ず、帯と本文だけが出ること。
5. `CharaSpeechWindow` など派生ウィンドウの見た目が変わらないこと。
6. `UseTalkerColor` を false→true→false と切り替えたとき、メッセージを進めなくても色が切り替わること。
7. `Enabled` を複数回切り替えても、名前プレートの幅が現在の名前に合い、マテリアルが増え続けないこと。
8. 3 行に折り返す長文が帯の中に収まること。

---

### Task 1: プロジェクトの骨組み

**Files:**
- Create: `CRC3D3.AdvWindowCustom.csproj`, `src/Plugin.cs`, `.gitignore`

- [ ] **Step 1:** `.gitignore` に `bin/`、`obj/`、`.claude/` を書く。
- [ ] **Step 2:** csproj を作る。`D:\CRC 3D 3\work\CRC3D3.DevBridge\plugin\CRC3D3.DevBridge.csproj` の BepInEx 5 部分を元にする（BepInEx 6 分岐と Mono.CSharp は落とす）。
  - `AssemblyName`/`RootNamespace`/`Product` = `CRC3D3.AdvWindowCustom`、`Version` = `0.1.0`、`TargetFramework` = `netstandard2.1`。
  - `GameDir` の解決と検証（`ValidateGameDir`）は DevBridge と同じ。
  - 参照: `Assembly-CSharp`（`Publicize="true"`）、`Unity.TextMeshPro`、`UnityEngine.UI`（いずれも `$(GameDir)\CRC 3D 3_Data\Managed\`）、`0Harmony`（`$(GameDir)\BepInEx\core\`）。すべて `Private=false`。
  - `Deploy` ターゲット: `AfterTargets="Build"`、`Condition="'$(Deploy)' == 'true'"` で `$(TargetPath)` を `$(GameDir)\BepInEx\plugins\CRC3D3.AdvWindowCustom\` へコピーする。
- [ ] **Step 3:** `src/Plugin.cs` に `[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)] public class Plugin : BaseUnityPlugin` を作り、`Awake` で `internal static ManualLogSource Log` を設定して読み込みログを出す。
- [ ] **Step 4:** `dotnet build -c Debug -p:GameDir="D:\CRC 3D 3"` が警告 0・エラー 0 で通ることを確認する。
- [ ] **Step 5:** コミット（`chore: プロジェクトの骨組みを追加する`）。

### Task 2: 設定とスタイル適用

**Files:**
- Create: `src/StyleSettings.cs`, `src/GradientSprite.cs`, `src/AdvWindowStyler.cs`

**Interfaces（Produces）:**
- `internal sealed class StyleSettings`
  - `StyleSettings(ConfigFile config)`: Spec の表の全項目を `ConfigEntry<T>` としてバインドする（色は `ConfigEntry<Color>`、数値は `float`、真偽は `bool`）。`OutlineWidth` は `AcceptableValueRange<float>(0f, 0.5f)`、`BandHeight`・`MessageWidth`・`MessageHeight` は `(1f, 2160f)`、`FontSize` は `(1f, 200f)`、位置オフセットは `(-2160f, 2160f)`。
  - 各項目は読み取り専用プロパティで値を返す: `Enabled`、`BandColor`、`BandHeight`、`MessageFontSize`、`MessageWidth`、`MessageHeight`、`MessageBottomOffset`、`UseTalkerColor`、`MessageTextColor`、`MessageOutlineColor`、`MessageOutlineWidth`、`NameFontSize`、`NameOffsetX`、`NameOffsetY`、`NameTextColor`、`NameOutlineColor`、`NameOutlineWidth`。
  - `event Action Changed`: いずれかの項目が変わったら発火（`ConfigFile.SettingChanged` と `ConfigFile.ConfigReloaded` を中継）。
  - `void ReloadIfFileChanged()`: cfg ファイルの最終更新時刻が前回と違えば `ConfigFile.Reload()` を呼ぶ。メインスレッドから呼ぶ前提（`FileSystemWatcher` は別スレッドで通知が来るので使わない）。
- `internal static class GradientSprite`
  - `static float AlphaAt(float t)`: `t`（0=下端、1=上端）に対し `1 - t*t` を 0..1 にクランプして返す。
  - `static Sprite Create()`: 幅 1・高さ 64・RGBA32・Clamp の白テクスチャに `AlphaAt` のアルファを入れたスプライトを返す。`hideFlags = HideAndDontSave`。
- `internal sealed class AdvWindowStyler : MonoBehaviour`
  - `static AdvWindowStyler Attach(MessageDisplayClassicStyle display, StyleSettings settings)`: 既に付いていればそれを返す。`display` の `_messageBackground`・`_namePlateBackground`・`_messgeTextDisplayText`・`_charaNameDisplayText` のどれかが null なら警告ログを出して null を返す。
  - `void Refresh()`: `settings.Enabled` なら `Apply()`、そうでなければ `Restore()`。
  - `float BandAlphaScale { get; }`: 適用中は `settings.BandColor.a`、未適用なら 1。
  - `bool IsApplied { get; }`
  - `void Restore()`: 下記のとおり元へ戻す。
  - `OnDestroy` で `Restore()` し、生成したスプライト・テクスチャ・マテリアルを破棄する。

**Apply の内容**（実機の試作で確認した値。座標は親 `Parent`＝全画面に対するもの）:

| 要素 | 変更 |
|---|---|
| `MessageBg`（Image） | `sprite` = グラデーション、`type` = Simple、`color` = `BandColor`（アルファは `BandColor.a × (1 - messageWindowTransparent)`）。RectTransform: anchorMin (0,0)、anchorMax (1,0)、pivot (0.5,0)、anchoredPosition (0,0)、sizeDelta (0, `BandHeight`) |
| `AdvMessage`（TMP） | RectTransform: anchorMin = anchorMax = (0.5,0)、pivot (0.5,0)、sizeDelta (`MessageWidth`, `MessageHeight`)、anchoredPosition (0, `MessageBottomOffset`)。`margin` = 0、`fontSize` = `MessageFontSize`。縁取りを設定。`color` = `UseTalkerColor` なら話者色、そうでなければ `MessageTextColor` |
| `NamePlate`（Image） | `enabled = false`。RectTransform: anchorMin = anchorMax = (0.5,0)、pivot (0,0.5)、anchoredPosition (`-MessageWidth/2 + NameOffsetX`, `NameOffsetY`) |
| `CharaNameText`（TMP） | `fontSize` = `NameFontSize`。縁取りを設定。`color` = `UseTalkerColor` なら話者色、そうでなければ `NameTextColor` |

- 縁取り用のマテリアルは、本文用・名前用を `new Material(元の fontSharedMaterial)` で 1 つずつ作って使い回し、`tmp.fontSharedMaterial` に入れる（`tmp.fontMaterial` は切り替えのたびにインスタンスが増えるので使わない）。`_FaceDilate` = 幅、`_OutlineWidth` = 幅、`_OutlineColor` = 色を入れ、`UpdateMeshPadding()` と `SetAllDirty()` を呼ぶ。
- 話者色は `GameMain.ConfigManager?.game` が null なら保存してある元の色を使う。
- NamePlate の幅（`sizeDelta.x`）は保存・復元の対象にせず、`Apply()` と `Restore()` の最後に現在の名前から計算し直す（ゲームの `charaNameText` セッターと同じ式: 名前テキストの 1 行目の幅 + `CharaNameText` の `anchoredPosition.x × 2`）。
- 元の値は最初の `Apply()` の直前に 1 度だけ保存する（各 RectTransform の anchorMin/anchorMax/pivot/anchoredPosition/sizeDelta、Image の sprite/type/color/enabled、TMP の fontSharedMaterial/fontSize/margin/color）。
- `Restore()` は最初に `IsApplied = false` にしてから保存した値を書き戻す（色は TMP へ直接書く）。背景のアルファは `1 - messageWindowTransparent`、文字色は話者色に戻す。未適用なら何もしない。

- [ ] **Step 1:** `StyleSettings` を実装する。
- [ ] **Step 2:** `GradientSprite` を実装する。
- [ ] **Step 3:** `AdvWindowStyler` を実装する。
- [ ] **Step 4:** ビルドが警告 0・エラー 0 で通ることを確認する。
- [ ] **Step 5:** コミット（`feat: ウィンドウの見た目を書き換える AdvWindowStyler を追加する`）。

### Task 3: パッチとプラグインの配線

**Files:**
- Create: `src/Patches.cs`
- Modify: `src/Plugin.cs`

**Interfaces:**
- Consumes: Task 2 の `StyleSettings`、`AdvWindowStyler.Attach` / `Refresh` / `BandAlphaScale` / `IsApplied`。
- Produces: `Plugin.Settings`（`internal static StyleSettings`）。

**Patches（すべて型の完全一致で絞る）:**

| 対象 | 種別 | 動作 |
|---|---|---|
| `MessageDisplayClassicStyle.Awake` | Postfix | `AdvWindowStyler.Attach` して `Refresh()` |
| `messageTextColor` セッター | Prefix（`ref Color32 value`） | 適用中かつ `UseTalkerColor=false` なら `value` を `MessageTextColor` に差し替える |
| `charaNameTextColor` セッター | Prefix（`ref Color32 value`） | 同上で `NameTextColor` |
| `ApplyMessageBackgroundTransparency` | Postfix | 適用中なら `_messageBackground` のアルファに `BandAlphaScale` を掛ける |

- 適用中かどうかは `__instance.GetComponent<AdvWindowStyler>()` の `IsApplied` で判定する。

**Plugin:**
- `Awake`: `Settings` を作る → `Harmony.CreateAndPatchAll(typeof(Patches), GUID)` → 既に存在する対象ウィンドウ（`FindObjectsOfType<MessageDisplayClassicStyle>(true)`）にも `Attach`/`Refresh` する（ゲーム起動後に読み込まれた場合のため）→ `Settings.Changed` で生存中の全 `AdvWindowStyler`（非アクティブを含む）を `Refresh()`。
- `Update`: 1 秒おきに `Settings.ReloadIfFileChanged()` を呼ぶ。
- `OnDestroy`: `Settings.Changed` の購読を外し、パッチを外し、全 `AdvWindowStyler` を破棄する（破棄時に復元される）。
  - 注意: CRC は起動中に BepInEx の管理 GameObject を破棄するが、`HideManagerGameObject = true` が設定済みなので通常は呼ばれない。

- [ ] **Step 1:** `Patches` を実装する。
- [ ] **Step 2:** `Plugin` を配線する。
- [ ] **Step 3:** ビルドが警告 0・エラー 0 で通ることを確認する。
- [ ] **Step 4:** コミット（`feat: Harmony パッチで ADV ウィンドウへスタイルを適用する`）。

### Task 4: 実機確認と README

**Files:**
- Create: `README.md`

- [ ] **Step 1:** 稼働中のゲームで確認する。ゲームを再起動できるならユーザーの了承を得て `crc3d3-devbridge:restart-verify` の手順で配備（`-p:Deploy=true`）→起動→セーブをロードして ADV を表示する。再起動しない場合は、まず試作で書き換えた値を元に戻してから、ビルドした DLL を `eval_csharp` から `Assembly.LoadFile` で読み込み、`Plugin` を GameObject に `AddComponent` して確認する。
- [ ] **Step 2:** スクリーンショットで、帯・本文・名前が参考画像（寄せたい見た目: `D:marecco_work\picmarec (20261129-011458).png`、変更前: `D:marecco_work\picmarec (20261129-011538).png`）に近いことを確認する。
- [ ] **Step 3:** Review Focus の 0〜8 を `eval_csharp` とスクリーンショットで確認する。
- [ ] **Step 4:** `README.md` に、概要、導入（DLL の置き場所と `HideManagerGameObject = true` が必要なこと）、設定項目の表、ビルド方法を書く。
- [ ] **Step 5:** コミット（`docs: README を追加する`）。
- [ ] **Step 6:** 通常起動での適用（起動時に読み込まれ、後から生成されたウィンドウに付くこと）は、ゲームの再起動が要る。再起動せずに確認した場合は、未確認として報告する。

## レビュー却下メモ

- `crc3d3-devbridge:restart-verify` がスキル一覧に無いという指摘 — 誤検知。このセッションには存在する（レビュアー側の環境に見えていないだけ）。
- 解像度・画面比率を変えた確認 — 未確認のまま見送り。Canvas が幅基準でスケールし、帯は横ストレッチ、本文は中央固定幅なので 16:9 以外でも崩れない構成。
