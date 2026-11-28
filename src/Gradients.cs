using UnityEngine;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// 帯・名前・選択肢に使う、位置で色やアルファが変わるテクスチャを作る。
    /// 高さ方向の位置は 0 = 下端、1 = 上端で表す。
    /// </summary>
    internal static class Gradients
    {
        private const int Height = 64;
        private const int BarWidth = 128;

        /// <summary>
        /// 帯の位置 <paramref name="t"/> でのアルファ（0〜1）を返す。
        /// 上から <paramref name="fadeRatio"/>（高さに対する割合、0〜1）の範囲だけが滑らかに透明になり、その下は不透明。
        /// </summary>
        public static float BandAlphaAt(float t, float fadeRatio)
        {
            if (fadeRatio <= 0f) return 1f;
            return 1f - Smooth((t - (1f - fadeRatio)) / fadeRatio);
        }

        /// <summary>
        /// 名前の位置 <paramref name="t"/> での色を返す。
        /// 上から <paramref name="topRatio"/>（高さに対する割合、0〜1）の範囲は <paramref name="top"/> のままで、
        /// その下で滑らかに変わり、下端で <paramref name="bottom"/> になる。
        /// </summary>
        public static Color NameColorAt(float t, Color top, Color bottom, float topRatio)
        {
            if (topRatio >= 1f) return top;
            return Color.Lerp(bottom, top, Smooth(t / (1f - topRatio)));
        }

        /// <summary>
        /// 縦 1 列の、まだ何も描いていないテクスチャを作る。返したテクスチャは呼び出し側が破棄する。
        /// </summary>
        public static Texture2D CreateTexture()
        {
            return new Texture2D(1, Height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
        }

        /// <summary>
        /// 白地にアルファだけが <see cref="BandAlphaAt"/> で変化するスプライトを作る。色は Image.color で付ける。
        /// 返したスプライトとそのテクスチャは呼び出し側が <see cref="DestroySprite"/> で破棄する。
        /// </summary>
        public static Sprite CreateBandFade(float fadeRatio)
        {
            var texture = CreateTexture();
            for (var y = 0; y < Height; y++)
            {
                texture.SetPixel(0, y, new Color(1f, 1f, 1f, BandAlphaAt(PositionOf(y), fadeRatio)));
            }
            texture.Apply();

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, Height), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>
        /// 選択肢のバーの横位置 <paramref name="t"/>（0 = 左端、1 = 右端）でのアルファ（0〜1）を返す。
        /// 左右それぞれ、端から <paramref name="edgeFadeRatio"/>（幅に対する割合、0〜0.5）の範囲が滑らかに透明になる。
        /// </summary>
        public static float ChoiceBarAlphaAt(float t, float edgeFadeRatio)
        {
            if (edgeFadeRatio <= 0f) return 1f;
            return Smooth(Mathf.Min(t, 1f - t) / edgeFadeRatio);
        }

        /// <summary>
        /// <paramref name="color"/> で塗り、アルファに <see cref="ChoiceBarAlphaAt"/> を掛けた横長のスプライトを作る。
        /// 返したスプライトとそのテクスチャは呼び出し側が <see cref="DestroySprite"/> で破棄する。
        /// </summary>
        public static Sprite CreateChoiceBar(Color color, float edgeFadeRatio)
        {
            var texture = new Texture2D(BarWidth, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            for (var x = 0; x < BarWidth; x++)
            {
                var pixel = color;
                pixel.a *= ChoiceBarAlphaAt(x / (BarWidth - 1f), edgeFadeRatio);
                texture.SetPixel(x, 0, pixel);
            }
            texture.Apply();

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, BarWidth, 1f), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>このクラスで作ったスプライトを、テクスチャごと破棄する。null なら何もしない。</summary>
        public static void DestroySprite(Sprite sprite)
        {
            if (sprite == null) return;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }

        /// <summary><see cref="CreateTexture"/> で作ったテクスチャを <see cref="NameColorAt"/> の色で塗り直す。</summary>
        public static void FillNameGradient(Texture2D texture, Color top, Color bottom, float topRatio)
        {
            for (var y = 0; y < Height; y++)
            {
                texture.SetPixel(0, y, NameColorAt(PositionOf(y), top, bottom, topRatio));
            }
            texture.Apply();
        }

        private static float PositionOf(int y) => y / (Height - 1f);

        /// <summary>0〜1 に切り詰めた <paramref name="x"/> を、両端で傾きが 0 になる曲線に乗せる。</summary>
        private static float Smooth(float x)
        {
            var u = Mathf.Clamp01(x);
            return u * u * (3f - 2f * u);
        }
    }
}
