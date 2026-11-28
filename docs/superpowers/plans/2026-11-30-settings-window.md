# 設定ウィンドウ 実装計画

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** AdvWindowCustom の cfg の見た目の 38 項目を、Alt+N で開くゲーム内ウィンドウから変えられるようにする。ウィンドウ操作中は ADV が進まない。

**Architecture:** FieldTweaks と同じ MTEUtils（サブモジュール）の `DockableWindowBase` / `WindowManagerBase` でウィンドウを作る。色の選択とコンボボックスのポップアップは PostEffects と同じ順で WindowManager に登録する。項目は `ConfigFile` から section・key で引き、行の並びと日本語名は `SettingsLayout` の表で決める。ADV が進まないよう、`CRC.InputManager` と `InputUtility` に Harmony の prefix を当てる（判定は純粋関数に切り出してテストする）。

**Tech Stack:** C# / netstandard2.1、BepInEx 5（HarmonyX）、Unity 2022.3 IMGUI、MTEUtils、xunit（net9.0）

**Spec:** `docs/superpowers/specs/2026-11-30-settings-window-design.md`

## Global Constraints

- 既存の cfg の項目名・セクション名・値の意味を変えない
- 新しい項目はセクション `Window`: `ToggleKey`（既定 `Alt+N`）、`UIScale`（1）、`X` / `Y` / `Width` / `Height`（すべて -1）。名前と意味は FieldTweaks の `Settings` と同じだが、**既定値は設計書に従う**（FieldTweaks の Width/Height は 320/400 なので写さない）。Width/Height が負なら初期サイズ 360×480 として扱い、そのサイズから右寄せの位置を計算する
- cfg を手で保存すると約 1 秒で反映される今の動き（`StyleSettings.ReloadIfFileChanged`）を残す。**外部で保存された値は、ウィンドウの未保存の変更より優先する**（手の編集を消さない）
- ゲームの逆コンパイル結果をソースに取り込まない（公開前提）
- コメントとログは日本語。関数内のコメントは「<却下した案>は採らない。<採ると起きる問題>」の形だけ
- git worktree を使わない。`main` で直接作業する
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`、配備: `-p:Deploy=true`（ゲーム停止中のみ）
- テスト: `dotnet test tests/CRC3D3.AdvWindowCustom.Tests`。合格に加え、実行件数がその Task の想定と合うことを見る
- FieldTweaks（`D:\CRC 3D 3\work\CRC3D3.FieldTweaks`）・PostEffects から写すファイルは、写したうえで名前空間を `CRC3D3.AdvWindowCustom` に替える（MTEUtils と `src/MTEUtilsCrc` は `COM3D2.MotionTimelineEditor` のまま）。写し元は変更しない

## Review Focus

1. ウィンドウの上で押したまま外へドラッグして離す → 離した瞬間も ADV が進まない（Task 2 のテスト）
2. 色の選択・フォント一覧のポップアップ（メインウィンドウの外に出る）の上でクリック → ADV が進まない（Task 5 で、表示中の全ウィンドウの矩形で判定する）
3. 外部で cfg を保存した直後（1 秒の読み直しより前）に GUI で値を変える → 外部の値が消えない（Task 3 の契約と Task 5 の実機確認）
4. スライダーのドラッグ中は cfg を書かず、離したときに 1 回だけ書く。保存に失敗したら未保存のまま残す（Task 2 のテスト）
5. `fonts` フォルダに無いファイル名が cfg に入っている → コンボボックスはその名前を選択中として出し、例外を出さない（Task 2 のテスト）

---

### Task 1: テストプロジェクトと、FieldTweaks から写す純粋な判定

**Files:**
- Create: `tests/CRC3D3.AdvWindowCustom.Tests/CRC3D3.AdvWindowCustom.Tests.csproj`（FieldTweaks のテスト csproj と同じ形。Unity を参照しない）
- Create: `src/Window/HotkeyInputRule.cs`、`src/Window/FieldCursorRule.cs`（FieldTweaks の `src/` から写す）
- Create: `tests/CRC3D3.AdvWindowCustom.Tests/HotkeyInputRuleTests.cs`、`FieldCursorRuleTests.cs`（FieldTweaks のテストを写す）
- Modify: `tools/release/config.ps1`（`$TestProject = 'tests\CRC3D3.AdvWindowCustom.Tests'`）

**Interfaces:**
- Produces: `HotkeyInputRule.IsReserved<TKey>(TKey bindKey, Modifiers bindModifiers, TKey gameKey, Modifiers pressed)`、`HotkeyInputRule.ToModifiers(bool ctrl, bool shift, bool alt)`、`FieldCursorRule.Decide(bool isWindowShown, bool isCursorLocked, bool isFieldMoveMode, bool isUnlockedByPlugin)`（FieldTweaks と同じ）

- [ ] **Step 1:** テスト csproj と写したテストを置き、`dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → 型が無くてコンパイルエラー
- [ ] **Step 2:** 2 つの判定を写して名前空間を替え、テスト csproj にリンクする（`<Compile Include="../../src/Window/....cs" Link=...>`）
- [ ] **Step 3:** `dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → FieldTweaks の 2 ファイル分と同じ件数がすべて合格。`dotnet build -p:GameDir="D:\CRC 3D 3"` → 成功（本体の `src/**/*.cs` が tests を含まないこと）
- [ ] **Step 4:** コミット `test: テストプロジェクトを足し、開閉キーとカーソルの判定を FieldTweaks から写す`

### Task 2: 入力の遮断・保存の遅延・フォント一覧・項目の表（純粋なロジック）

**Files:**
- Create: `src/Window/WindowPressTracker.cs`、`src/Window/InputBlockRule.cs`、`src/Window/PendingConfigSave.cs`、`src/Window/FontFileList.cs`、`src/Window/SettingsLayout.cs`
- Test: 同名の `*Tests.cs` を `tests/CRC3D3.AdvWindowCustom.Tests/` に置き、5 ファイルをテスト csproj にリンクする

**Interfaces:**
- Produces:
  - `sealed class WindowPressTracker { bool Update(int frame, bool anyButtonHeld, bool mouseOverWindow); }` — 戻り値は「今の押下がウィンドウの上で始まったか」。押下が始まったフレームのカーソル位置だけで決め、ボタンをすべて離すまで保つ。離したフレームも true を返し、その次のフレームで false に戻る（離した瞬間の `GetMouseButtonUp` も止めるため）。**同じ frame で何度呼んでも状態は 1 回だけ進み、同じ値を返す**（Harmony の prefix とプラグインの Update のどちらが先に呼んでも同じ結果にするため）
  - `static class InputBlockRule`:
    - `bool ShouldBlockMouse(bool windowShown, bool mouseOverAnyWindow, bool pressStartedOnWindow)` — `windowShown && (mouseOverAnyWindow || pressStartedOnWindow)`
    - `bool ShouldBlockGameKeys(bool windowShown, bool textFieldFocused)` — `windowShown && textFieldFocused`
  - `sealed class PendingConfigSave { void MarkDirty(); void Discard(); bool ShouldSave(bool mouseButtonHeld); void MarkSaved(); bool IsDirty { get; } }` — `ShouldSave` は dirty かつボタンを離しているときに true（dirty は下ろさない）。保存に成功したら呼び側が `MarkSaved()` で下ろす。失敗したら dirty のまま次の機会に再び true になる。`Discard()` は外部の編集を読み込んだときに未保存の変更を捨てる
  - `static class FontFileList { IReadOnlyList<string> List(string directory); IReadOnlyList<string> WithCurrent(IReadOnlyList<string> files, string current); }` — `List` は `.otf` / `.ttf` のファイル名（拡張子付き、大文字小文字を区別しない昇順）。フォルダが無い・読めない（`IOException`・`UnauthorizedAccessException`）ときは空。`WithCurrent` は先頭に空文字（＝ゲームのフォント）を置き、`current` が空でなく一覧に無ければ末尾に足す
  - `static class SettingsLayout { IReadOnlyList<Tab> Tabs { get; } }`、`sealed class Tab { string Title; string Section; IReadOnlyList<Row> Rows; }`、`sealed class Row { string Section; string Key; string Label; }` — タブは 全体（General）・帯（Band）・本文（Message）・名前（Name）・選択肢（Choices）の順。Label は README の「内容」の列を縮めた日本語（例: Band/Height → 「帯の高さ」）。全体タブは General/Enabled・Window/ToggleKey・Window/UIScale の 3 行（後ろ 2 行だけ Section が Window）

- [ ] **Step 1: テストを書く**
  - `WindowPressTrackerTests`: フレーム 1 でウィンドウ上で押す→2 で外へ→3 で離す→4、の戻り値が true・true・true・false。外で押してウィンドウへ入っても false。同じフレームで 2 回呼んでも 2 回目は 1 回目と同じ値で、状態が先へ進まない
  - `InputBlockRuleTests`: 閉じていれば常に false。開いていて、どれかのウィンドウの上にある・ウィンドウで押し始めた、のどちらかで true。入力欄にフォーカスがあるときだけキーを止める
  - `PendingConfigSaveTests`: dirty でもボタンを押している間は false。離すと true、`MarkSaved` しなければ次も true（保存の失敗を想定）、`MarkSaved` の後は false。`Discard` の後は false
  - `FontFileListTests`: 一時フォルダに `b.otf`・`A.ttf`・`c.txt` → `["A.ttf","b.otf"]`。無いフォルダ → 空。`WithCurrent(["A.ttf"], "gone.otf")` → `["", "A.ttf", "gone.otf"]`。`WithCurrent(["A.ttf"], "")` → `["", "A.ttf"]`
  - `SettingsLayoutTests`: 全行の (Section, Key) の集合が、次の 40 組と過不足なく一致する（見た目の 38 項目は `StyleSettings` の `Bind` と README の表の行に一致）。各タブの行数は 3・3・11・11・12。Window 以外の行の Section はタブの Section と一致
    - General: Enabled／Window: ToggleKey, UIScale
    - Band: Color, Height, FadeRatio
    - Message: FontFile, FontSize, Width, Height, BottomOffset, LineSpacing, UseTalkerColor, AdvanceSound, TextColor, OutlineColor, OutlineWidth
    - Name: FontFile, FontSize, OffsetX, OffsetY, TextColor, TalkerGradient, GradientWhiteRatio, GradientStrength, OutlineColor, OutlineTalkerTint, OutlineWidth
    - Choices: Enabled, FontFile, FontSize, TextColor, Color, HighlightColor, Width, Height, Spacing, CenterY, EdgeFadeRatio, SlideDistance
- [ ] **Step 2:** `dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → 型が無くてコンパイルエラー
- [ ] **Step 3:** 5 つのクラスを実装する
- [ ] **Step 4:** `dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → Task 1 の件数に今回の件数を足した数がすべて合格
- [ ] **Step 5:** コミット `feat(window): 入力の遮断・保存の遅延・フォント一覧・項目の表の判定を足す`

### Task 3: MTEUtils の取り込み、Window セクション、保存の調停

**Files:**
- Modify: `.gitmodules` / `MTEUtils`（`git submodule add -b master https://github.com/kidonaru/COM3D2.MTEUtils.git MTEUtils`。FieldTweaks と同じコミット `0562d144` に合わせる）
- Modify: `CRC3D3.AdvWindowCustom.csproj`（FieldTweaks の csproj の MTEUtils のリンク 26 行と、`MTEUtils\GUIView.cs` が無いときのエラーを写す）
- Create: `src/MTEUtilsCrc/MTEUtils.cs`、`HostClients.cs`、`README.md`（FieldTweaks から写す）
- Create: `src/Window/WindowSettings.cs`
- Modify: `src/StyleSettings.cs`

