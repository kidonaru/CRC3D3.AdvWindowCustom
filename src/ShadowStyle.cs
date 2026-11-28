using BepInEx.Configuration;
using UnityEngine;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>文字の影の見た目。<see cref="Offset"/> は anchoredPosition に足す向き（y は上が正）。</summary>
    internal struct ShadowStyle
    {
        public bool Enabled;
        public Color Color;
        public Vector2 Offset;
        public float Softness;
        public float Spread;
    }

    /// <summary>1 つのセクションに置く、文字の影の設定項目。</summary>
    internal sealed class ShadowSettings
    {
        private static readonly AcceptableValueRange<float> OffsetRange = new AcceptableValueRange<float>(-20f, 20f);
        private static readonly AcceptableValueRange<float> SoftnessRange = new AcceptableValueRange<float>(0f, 1f);
        private static readonly AcceptableValueRange<float> SpreadRange = new AcceptableValueRange<float>(-0.5f, 0.5f);

        private readonly ConfigEntry<bool> _enabled;
        private readonly ConfigEntry<Color> _color;
        private readonly ConfigEntry<float> _offsetX;
        private readonly ConfigEntry<float> _offsetY;
        private readonly ConfigEntry<float> _softness;
        private readonly ConfigEntry<float> _spread;

        /// <summary>
        /// <paramref name="section"/> に影の項目を登録する。<paramref name="target"/> は説明文に入れる対象の名前（「本文」など）。
        /// <paramref name="defaultOffset"/> は右方向・下方向のずれの既定値で、両方に同じ値を使う。
        /// </summary>
        public ShadowSettings(ConfigFile config, string section, string target, Color defaultColor, float defaultOffset)
        {
            _enabled = config.Bind(section, "ShadowEnabled", true, $"true にすると、{target}の文字に影を付ける");
            _color = config.Bind(section, "ShadowColor", defaultColor,
                $"{target}の影の色（RRGGBBAA）。アルファは影の濃さ");
            _offsetX = config.Bind(section, "ShadowOffsetX", defaultOffset,
                new ConfigDescription($"{target}の影の右方向へのずれ", OffsetRange));
            _offsetY = config.Bind(section, "ShadowOffsetY", defaultOffset,
                new ConfigDescription($"{target}の影の下方向へのずれ", OffsetRange));
            _softness = config.Bind(section, "ShadowSoftness", 0f,
                new ConfigDescription($"{target}の影のぼかし", SoftnessRange));
            _spread = config.Bind(section, "ShadowSpread", 0f,
                new ConfigDescription($"{target}の影の広がり（縁取りを含めた文字の外形からの太らせ量）", SpreadRange));
        }

        public ShadowStyle Style => new ShadowStyle
        {
            Enabled = _enabled.Value,
            Color = _color.Value,
            Offset = new Vector2(_offsetX.Value, -_offsetY.Value),
            Softness = _softness.Value,
            Spread = _spread.Value,
        };
    }
}
