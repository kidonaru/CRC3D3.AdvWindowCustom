# 設定ウィンドウ 設計

## 目的と理由

AdvWindowCustom の見た目の設定（今は `BepInEx\config\CRC3D3.AdvWindowCustom.cfg` を手で書き換える 38 項目）を、ゲームの中のウィンドウから変えられるようにする。

ユーザーの使い方は「ADV を進めながら、その場で見た目を詰める」。メッセージウィンドウと選択肢は ADV の場面にしか出ないので、見本を別に出す必要は無い。ADV の画面を見ながら値を動かし、すぐ反映されることが要になる。

## ゴール

- 開閉キー（既定 Alt+N）でウィンドウを開閉できる。キーは cfg で変えられる
- cfg の全 38 項目を、ウィンドウから変えられる。変えた値はすぐ画面のメッセージウィンドウ・選択肢に反映され、cfg にも保存される
- ウィンドウを操作している間、ADV が進まない（左クリックの文送り、Enter の文送りが起きない）。ウィンドウの裏のゲーム UI も押されない
- ウィンドウの位置・大きさを覚える（次に開いたとき、次に起動したとき）
- 開閉キーを押したとき、同じキーに割り当てられたゲームの操作は動かない（FieldTweaks・PostEffects と同じ）

## ゴールではないもの

- ADV の外で見本のメッセージウィンドウを出すこと
- 設定のプリセット（複数の見た目の保存・切り替え）
- 新しい設定項目を足すこと。ウィンドウは今の 38 項目を扱うだけ
- FieldTweaks・PostEffects のウィンドウが ADV 中にクリックを通してしまうか、の調査と修正（下の「申し送り」に書く）

## 失敗とみなすこと（動いていても）

- ウィンドウのスライダーやボタンを触ると、ADV の文が進む・選択肢が選ばれる
- スライダーを動かすたびに cfg が毎フレーム書き込まれ、カクつく
- cfg を手で編集して保存したとき、ウィンドウを開いていても反映されない、またはウィンドウの値が古いまま上書きして手の編集を消す

## 制約

- BepInEx 5、netstandard2.1、ゲームの Unity 2022.3.62（Mono）。既存の csproj・`MyPluginInfo`（BepInEx.PluginInfoProps）を使う
- 公開前提（GitHub Releases）。ゲームの逆コンパイル結果をソースに取り込まない
- 既存の cfg の項目名・セクション名・値の意味を変えない。既存利用者の cfg がそのまま読めること
- 今の「cfg を保存すると約 1 秒で反映」（`StyleSettings.ReloadIfFileChanged`）は残す
- コメント規約は親ワークスペースの CLAUDE.md に従う（関数内のコメントは「却下した案は採らない。採ると起きる問題」の形だけ、日本語）

## 作り方の候補と選んだもの

| 案 | 内容 | 長所 | 短所 |
|---|---|---|---|
| **A（採用）** | FieldTweaks と同じく MTEUtils（サブモジュール `kidonaru/COM3D2.MTEUtils`）の GUI 部品でウィンドウを作る | スライダー・色の選択・ドラッグ・位置の保存が既製。3 つのプラグインで見た目と操作が揃う | サブモジュールとリンクするファイルが増える |
| B | 外部プラグイン ConfigurationManager に任せる | コードがほぼ要らない | 利用者に別プラグインを入れてもらう必要がある。色は文字入力。文送りの対策は別に要る |
| C | MTEUtils を使わず IMGUI で一から書く | 依存が増えない | 色の選択・ドラッグなどを作り直す。他のプラグインと見た目が揃わない |

ユーザーが A を選んだ。

## 決まっていること

### 土台（FieldTweaks から写す）

- MTEUtils をサブモジュールとして足し、FieldTweaks の csproj と同じファイルだけをリンクする。`MTEUtils.cs` と `*Client.cs` は CRC でコンパイルできないので、FieldTweaks の `src/MTEUtilsCrc`（CRC 向けの差し替え）を写す
- ウィンドウの基盤（`MainWindow : DockableWindowBase`、`WindowManager : WindowManagerBase`）、位置・大きさの保存、UI 倍率、画面サイズ変更への追従、タイトル画面に戻ったら閉じる、例外時にウィンドウを閉じる処理は、FieldTweaks の作りに倣う
- ウィンドウは ADV の場面に限らず、どこでも開ける（ユーザーの判断）。フィールドの移動中はゲームがカーソルをロックするので、FieldTweaks と同じく、開いている間だけロックを外す処理（`FieldCursorRule` と `WindowManager` のカーソル・カメラの処理）も写す
- 開閉キーの判定と、同じキーのゲーム操作を止める仕組みは、FieldTweaks の `HotkeyInputRule` / `GameHotkeyGuard`（2026-11-30 に追加）をそのまま写す

### 新しい cfg の項目（セクション `Window`）

FieldTweaks と同じ名前・意味にする。

| キー | 既定 | 内容 |
|---|---|---|
| ToggleKey | Alt+N | ウィンドウを開閉するキー。読めない値・修飾キーだけの値は既定に戻す |
| UIScale | 1 | ウィンドウの倍率 |
| X / Y / Width / Height | -1 | ウィンドウの位置と大きさ。負の値なら画面の右寄せで開く |

N はゲームのキー割り当て（`InputManager` の E・Esc・M・Q・R・P・T）に無い。

