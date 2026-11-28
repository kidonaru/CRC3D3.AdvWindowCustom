using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// フォントフォルダのフォントファイルから TMP のフォントアセットを作り、ファイル名ごとに使い回す。
    /// 作ったアセットはこのクラスが所有し、<see cref="Dispose"/> で破棄する。
    /// </summary>
    internal sealed class FontProvider : IDisposable
    {
        // ゲームのフォントと同じ余白比率は採らない。縁取りは余白の幅までしか太くできない
        private const int SamplingPointSize = 48;
        private const int AtlasPadding = 9;
        private const int AtlasSize = 2048;

        private readonly string _directory;
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public FontProvider(string directory)
        {
            _directory = directory;
        }

        /// <summary>
        /// <paramref name="fileName"/> のフォントアセットを返す。空文字・ファイルが無い・読めない場合は null を返す
        /// （読めない理由は初回だけ警告ログに出す）。
        /// 収録されていない文字は <paramref name="fallback"/> のフォントで表示される。
        /// </summary>
        public TMP_FontAsset Get(string fileName, TMP_FontAsset fallback)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;

            if (!_entries.TryGetValue(fileName, out var entry))
            {
                entry = Load(fileName);
                _entries[fileName] = entry;
            }
            // 初回の読み込み時だけには登録しない。同じファイルを、元のフォントが違う別の文字から使うことがある
            if (entry.Asset != null && fallback != null && !entry.Asset.fallbackFontAssetTable.Contains(fallback))
            {
                entry.Asset.fallbackFontAssetTable.Add(fallback);
            }
            return entry.Asset;
        }

        public void Dispose()
        {
            foreach (var entry in _entries.Values)
            {
                if (entry.Asset != null)
                {
                    foreach (var texture in entry.Asset.atlasTextures)
                    {
                        if (texture != null) UnityEngine.Object.Destroy(texture);
                    }
                    UnityEngine.Object.Destroy(entry.Asset.material);
                    UnityEngine.Object.Destroy(entry.Asset);
                }
                if (entry.Font != null) UnityEngine.Object.Destroy(entry.Font);
            }
            _entries.Clear();
        }

        private Entry Load(string fileName)
        {
            try
            {
                // cfg の値をそのままパスにはしない。"..\" を含む値でフォントフォルダの外を読めてしまう
                var path = Path.Combine(_directory, Path.GetFileName(fileName));
                if (!File.Exists(path))
                {
                    Plugin.Log.LogWarning($"フォントファイルが見つからないため、ゲームのフォントを使います: {path}");
                    return default;
                }
                return Create(path);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException)
            {
                Plugin.Log.LogWarning($"フォント \"{fileName}\" を読み込めないため、ゲームのフォントを使います: {ex.Message}");
                return default;
            }
        }

        private static Entry Create(string path)
        {
            var font = new Font(path);
            var asset = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA,
                AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true);
            if (asset == null)
            {
                Plugin.Log.LogWarning($"フォントファイルを読み込めないため、ゲームのフォントを使います: {path}");
                UnityEngine.Object.Destroy(font);
                return default;
            }

            asset.name = Path.GetFileNameWithoutExtension(path);
            asset.hideFlags = HideFlags.HideAndDontSave;
            asset.fallbackFontAssetTable = new List<TMP_FontAsset>();
            return new Entry { Font = font, Asset = asset };
        }

        private struct Entry
        {
            public Font Font;
            public TMP_FontAsset Asset;
        }
    }
}
