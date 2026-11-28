using AdvSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// ADV メッセージウィンドウ 1 つの見た目を書き換え、元にも戻せるようにする。
    /// 対象ウィンドウと同じ GameObject に付ける。破棄されると元の見た目へ戻す。
    /// </summary>
    internal sealed class AdvWindowStyler : MonoBehaviour
    {
        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private const int VerticesPerCharacter = 4;
        private const float PackedUvScale = 511f;
        private const float PackedUvStride = 4096f;

        private MessageDisplayClassicStyle _display;
        private StyleSettings _settings;
        private FontProvider _fonts;

        private Image _band;
        private Image _namePlate;
        private TMP_Text _message;
        private TMP_Text _name;

        private bool _captured;
        private RectSnapshot _bandRect;
        private RectSnapshot _messageRect;
        private RectSnapshot _namePlateRect;
        private Sprite _bandSprite;
        private Image.Type _bandType;
        private Color _bandColor;
        private bool _namePlateEnabled;
        private TextSnapshot _messageText;
        private TextSnapshot _nameText;

        private Sprite _bandFade;
        private float _bandFadeRatio;
        private OutlineMaterial _messageOutline;
        private OutlineMaterial _nameOutline;
        private TextShadow _messageShadow;
        private TextShadow _nameShadow;
        private Texture2D _nameGradient;
        private bool _nameGradientUvHooked;
        private Color32 _nameTalkerColor;

        /// <summary>カスタムの見た目を適用している間 true。</summary>
        public bool IsApplied { get; private set; }

        /// <summary>ゲームが決めた背景のアルファに掛ける倍率。未適用なら 1。</summary>
        public float BandAlphaScale => IsApplied ? _settings.BandColor.a : 1f;

        /// <summary>
        /// <paramref name="display"/> に Styler を付けて返す。既に付いていればそれを返す。
        /// ウィンドウの構成が想定と違うときは警告を出して null を返す。
        /// </summary>
        public static AdvWindowStyler Attach(MessageDisplayClassicStyle display, StyleSettings settings, FontProvider fonts)
        {
            if (display.TryGetComponent<AdvWindowStyler>(out var existing)) return existing;

            if (display._messageBackground == null || display._namePlateBackground == null
                || display._messgeTextDisplayText == null || display._charaNameDisplayText == null)
            {
                Plugin.Log.LogWarning($"{display.name} の構成が想定と違うため、見た目を変更しません");
                return null;
            }

            var styler = display.gameObject.AddComponent<AdvWindowStyler>();
            styler._display = display;
            styler._settings = settings;
            styler._fonts = fonts;
            styler._band = display._messageBackground;
            styler._namePlate = display._namePlateBackground;
            styler._message = display._messgeTextDisplayText;
            styler._name = display._charaNameDisplayText;
            return styler;
        }

        /// <summary>現在の設定に合わせて、適用または復元する。</summary>
        public void Refresh()
        {
            if (_settings.Enabled) Apply();
            else Restore();
        }

        /// <summary>元の見た目へ戻す。未適用なら何もしない。</summary>
        public void Restore()
        {
            if (!IsApplied) return;
            IsApplied = false;

            if (_band != null)
            {
                _bandRect.WriteTo(_band.rectTransform);
                _band.sprite = _bandSprite;
                _band.type = _bandType;
                _band.color = WithAlpha(_bandColor, GameOpacity());
            }
            if (_namePlate != null)
            {
                _namePlateRect.WriteTo(_namePlate.rectTransform);
                _namePlate.enabled = _namePlateEnabled;
            }
            if (_message != null)
            {
                _messageRect.WriteTo(_message.rectTransform);
                _messageText.WriteTo(_message, TalkerColor(_messageText.Color));
            }
            RemoveShadow(ref _messageShadow);
            RemoveShadow(ref _nameShadow);
            if (_name != null)
            {
                HookNameGradientUv(false);
                _nameText.WriteTo(_name, TalkerColor(_nameText.Color));
            }
            FitNamePlateToName();
        }

        /// <summary>
        /// ゲームが本文に付けようとした話者色 <paramref name="talkerColor"/> を受け取り、実際に付ける色を返す。
        /// </summary>
        public Color32 ResolveMessageColor(Color32 talkerColor)
        {
            return _settings.UseTalkerColor ? talkerColor : (Color32)_settings.MessageTextColor;
        }

        /// <summary>
        /// ゲームが名前に付けようとした話者色 <paramref name="talkerColor"/> を受け取り、実際に付ける頂点色を返す。
        /// 副作用として、名前のグラデーション・縁取り・影の色を話者色に合わせて更新する。
        /// </summary>
        public Color32 ResolveNameColor(Color32 talkerColor)
        {
            _nameTalkerColor = talkerColor;
            ApplyNameTalkerColor();
            // グラデーション中は白以外の頂点色を返さない。テクスチャの色に乗算されて濁る
            return _settings.NameTalkerGradient ? White : (Color32)_settings.NameTextColor;
        }

        private void Apply()
        {
            Capture();
            IsApplied = true;

            ApplyBand();

            var bottomCenter = new Vector2(0.5f, 0f);
            var messageRect = _message.rectTransform;
            messageRect.anchorMin = bottomCenter;
            messageRect.anchorMax = bottomCenter;
            messageRect.pivot = bottomCenter;
            messageRect.sizeDelta = new Vector2(_settings.MessageWidth, _settings.MessageHeight);
            messageRect.anchoredPosition = new Vector2(0f, _settings.MessageBottomOffset);
            _message.margin = Vector4.zero;
            _message.fontSize = _settings.MessageFontSize;
            _message.lineSpacing = _settings.MessageLineSpacing;
            OutlineMaterial.Apply(_message, ref _messageOutline, _messageText,
                _fonts.Get(_settings.MessageFontFile, _messageText.Font),
                _settings.MessageOutlineWidth, _settings.MessageOutlineColor);
            _message.color = ResolveMessageColor(TalkerColor(_messageText.Color));

            _namePlate.enabled = false;
            var namePlateRect = _namePlate.rectTransform;
            namePlateRect.anchorMin = bottomCenter;
            namePlateRect.anchorMax = bottomCenter;
            namePlateRect.pivot = new Vector2(0f, 0.5f);
            namePlateRect.anchoredPosition = new Vector2(
                -_settings.MessageWidth / 2f + _settings.NameOffsetX, _settings.NameOffsetY);
            _name.fontSize = _settings.NameFontSize;
            OutlineMaterial.Apply(_name, ref _nameOutline, _nameText,
                _fonts.Get(_settings.NameFontFile, _nameText.Font),
                _settings.NameOutlineWidth, _settings.NameOutlineColor);
            HookNameGradientUv(_settings.NameTalkerGradient);
            _name.color = ResolveNameColor(TalkerColor(_nameText.Color));

            FitNamePlateToName();
            ConfigureShadow(ref _messageShadow, _message, _settings.MessageShadow, _settings.MessageOutlineWidth);
            ConfigureShadow(ref _nameShadow, _name, NameShadowStyle(), _settings.NameOutlineWidth);
        }

        private static void ConfigureShadow(ref TextShadow shadow, TMP_Text source, ShadowStyle style, float outlineWidth)
        {
            if (shadow == null) shadow = TextShadow.Create(source);
            shadow?.Configure(style, outlineWidth);
        }

        private static void RemoveShadow(ref TextShadow shadow)
        {
            if (shadow != null) shadow.Remove();
            shadow = null;
        }

        private void ApplyBand()
        {
            if (_bandFade == null || !Mathf.Approximately(_bandFadeRatio, _settings.BandFadeRatio))
            {
                Gradients.DestroySprite(_bandFade);
                _bandFadeRatio = _settings.BandFadeRatio;
                _bandFade = Gradients.CreateBandFade(_bandFadeRatio);
            }
            _band.sprite = _bandFade;
            _band.type = Image.Type.Simple;
            _band.color = WithAlpha(_settings.BandColor, _settings.BandColor.a * GameOpacity());

            var bandRect = _band.rectTransform;
            bandRect.anchorMin = new Vector2(0f, 0f);
            bandRect.anchorMax = new Vector2(1f, 0f);
            bandRect.pivot = new Vector2(0.5f, 0f);
            bandRect.anchoredPosition = Vector2.zero;
            bandRect.sizeDelta = new Vector2(0f, _settings.BandHeight);
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;

            _bandRect = RectSnapshot.Of(_band.rectTransform);
            _messageRect = RectSnapshot.Of(_message.rectTransform);
            _namePlateRect = RectSnapshot.Of(_namePlate.rectTransform);
            _bandSprite = _band.sprite;
            _bandType = _band.type;
            _bandColor = _band.color;
            _namePlateEnabled = _namePlate.enabled;
            _messageText = TextSnapshot.Of(_message);
            _nameText = TextSnapshot.Of(_name);
        }

        private void ApplyNameTalkerColor()
        {
            if (_nameShadow != null)
            {
                _nameShadow.SetColor(NameShadowStyle().Color);
            }

            var material = _nameOutline.Material;
            if (material == null) return;

            material.SetColor(ShaderUtilities.ID_OutlineColor,
                TintWithTalker(_settings.NameOutlineColor, _settings.NameOutlineTalkerTint));

            if (_settings.NameTalkerGradient)
            {
                if (_nameGradient == null) _nameGradient = Gradients.CreateTexture();
                Color textColor = _settings.NameTextColor;
                var top = Color.Lerp(textColor, _nameTalkerColor, _settings.NameGradientTopStrength);
                var bottom = Color.Lerp(textColor, _nameTalkerColor, _settings.NameGradientStrength);
                Gradients.FillNameGradient(_nameGradient, top, bottom, _settings.NameGradientWhiteRatio);
                material.SetTexture(ShaderUtilities.ID_FaceTex, _nameGradient);
            }
            else
            {
                material.SetTexture(ShaderUtilities.ID_FaceTex, null);
            }
            _name.SetAllDirty();
        }

        private void HookNameGradientUv(bool hook)
        {
            if (hook == _nameGradientUvHooked) return;
            _nameGradientUvHooked = hook;
            if (hook) _name.OnPreRenderText += WriteNameGradientUv;
            else _name.OnPreRenderText -= WriteNameGradientUv;
        }

        /// <summary>
        /// 名前の各頂点に、グラデーションのテクスチャ上の縦位置（文字列の下端 = 0、上端 = 1）を書き込む。
        /// </summary>
        private static void WriteNameGradientUv(TMP_TextInfo info)
        {
            // TMP の verticalMapping には任せない。文字の余白ぶん 0 を下回る値が出て、負の値は詰め込み形式で表せずシェーダー側で化ける
            var minY = float.MaxValue;
            var maxY = float.MinValue;
            for (var c = 0; c < info.characterCount; c++)
            {
                var character = info.characterInfo[c];
                if (!character.isVisible) continue;
                var vertices = info.meshInfo[character.materialReferenceIndex].vertices;
                for (var k = 0; k < VerticesPerCharacter; k++)
                {
                    var y = vertices[character.vertexIndex + k].y;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxY <= minY) return;

            for (var c = 0; c < info.characterCount; c++)
            {
                var character = info.characterInfo[c];
                if (!character.isVisible) continue;
                var mesh = info.meshInfo[character.materialReferenceIndex];
                for (var k = 0; k < VerticesPerCharacter; k++)
                {
                    var index = character.vertexIndex + k;
                    var v = (mesh.vertices[index].y - minY) / (maxY - minY);
                    mesh.uvs2[index].x = PackFaceUv(0f, v);
                }
            }
        }

        /// <summary>TMP のシェーダーが uv2.x から取り出す形式（TMP_Text.PackUV と同じ）へ、フェイステクスチャの UV を詰める。</summary>
        private static float PackFaceUv(float u, float v)
        {
            return (int)(u * PackedUvScale) * PackedUvStride + (int)(v * PackedUvScale);
        }

        /// <summary>名前プレートの幅を、ゲームの charaNameText セッターと同じ式で今の名前に合わせ直す。</summary>
        private void FitNamePlateToName()
        {
            if (_name == null || _namePlate == null || string.IsNullOrEmpty(_name.text)) return;

            _name.ForceMeshUpdate(true);
            var info = _name.textInfo;
            if (info == null || info.lineCount == 0) return;

            var plateRect = _namePlate.rectTransform;
            var size = plateRect.sizeDelta;
            size.x = info.lineInfo[0].length + _name.rectTransform.anchoredPosition.x * 2f;
            plateRect.sizeDelta = size;
        }

        /// <summary>名前の影の設定に、今の話者色を ShadowTalkerTint の割合で混ぜたものを返す。</summary>
        private ShadowStyle NameShadowStyle()
        {
            var style = _settings.NameShadow;
            style.Color = TintWithTalker(style.Color, _settings.NameShadowTalkerTint);
            return style;
        }

        /// <summary><paramref name="baseColor"/> に今の話者色を <paramref name="amount"/> の割合で混ぜる。アルファは <paramref name="baseColor"/> のまま。</summary>
        private Color TintWithTalker(Color baseColor, float amount)
        {
            var tinted = Color.Lerp(baseColor, _nameTalkerColor, amount);
            tinted.a = baseColor.a;
            return tinted;
        }

        private Color32 TalkerColor(Color32 fallback)
        {
            // 無条件には呼ばない。起動直後と終了中は ConfigManager が無く、GetTalkerTypeColor は null を確認しない
            if (_display == null || GameMain.ConfigManager?.game?.advTalkerTypeColors == null) return fallback;
            return Utility.GetTalkerTypeColor(_display.talkerType);
        }

        /// <summary>ゲームの「ウィンドウ透明度」設定から決まる不透明度（0〜1）。</summary>
        private static float GameOpacity()
        {
            return 1f - (GameMain.ConfigManager?.game?.messageWindowTransparent ?? 0f);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private void OnDestroy()
        {
            Restore();
            Gradients.DestroySprite(_bandFade);
            _messageOutline.Destroy();
            _nameOutline.Destroy();
            if (_nameGradient != null) Destroy(_nameGradient);
        }
    }
}
