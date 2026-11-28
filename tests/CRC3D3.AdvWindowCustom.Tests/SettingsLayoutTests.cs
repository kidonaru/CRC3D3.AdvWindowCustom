using System.Linq;
using Xunit;

namespace CRC3D3.AdvWindowCustom.Tests
{
    public class SettingsLayoutTests
    {
        [Fact]
        public void 五つのタブを指定の順序と行数で表示する()
        {
            Assert.Equal(new[] { "全体", "帯", "本文", "名前", "選択肢" }, SettingsLayout.Tabs.Select(t => t.Title));
            Assert.Equal(new[] { "General", "Band", "Message", "Name", "Choices" }, SettingsLayout.Tabs.Select(t => t.Section));
            Assert.Equal(new[] { 3, 3, 17, 19, 12 }, SettingsLayout.Tabs.Select(t => t.Rows.Count));
        }

        [Fact]
        public void 全項目が過不足や重複なく対応する()
        {
            var expected = new[]
            {
                "General/Enabled", "Window/ToggleKey", "Window/UIScale",
                "Band/Color", "Band/Height", "Band/FadeRatio",
                "Message/FontFile", "Message/FontSize", "Message/Width", "Message/Height", "Message/BottomOffset",
                "Message/LineSpacing", "Message/UseTalkerColor", "Message/AdvanceSound", "Message/TextColor", "Message/OutlineColor", "Message/OutlineWidth",
                "Message/ShadowEnabled", "Message/ShadowColor", "Message/ShadowOffsetX", "Message/ShadowOffsetY", "Message/ShadowSoftness", "Message/ShadowSpread",
                "Name/FontFile", "Name/FontSize", "Name/OffsetX", "Name/OffsetY", "Name/TextColor", "Name/TalkerGradient",
                "Name/GradientWhiteRatio", "Name/GradientTopStrength", "Name/GradientStrength", "Name/OutlineColor", "Name/OutlineTalkerTint", "Name/OutlineWidth",
                "Name/ShadowEnabled", "Name/ShadowColor", "Name/ShadowTalkerTint", "Name/ShadowOffsetX", "Name/ShadowOffsetY", "Name/ShadowSoftness", "Name/ShadowSpread",
                "Choices/Enabled", "Choices/FontFile", "Choices/FontSize", "Choices/TextColor", "Choices/Color", "Choices/HighlightTextColor",
                "Choices/Width", "Choices/Height", "Choices/Spacing", "Choices/CenterY", "Choices/EdgeFadeRatio", "Choices/SlideDistance"
            };
            var rows = SettingsLayout.Tabs.SelectMany(t => t.Rows).ToArray();
            Assert.Equal(expected.OrderBy(x => x), rows.Select(r => r.Section + "/" + r.Key).OrderBy(x => x));
            Assert.All(rows, r => Assert.False(string.IsNullOrWhiteSpace(r.Label)));
            foreach (var tab in SettingsLayout.Tabs)
                Assert.All(tab.Rows.Where(r => r.Section != "Window"), r => Assert.Equal(tab.Section, r.Section));
        }

        [Fact]
        public void 全体タブは有効設定と開閉キーと倍率の順に並ぶ()
        {
            Assert.Equal(new[] { "Enabled", "ToggleKey", "UIScale" }, SettingsLayout.Tabs[0].Rows.Select(r => r.Key));
            Assert.Equal(new[] { "開閉キー", "UI の倍率" }, SettingsLayout.Tabs[0].Rows.Skip(1).Select(r => r.Label));
            Assert.Equal("帯の高さ", SettingsLayout.Tabs[1].Rows.Single(r => r.Key == "Height").Label);
            Assert.Equal("本文のフォント", SettingsLayout.Tabs[2].Rows.Single(r => r.Key == "FontFile").Label);
        }

        [Fact]
        public void 本文のタブの末尾に影の行がある()
        {
            AssertTailKeys("Message",
                "ShadowEnabled", "ShadowColor", "ShadowOffsetX", "ShadowOffsetY", "ShadowSoftness", "ShadowSpread");
        }

        [Fact]
        public void 名前のタブの末尾に話者別の色の割合を含む影の行がある()
        {
            AssertTailKeys("Name",
                "ShadowEnabled", "ShadowColor", "ShadowTalkerTint", "ShadowOffsetX", "ShadowOffsetY", "ShadowSoftness", "ShadowSpread");
        }

        [Fact]
        public void 名前のグラデーションは上端と下端の話者別の色の強さが並ぶ()
        {
            var keys = SettingsLayout.Tabs.Single(t => t.Section == "Name").Rows.Select(r => r.Key).ToList();
            Assert.Equal(keys.IndexOf("GradientTopStrength") + 1, keys.IndexOf("GradientStrength"));
        }

        private static void AssertTailKeys(string section, params string[] expected)
        {
            var tab = SettingsLayout.Tabs.Single(t => t.Section == section);
            Assert.Equal(expected, tab.Rows.Skip(tab.Rows.Count - expected.Length).Select(r => r.Key));
        }
    }
}
