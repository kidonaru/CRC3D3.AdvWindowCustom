# CRC3D3.AdvWindowCustom

CRC 3D 3 の ADV のメッセージウィンドウと選択肢の見た目を変える BepInEx 5 プラグインです。

枠つきの黒い箱と話者別の色つき文字、画面右上の選択肢を、ノベルゲーム風の見た目に置き換えます。

- 画面下に、上端だけが透明へぼける横いっぱいの半透明の帯を敷く
- 本文は白文字に暗い縁取り
- 名前は枠を消し、帯の上に大きめの縁取り文字で出す。上半分が白、下端がゲームの話者別の色になるグラデーションで、縁取りにも話者別の色を少し混ぜる
- フォントを源ノ角ゴシック（Source Han Sans JP）に変える
- 選択肢は画面中央に縦に並べ、左右の端が透明へぼける薄い白の下地に、縁取りつきの白文字を中央寄せで出す

対象は通常の ADV ウィンドウ（`AdvBaseMessageWindow`）と選択肢です。バックログ、吹き出し型や動画風のウィンドウは変えません。

## 導入

1. BepInEx 5 を CRC 3D 3 に導入します。
2. `BepInEx\config\BepInEx.cfg` の `[Chainloader]` で `HideManagerGameObject = true` にします。
   CRC 3D 3 は起動中に BepInEx の管理オブジェクトを破棄するため、これが無いとプラグインが止まります。
