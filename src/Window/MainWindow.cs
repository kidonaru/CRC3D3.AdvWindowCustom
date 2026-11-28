using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using COM3D2.MotionTimelineEditor;
using UnityEngine;

namespace CRC3D3.AdvWindowCustom
{
    internal sealed class MainWindow : DockableWindowBase
    {
        private const int WindowId = 815379;
        private const int MinContentWidth = 320;
        private const int MinContentHeight = 210;
        private const float RowHeight = 20f;
        private const float SaveRetryIntervalSeconds = 1f;
        private readonly WindowSettings _settings;
        private readonly ConfigFile _config;
        private readonly StyleSettings _styleSettings;
        private readonly string _fontsDirectory;
        private readonly PendingConfigSave _pendingSave = new PendingConfigSave();
        private readonly GUIView _rootView = new GUIView();
        private readonly GUIView _contentView = new GUIView();
        private readonly HashSet<string> _warnedRows = new HashSet<string>();
        private readonly Dictionary<ConfigEntryBase, GUIComboBox<string>> _fontCombos = new Dictionary<ConfigEntryBase, GUIComboBox<string>>();
        private readonly string[] _tabTitles = SettingsLayout.Tabs.Select(tab => tab.Title).ToArray();
        private IReadOnlyList<string> _fontFiles = Array.Empty<string>();
        private RectInt? _unsavedPlacement;
        private bool _saveSuspended;
        private bool _originalSaveOnConfigSet;
        private bool _warnedFonts;
        private float _nextSaveTime;
        private bool _warnedSaveFailure;
        private int _selectedTab;
        private float _tabScroll;
        private string _toggleKeyText;
        private string _lastToggleKeyValue;
        private string _toggleKeyError;

        internal Action Closed { get; set; }
        protected override int windowId => WindowId;
        protected override string windowTitle => "AdvWindowCustom " + MyPluginInfo.PLUGIN_VERSION;
        protected override int minWidth => Mathf.CeilToInt(MinContentWidth * GUIScale.scale);
        protected override int minHeight => Mathf.CeilToInt(MinContentHeight * GUIScale.scale);

        public MainWindow(WindowSettings windowSettings, ConfigFile config, StyleSettings styleSettings, string fontsDirectory)
        {
            _settings = windowSettings;
            _config = config;
            _styleSettings = styleSettings;
            _fontsDirectory = fontsDirectory;
        }

        public override void Init()
        {
            base.Init();
            InitView();
        }

        public override void OnLoad()
        {
            if (!_saveSuspended)
            {
                _originalSaveOnConfigSet = _config.SaveOnConfigSet;
                _config.SaveOnConfigSet = false;
                _saveSuspended = true;
            }
            isShowWnd = true;
            _fontFiles = FontFileList.List(_fontsDirectory);
            _fontCombos.Clear();
            if (_fontFiles.Count == 0 && !_warnedFonts)
            {
                _warnedFonts = true;
                Plugin.Log.LogWarning($"フォントの一覧が空です。フォルダの有無と読み取り権限を確認してください: {_fontsDirectory}");
            }
            _toggleKeyText = _lastToggleKeyValue = _settings.ToggleKey.Value;
            _toggleKeyError = null;
            base.OnLoad();
        }

        public override void Update()
        {
            base.Update();
            var rect = windowRect;
            if (rect.width < minWidth || rect.height < minHeight)
            {
                rect.width = Mathf.Max(rect.width, minWidth);
                rect.height = Mathf.Max(rect.height, minHeight);
                rect.x = Mathf.Max(Mathf.Min(rect.x, Screen.width - rect.width), 0f);
                rect.y = Mathf.Max(Mathf.Min(rect.y, Screen.height - rect.height), 0f);
                windowRect = rect;
            }
            if (!Input.GetMouseButton(0))
                FlushPlacement();
            if (_pendingSave.ShouldSave(Input.GetMouseButton(0)) && Time.unscaledTime >= _nextSaveTime)
                SavePending();
        }

        public override void Close()
        {
            try
            {
                FlushPlacement();
                SavePending();
            }
            finally
            {
                if (_saveSuspended)
                {
                    _config.SaveOnConfigSet = _originalSaveOnConfigSet;
                    _saveSuspended = false;
                }
                base.Close();
                Closed?.Invoke();
            }
        }

        public override void OnScreenSizeChanged()
        {
            var rect = windowRect;
            rect.width = Mathf.Max(Mathf.Min(rect.width, Screen.width), minWidth);
            rect.height = Mathf.Max(Mathf.Min(rect.height, Screen.height), minHeight);
            windowRect = rect;
            base.OnScreenSizeChanged();
        }