### ウィンドウの中身

- 区分を 5 つに分ける: 全体（General）・帯（Band）・本文（Message）・名前（Name）・選択肢（Choices）。cfg のセクションと一致させる
- 区分はタブで切り替える（1 画面に 38 項目は縦に長すぎる）。タブの部品は MTEUtils の `TabBarDrawer` を使う
- 部品の対応:
  - 数値 → スライダー＋数値入力。範囲は cfg の `AcceptableValueRange` と同じ。リセット（既定値へ戻す）ボタンを付ける
  - 色 → 色の見本＋色の選択（MTEUtils の `ColorPickerWindow`）。アルファも変えられる
  - 真偽 → チェックボックス
  - フォント（`FontFile`）→ `fonts` フォルダのファイル一覧から選ぶコンボボックス。先頭に「ゲームのフォント」（空文字）を置く
- 項目の表示名は日本語にする。README の「内容」の列と同じ言い回しを使う

### 反映と保存

- ウィンドウで値を変えたら、`ConfigEntry.Value` を書く。既存の `SettingChanged` → `StyleSettings.Changed` → `RefreshAll` の流れで画面に出る
- スライダーのドラッグ中は、画面には毎回反映するが、cfg のファイルへは書かない。マウスの左ボタンを離したときに 1 回だけ保存する（`SaveOnConfigSet` を一時的に止めて、離したときに `ConfigFile.Save()`）
- 手で cfg を書き換えた場合は、今の `ReloadIfFileChanged` で読み直し、ウィンドウの表示もその値に追従する（ウィンドウは毎フレーム `ConfigEntry.Value` を読んで描くので、値を自前で持たない）
- 自分の保存で更新時刻が変わっても、`ReloadIfFileChanged` が二重に読み直さないこと（今は `OnSettingChanged` が更新時刻を記録しているが、保存を遅らせると、保存後の時刻を記録し直す必要がある）

### ADV を進めないための入力の遮断

ADV の文送りは `MessageManager.ProcessInput` で、次のどちらかが起きたとき:

- `InputUtility.GetKeyDown(KeyCode.Return)`
- `InputManager.GetMouseButtonDown(MouseButtonType.Left)` かつ `InputUtility.IsPassThroughHit(...)`（uGUI に当たらなかった）

FieldTweaks の遮断（カーソルがウィンドウ上にある間は EventSystem を止める）だけでは、uGUI の当たり判定が 0 件になり、文送りが起きる。そこで:

- カーソルがウィンドウ上にある間、またはウィンドウの上で押し始めたドラッグが続いている間は、`CRC.InputManager` の `GetMouseButton` / `GetMouseButtonDown` / `GetMouseButtonUp(MouseButtonType)` を Harmony の prefix で false にする
- ウィンドウの数値入力欄などにキーボードの入力先がある間（`GUIUtility.keyboardControl != 0`）は、ゲームのキー操作をすべて止める（作り手の判断）。対象は次の 2 つ
  - `CRC.InputManager` の `GetKey` / `GetKeyDown` / `GetKeyUp(VirtualKeyCode)`。Esc（サークルメニュー・オートとスキップの解除）や E・M・Q・R・P・T のゲーム操作が、入力欄への打鍵で動かないように
  - `InputUtility.GetKeyDown(KeyCode)` を Return に限って false にする（ADV の Enter の文送り）
  - `VirtualKeyCode` 版のパッチは開閉キーの遮断（`GameHotkeyGuard`）と同じメソッドに当たるので、1 つの prefix で「開閉キーと一致」または「入力欄に入力先がある」のどちらかなら止める形にまとめてよい
- EventSystem とカメラの止め方は FieldTweaks の `WindowManager.UpdateInputBlock` に倣う
- 止めるのはウィンドウを開いている間だけ。閉じたらすべて元に戻す

## 作り手に任せること

- ウィンドウの初期の大きさ、行の高さ、ラベルの幅
- タブの並びの細部（全体のタブに Enabled と開閉キーの説明を置く、など）
- テストの切り分け。純粋な判定（開閉キー、入力を止めるかどうかの判定、ドラッグ中の保存の遅延）はテストを書き、GUI と Harmony は実機で確かめる
- FieldTweaks から写すときに、AdvWindowCustom に要らない部分（テクスチャ・マテリアルの一覧など）を落とすこと
- 色の選択・文字の入力でも保存を遅らせるか、ウィンドウの位置を保存したときの cfg の更新時刻の扱い、ポップアップ（色の選択・コンボボックス）の矩形を「ウィンドウ上」の判定に含めるか。どれも「ADV が進まない」「手の編集を消さない」を満たす形で決める

## 実機での確かめ方

合成したキー・クリックはゲームの `Input` に届かない（PostEffects の `docs/crc-porting-notes.md`）。自動で確かめられるのは「パッチが当たる」「判定が正しい」「値を書くと画面が変わる」「cfg に保存される」まで。実際に Alt+N を押す・ウィンドウをクリックして ADV が進まないことは、ユーザーに確かめてもらう。

## 申し送り

- FieldTweaks・PostEffects のウィンドウも、ADV 中にウィンドウをクリックすると文が進む可能性がある（同じ遮断のしかたのため）。この設計で入れる入力の遮断がうまく行ったら、両方へ広げるかをユーザーに相談する
