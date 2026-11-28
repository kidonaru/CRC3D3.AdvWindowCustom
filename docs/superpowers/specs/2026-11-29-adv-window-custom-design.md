# ADV ウィンドウの見た目カスタム 設計

## 目的

CRC 3D 3 の ADV メッセージウィンドウ（枠つきの黒い箱＋話者別の色つき文字）を、ノベルゲーム風の見た目に寄せる。
画面下に横いっぱいの半透明グラデーション帯を敷き、枠を消し、白文字に縁取りを付け、名前を帯の上に太い縁取り文字で出す。

## 範囲

- 対象は `AdvBaseMessageWindow`（型がちょうど `AdvSystem.MessageDisplayClassicStyle` のもの）だけ。
- 範囲外: 選択肢ボタン、バックログ、下部ツールバーの追加、派生クラスのウィンドウ（`CharaSpeechWindow`、`MessageDisplayNewStyle`）。

## 制約（実機で確認済み）

- ウィンドウは `Parent/MessageBg`（Image、1000×139）の下に `AdvMessage`（本文 TMP）と `NamePlate`（9 スライス Image）/`CharaNameText`（名前 TMP）を持つ。
- Canvas は 1920×1080 基準の ScaleWithScreenSize。レイアウト値はこの基準で持つ。
- `CharaSpeechWindow` と `MessageDisplayNewStyle` は `MessageDisplayClassicStyle` を継承し `base.Awake()` を呼ぶ。パッチは型の完全一致で絞る。
- 文字色は `SetMessage` と `MessageManager.RefreshTalkerColor` が、色セッター経由で話者別の色に上書きする。
- `visible = true` のたびに `ApplyMessageBackgroundTransparency` が背景のアルファを `1 - messageWindowTransparent` で上書きする。
- フォントは `Root_BIZUDGothic-Regular SDF`（日本語はフォールバック `ja_BIZUDGothic-Regular SDF`、39pt・padding 5）。
  縁取りは `_OutlineWidth` と同じ値を `_FaceDilate` に入れると文字が痩せない。padding が小さいので太さの上限は 0.5 程度。

## 方式

採用: **Harmony で `Awake` などに Postfix を当て、既存の uGUI 要素を書き換える**。

- 却下: 毎フレーム `Update` で上書きする。無駄が多く、ゲーム側の更新と取り合いになる。
- 却下: 独自の Canvas とテキストを作って元のウィンドウを隠す。文字送り・非表示・親の付け替えなどゲーム側の制御を全部作り直すことになる。

## 構成

- `Plugin`: 設定のバインド、Harmony パッチの適用、設定変更時の再適用。
- `StyleSettings`: BepInEx の設定項目をまとめる。
- `AdvWindowStyler`（対象ウィンドウに付ける MonoBehaviour）: 元の値を覚え、`Apply()` で見た目を書き換え、`Restore()` で戻す。
- `Patches`: `Awake` の Postfix で `AdvWindowStyler` を付ける。色セッターの Prefix で色を差し替える。`ApplyMessageBackgroundTransparency` の Postfix で帯の濃さを掛け直す。
- `GradientSprite`: 下が不透明・上が透明の縦グラデーションのスプライトを作る。

## 設定（cfg。ファイルを保存すると 1 秒以内に反映）

| セクション | キー | 既定 |
|---|---|---|
| General | Enabled | true |
| Band | Color（アルファが帯の濃さ） | 1A17178C |
| Band | Height / FadeRatio | 240 / 0.3 |
| Message | FontFile | SourceHanSansJP-Bold.otf |
| Message | FontSize / Width / Height / BottomOffset / LineSpacing | 36 / 1200 / 160 / 32 / -25 |
| Message | UseTalkerColor | false |
| Message | TextColor / OutlineColor / OutlineWidth | FFFFFFFF / 281914FF / 0.3 |
| Name | FontFile | SourceHanSansJP-Heavy.otf |
| Name | FontSize / OffsetX / OffsetY | 44 / -40 / 250 |
| Name | TextColor / TalkerGradient / GradientWhiteRatio / GradientStrength | FFFFFFFF / true / 0.5 / 0.6 |
| Name | OutlineColor / OutlineTalkerTint / OutlineWidth | 000000FF / 0.35 / 0.2 |
| Choices | Enabled / FontFile / FontSize / TextColor | true / SourceHanSansJP-Bold.otf / 30 / FFFFFFFF |
| Choices | Color / HighlightColor / EdgeFadeRatio | FFFFFF66 / FFB8CCBF / 0.35 |
| Choices | Width / Height / Spacing / CenterY / SlideDistance | 900 / 72 / 22 / 400 / 40 |

## 追加の要望（2026-11-29、実装中に受領）

- フォントはリポジトリの `fonts/`（源ノ角ゴシック）を使う。実行時に DLL の隣の `fonts` フォルダから読み、TMP の動的フォントアセットを作る。
  アトラスの余白をゲームのフォントより大きく取り（48pt・余白 9）、縁取りを太くできるようにする。
- 下地を参考画像に近づける。下へ濃くなるグラデーションではなく、一様な濃さで上端だけが透明へぼける帯にする。
- 名前はグラデーションにする。上側は `Name.TextColor`、下端はゲーム設定の話者別の色。
  話者色を白で薄めるのではなく、中間までを白のままにして、その下で話者色へ変える（`Name.GradientWhiteRatio`）。
  TMP の頂点グラデーションは上下 2 色しか持てないので、縦 1 列のテクスチャを作ってマテリアルの `_FaceTex` に入れる。
  TMP 標準のテクスチャマッピングは、文字の余白ぶん負の座標が出て詰め込み形式（uv2.x）で化けるため、
  `OnPreRenderText` で各頂点の縦位置を自前で書き込む。
  ゲームが名前の色セッターへ渡す話者色を Prefix で受け取り、テクスチャと縁取りの色を更新する。
- 名前の縁取りは黒の細め（0.2）にし、話者色を少し混ぜる（`Name.OutlineTalkerTint`）。
- 名前のグラデーションを少し薄くする。下端の色を話者色そのものではなく、白と混ぜた色にする（`Name.GradientStrength`）。
- 選択肢もノベルゲームでよくある見た目に近づける（当初は範囲外としていたが、追加で対象にした）。
  画面右上に並ぶ枠つきのボタンを、画面中央に縦に並ぶ横長のバーにする。下地は薄い白で左右の端をぼかし、文字は白＋縁取りで中央寄せ。
  - `ChoicesManager` に `ChoicesStyler` を付ける。ゲームのレイアウトグループ（右上寄せ）は止め、表示中の数に合わせて上下中央に自前で並べる。
    並べ直すのは `ChoicesManager.SetPage` の Postfix（表示する選択肢が入れ替わる唯一の箇所）。
  - `ChoicesButton` は Awake で覚えた位置と幅を、登場の動き（幅ぶん右から滑り込む）とマウスオーバー（横へずらす）に使う。
    並べ直すたびにこの 2 つを書き換え、滑り込む距離は `Choices.SlideDistance`、マウスオーバーのずれは 0 にする。
  - ボタンは SpriteSwap で切り替わるので、通常とハイライトの 2 枚のスプライトを色ごと焼いて作る。

## 確認方法

見た目の変更なので、実機のスクリーンショットで確認する。純粋なロジックはグラデーションのアルファ計算だけなので、テストプロジェクトは作らない。
