# CRC3D3.AdvWindowCustom

CRC 3D 3 の ADV のメッセージウィンドウと選択肢を、ノベルゲーム風の見た目に置き換える BepInEx 5 プラグインです。

- 画面下に半透明の帯を敷き、本文と名前を縁取り文字で出す
- フォントを源ノ角ゴシック（Source Han Sans JP）に変える
- 選択肢を画面中央に縦に並べる

## 導入と使い方

導入方法・使い方・設定は、ドキュメントサイトにまとめています。

- [AdvWindowCustom のページ](https://kidonaru.github.io/CRC3D3.Docs/plugins/adv-window-custom)
- [BepInEx の導入](https://kidonaru.github.io/CRC3D3.Docs/guide/bepinex)（はじめて MOD を入れるときはここから）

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
