# 文字の影 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 本文・名前・選択肢の文字に、設定ウィンドウから調整できるぼかし付きの影を付ける。

**Architecture:** ゲームの TMP シェーダーは Underlay の分岐が削られているので、対象の文字の直前の兄弟に影用の `TextMeshProUGUI` を置き、毎フレーム（LateUpdate）元の文字から内容と配置を写して少しずらす。影のマテリアルは元の文字のマテリアルを複製し、縁取りを消して `_FaceDilate`（広がり）と `_OutlineSoftness`（ぼかし）で影の形を作る。設定は縁取りと同じく本文・名前で別に持ち、選択肢は本文の設定を使う。

**Tech Stack:** C# netstandard2.1 / BepInEx 5 / TextMeshPro（ゲーム同梱）/ xUnit（net9.0、純粋な計算だけをソース直リンク）

**Spec:** `docs/superpowers/specs/2026-12-01-text-shadow-design.md`

## Global Constraints

- コメントとログは日本語。関数内コメントは `// <却下した案>は採らない。<採ると起きる問題>` の形だけ
- `src/**/*.cs` は csproj が自動で拾う。テストに入れる純粋なファイルは tests の csproj に `<Compile Include=... Link=...>` で足す
- 影は単色（名前のグラデーションは付けない）。帯・下地には付けない
- `Enabled = false`・`Choices.Enabled = false`・Styler の破棄で、影の GameObject とマテリアルを残さない
- ビルド: `dotnet build -c Release -p:GameDir="D:\CRC 3D 3"`。`-p:Deploy=true` で実機へコピー（ゲーム起動中は DLL がロックされて失敗する）
- テスト: `dotnet test tests/CRC3D3.AdvWindowCustom.Tests`

## Review Focus

1. 本文が一文字ずつ表示される途中: 影も同じ文字数だけ出ている（影が全文を先に出さない）
2. 元の文字の GameObject が非アクティブ・TMP が無効になったとき: 影も消える（兄弟なので自動では消えない）
3. 元の文字の親にレイアウトグループがあるとき: 影が並べ替えの対象にならず、元の文字の位置もずれない（`LayoutElement.ignoreLayout`）
4. フォントや縁取りの設定を変えたとき: 影のマテリアルも新しいフォントに作り直され、古いマテリアルが漏れない
5. 影の兄弟がマウス操作を奪わない（`raycastTarget = false`）。選択肢のボタンのクリックが今まで通り効く

すべて Task 3 Step 4 の実機確認で見る（Unity 依存のため単体テストは無い）。

---

### Task 1: 影の設定項目と、影の形の計算

**Files:**
- Create: `src/ShadowRule.cs`
- Modify: `src/StyleSettings.cs`（Message・Name に項目を足す）
- Modify: `src/Window/SettingsLayout.cs`（本文・名前タブに行を足す）
- Modify: `tests/CRC3D3.AdvWindowCustom.Tests/CRC3D3.AdvWindowCustom.Tests.csproj`（`src/ShadowRule.cs` をリンク）
- Test: `tests/CRC3D3.AdvWindowCustom.Tests/ShadowRuleTests.cs`
- Modify: `tests/CRC3D3.AdvWindowCustom.Tests/SettingsLayoutTests.cs`（行数と全キーの期待値）
- Modify: `README.md`（設定表に行を足す）

**Interfaces:**
- Produces:
  - `public static class ShadowRule` （Unity 非依存）
    - `public static float FaceDilate(float outlineWidth, float spread)` — 影の `_FaceDilate`。縁取りを含めた文字の外形に揃えるため `outlineWidth * 1.5f + spread` を [0, 1] に収める（1.5 は仮の係数。根拠: プラグインは縁取りに `_FaceDilate = _OutlineWidth = w` を入れ、TMP の SDF では縁取りの外側は `_OutlineWidth` の半分だけ外へ出る。ただし `_ScaleRatioA` が縁取りと影のマテリアルで違うと合わないので、Task 3 Step 4 の比較で確定し、係数を変えたらテストも直す）
    - `public static bool IsVisible(bool enabled, float alpha)` — `enabled && alpha > 0`
  - `StyleSettings` に、Message と Name それぞれ:
    - `ShadowEnabled`（bool、既定 true）「影を付ける」
    - `ShadowColor`（Color、既定 `000000B3`）「影の色（RRGGBBAA）。アルファは影の濃さ」
    - `ShadowOffsetX`（float、既定 3、範囲 -20〜20）「影の右方向へのずれ」
    - `ShadowOffsetY`（float、既定 3、範囲 -20〜20）「影の下方向へのずれ」
    - `ShadowSoftness`（float、既定 0.3、範囲 0〜1）「影のぼかし」
    - `ShadowSpread`（float、既定 0、範囲 -0.5〜0.5）「影の広がり（縁取りを含めた文字の外形からの太らせ量）」
  - プロパティ名: `MessageShadowEnabled`・`MessageShadowColor`・`MessageShadowOffset`（`Vector2`、x = OffsetX、y = -OffsetY で anchoredPosition 向けに変換済み）・`MessageShadowSoftness`・`MessageShadowSpread`、Name も同じ形（`NameShadow...`）
  - 既定値は Task 3 の実機確認で見直してよい（変えたら README も直す）