**Interfaces:**
- Produces:
  - `sealed class WindowSettings { const string DefaultToggleKey = "Alt+N"; ConfigEntry<string> ToggleKey; ConfigEntry<float> UIScale; ConfigEntry<int> WindowX, WindowY, WindowWidth, WindowHeight; WindowSettings(ConfigFile config); void SetPlacement(RectInt rect); }` — 説明文・UIScale の範囲は FieldTweaks の `Settings` の Window セクションと同じ。`SetPlacement` は 4 項目に値を書くだけで、**保存しない**（FieldTweaks の `SaveWindowPlacement` の `config.Save()` は写さない。保存は Task 5 の共通の経路で行う）
  - `StyleSettings` の変更:
    - `OnSettingChanged`: Section が `Window` の変更は `Changed` に流さない。更新時刻（`_lastWriteTimeUtc`）は、`_config.SaveOnConfigSet` が true のとき（＝その変更でファイルが書かれたとき）だけ記録し直す。ウィンドウが自動保存を止めている間の変更では記録しない（未読の外部更新を既読扱いにしないため）
    - `bool ReloadIfFileChanged()` — 戻り値を足す。読み直したら true
    - `void NoteFileWritten()` — 自分で `ConfigFile.Save()` に成功した直後に呼び、更新時刻を記録し直す