3. [Releases](https://github.com/kidonaru/CRC3D3.AdvWindowCustom/releases) から zip をダウンロードし、中身をゲームフォルダ（`CRC 3D 3.exe` のあるフォルダ）へそのまま展開します。
   `BepInEx\plugins\CRC3D3.AdvWindowCustom\` に `CRC3D3.AdvWindowCustom.dll` と `fonts` フォルダが置かれます。

## ウィンドウ

Alt+N で設定ウィンドウを開閉できます。ADV を含む、どの場面でも開けます。
ウィンドウや色・フォントのポップアップの上の操作では ADV は進みません。
入力欄に入力中はゲームのキー操作が止まります。
変更はすぐ画面に反映され、cfg に保存されます。スライダーのドラッグ中は保存を待ち、左ボタンを離したときにまとめて保存します。
「全体」タブの「すべての見た目を既定に戻す」で、見た目の設定をまとめて既定値に戻せます（確認あり。開閉キー・ウィンドウの位置と倍率は残ります）。

## 設定

初回起動で `BepInEx\config\CRC3D3.AdvWindowCustom.cfg` が作られます。
ゲームの起動中にファイルを保存すると、1 秒ほどで画面へ反映されます。

長さと位置は、画面を 1920×1080 としたときの単位です。色は `RRGGBBAA` で書きます。

| セクション | キー | 既定 | 内容 |
|---|---|---|---|
| General | Enabled | true | false にすると、ウィンドウも選択肢も元の見た目に戻し、テキスト送りの効果音も鳴らす |
| Window | ToggleKey | Alt+N | ウィンドウを開閉するキー。Ctrl・Shift・Alt と Unity の KeyCode 名を + でつなぐ。読めない値や、修飾キーだけ・Enter・マウスのボタンの値は既定のキーを使う |
| Window | UIScale | 1 | ウィンドウの表示倍率（0.5〜3） |
| Window | X | -1 | ウィンドウの左位置。負なら右寄せで開く |
| Window | Y | -1 | ウィンドウの上位置。負なら右寄せで開く |
| Window | Width | -1 | ウィンドウの幅。負なら初期サイズ 360 を使う |
| Window | Height | -1 | ウィンドウの高さ。負なら初期サイズ 480 を使う |
| Band | Color | FFFFFF8C | 帯の色。アルファは帯の濃さ |
| Band | Height | 240 | 帯の高さ |
| Band | FadeRatio | 0.3 | 帯の上端が透明へぼける範囲（帯の高さに対する割合、0〜1） |
| Message | FontFile | SourceHanSansJP-Bold.otf | 本文のフォント。`fonts` フォルダにあるファイル名。空にするとゲームのフォント |
| Message | FontSize | 36 | 本文の文字サイズ |
| Message | Width | 1200 | 本文の表示幅（画面中央に置く） |
| Message | Height | 160 | 本文の表示高さ。はみ出た行は表示されない |
| Message | BottomOffset | 32 | 画面下端から本文の下端までの距離 |
| Message | LineSpacing | -25 | 本文の行間の調整（TextMeshPro の lineSpacing。0 でフォント既定の行間） |
| Message | UseTalkerColor | false | true にすると、本文にゲームの話者別の色を使う |
| Message | AdvanceSound | false | true にすると、クリックや Enter でテキストを送るときにゲームの効果音を鳴らす |
| Message | TextColor | FFFFFFFF | 本文の文字色 |
| Message | OutlineColor | 281914FF | 本文の縁取りの色 |
| Message | OutlineWidth | 0.1 | 本文の縁取りの太さ（0〜0.5） |
| Message | ShadowEnabled | true | true にすると、本文の文字に影を付ける |
| Message | ShadowColor | 281914FF | 本文の影の色。アルファは影の濃さ |
| Message | ShadowOffsetX | 1.5 | 本文の影の右方向へのずれ（-20〜20） |
| Message | ShadowOffsetY | 1.5 | 本文の影の下方向へのずれ（-20〜20） |
| Message | ShadowSoftness | 0 | 本文の影のぼかし（0〜1） |
| Message | ShadowSpread | 0 | 本文の影の広がり。縁取りを含めた文字の外形からの太らせ量（-0.5〜0.5） |
| Name | FontFile | SourceHanSansJP-Heavy.otf | 名前のフォント。`fonts` フォルダにあるファイル名。空にするとゲームのフォント |
| Name | FontSize | 44 | 名前の文字サイズ |
| Name | OffsetX | -40 | 本文の左端から名前の左端までの横方向の距離 |
| Name | OffsetY | 250 | 画面下端から名前の中心までの距離 |
| Name | TextColor | FFFFFFFF | 名前の文字色。TalkerGradient が true のときはグラデーションの上側の元になる色 |
| Name | TalkerGradient | true | 名前を上から下へのグラデーションにする。上側は TextColor（GradientTopStrength で話者別の色を混ぜられる）、下端はゲームの話者別の色 |
| Name | GradientWhiteRatio | 0.3 | グラデーションで、上端の色のままにする範囲（文字の高さに対する割合、0〜1）。その下で下端の色へ変わる |
| Name | GradientTopStrength | 0.15 | グラデーションの上端に出す話者別の色の強さ（1 で話者別の色そのもの、0 で TextColor のまま） |
| Name | GradientStrength | 0.6 | グラデーションの下端に出す話者別の色の強さ（1 で話者別の色そのもの、0 で TextColor のまま） |
| Name | OutlineColor | 000000FF | 名前の縁取りの色 |
| Name | OutlineTalkerTint | 0.35 | 名前の縁取りに混ぜる、ゲームの話者別の色の割合（0〜1。0 で OutlineColor のまま） |
| Name | OutlineWidth | 0.15 | 名前の縁取りの太さ（0〜0.5） |
| Name | ShadowEnabled | true | true にすると、名前の文字に影を付ける |
| Name | ShadowColor | 000000FF | 名前の影の色。アルファは影の濃さ |
| Name | ShadowTalkerTint | 0.35 | 名前の影に混ぜる、ゲームの話者別の色の割合（0〜1。0 で ShadowColor のまま）。アルファは ShadowColor のもの |
| Name | ShadowOffsetX | 3 | 名前の影の右方向へのずれ（-20〜20） |
| Name | ShadowOffsetY | 3 | 名前の影の下方向へのずれ（-20〜20） |
| Name | ShadowSoftness | 0 | 名前の影のぼかし（0〜1） |
| Name | ShadowSpread | 0 | 名前の影の広がり。縁取りを含めた文字の外形からの太らせ量（-0.5〜0.5） |
| Choices | Enabled | true | false にすると、選択肢だけ元の見た目に戻す |
| Choices | FontFile | SourceHanSansJP-Bold.otf | 選択肢のフォント。`fonts` フォルダにあるファイル名。空にするとゲームのフォント |
| Choices | FontSize | 30 | 選択肢の文字サイズ |
| Choices | TextColor | FFFFFFFF | 選択肢の文字色。縁取りと影は本文（Message）の設定を使う |
| Choices | Color | FFFFFF66 | 選択肢の下地の色 |
| Choices | HighlightTextColor | FFB8CCFF | マウスを乗せた選択肢の文字色。下地の色は変えない |
| Choices | Width | 900 | 選択肢 1 つの幅 |
| Choices | Height | 72 | 選択肢 1 つの高さ |
| Choices | Spacing | 22 | 選択肢どうしの間隔 |
| Choices | CenterY | 540 | 画面上端から、並んだ選択肢全体の中心までの距離（540 で画面の上下中央） |
| Choices | EdgeFadeRatio | 0.35 | 下地の左右の端が透明へぼける範囲（幅に対する割合、0〜0.5） |
| Choices | SlideDistance | 40 | 選択肢が現れるときに右から滑り込む距離（0 でその場に現れる） |

ゲーム内コンフィグの「メッセージウィンドウの透明度」は、帯の濃さにそのまま掛かります。

既定の文字サイズ・幅・行間は、元のウィンドウと同じ文字数（3 行で約 96 文字）が収まるように決めています。
文字を大きくする・幅を狭める・フォントを変えるときは、長い台詞が途中で切れないか確認してください。

## フォント

`fonts` フォルダの `.otf` / `.ttf` を、cfg の `FontFile` にファイル名で指定して使えます。
指定したファイルが無い・読めないときは、警告をログに出してゲームのフォントで表示します。
フォントに収録されていない文字も、ゲームのフォントで表示します。

同梱の源ノ角ゴシックは SIL Open Font License 1.1 で配布されています（`fonts\SourceHanSansJP-LICENSE.txt`）。

## 規約

### MOD規約

※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」を購入されている方のみが利用できます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」上で表示する目的以外の利用は禁止します。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。

## ビルド

.NET SDK が必要です。`GameDir` に CRC 3D 3 のインストール先を渡します。

```
dotnet build -c Release -p:GameDir="D:\CRC 3D 3"
```

`-p:Deploy=true` を付けると、ビルドした DLL と `fonts` フォルダを `BepInEx\plugins\CRC3D3.AdvWindowCustom\` へコピーします。
ゲームの起動中は DLL がロックされていてコピーに失敗するので、ゲームを終了してから実行します。

## リリース

ゲームフォルダは環境変数 `GAME_DIR` か、リポジトリ直下の `.env` に `GAME_DIR=D:\CRC 3D 3` と書いて渡します。

1. `bump-version.bat <major|minor|patch>` でバージョンを上げます。下の変更履歴に `TODO` の見出しが入るので、内容を書いてコミットし、push します
2. `release.bat` で Release ビルドを行い、`output\` に配布用 zip を作ります（中身の確認用。公開時は deploy.bat が作り直します）
3. `deploy.bat -DryRun` で公開前チェックと Release Note を確認し、`deploy.bat` で GitHub Releases に公開します

## 変更履歴

### v0.1.0
- 初回リリース