- [ ] **Step 1: 失敗するテストを書く** — `ShadowRuleTests.cs`

```csharp
[Theory]
[InlineData(0f, 0f, 0f)]
[InlineData(0.2f, 0f, 0.3f)]
[InlineData(0.2f, 0.1f, 0.4f)]
[InlineData(0f, -0.3f, 0f)]   // 0 未満は 0
[InlineData(0.5f, 0.5f, 1f)]  // 1 を超えたら 1
public void 縁取りを含めた外形に広がりを足して0から1に収める(float outline, float spread, float expected)
    => Assert.Equal(expected, ShadowRule.FaceDilate(outline, spread), 3);

[Theory]
[InlineData(true, 0.7f, true)]
[InlineData(true, 0f, false)]
[InlineData(false, 0.7f, false)]
public void 有効でアルファが正のときだけ影を出す(bool enabled, float alpha, bool expected)
    => Assert.Equal(expected, ShadowRule.IsVisible(enabled, alpha));

[Fact]
public void 本文と名前のタブに影の行がある()
// SettingsLayout の Message・Name タブの末尾 6 行が Shadow{Enabled,Color,OffsetX,OffsetY,Softness,Spread} の順で入っている
```

既存の `SettingsLayoutTests` も直す:
- `五つのタブを指定の順序と行数で表示する`: 行数を `{ 3, 3, 17, 17, 12 }` にする
- `四十項目が過不足や重複なく対応する` → `五十二項目が過不足や重複なく対応する` に改名し、期待キーに `Message/Shadow*`・`Name/Shadow*` の 12 個を足す

