using System;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>文字の影のマテリアルに入れる値と、影を出すかの判定。</summary>
    public static class ShadowRule
    {
        // 縁取りは _FaceDilate と _OutlineWidth に同じ太さ w を入れる。SDF 上で縁取りの外端は _FaceDilate と _OutlineWidth の和の位置にある（実機の比較でも 2w で揃った）
        private const float OutlineToDilate = 2f;

        /// <summary>
        /// 縁取りの太さ <paramref name="outlineWidth"/> の文字の外形に、広がり <paramref name="spread"/> を足した影の _FaceDilate を返す（0〜1）。
        /// </summary>
        public static float FaceDilate(float outlineWidth, float spread)
        {
            return Math.Min(1f, Math.Max(0f, outlineWidth * OutlineToDilate + spread));
        }

        public static bool IsVisible(bool enabled, float alpha)
        {
            return enabled && alpha > 0f;
        }
    }
}
