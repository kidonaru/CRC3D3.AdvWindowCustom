using System;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// 見た目の設定項目。長さ・位置は Canvas の基準解像度 1920×1080 の単位で持つ。
    /// </summary>
    internal sealed class StyleSettings
    {
        private static readonly AcceptableValueRange<float> SizeRange = new AcceptableValueRange<float>(1f, 2160f);
        private static readonly AcceptableValueRange<float> FontSizeRange = new AcceptableValueRange<float>(1f, 200f);
        private static readonly AcceptableValueRange<float> OffsetRange = new AcceptableValueRange<float>(-2160f, 2160f);
        private static readonly AcceptableValueRange<float> OutlineRange = new AcceptableValueRange<float>(0f, 0.5f);
        private static readonly AcceptableValueRange<float> RatioRange = new AcceptableValueRange<float>(0f, 1f);
        private static readonly AcceptableValueRange<float> EdgeFadeRange = new AcceptableValueRange<float>(0f, 0.5f);
        private static readonly AcceptableValueRange<float> DistanceRange = new AcceptableValueRange<float>(0f, 2160f);
        private static readonly AcceptableValueRange<float> LineSpacingRange = new AcceptableValueRange<float>(-100f, 200f);

        private readonly ConfigFile _config;
        private DateTime _lastWriteTimeUtc;
        private bool _reloading;
        private int _batchDepth;
        private bool _changedInBatch;

        private readonly ConfigEntry<bool> _enabled;
        private readonly ConfigEntry<Color> _bandColor;
        private readonly ConfigEntry<float> _bandHeight;
        private readonly ConfigEntry<float> _bandFadeRatio;
        private readonly ConfigEntry<string> _messageFontFile;
        private readonly ConfigEntry<float> _messageLineSpacing;
        private readonly ConfigEntry<string> _nameFontFile;
        private readonly ConfigEntry<bool> _nameTalkerGradient;
        private readonly ConfigEntry<float> _nameGradientWhiteRatio;
        private readonly ConfigEntry<float> _nameGradientStrength;
        private readonly ConfigEntry<float> _nameGradientTopStrength;
        private readonly ConfigEntry<float> _nameShadowTalkerTint;
        private readonly ConfigEntry<bool> _choicesEnabled;
        private readonly ConfigEntry<string> _choicesFontFile;
        private readonly ConfigEntry<float> _choicesFontSize;
        private readonly ConfigEntry<Color> _choicesTextColor;
        private readonly ConfigEntry<Color> _choicesColor;
        private readonly ConfigEntry<Color> _choicesHighlightTextColor;
        private readonly ConfigEntry<float> _choicesWidth;
        private readonly ConfigEntry<float> _choicesHeight;
        private readonly ConfigEntry<float> _choicesSpacing;
        private readonly ConfigEntry<float> _choicesCenterY;
        private readonly ConfigEntry<float> _choicesEdgeFadeRatio;
        private readonly ConfigEntry<float> _choicesSlideDistance;
        private readonly ConfigEntry<float> _nameOutlineTalkerTint;
        private readonly ConfigEntry<float> _messageFontSize;
        private readonly ConfigEntry<float> _messageWidth;
        private readonly ConfigEntry<float> _messageHeight;
        private readonly ConfigEntry<float> _messageBottomOffset;
        private readonly ConfigEntry<bool> _useTalkerColor;
        private readonly ConfigEntry<bool> _advanceSound;
        private readonly ConfigEntry<Color> _messageTextColor;
        private readonly ConfigEntry<Color> _messageOutlineColor;
        private readonly ConfigEntry<float> _messageOutlineWidth;
        private readonly ConfigEntry<float> _nameFontSize;
        private readonly ConfigEntry<float> _nameOffsetX;
        private readonly ConfigEntry<float> _nameOffsetY;
        private readonly ConfigEntry<Color> _nameTextColor;
        private readonly ConfigEntry<Color> _nameOutlineColor;
        private readonly ConfigEntry<float> _nameOutlineWidth;
        private readonly ShadowSettings _messageShadow;
        private readonly ShadowSettings _nameShadow;

        /// <summary>いずれかの項目が変わったときに、メインスレッドで 1 回呼ばれる。</summary>
        public event Action Changed;

        public StyleSettings(ConfigFile config)
        {
            _config = config;

            _enabled = config.Bind("General", "Enabled", true, "false にすると、ウィンドウも選択肢も元の見た目に戻し、テキスト送りの効果音も鳴らす");

            _bandColor = config.Bind("Band", "Color", (Color)new Color32(0xFF, 0xFF, 0xFF, 0x8C),
                "帯の色（RRGGBBAA）。アルファは帯の濃さ");
            _bandHeight = Bind(config, "Band", "Height", 240f, "帯の高さ", SizeRange);
            _bandFadeRatio = Bind(config, "Band", "FadeRatio", 0.3f, "帯の上端が透明へぼける範囲（帯の高さに対する割合）", RatioRange);

            _messageFontFile = config.Bind("Message", "FontFile", "SourceHanSansJP-Bold.otf",
                "本文のフォント。プラグインの fonts フォルダにあるファイル名で指定する。空にするとゲームのフォントを使う");
            _messageFontSize = Bind(config, "Message", "FontSize", 36f, "本文の文字サイズ", FontSizeRange);
            _messageWidth = Bind(config, "Message", "Width", 1200f, "本文の表示幅（画面中央に置く）", SizeRange);
            _messageHeight = Bind(config, "Message", "Height", 160f, "本文の表示高さ。はみ出た行は表示されない", SizeRange);
            _messageBottomOffset = Bind(config, "Message", "BottomOffset", 32f, "画面下端から本文の下端までの距離", OffsetRange);
            _messageLineSpacing = Bind(config, "Message", "LineSpacing", -25f, "本文の行間の調整（TextMeshPro の lineSpacing。0 でフォント既定の行間）", LineSpacingRange);
            _useTalkerColor = config.Bind("Message", "UseTalkerColor", false,
                "true にすると、本文の文字色にゲームの話者別の色を使う（TextColor は無視される）");
            _advanceSound = config.Bind("Message", "AdvanceSound", false,
                "true にすると、クリックや Enter でテキストを送るときにゲームの効果音を鳴らす");
            _messageTextColor = config.Bind("Message", "TextColor", (Color)new Color32(0xFF, 0xFF, 0xFF, 0xFF), "本文の文字色");
            _messageOutlineColor = config.Bind("Message", "OutlineColor", (Color)new Color32(0x28, 0x19, 0x14, 0xFF), "本文の縁取りの色");
            _messageOutlineWidth = Bind(config, "Message", "OutlineWidth", 0.1f, "本文の縁取りの太さ", OutlineRange);
            _messageShadow = new ShadowSettings(config, "Message", "本文", new Color32(0x28, 0x19, 0x14, 0xFF), 1.5f);

            _nameFontFile = config.Bind("Name", "FontFile", "SourceHanSansJP-Heavy.otf",
                "名前のフォント。プラグインの fonts フォルダにあるファイル名で指定する。空にするとゲームのフォントを使う");
            _nameFontSize = Bind(config, "Name", "FontSize", 44f, "名前の文字サイズ", FontSizeRange);
            _nameOffsetX = Bind(config, "Name", "OffsetX", -40f, "本文の左端から名前の左端までの横方向の距離", OffsetRange);
            _nameOffsetY = Bind(config, "Name", "OffsetY", 250f, "画面下端から名前の中心までの距離", OffsetRange);
            _nameTextColor = config.Bind("Name", "TextColor", (Color)new Color32(0xFF, 0xFF, 0xFF, 0xFF),
                "名前の文字色。TalkerGradient が true のときはグラデーションの上側の元になる色");
            _nameTalkerGradient = config.Bind("Name", "TalkerGradient", true,
                "true にすると、名前を上から下へのグラデーションにする。上側は TextColor（GradientTopStrength で話者別の色を混ぜられる）、下端はゲームの話者別の色");
            _nameGradientWhiteRatio = Bind(config, "Name", "GradientWhiteRatio", 0.3f,
                "グラデーションで、上端の色のままにする範囲（文字の高さに対する割合）。その下で下端の色へ変わる", RatioRange);
            _nameGradientStrength = Bind(config, "Name", "GradientStrength", 0.6f,
                "グラデーションの下端に出す話者別の色の強さ（1 で話者別の色そのもの、0 で TextColor のまま）", RatioRange);
            _nameGradientTopStrength = Bind(config, "Name", "GradientTopStrength", 0.15f,
                "グラデーションの上端に出す話者別の色の強さ（1 で話者別の色そのもの、0 で TextColor のまま）", RatioRange);
            _nameOutlineColor = config.Bind("Name", "OutlineColor", (Color)new Color32(0x00, 0x00, 0x00, 0xFF), "名前の縁取りの色");
            _nameOutlineTalkerTint = Bind(config, "Name", "OutlineTalkerTint", 0.35f,
                "名前の縁取りに混ぜる、ゲームの話者別の色の割合（0 で OutlineColor のまま）", RatioRange);
            _nameOutlineWidth = Bind(config, "Name", "OutlineWidth", 0.15f, "名前の縁取りの太さ", OutlineRange);
            _nameShadow = new ShadowSettings(config, "Name", "名前", new Color32(0x00, 0x00, 0x00, 0xFF), 3f);
            _nameShadowTalkerTint = Bind(config, "Name", "ShadowTalkerTint", 0.35f,
                "名前の影に混ぜる、ゲームの話者別の色の割合（0 で ShadowColor のまま）。アルファは ShadowColor のものを使う", RatioRange);

            _choicesEnabled = config.Bind("Choices", "Enabled", true, "false にすると、選択肢だけ元の見た目に戻す");
            _choicesFontFile = config.Bind("Choices", "FontFile", "SourceHanSansJP-Bold.otf",
                "選択肢のフォント。プラグインの fonts フォルダにあるファイル名で指定する。空にするとゲームのフォントを使う");
            _choicesFontSize = Bind(config, "Choices", "FontSize", 30f, "選択肢の文字サイズ", FontSizeRange);
            _choicesTextColor = config.Bind("Choices", "TextColor", (Color)new Color32(0xFF, 0xFF, 0xFF, 0xFF),
                "選択肢の文字色。縁取りと影は本文（Message）の設定を使う");
            _choicesColor = config.Bind("Choices", "Color", (Color)new Color32(0xFF, 0xFF, 0xFF, 0x66), "選択肢の下地の色（RRGGBBAA）");
            _choicesHighlightTextColor = config.Bind("Choices", "HighlightTextColor", (Color)new Color32(0xFF, 0xB8, 0xCC, 0xFF),
                "マウスを乗せた選択肢の文字色（RRGGBBAA）。下地の色は変えない");
            _choicesWidth = Bind(config, "Choices", "Width", 900f, "選択肢 1 つの幅", SizeRange);
            _choicesHeight = Bind(config, "Choices", "Height", 72f, "選択肢 1 つの高さ", SizeRange);
            _choicesSpacing = Bind(config, "Choices", "Spacing", 22f, "選択肢どうしの間隔", DistanceRange);
            _choicesCenterY = Bind(config, "Choices", "CenterY", 540f, "画面上端から、並んだ選択肢全体の中心までの距離", OffsetRange);
            _choicesEdgeFadeRatio = Bind(config, "Choices", "EdgeFadeRatio", 0.35f,
                "下地の左右の端が透明へぼける範囲（幅に対する割合）", EdgeFadeRange);
            _choicesSlideDistance = Bind(config, "Choices", "SlideDistance", 40f,
                "選択肢が現れるときに右から滑り込む距離（0 でその場に現れる）", DistanceRange);

            config.SettingChanged += OnSettingChanged;
            _lastWriteTimeUtc = ReadWriteTimeUtc();
        }

        public bool Enabled => _enabled.Value;
        public Color BandColor => _bandColor.Value;
        public float BandHeight => _bandHeight.Value;
        public float BandFadeRatio => _bandFadeRatio.Value;
        public string MessageFontFile => _messageFontFile.Value;
        public float MessageLineSpacing => _messageLineSpacing.Value;
        public string NameFontFile => _nameFontFile.Value;
        public bool NameTalkerGradient => _nameTalkerGradient.Value;
        public float NameGradientWhiteRatio => _nameGradientWhiteRatio.Value;
        public float NameGradientStrength => _nameGradientStrength.Value;
        public float NameGradientTopStrength => _nameGradientTopStrength.Value;
        public float NameShadowTalkerTint => _nameShadowTalkerTint.Value;
        public bool ChoicesEnabled => _choicesEnabled.Value;
        public string ChoicesFontFile => _choicesFontFile.Value;
        public float ChoicesFontSize => _choicesFontSize.Value;
        public Color ChoicesTextColor => _choicesTextColor.Value;
        public Color ChoicesColor => _choicesColor.Value;
        public Color ChoicesHighlightTextColor => _choicesHighlightTextColor.Value;
        public float ChoicesWidth => _choicesWidth.Value;
        public float ChoicesHeight => _choicesHeight.Value;
        public float ChoicesSpacing => _choicesSpacing.Value;
        public float ChoicesCenterY => _choicesCenterY.Value;
        public float ChoicesEdgeFadeRatio => _choicesEdgeFadeRatio.Value;
        public float ChoicesSlideDistance => _choicesSlideDistance.Value;
        public float NameOutlineTalkerTint => _nameOutlineTalkerTint.Value;
        public float MessageFontSize => _messageFontSize.Value;
        public float MessageWidth => _messageWidth.Value;
        public float MessageHeight => _messageHeight.Value;
        public float MessageBottomOffset => _messageBottomOffset.Value;
        public bool UseTalkerColor => _useTalkerColor.Value;
        public bool AdvanceSound => _advanceSound.Value;
        public Color MessageTextColor => _messageTextColor.Value;
        public Color MessageOutlineColor => _messageOutlineColor.Value;
        public float MessageOutlineWidth => _messageOutlineWidth.Value;
        public float NameFontSize => _nameFontSize.Value;
        public float NameOffsetX => _nameOffsetX.Value;
        public float NameOffsetY => _nameOffsetY.Value;
        public Color NameTextColor => _nameTextColor.Value;
        public Color NameOutlineColor => _nameOutlineColor.Value;
        public float NameOutlineWidth => _nameOutlineWidth.Value;
        public ShadowStyle MessageShadow => _messageShadow.Style;
        public ShadowStyle NameShadow => _nameShadow.Style;

        /// <summary>
        /// cfg ファイルが前回の確認以降に書き換えられていれば読み直し、変更を通知したときに true を返す。メインスレッドから呼ぶこと。
        /// </summary>
        public bool ReloadIfFileChanged()
        {
            // ファイルが無いときの読み直しは採らない。Reload が例外を投げ、1 秒おきに失敗し続ける
            if (!File.Exists(_config.ConfigFilePath)) return false;

            var writeTime = ReadWriteTimeUtc();
            if (writeTime == _lastWriteTimeUtc) return false;

            // 自動保存を有効にしたままの読み直しは採らない。値が変わるたびに cfg 全体が書き戻され、未読行の編集が消える
            var saveOnConfigSet = _config.SaveOnConfigSet;
            _config.SaveOnConfigSet = false;
            _reloading = true;
            try
            {
                _config.Reload();
            }
            catch (IOException ex)
            {
                // 更新時刻を進める案は採らない。エディタが保存途中で掴んでいただけでも、次回の読み直しが飛ばされる
                Plugin.Log.LogDebug($"cfg の読み直しを次回に回します: {ex.Message}");
                return false;
            }
            catch (ArgumentException ex)
            {
                // IOException と同じ扱いは採らない。書式の誤りは待っても直らず、1 秒おきに同じ警告を出し続ける
                Plugin.Log.LogWarning($"cfg に読めない行があります。そこまでに読めた項目だけを反映します: {ex.Message}");
            }
            finally
            {
                _reloading = false;
                _config.SaveOnConfigSet = saveOnConfigSet;
            }

            _lastWriteTimeUtc = writeTime;
            NotifyChanged();
            return true;
        }

        /// <summary>cfg ファイルに、まだ読み込めていない更新があるか（読み直しが失敗したままのときに true）。</summary>
        public bool HasUnreadFileChange()
        {
            return File.Exists(_config.ConfigFilePath) && ReadWriteTimeUtc() != _lastWriteTimeUtc;
        }

        /// <summary>自分で ConfigFile.Save() に成功した直後に呼び、保存済みの更新時刻を記録する。</summary>
        public void NoteFileWritten()
        {
            _lastWriteTimeUtc = ReadWriteTimeUtc();
        }

        /// <summary>設定ファイルのイベント購読を外す。以後 <see cref="Changed"/> は呼ばれない。</summary>
        public void Dispose()
        {
            _config.SettingChanged -= OnSettingChanged;
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs e)
        {
            // Reload 中の個別通知は採らない。項目ごとに通知すると、読み直し途中の値で画面が更新される
            if (_reloading) return;
            if (_config.SaveOnConfigSet)
            {
                _lastWriteTimeUtc = ReadWriteTimeUtc();
            }
            if (e.ChangedSetting.Definition.Section == "Window") return;
            NotifyChanged();
        }

        /// <summary>
        /// <see cref="Changed"/> の通知を、<see cref="EndBatch"/> まで 1 回にまとめる。
        /// 入れ子にでき、最も外側の EndBatch で変更があれば 1 回だけ通知する。必ず finally で EndBatch と対にすること。
        /// </summary>
        public void BeginBatch() => _batchDepth++;

        /// <summary><see cref="BeginBatch"/> と対で呼ぶ。</summary>
        public void EndBatch()
        {
            if (_batchDepth == 0 || --_batchDepth > 0) return;
            if (!_changedInBatch) return;
            _changedInBatch = false;
            Changed?.Invoke();
        }

        private void NotifyChanged()
        {
            if (_batchDepth > 0)
            {
                _changedInBatch = true;
                return;
            }
            Changed?.Invoke();
        }

        private DateTime ReadWriteTimeUtc() => File.GetLastWriteTimeUtc(_config.ConfigFilePath);

        private static ConfigEntry<float> Bind(ConfigFile config, string section, string key, float defaultValue,
            string description, AcceptableValueRange<float> range)
        {
            return config.Bind(section, key, defaultValue, new ConfigDescription(description, range));
        }
    }
}
