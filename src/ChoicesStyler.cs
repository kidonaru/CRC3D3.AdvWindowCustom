using AdvSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// 選択肢の見た目を、画面中央に縦に並ぶ横長のバーに書き換え、元にも戻せるようにする。
    /// ChoicesManager と同じ GameObject に付ける。破棄されると元の見た目へ戻す。
    /// </summary>
    internal sealed class ChoicesStyler : MonoBehaviour
    {
        private const float PageButtonGap = 16f;

        // 文字の幅ちょうどには合わせない。端数の誤差で文字欄がわずかに足りず、最後の文字が次の行へ送られて切れる
        private const float TextWidthMargin = 2f;

        private ChoicesManager _manager;
        private StyleSettings _settings;
        private FontProvider _fonts;

        private RectTransform _items;
        private VerticalLayoutGroup _layoutGroup;
        private ButtonParts[] _buttons;

        private bool _captured;
        private RectSnapshot _itemsRect;
        private bool _layoutGroupEnabled;
        private RectSnapshot _prevPageRect;
        private RectSnapshot _nextPageRect;

        private Sprite _bar;
        private Sprite _highlightBar;
        private Color _barColor;
        private float _barEdgeFadeRatio;

        /// <summary>カスタムの見た目を適用している間 true。</summary>
        public bool IsApplied { get; private set; }

        /// <summary>
        /// <paramref name="manager"/> に Styler を付けて返す。既に付いていればそれを返す。
        /// 選択肢の構成が想定と違うときは警告を出して null を返す。
        /// </summary>
        public static ChoicesStyler Attach(ChoicesManager manager, StyleSettings settings, FontProvider fonts)
        {
            if (manager.TryGetComponent<ChoicesStyler>(out var existing)) return existing;

            var buttons = CollectButtons(manager);
            if (buttons == null)
            {
                Plugin.Log.LogWarning($"{manager.name} の構成が想定と違うため、選択肢の見た目を変更しません");
                return null;
            }

            var styler = manager.gameObject.AddComponent<ChoicesStyler>();
            styler._manager = manager;
            styler._settings = settings;
            styler._fonts = fonts;
            styler._buttons = buttons;
            styler._items = (RectTransform)buttons[0].Button.transform.parent;
            styler._layoutGroup = styler._items.GetComponent<VerticalLayoutGroup>();
            return styler;
        }

        /// <summary>現在の設定に合わせて、適用または復元する。</summary>
        public void Refresh()
        {
            if (_settings.Enabled && _settings.ChoicesEnabled) Apply();
            else Restore();
        }

        /// <summary>
        /// 表示中の選択肢の数に合わせて、ボタンとページ送りボタンを並べ直す。未適用なら何もしない。
        /// ゲームが表示する選択肢を入れ替えた直後に呼ぶ。
        /// </summary>
        public void Layout()
        {
            if (!IsApplied) return;

            var width = _settings.ChoicesWidth;
            var height = _settings.ChoicesHeight;
            var pitch = height + _settings.ChoicesSpacing;
            var maxTextWidth = _items.rect.width;

            var visibleCount = 0;
            foreach (var parts in _buttons)
            {
                if (parts.Button.gameObject.activeSelf) visibleCount++;
            }
            var totalHeight = visibleCount * height + Mathf.Max(0, visibleCount - 1) * _settings.ChoicesSpacing;
            var top = _settings.ChoicesCenterY - totalHeight / 2f;

            for (var i = 0; i < _buttons.Length; i++)
            {
                var button = _buttons[i].Button;
                var rect = (RectTransform)button.transform;
                rect.sizeDelta = new Vector2(width, height);
                FitTextWidth(_buttons[i].Text, width, maxTextWidth);
                var position = new Vector2(
                    _items.rect.width / 2f + width * (rect.pivot.x - 0.5f),
                    -(top + i * pitch + height * (1f - rect.pivot.y)));
                rect.anchoredPosition = position;

                // ボタンが Awake で覚えた位置のままにはしない。登場の動きとマウスオーバーがその位置へ戻してしまう
                button._imageDefaultAnchoredPosition = position;
                // 幅は入れない。ゲームはこの幅ぶん右から滑り込ませるので、横長のバーだと画面外から飛んでくる
                button._imageDefaultSizeDelta = new Vector2(_settings.ChoicesSlideDistance, height);
            }

            PlacePageButton(_manager.pagePrevButton, top - PageButtonGap, above: true);
            PlacePageButton(_manager.pageNextButton, top + totalHeight + PageButtonGap, above: false);
        }

        /// <summary>元の見た目へ戻す。未適用なら何もしない。</summary>
        public void Restore()
        {
            if (!IsApplied) return;
            IsApplied = false;

            if (_items != null) _itemsRect.WriteTo(_items);
            for (var i = 0; i < _buttons.Length; i++)
            {
                // foreach は採らない。構造体のコピーを書き換えるだけで、配列に破棄済みの影への参照が残る
                if (_buttons[i].Button == null) continue;
                _buttons[i].Restore();
            }
            if (_manager != null)
            {
                if (_manager.pagePrevButton != null) _prevPageRect.WriteTo((RectTransform)_manager.pagePrevButton.transform);
                if (_manager.pageNextButton != null) _nextPageRect.WriteTo((RectTransform)_manager.pageNextButton.transform);
            }
            if (_layoutGroup != null) _layoutGroup.enabled = _layoutGroupEnabled;
        }

        private static ButtonParts[] CollectButtons(ChoicesManager manager)
        {
            if (manager.choiceButtons == null || manager.choiceButtons.Length == 0) return null;

            var buttons = new ButtonParts[manager.choiceButtons.Length];
            for (var i = 0; i < buttons.Length; i++)
            {
                var button = manager.choiceButtons[i];
                if (button == null || !(button.targetGraphic is Image image) || button.buttonText == null) return null;
                if (!(button.transform.parent is RectTransform)) return null;
                buttons[i] = new ButtonParts { Button = button, Image = image, Text = button.buttonText };
            }
            return buttons;
        }

        private void Apply()
        {
            Capture();
            IsApplied = true;

            // レイアウトグループによる再配置は採らない。自前の中央配置が右上寄せへ戻される
            if (_layoutGroup != null) _layoutGroup.enabled = false;
            _items.anchoredPosition = new Vector2(0f, _items.anchoredPosition.y);

            UpdateBars();
            for (var i = 0; i < _buttons.Length; i++)
            {
                ref var parts = ref _buttons[i];
                parts.Image.sprite = _bar;
                var sprites = parts.Button.spriteState;
                sprites.highlightedSprite = _highlightBar;
                sprites.pressedSprite = _highlightBar;
                // 選択状態の画像は差し替えない。Selectable.OnEnable は前回クリックした選択中のボタンを選択状態に戻すので、マウスが離れていても強調が残る
                parts.Button.spriteState = sprites;
                parts.Button._selectedImageOffsetX = 0f;

                var textRect = parts.Text.rectTransform;
                textRect.anchoredPosition = Vector2.zero;
                parts.Text.fontSize = _settings.ChoicesFontSize;
                parts.Text.alignment = TextAlignmentOptions.Center;
                parts.Text.color = TextColorOf(parts.Button, parts.Image);
                // 縁取りのマテリアルは全ボタンで 1 つにまとめない。複製元が違うボタンがあると、作り直しで先のボタンが使っているものを破棄する
                OutlineMaterial.Apply(parts.Text, ref parts.Outline, parts.OriginalText,
                    _fonts.Get(_settings.ChoicesFontFile, parts.OriginalText.Font),
                    _settings.MessageOutlineWidth, _settings.MessageOutlineColor);
                if (parts.Shadow == null) parts.Shadow = TextShadow.Create(parts.Text);
                if (parts.Shadow != null) parts.Shadow.Configure(_settings.MessageShadow, _settings.MessageOutlineWidth);
            }

            Layout();
        }

        // Button の ColorTint で文字色を変える案は採らない。targetGraphic は下地の Image で、ゲームの ResetState もそれを前提にしている
        private void LateUpdate()
        {
            if (!IsApplied) return;

            for (var i = 0; i < _buttons.Length; i++)
            {
                if (_buttons[i].Button == null) continue;
                _buttons[i].Text.color = TextColorOf(_buttons[i].Button, _buttons[i].Image);
            }
        }

        // マウスの判定を Selectable の状態（強調用の画像）だけに任せる案は採らない。前回クリックしたボタンは選択状態に戻り、選択状態はマウスを乗せた状態より優先されるので、そのボタンだけ色が変わらない
        // 画像の判定を外す案も採らない。選んだ直後は全ボタンが操作不可になり、ゲームが強調用の画像を入れるだけなので、選んだ選択肢の色がフェードアウト前に戻る
        private Color TextColorOf(ChoicesButton button, Image image)
        {
            var hovered = button.isPointerIn && button.IsInteractable();
            var chosen = _highlightBar != null && image.overrideSprite == _highlightBar;
            return hovered || chosen ? _settings.ChoicesHighlightTextColor : _settings.ChoicesTextColor;
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;

            _itemsRect = RectSnapshot.Of(_items);
            _layoutGroupEnabled = _layoutGroup != null && _layoutGroup.enabled;
            for (var i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Capture();
            }
            if (_manager.pagePrevButton != null) _prevPageRect = RectSnapshot.Of((RectTransform)_manager.pagePrevButton.transform);
            if (_manager.pageNextButton != null) _nextPageRect = RectSnapshot.Of((RectTransform)_manager.pageNextButton.transform);
        }

        private void UpdateBars()
        {
            var color = _settings.ChoicesColor;
            var edgeFadeRatio = _settings.ChoicesEdgeFadeRatio;
            if (_bar != null && color == _barColor && Mathf.Approximately(edgeFadeRatio, _barEdgeFadeRatio)) return;

            Gradients.DestroySprite(_bar);
            Gradients.DestroySprite(_highlightBar);
            _barColor = color;
            _barEdgeFadeRatio = edgeFadeRatio;
            _bar = Gradients.CreateChoiceBar(color, edgeFadeRatio);
            // 下地と同じスプライトは使い回さない。overrideSprite は上書きが無いと sprite を返すので、強調中かを見分けられない
            _highlightBar = Gradients.CreateChoiceBar(color, edgeFadeRatio);
        }

        /// <summary>
        /// 文字欄の幅を、下地の左右のぼける範囲を除いた幅にする。文がそれより長ければ、
        /// 下地はそのままに文字欄だけを <paramref name="maxWidth"/> まで左右へ広げる。
        /// </summary>
        private void FitTextWidth(TMP_Text text, float barWidth, float maxWidth)
        {
            var baseWidth = barWidth * (1f - _settings.ChoicesEdgeFadeRatio);
            var textWidth = Mathf.Clamp(Mathf.Ceil(text.preferredWidth) + TextWidthMargin, baseWidth, Mathf.Max(baseWidth, maxWidth));
            text.rectTransform.sizeDelta = new Vector2(textWidth - barWidth, 0f);
        }

        /// <summary>
        /// ページ送りボタンを、画面上端からの距離 <paramref name="edgeY"/> に接するように横中央へ置く。
        /// <paramref name="above"/> が true ならボタンの下端、false なら上端を合わせる。
        /// </summary>
        private static void PlacePageButton(Button button, float edgeY, bool above)
        {
            if (button == null) return;

            var rect = (RectTransform)button.transform;
            var topCenter = new Vector2(0.5f, 1f);
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(0.5f, above ? 0f : 1f);
            rect.anchoredPosition = new Vector2(0f, -edgeY);
        }

        private void OnDestroy()
        {
            Restore();
            Gradients.DestroySprite(_bar);
            Gradients.DestroySprite(_highlightBar);
            for (var i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Outline.Destroy();
            }
        }

        /// <summary>選択肢ボタン 1 つぶんの部品と、書き換える前の状態。</summary>
        private struct ButtonParts
        {
            public ChoicesButton Button;
            public Image Image;
            public TMP_Text Text;
            public TextSnapshot OriginalText;
            public OutlineMaterial Outline;
            public TextShadow Shadow;

            private RectSnapshot _rect;
            private RectSnapshot _textRect;
            private Sprite _sprite;
            private SpriteState _spriteState;
            private float _selectedImageOffsetX;
            private bool _hasDefaults;
            private Vector2 _defaultAnchoredPosition;
            private Vector2 _defaultSizeDelta;

            public void Capture()
            {
                _rect = RectSnapshot.Of((RectTransform)Button.transform);
                _textRect = RectSnapshot.Of(Text.rectTransform);
                _sprite = Image.sprite;
                _spriteState = Button.spriteState;
                _selectedImageOffsetX = Button._selectedImageOffsetX;
                OriginalText = TextSnapshot.Of(Text);

                // 今の配置を基準位置の代わりには使わない。マウスオーバー中や登場の動きの途中だと、ずれた位置を覚えてしまう
                _hasDefaults = Button.canvasGroup != null;
                _defaultAnchoredPosition = Button._imageDefaultAnchoredPosition;
                _defaultSizeDelta = Button._imageDefaultSizeDelta;
            }

            public void Restore()
            {
                if (Shadow != null) Shadow.Remove();
                Shadow = null;
                _rect.WriteTo((RectTransform)Button.transform);
                // Awake 前のボタンには書かない。Awake が今の配置から覚え直すので、ここで書いた値は上書きされる
                if (Button.canvasGroup != null)
                {
                    // 覚えたときに Awake 前だったボタンは、配置の値を使う。Awake が覚えるはずだった値と同じ
                    Button._imageDefaultAnchoredPosition = _hasDefaults ? _defaultAnchoredPosition : _rect.AnchoredPosition;
                    Button._imageDefaultSizeDelta = _hasDefaults ? _defaultSizeDelta : _rect.SizeDelta;
                }
                Button._selectedImageOffsetX = _selectedImageOffsetX;
                Button.spriteState = _spriteState;
                if (Image != null) Image.sprite = _sprite;
                if (Text != null)
                {
                    _textRect.WriteTo(Text.rectTransform);
                    OriginalText.WriteTo(Text, OriginalText.Color);
                }
            }
        }
    }
}
