using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CRC3D3.AdvWindowCustom
{
    public static class FontFileList
    {
        /// <summary>
        /// 直下のフォントのファイル名を、大文字小文字を区別しない昇順で返す。
        /// フォルダが存在しないか、入出力やアクセス権の問題で読めなければ空を返す。
        /// </summary>
        public static IReadOnlyList<string> List(string directory)
        {
            try
            {
                return Directory.EnumerateFiles(directory)
                    .Where(path => string.Equals(Path.GetExtension(path), ".otf", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(Path.GetExtension(path), ".ttf", StringComparison.OrdinalIgnoreCase))
                    .Select(Path.GetFileName)
                    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch (IOException)
            {
                return Array.Empty<string>();
            }
            catch (UnauthorizedAccessException)
            {
                return Array.Empty<string>();
            }
        }

        public static IReadOnlyList<string> WithCurrent(IReadOnlyList<string> files, string current)
        {
            var result = new List<string> { string.Empty };
            result.AddRange(files.Where(file => !string.IsNullOrEmpty(file)));
            if (!string.IsNullOrEmpty(current) && !result.Contains(current))
                result.Add(current);
            return result;
        }
    }
}