        protected override void LoadPlacement(out int x, out int y, out int width, out int height)
        {
            width = Mathf.Max(Mathf.Min(_settings.WindowWidth.Value < 0 ? 360 : _settings.WindowWidth.Value, Screen.width), minWidth);
            height = Mathf.Max(Mathf.Min(_settings.WindowHeight.Value < 0 ? 480 : _settings.WindowHeight.Value, Screen.height), minHeight);
            x = _settings.WindowX.Value;
            y = _settings.WindowY.Value;
            if (x < 0 || y < 0)
            {
                x = Mathf.Max(Screen.width - width - 30, 0);
                y = 100;
            }
        }

        protected override void StorePlacement(int x, int y, int width, int height)
        {
            _unsavedPlacement = new RectInt(x, y, width, height);
        }

        protected override void OnSizeChanged(int width, int height) => InitView();

        private void InitView()
        {
            _rootView.Init(localWindowRect);
            _contentView.parent = _rootView;
            _contentView.Init(contentRect);
        }

        /// <summary>外部ファイルを読み込んだ後、古い保存待ちの変更を破棄する。</summary>
        internal void DiscardPendingChanges()
        {
            _pendingSave.Discard();
            _unsavedPlacement = null;
        }

        /// <summary>外部ファイルの変更を優先して読み直し、異なる値だけを反映して保存待ちにする。</summary>
        public void ApplyValue(ConfigEntryBase entry, object value)
        {
            if (_styleSettings.ReloadIfFileChanged())
                DiscardPendingChanges();
            if (Equals(entry.BoxedValue, value))
                return;
            entry.BoxedValue = value;
            _pendingSave.MarkDirty();
        }

        private void FlushPlacement()
        {
            if (!_unsavedPlacement.HasValue)
                return;
            if (_styleSettings.ReloadIfFileChanged())
            {
                DiscardPendingChanges();
                return;
            }
            var rect = _unsavedPlacement.Value;
            _unsavedPlacement = null;
            _settings.SetPlacement(rect);
            _pendingSave.MarkDirty();
        }

        private void SavePending()
        {
            if (!_pendingSave.IsDirty)
                return;
            try
            {
                if (_styleSettings.ReloadIfFileChanged())
                {
                    DiscardPendingChanges();
                    return;
                }
                // 読み直しに失敗したまま保存する形は採らない。未読の外部の編集を、メモリの古い値で上書きしてしまう
                if (_styleSettings.HasUnreadFileChange())
                {
                    DelayNextSave();
                    return;
                }
                _config.Save();
                _styleSettings.NoteFileWritten();
                _pendingSave.MarkSaved();
                _warnedSaveFailure = false;
            }
            catch (Exception e)
            {
                DelayNextSave();
                // 失敗のたびに警告する形は採らない。ロックが解けるまで毎秒同じ警告がログを埋める
                if (_warnedSaveFailure)
                    return;
                _warnedSaveFailure = true;
                Plugin.Log.LogWarning($"設定を保存できませんでした。保存できるまで再試行します: {e}");
            }
        }

        private void DelayNextSave() => _nextSaveTime = Time.unscaledTime + SaveRetryIntervalSeconds;

        private void SelectTab(int index)
        {
            _selectedTab = index;
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
            ColorPickerWindow.instance.Close();
            ComboBoxPopupWindow.instance.Close();
        }

        protected override void DrawContent()
        {
            _rootView.ResetLayout();
            var view = _contentView;
            view.ResetLayout();
            var tabRect = view.GetDrawRect(-1, TabBarDrawer.TAB_HEIGHT);
            // タブ用の別ポップアップは採らない。登録したウィンドウ群の外に入力遮断の対象が増えてしまう
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && tabRect.Contains(Event.current.mousePosition))
                Event.current.Use();
            TabBarDrawer.Draw(WindowId, _tabTitles, _selectedTab, new TabBarDrawer.Geometry
            {
                x = tabRect.x, y = tabRect.y, availableWidth = tabRect.width,
                headerHeight = tabRect.yMax
            }, ref _tabScroll, (index, _) => SelectTab(index), SelectTab);
            view.NextElement(tabRect);
            view.AddSpace(5);
            view.BeginScrollView(-1, Mathf.Max(1, view.viewRect.height - view.currentPos.y - 5), GUIView.AutoScrollViewRect, false, true);
            foreach (var row in SettingsLayout.Tabs[_selectedTab].Rows)
                DrawRow(view, row);
            if (_selectedTab == 0)
                DrawResetAll(view);
            view.EndScrollView();
            ComboBoxPopupWindow.instance.ProcessFocus(_rootView, this);
        }

