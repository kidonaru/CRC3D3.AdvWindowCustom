using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// 元の文字を毎フレーム写し、少しずらして後ろに描く影。元の文字の直前の兄弟に置く。
    /// ゲームの TMP シェーダーは Underlay の分岐がビルドで削られていて、マテリアルだけでは影を描けない。
    /// </summary>
    internal sealed class TextShadow : MonoBehaviour
    {
        private TMP_Text _source;
        private TextMeshProUGUI _text;
        private RectTransform _rect;
        private ShadowStyle _style;
        private float _outlineWidth;
        private Material _sourceMaterial;
        private Material _material;

        /// <summary>
        /// <paramref name="source"/> の影を作り、兄弟順で <paramref name="source"/> の直前へ置いて返す。
        /// <see cref="Configure"/> を呼ぶまでは何も描かない。親が無いときは null を返す。
        /// </summary>
        public static TextShadow Create(TMP_Text source)
        {
            var parent = source.transform.parent;
            if (parent == null) return null;

            var go = new GameObject(source.name + "Shadow") { layer = source.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(source.transform.GetSiblingIndex());

            var shadow = go.AddComponent<TextShadow>();
            shadow._source = source;
            shadow._text = go.AddComponent<TextMeshProUGUI>();
            shadow._text.enabled = false;
            shadow._text.overrideColorTags = true;
            shadow._text.enableVertexGradient = false;
            shadow._rect = shadow._text.rectTransform;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            return shadow;
        }

        /// <summary>影の見た目を変える。<paramref name="outlineWidth"/> は元の文字の縁取りの太さ。</summary>
        public void Configure(ShadowStyle style, float outlineWidth)
        {
            _style = style;
            _outlineWidth = outlineWidth;
            if (_material != null) ApplyMaterialValues();
            Sync();
        }

        /// <summary>影の色だけを変える。<see cref="Configure"/> と違い、マテリアルの値の再設定とメッシュ全体の作り直しをしない。</summary>
        public void SetColor(Color color)
        {
            _style.Color = color;
            Sync();
        }

        /// <summary>影とそのマテリアルを破棄する。呼んだ後は使わない。</summary>
        public void Remove()
        {
            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            Sync();
        }

        private void Sync()
        {
            if (_source == null)
            {
                Destroy(gameObject);
                return;
            }

            var visible = _source.isActiveAndEnabled && ShadowRule.IsVisible(_style.Enabled, _style.Color.a);
            if (_text.enabled != visible) _text.enabled = visible;
            // 隠している間も写す案は採らない。本文の一文字ずつの表示に合わせて毎フレーム影のメッシュを作り直すことになる
            if (!visible) return;

            // Create で一度だけ設定する案は採らない。非アクティブな親の下では後から走る Awake が raycastTarget を true に戻し、影がクリックを奪う
            if (_text.raycastTarget) _text.raycastTarget = false;
            SyncText();
            SyncRect();

            var color = _style.Color;
            color.a *= _source.color.a;
            if (_text.color != color) _text.color = color;
        }

        private void SyncText()
        {
            var source = _source;
            var text = _text;
            // font をマテリアルの後に写す案は採らない。font の代入がマテリアルをそのフォントの既定へ置き換える
            if (text.font != source.font) text.font = source.font;
            if (_sourceMaterial != source.fontSharedMaterial) RebuildMaterial();
            if (text.fontSharedMaterial != _material) text.fontSharedMaterial = _material;

            if (text.text != source.text) text.text = source.text;
            if (text.fontSize != source.fontSize) text.fontSize = source.fontSize;
            if (text.fontStyle != source.fontStyle) text.fontStyle = source.fontStyle;
            if (text.fontWeight != source.fontWeight) text.fontWeight = source.fontWeight;
            if (text.alignment != source.alignment) text.alignment = source.alignment;
            if (text.lineSpacing != source.lineSpacing) text.lineSpacing = source.lineSpacing;
            if (text.paragraphSpacing != source.paragraphSpacing) text.paragraphSpacing = source.paragraphSpacing;
            if (text.characterSpacing != source.characterSpacing) text.characterSpacing = source.characterSpacing;
            if (text.wordSpacing != source.wordSpacing) text.wordSpacing = source.wordSpacing;
            if (text.margin != source.margin) text.margin = source.margin;
            if (text.enableWordWrapping != source.enableWordWrapping) text.enableWordWrapping = source.enableWordWrapping;
            if (text.overflowMode != source.overflowMode) text.overflowMode = source.overflowMode;
            if (text.richText != source.richText) text.richText = source.richText;
            if (text.enableKerning != source.enableKerning) text.enableKerning = source.enableKerning;
            if (text.enableAutoSizing != source.enableAutoSizing) text.enableAutoSizing = source.enableAutoSizing;
            if (text.fontSizeMin != source.fontSizeMin) text.fontSizeMin = source.fontSizeMin;
            if (text.fontSizeMax != source.fontSizeMax) text.fontSizeMax = source.fontSizeMax;
            if (text.maxVisibleCharacters != source.maxVisibleCharacters) text.maxVisibleCharacters = source.maxVisibleCharacters;
            if (text.maxVisibleLines != source.maxVisibleLines) text.maxVisibleLines = source.maxVisibleLines;
            if (text.firstVisibleCharacter != source.firstVisibleCharacter) text.firstVisibleCharacter = source.firstVisibleCharacter;
            if (text.pageToDisplay != source.pageToDisplay) text.pageToDisplay = source.pageToDisplay;
        }

        private void SyncRect()
        {
            var source = _source.rectTransform;
            var rect = _rect;
            if (rect.anchorMin != source.anchorMin) rect.anchorMin = source.anchorMin;
            if (rect.anchorMax != source.anchorMax) rect.anchorMax = source.anchorMax;
            if (rect.pivot != source.pivot) rect.pivot = source.pivot;
            if (rect.sizeDelta != source.sizeDelta) rect.sizeDelta = source.sizeDelta;
            if (rect.localRotation != source.localRotation) rect.localRotation = source.localRotation;
            if (rect.localScale != source.localScale) rect.localScale = source.localScale;
            var position = source.anchoredPosition + _style.Offset;
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        }

        private void RebuildMaterial()
        {
            DestroyMaterial();
            _sourceMaterial = _source.fontSharedMaterial;
            if (_sourceMaterial == null) return;

            _material = new Material(_sourceMaterial) { hideFlags = HideFlags.HideAndDontSave };
            // 縁取りを残す案は採らない。縁取りの色が混ざり、単色の影にならない
            _material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            _material.SetTexture(ShaderUtilities.ID_FaceTex, null);
            _material.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            ApplyMaterialValues();
        }

        private void ApplyMaterialValues()
        {
            _material.SetFloat(ShaderUtilities.ID_FaceDilate, ShadowRule.FaceDilate(_outlineWidth, _style.Spread));
            _material.SetFloat(ShaderUtilities.ID_OutlineSoftness, _style.Softness);
            _text.UpdateMeshPadding();
            _text.SetAllDirty();
        }

        private void DestroyMaterial()
        {
            if (_material != null) Destroy(_material);
            _material = null;
            _sourceMaterial = null;
        }

        private void OnDestroy()
        {
            DestroyMaterial();
        }
    }
}
