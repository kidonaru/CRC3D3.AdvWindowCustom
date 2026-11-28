using TMPro;
using UnityEngine;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>縁取り用に作ったマテリアルと、その複製元。</summary>
    internal struct OutlineMaterial
    {
        public Material Material;
        public Material Source;

        /// <summary>
        /// <paramref name="text"/> にフォントと縁取りを付ける。
        /// <paramref name="customFont"/> が null なら <paramref name="original"/> のフォントのまま縁取りだけ付ける。
        /// <paramref name="outline"/> のマテリアルは必要なときだけ作り直し、呼び出し側が <see cref="Destroy"/> で破棄する。
        /// </summary>
        public static void Apply(TMP_Text text, ref OutlineMaterial outline, TextSnapshot original,
            TMP_FontAsset customFont, float width, Color color)
        {
            var font = customFont != null ? customFont : original.Font;
            var source = customFont != null ? customFont.material : original.Material;

            // text.fontMaterial は使わない。共有マテリアルへ戻したあと取り直すたびにインスタンスが増える
            if (outline.Material == null || outline.Source != source)
            {
                outline.Destroy();
                outline.Source = source;
                outline.Material = new Material(source)
                {
                    // フォントアセット既定の Mobile 版シェーダーのままにはしない。縁取りにキーワードの有効化が要り、ゲームの文字と描画が揃わない
                    shader = original.Material.shader,
                    hideFlags = HideFlags.HideAndDontSave,
                };
            }
            // _OutlineWidth だけにはしない。縁取りは輪郭の内側にも食い込むので、同じ量だけ太らせないと字が痩せる
            outline.Material.SetFloat(ShaderUtilities.ID_FaceDilate, width);
            outline.Material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            outline.Material.SetColor(ShaderUtilities.ID_OutlineColor, color);

            if (text.font != font) text.font = font;
            text.fontSharedMaterial = outline.Material;
            text.UpdateMeshPadding();
            text.SetAllDirty();
        }

        public void Destroy()
        {
            if (Material != null) Object.Destroy(Material);
            Material = null;
            Source = null;
        }
    }

    /// <summary>RectTransform の配置を覚えておき、あとで書き戻す。</summary>
    internal struct RectSnapshot
    {
        public Vector2 AnchoredPosition;
        public Vector2 SizeDelta;
        private Vector2 _anchorMin;
        private Vector2 _anchorMax;
        private Vector2 _pivot;

        public static RectSnapshot Of(RectTransform rect)
        {
            return new RectSnapshot
            {
                AnchoredPosition = rect.anchoredPosition,
                SizeDelta = rect.sizeDelta,
                _anchorMin = rect.anchorMin,
                _anchorMax = rect.anchorMax,
                _pivot = rect.pivot,
            };
        }

        public void WriteTo(RectTransform rect)
        {
            rect.anchorMin = _anchorMin;
            rect.anchorMax = _anchorMax;
            rect.pivot = _pivot;
            rect.anchoredPosition = AnchoredPosition;
            rect.sizeDelta = SizeDelta;
        }
    }

    /// <summary>TMP の文字の見た目（フォント・マテリアル・大きさ・揃えなど）を覚えておき、あとで書き戻す。</summary>
    internal struct TextSnapshot
    {
        public TMP_FontAsset Font;
        public Material Material;
        public Color32 Color;
        private float _fontSize;
        private float _lineSpacing;
        private Vector4 _margin;
        private TextAlignmentOptions _alignment;

        public static TextSnapshot Of(TMP_Text text)
        {
            return new TextSnapshot
            {
                Font = text.font,
                Material = text.fontSharedMaterial,
                Color = text.color,
                _fontSize = text.fontSize,
                _lineSpacing = text.lineSpacing,
                _margin = text.margin,
                _alignment = text.alignment,
            };
        }

        /// <summary>覚えた見た目を書き戻す。色だけは <paramref name="color"/> を使う（覚えた時点から変わっていることがある）。</summary>
        public void WriteTo(TMP_Text text, Color32 color)
        {
            // マテリアルを先には戻さない。font の代入がマテリアルをそのフォントの既定へ置き換える
            if (text.font != Font) text.font = Font;
            text.fontSharedMaterial = Material;
            text.fontSize = _fontSize;
            text.lineSpacing = _lineSpacing;
            text.margin = _margin;
            text.alignment = _alignment;
            text.color = color;
            text.UpdateMeshPadding();
            text.SetAllDirty();
        }
    }
}