        private void DrawRow(GUIView view, Row row)
        {
            var definition = new ConfigDefinition(row.Section, row.Key);
            if (!_config.ContainsKey(definition))
            {
                WarnRow(row);
                return;
            }
            var entry = _config[definition];
            if (entry.SettingType == typeof(float) && entry.Description.AcceptableValues is AcceptableValueRange<float> range)
            {
                view.DrawLabel(row.Label, -1, RowHeight);
                view.DrawSliderValue(new GUIView.SliderOption
                {
                    label = null, width = -1, fieldType = FloatFieldType.F3,
                    min = range.MinValue, max = range.MaxValue, defaultValue = (float)entry.DefaultValue,
                    value = (float)entry.BoxedValue, onChanged = value => ApplyValue(entry, value),
                    tooltip = entry.Description.Description
                });
            }
            else if (entry.SettingType == typeof(Color))
            {
                view.DrawLabel(row.Label, -1, RowHeight);
                view.DrawColor(view.GetColorFieldCache(row.Section + "/" + row.Key, true),
                    (Color)entry.BoxedValue, (Color)entry.DefaultValue, color => ApplyValue(entry, color), displayLabel: "");
            }
            else if (entry.SettingType == typeof(bool))
                view.DrawToggle(row.Label, (bool)entry.BoxedValue, -1, RowHeight, value => ApplyValue(entry, value));
            else if (entry.SettingType == typeof(string) && row.Key == "FontFile")
                DrawFont(view, row, entry);
            else if (row.Section == "Window" && row.Key == "ToggleKey")
                DrawToggleKey(view, row, entry);
            else
                WarnRow(row);
            view.AddSpace(4);
        }

        private void DrawFont(GUIView view, Row row, ConfigEntryBase entry)
        {
            if (!_fontCombos.TryGetValue(entry, out var combo))
            {
                combo = new GUIComboBox<string>
                {
                    getName = (name, _) => string.IsNullOrEmpty(name) ? "ゲームのフォント" : name,
                    showArrow = false, onSelected = (name, _) => ApplyValue(entry, name),
                    contentSize = new Vector2(300, 300)
                };
                _fontCombos.Add(entry, combo);
            }
            var current = (string)entry.BoxedValue;
            if (combo.items.Count == 0 || combo.currentItem != current)
            {
                combo.items = FontFileList.WithCurrent(_fontFiles, current).ToList();
                combo.currentItem = current;
            }
            combo.buttonSize = new Vector2(view.viewRect.width - 30, RowHeight);
            view.DrawLabel(row.Label, -1, RowHeight);
            combo.DrawButton(view);
        }

        private void DrawToggleKey(GUIView view, Row row, ConfigEntryBase entry)
        {
            var current = (string)entry.BoxedValue;
            if (_lastToggleKeyValue != current)
                _toggleKeyText = _lastToggleKeyValue = current;
            view.DrawLabel(row.Label, -1, RowHeight);
            view.DrawTextField(null, 0, _toggleKeyText, -1, RowHeight, value => _toggleKeyText = value);
            if (view.DrawButton("適用", 60, RowHeight))
            {
                if (Plugin.IsUsableToggleKeyCode(new KeyBind(_toggleKeyText ?? "").keyCode))
                {
                    ApplyValue(entry, _toggleKeyText);
                    _lastToggleKeyValue = (string)entry.BoxedValue;
                    _toggleKeyError = null;
                }
                else
                    _toggleKeyError = "キー名が不正か、修飾キーだけ・Enter・マウスのボタンです";
            }
            if (_toggleKeyError != null)
                view.DrawLabel(_toggleKeyError, -1, RowHeight, textColor: Color.red);
        }

        private void DrawResetAll(GUIView view)
        {
            view.AddSpace(10);
            // 押してすぐ戻す形は採らない。全項目の調整を 1 回の誤クリックで失う
            if (view.DrawButton("すべての見た目を既定に戻す", 200, RowHeight))
                DialogPopupWindow.ShowConfirmDialog("見た目の設定をすべて既定に戻しますか？\n（開閉キー・ウィンドウの位置と倍率は残します）", ResetAllStyles);
        }

        /// <summary>Window セクション以外の、表にある全項目を既定値へ戻し、保存待ちにする。</summary>
        public void ResetAllStyles()
        {
            _styleSettings.BeginBatch();
            try
            {
                foreach (var row in SettingsLayout.Tabs.SelectMany(tab => tab.Rows))
                {
                    if (row.Section == "Window")
                        continue;
                    var definition = new ConfigDefinition(row.Section, row.Key);
                    if (_config.ContainsKey(definition))
                        ApplyValue(_config[definition], _config[definition].DefaultValue);
                }
            }
            finally
            {
                _styleSettings.EndBatch();
            }
        }

        private void WarnRow(Row row)
        {
            var key = row.Section + "/" + row.Key;
            if (_warnedRows.Add(key))
                Plugin.Log.LogWarning($"設定の行を表示できません。項目または対応する部品がありません: {key}");
        }
    }
}