- [ ] **Step 2: テストが失敗するのを確かめる** — `dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → `ShadowRule` が無くてビルドエラー
- [ ] **Step 3: `ShadowRule` を実装し、テストの csproj にリンクする。StyleSettings に 12 項目、SettingsLayout の本文タブ（OutlineWidth の後ろ）と名前タブ（OutlineWidth の後ろ）に 6 行ずつ足す**。ラベル: 「影を付ける」「影の色」「影の右へのずれ」「影の下へのずれ」「影のぼかし」「影の広がり」の頭に「本文の」「名前の」を付ける
- [ ] **Step 4: テストが通るのを確かめる** — `dotnet test tests/CRC3D3.AdvWindowCustom.Tests` → PASS。本体も `dotnet build -c Release -p:GameDir="D:\CRC 3D 3"` が通る
- [ ] **Step 5: README の設定表に 12 行を足す**（Choices の TextColor の説明に「影は本文の設定を使う」を足す）
- [ ] **Step 6: コミット** — `feat: 文字の影の設定項目を足す`

### Task 2: 影の部品 `TextShadow`

**Files:**
- Create: `src/TextShadow.cs`

**Interfaces:**
- Consumes: `ShadowRule.FaceDilate`・`ShadowRule.IsVisible`
- Produces:
  - `internal struct ShadowStyle { public bool Enabled; public Color Color; public Vector2 Offset; public float Softness; public float Spread; }`
  - `internal sealed class TextShadow : MonoBehaviour`
    - `public static TextShadow Create(TMP_Text source)` — `source` の親の下に `"<source名>Shadow"` を作り、兄弟順で `source` の直前へ置く。`TextMeshProUGUI`（`raycastTarget = false`）と `LayoutElement { ignoreLayout = true }` を付ける
    - `public void Configure(ShadowStyle style, float outlineWidth)` — 値を覚え、マテリアルの値を更新する
    - `public void Remove()` — マテリアルと GameObject を破棄する。呼んだ後は使わない

振る舞い（`Sync()` を LateUpdate で毎フレーム、加えて `Create` 直後と `Configure` の最後で 1 回呼ぶ。作成時の TMP は無効にしておき、最初の `Sync` までは描かない）:
- `source` が破棄済みなら自分を破棄する
- 表示: `source.isActiveAndEnabled && ShadowRule.IsVisible(style.Enabled, style.Color.a)` のときだけ自分の TMP を有効にする。表示しないときは以下の写しを飛ばす（無効時に毎フレームのメッシュ更新をしない）
- 写すもの（値が変わったときだけ代入）: `text`、`font`、`fontSize`、`fontStyle`、`alignment`、`lineSpacing`、`characterSpacing`、`wordSpacing`、`margin`、`enableWordWrapping`、`overflowMode`、`richText`、`enableKerning`、`enableAutoSizing`・`fontSizeMin`・`fontSizeMax`、`maxVisibleCharacters`・`maxVisibleLines`・`firstVisibleCharacter`、RectTransform の anchorMin/anchorMax/pivot/sizeDelta/localRotation/localScale、`anchoredPosition + style.Offset`
- 単色: 影の TMP は `overrideColorTags = true`、`enableVertexGradient = false` にする（本文の色タグやグラデーションを影に持ち込まない）
- 色: `new Color(style.Color.r, g, b, style.Color.a * source.color.a)`（元の文字のフェードに合わせる）
- マテリアル: `source.fontSharedMaterial` が前回と違えば複製し直す（古いものは破棄）。複製したら `_FaceTex` を null、`_OutlineWidth` を 0、`_FaceColor` を白にする。`Configure` と作り直しのたびに `_FaceDilate = ShadowRule.FaceDilate(outlineWidth, style.Spread)`、`_OutlineSoftness = style.Softness` を入れ、`UpdateMeshPadding()` を呼ぶ
- `OnDestroy` でマテリアルを破棄する

- [ ] **Step 1: `TextShadow` と `ShadowStyle` を実装する**
- [ ] **Step 2: ビルドが通るのを確かめる** — `dotnet build -c Release -p:GameDir="D:\CRC 3D 3"`
- [ ] **Step 3: コミット** — `feat: 文字を複製して後ろに描く影の部品を足す`

### Task 3: 本文・名前・選択肢に影を付ける

**Files:**
- Modify: `src/AdvWindowStyler.cs`
- Modify: `src/ChoicesStyler.cs`

**Interfaces:**
- Consumes: `TextShadow.Create/Configure/Remove`、`ShadowStyle`、Task 1 の `StyleSettings` のプロパティ

- [ ] **Step 1: AdvWindowStyler** — `_messageShadow`・`_nameShadow` を持つ。`Apply` の最後で、無ければ `TextShadow.Create`、あれば再利用し、`Configure(MessageStyle, MessageOutlineWidth)` / `Configure(NameStyle, NameOutlineWidth)` を呼ぶ。`Restore` で `Remove()` して null に戻す（`OnDestroy` は `Restore` 経由で片付く）
- [ ] **Step 2: ChoicesStyler** — `ButtonParts` に `TextShadow Shadow` を足す。`Apply` のボタンごとに作成・`Configure(本文の ShadowStyle, MessageOutlineWidth)`。`ButtonParts.Restore` と `OnDestroy` で `Remove()`
- [ ] **Step 3: ビルドして実機へ配備する** — ゲームを終了してから `dotnet build -c Release -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`、ゲームを起動してセーブをロードし、ADV の会話と選択肢が出る場面まで進める（crc3d3-devbridge:restart-verify スキルに従う）
- [ ] **Step 4: 実機で確かめる**（screenshot と eval_csharp）
  - 本文・名前・選択肢に、右下へずれたぼかし付きの影が文字の後ろに出ている
  - 本文の一文字ずつの表示中に撮り、影の文字数が本文と同じ（`maxVisibleCharacters` か `text` の長さを eval で比べる）
  - 影の外形の係数を確定する: 影の色を不透明の赤、ずれ 0・広がり 0・ぼかし 0 にし、縁取りの太さ 0／0.2／0.5 で、影が縁取りの外側からはみ出さず内側にも引っ込まないかを拡大して撮る。ゲーム既定フォントとカスタムフォントの両方で見る。揃わなければ `ShadowRule.FaceDilate` の係数を直し、テストも直す
  - カスタムフォントに無い文字（ゲームフォントへのフォールバック）を含む文でも影が単色・同じぼかしで出る（フォールバック用のサブメッシュのマテリアルに影の値が伝わるか）。伝わらなければ、サブメッシュのマテリアルの扱いを決めてから進む
  - 色タグを含む文で、影が単色のまま
  - 設定ウィンドウで影の色・ずれ・ぼかし・広がり・オンオフを変えると即座に反映される。フォントを変えても影が追従し、古いマテリアルが残らない（`Resources.FindObjectsOfTypeAll<Material>()` の数を切り替えの前後で比べる）
  - 元の文字の GameObject の非アクティブ化→再表示、TMP の `enabled` の無効化→再有効化で、影も消えて戻る
  - 親にレイアウトグループがある文字（選択肢など）で、影を付けても元の文字の位置が変わらない（付ける前後の `anchoredPosition` を比べる）
  - 名前が変わった直後・長い選択肢・解像度の変更の直後に、影が前の位置や白い文字で一瞬見えない
  - 有効／無効とフォント切替を何度か繰り返したあと、`General.Enabled = false`・`Choices.Enabled = false` で影が残らない（`Resources.FindObjectsOfTypeAll<TextShadow>()` で非アクティブも含めて数える）
  - 選択肢のクリック・マウスオーバーが今まで通り効く
  - 既定値の見え方が読みやすさに効いているかを見て、必要なら既定値を調整する（README とテストも合わせる）
- [ ] **Step 5: コミット** — `feat: 本文・名前・選択肢の文字に影を付ける`
