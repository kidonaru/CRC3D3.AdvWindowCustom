using System;
using System.Collections.Generic;

namespace CRC3D3.AdvWindowCustom
{
    public static class SettingsLayout
    {
        public static IReadOnlyList<Tab> Tabs { get; } = Array.AsReadOnly(new[]
        {
            new Tab("全体", "General",
                new Row("General", "Enabled", "見た目の変更を有効にする"),
                new Row("Window", "ToggleKey", "開閉キー"),
                new Row("Window", "UIScale", "UI の倍率")),
            new Tab("帯", "Band",
                new Row("Band", "Color", "帯の色"),
                new Row("Band", "Height", "帯の高さ"),
                new Row("Band", "FadeRatio", "上端がぼける範囲")),
            new Tab("本文", "Message",
                new Row("Message", "FontFile", "本文のフォント"),
                new Row("Message", "FontSize", "本文の文字サイズ"),
                new Row("Message", "Width", "本文の表示幅"),
                new Row("Message", "Height", "本文の表示高さ"),
                new Row("Message", "BottomOffset", "画面下端から本文までの距離"),
                new Row("Message", "LineSpacing", "本文の行間の調整"),
                new Row("Message", "UseTalkerColor", "本文に話者別の色を使う"),
                new Row("Message", "AdvanceSound", "テキスト送りの効果音を鳴らす"),
                new Row("Message", "TextColor", "本文の文字色"),
                new Row("Message", "OutlineColor", "本文の縁取りの色"),
                new Row("Message", "OutlineWidth", "本文の縁取りの太さ"),
                new Row("Message", "ShadowEnabled", "本文の影を付ける"),
                new Row("Message", "ShadowColor", "本文の影の色"),
                new Row("Message", "ShadowOffsetX", "本文の影の右へのずれ"),
                new Row("Message", "ShadowOffsetY", "本文の影の下へのずれ"),
                new Row("Message", "ShadowSoftness", "本文の影のぼかし"),
                new Row("Message", "ShadowSpread", "本文の影の広がり")),
            new Tab("名前", "Name",
                new Row("Name", "FontFile", "名前のフォント"),
                new Row("Name", "FontSize", "名前の文字サイズ"),
                new Row("Name", "OffsetX", "本文から名前までの横方向の距離"),
                new Row("Name", "OffsetY", "画面下端から名前の中心までの距離"),
                new Row("Name", "TextColor", "名前の文字色"),
                new Row("Name", "TalkerGradient", "名前をグラデーションにする"),
                new Row("Name", "GradientWhiteRatio", "上端の色のままにする範囲"),
                new Row("Name", "GradientTopStrength", "上端の話者別の色の強さ"),
                new Row("Name", "GradientStrength", "下端の話者別の色の強さ"),
                new Row("Name", "OutlineColor", "名前の縁取りの色"),
                new Row("Name", "OutlineTalkerTint", "縁取りに混ぜる話者別の色の割合"),
                new Row("Name", "OutlineWidth", "名前の縁取りの太さ"),
                new Row("Name", "ShadowEnabled", "名前の影を付ける"),
                new Row("Name", "ShadowColor", "名前の影の色"),
                new Row("Name", "ShadowTalkerTint", "影に混ぜる話者別の色の割合"),
                new Row("Name", "ShadowOffsetX", "名前の影の右へのずれ"),
                new Row("Name", "ShadowOffsetY", "名前の影の下へのずれ"),
                new Row("Name", "ShadowSoftness", "名前の影のぼかし"),
                new Row("Name", "ShadowSpread", "名前の影の広がり")),
            new Tab("選択肢", "Choices",
                new Row("Choices", "Enabled", "選択肢の見た目の変更を有効にする"),
                new Row("Choices", "FontFile", "選択肢のフォント"),
                new Row("Choices", "FontSize", "選択肢の文字サイズ"),
                new Row("Choices", "TextColor", "選択肢の文字色"),
                new Row("Choices", "Color", "選択肢の下地の色"),
                new Row("Choices", "HighlightTextColor", "マウスを乗せた選択肢の文字色"),
                new Row("Choices", "Width", "選択肢の幅"),
                new Row("Choices", "Height", "選択肢の高さ"),
                new Row("Choices", "Spacing", "選択肢どうしの間隔"),
                new Row("Choices", "CenterY", "画面上端から選択肢の中心までの距離"),
                new Row("Choices", "EdgeFadeRatio", "左右の端がぼける範囲"),
                new Row("Choices", "SlideDistance", "右から滑り込む距離"))
        });
    }

    public sealed class Tab
    {
        public string Title { get; }
        public string Section { get; }
        public IReadOnlyList<Row> Rows { get; }

        public Tab(string title, string section, params Row[] rows)
        {
            Title = title;
            Section = section;
            Rows = Array.AsReadOnly((Row[])rows.Clone());
        }
    }

    public sealed class Row
    {
        public string Section { get; }
        public string Key { get; }
        public string Label { get; }

        public Row(string section, string key, string label)
        {
            Section = section;
            Key = key;
            Label = label;
        }
    }
}
