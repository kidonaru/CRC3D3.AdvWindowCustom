using System;
using System.IO;
using Xunit;

namespace CRC3D3.AdvWindowCustom.Tests
{
    public class FontFileListTests
    {
        [Fact]
        public void フォントのファイル名だけを大文字小文字を区別しない昇順で返す()
        {
            var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                foreach (var name in new[] { "b.otf", "A.ttf", "c.txt", "z.TTF", "D.OTF" })
                    File.WriteAllText(Path.Combine(directory, name), "");
                Directory.CreateDirectory(Path.Combine(directory, "folder.ttf"));
                Assert.Equal(new[] { "A.ttf", "b.otf", "D.OTF", "z.TTF" }, FontFileList.List(directory));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Fact]
        public void 無いフォルダでは空を返す()
        {
            Assert.Empty(FontFileList.List(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
        }

        [Fact]
        public void フォルダの代わりにファイルを指定しても空を返す()
        {
            var path = Path.GetTempFileName();
            try { Assert.Empty(FontFileList.List(path)); }
            finally { File.Delete(path); }
        }

        [Fact]
        public void 現在のフォントが無ければ末尾へ残す()
        {
            Assert.Equal(new[] { "", "A.ttf", "gone.otf" }, FontFileList.WithCurrent(new[] { "A.ttf" }, "gone.otf"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("A.ttf")]
        public void 空文字または既存のフォントを重複させない(string current)
        {
            Assert.Equal(new[] { "", "A.ttf" }, FontFileList.WithCurrent(new[] { "A.ttf" }, current));
        }
    }
}