- [ ] **Step 1:** サブモジュール・リンク・`MTEUtilsCrc` を足し、`dotnet build -p:GameDir="D:\CRC 3D 3"` → 成功（警告 0）
- [ ] **Step 2:** `WindowSettings` と `StyleSettings` の変更を入れ、`Plugin.Awake` で `new WindowSettings(Config)` を作る（まだ使わない）。`Plugin.Update` の `ReloadIfFileChanged()` の呼び方は変えない
- [ ] **Step 3:** ビルド成功。`dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → Task 2 と同じ件数がすべて合格
- [ ] **Step 4:** コミット `build: MTEUtils を取り込み、ウィンドウ用の設定と保存の調停を足す`

### Task 4: ゲーム入力の遮断（Harmony）

**Files:**
- Create: `src/Window/GameInputGuard.cs`（FieldTweaks の `GameHotkeyGuard` を写して広げる）

**Interfaces:**
- Consumes: `HotkeyInputRule`（Task 1）
- Produces: `internal static class GameInputGuard { static void Install(Func<KeyBind> getToggleKey, Func<bool> shouldBlockMouse, Func<bool> shouldBlockGameKeys); static void Uninstall(); }`
  - `CRC.InputManager.GetKey/GetKeyDown/GetKeyUp(VirtualKeyCode)`: 開閉キーと一致、または `shouldBlockGameKeys()` なら false
  - `CRC.InputManager.GetMouseButton/GetMouseButtonDown/GetMouseButtonUp(MouseButtonType)`: `shouldBlockMouse()` なら false
  - `Scourt.Utility.InputUtility.GetKeyDown(KeyCode)`: 引数が `KeyCode.Return` かつ `shouldBlockGameKeys()` なら false
  - Install の失敗時は当てた分を外してエラーを出し、例外を投げない。prefix の例外は 1 回だけログを出し、以後は素通し（FieldTweaks と同じ）
  - `shouldBlockMouse` は prefix の中から呼ばれる。中で `WindowPressTracker.Update(Time.frameCount, ...)` を回すので、プラグインの Update との順序に依らず今のフレームの判定になる

- [ ] **Step 1:** 実装してビルド成功
- [ ] **Step 2:** `Plugin.Awake` で Install（判定のラムダは Task 5 まで `() => false`）、`OnDestroy` で Uninstall
- [ ] **Step 3:** 配備して実機で `HarmonyLib.Harmony.GetPatchInfo` を見て、7 メソッドに prefix が当たることを確かめる（`crc3d3-devbridge:restart-verify`。セーブはロードだけ）
- [ ] **Step 4:** コミット `feat(window): ウィンドウ操作中のゲーム入力を止める仕組みを足す`

### Task 5: ウィンドウ本体

**Files:**
- Create: `src/Window/WindowManager.cs`（FieldTweaks の `WindowManager` を写す。カーソルのロック解除・カメラ・EventSystem の遮断を含む）
- Create: `src/Window/MainWindow.cs`（FieldTweaks の `MainWindow` の枠組みを写し、中身を差し替える）
- Modify: `src/Plugin.cs`（開閉キー、`WindowManager` の Update / OnGUI、タイトル画面で閉じる、例外で閉じる。FieldTweaks の `Plugin` に倣う）
- Modify: `README.md`（「設定」の前に「ウィンドウ」の節: Alt+N、どこでも開ける、ウィンドウの上の操作で ADV が進まない、入力欄に入力中はゲームのキー操作が止まる。表に Window セクションの 6 項目）

**Interfaces:**
- Consumes: `WindowSettings`、`SettingsLayout`、`FontFileList`、`PendingConfigSave`、`WindowPressTracker`、`InputBlockRule`、`GameInputGuard`、`StyleSettings.ReloadIfFileChanged` / `NoteFileWritten`
- Produces: `MainWindow(WindowSettings windowSettings, ConfigFile config, StyleSettings styleSettings, string fontsDirectory)`、`WindowManager(WindowSettings settings, MainWindow mainWindow)`、`MainWindow.ApplyValue(ConfigEntryBase entry, object value)`（GUI からの書き込みはすべてここを通る。実機確認で eval から呼ぶ）

- [ ] **Step 1: 枠と登録。** `windowTitle` は `"AdvWindowCustom " + MyPluginInfo.PLUGIN_VERSION`。WindowId は `815379`（FieldTweaks の 815378 と重ならない）。`WindowManager.Init` で PostEffects の `Manager/WindowManager.cs` と同じ順に登録する: メインウィンドウ → `ColorPickerWindow.instance` → `ComboBoxPopupWindow.instance`（コンボボックスを持つウィンドウより後）。カーソルがウィンドウ上にあるかは、PostEffects の `UpdateInputBlock` と同じく、**表示中の全ウィンドウ**の矩形で判定する。EventSystem・カメラの遮断、押下の追跡、`GameInputGuard` のマウスの判定は、すべてこの同じ判定を使う
- [ ] **Step 2: 配置。** 起動時、`WindowSettings` の Width/Height が負なら 360×480、X/Y が負なら右寄せで位置を決める（サイズを決めてから位置を計算する）。動かしたら `WindowSettings.SetPlacement` → `PendingConfigSave.MarkDirty()`
- [ ] **Step 3: 行を描く。** `SettingsLayout` の行ごとに `config[section, key]` を `ConfigEntryBase` で引き、`SettingType` で部品を選ぶ:
  - `float` → `DrawSliderValue`（min/max は `AcceptableValueRange<float>`、範囲の無い UIScale は FieldTweaks の範囲、既定値は `DefaultValue`）
  - `Color` → `DrawColor`（`GetColorFieldCache`、リセットは既定値。アルファも変えられる）
  - `bool` → `DrawToggle`
  - Key が `FontFile` → `GUIComboBox<string>`（項目は `FontFileList.WithCurrent(一覧, 今の値)`、空文字は「ゲームのフォント」と表示）。一覧（`FontFileList.List`）はウィンドウを開いたときに 1 回だけ読む。読めなかったら空で、警告を 1 回だけ出す
  - Window/ToggleKey → 文字入力欄と「適用」ボタン。入力中の文字列は MainWindow が持ち、ConfigEntry へは「適用」を押したときだけ書く。書く前に FieldTweaks の `Plugin.IsUsableToggleKeyCode` と同じ判定で確かめ、使えない値なら書かずにウィンドウに理由を出す
  - 表に無い・引けない行は、ウィンドウを初めて描くときに 1 回だけ警告を出して飛ばす
- [ ] **Step 4: 書き込みと保存の調停。** `ApplyValue` は次の順で動く:
  1. `styleSettings.ReloadIfFileChanged()` を呼ぶ。true（外部の編集を読み込んだ）なら `PendingConfigSave.Discard()`
  2. `entry.BoxedValue = value`、`PendingConfigSave.MarkDirty()`

  ウィンドウを開いている間は `config.SaveOnConfigSet = false`。`MainWindow.Update` で `ShouldSave(Input.GetMouseButton(0))` が true なら、`ReloadIfFileChanged()` が true のときは `Discard()` して保存しない。false なら `config.Save()` → 成功したら `styleSettings.NoteFileWritten()` と `MarkSaved()`、失敗（`IOException` など）したら警告を出して dirty のまま次の機会に回す。閉じる・破棄するときは同じ手順で保存を試み、成否にかかわらず `finally` で `SaveOnConfigSet` を元の値へ戻し、入力の遮断を解く
- [ ] **Step 5: 遮断の判定をつなぐ。** `GameInputGuard` に渡すラムダ:
  - マウス: `InputBlockRule.ShouldBlockMouse(isShowWnd, 表示中の全ウィンドウのどれかの上, pressTracker.Update(Time.frameCount, 何かのボタンを押している, 表示中の全ウィンドウのどれかの上))`
  - キー: `InputBlockRule.ShouldBlockGameKeys(isShowWnd, GUIUtility.keyboardControl != 0)`
- [ ] **Step 6:** ビルド成功・`dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → Task 2 と同じ件数がすべて合格
- [ ] **Step 7: 実機で確かめる**（`crc3d3-devbridge:restart-verify`。セーブはロードだけで、ゲーム内でセーブしない。cfg は試す前に控え、終わったら戻す）
  - ウィンドウを eval で開閉し、表示中は `shouldBlockMouse` がカーソルの位置に応じて変わる。閉じると常に false
  - ADV の場面で `ApplyValue` に帯の高さなどを渡すと画面が変わり、`Update` の後で cfg のファイルが書かれる。もう一度 `ReloadIfFileChanged()` を呼んでも false（自分の保存を読み直さない）
  - 外部の編集を優先すること: cfg の別の項目（例: Name/FontSize）をファイルに直接書いて保存し、1 秒以内に `ApplyValue` で Band/Height を変える → Name/FontSize は外部の値のまま、cfg のファイルにも残る
  - ウィンドウの位置だけを変えても `RefreshAll` が呼ばれない（`StyleSettings.Changed` に計測用のハンドラーを足して数える。終わったら外す）。位置と見た目を続けて変えても、cfg の書き込みはボタンを離したときの 1 回
  - 色の選択とフォント一覧のポップアップを開き、`ColorPickerWindow.instance` / `ComboBoxPopupWindow.instance` が表示中になり、その矩形の上でも `shouldBlockMouse` が true
  - プラグイン由来の例外がログに無い
  - 実際のキー・クリックはユーザーに確かめてもらう: Alt+N で開閉、ウィンドウとポップアップの上のクリック・ドラッグ（外で離す）で ADV が進まない、入力欄で Esc や Enter を押しても ADV が反応しない、色・アルファ・フォントを変えると画面に出る
- [ ] **Step 8:** コミット `feat(window): 見た目の設定をゲーム内で変えるウィンドウを追加する`

## レビュー却下メモ

- なし（2026-11-30 の plan-review の指摘 R1〜R10 はすべて取り込んだ）
