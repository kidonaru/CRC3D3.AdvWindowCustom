using System;
using System.IO;
using AdvSystem;
using BepInEx;
using BepInEx.Logging;
using COM3D2.MotionTimelineEditor;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// ADV のメッセージウィンドウと選択肢の見た目を、ノベルゲーム風（下部の半透明の帯、縁取り文字、中央に並ぶ選択肢）に変えるプラグイン。
    /// </summary>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        private const float ConfigCheckIntervalSeconds = 1f;
        private const string FontFolderName = "fonts";

        private sealed class GUIOption : GUIOptionBase
        {
            public override Color accentColor => Color.cyan;
        }

        internal static ManualLogSource Log;
        internal static StyleSettings Settings;
        internal static FontProvider Fonts;

        private Harmony _harmony;
        private WindowSettings _windowSettings;
        private float _nextConfigCheckTime;
        private WindowManager _windowManager;
        private KeyBind _toggleKey;
        private bool _isWindowShown;

        internal WindowManager WindowManager => _windowManager;

        internal bool IsWindowShown
        {
            get => _isWindowShown;
            set
            {
                if (_isWindowShown == value || _windowManager == null)
                    return;
                _isWindowShown = value;
                if (value)
                {
                    _windowManager.OnLoad();
                    _windowManager.OnPluginEnable();
                }
                else
                    _windowManager.OnPluginDisable();
            }
        }

        private void Awake()
        {
            Log = Logger;
            MTEUtils.logOutput = WriteMteLog;
            _windowSettings = new WindowSettings(Config);
            _toggleKey = ParseToggleKey(_windowSettings.ToggleKey.Value);
            _windowSettings.ToggleKey.SettingChanged += OnToggleKeyChanged;
            Settings = new StyleSettings(Config);
            Fonts = new FontProvider(Path.Combine(Path.GetDirectoryName(Info.Location), FontFolderName));
            _harmony = Harmony.CreateAndPatchAll(typeof(Patches), MyPluginInfo.PLUGIN_GUID);
            GameInputGuard.Install(() => _toggleKey,
                () => _windowManager?.ShouldBlockMouse(IsWindowShown) ?? false,
                () => InputBlockRule.ShouldBlockGameKeys(IsWindowShown, GUIUtility.keyboardControl != 0));
            SceneManager.sceneLoaded += OnSceneLoaded;

            // Awake のパッチだけに頼る形は採らない。ウィンドウが先に作られていた場合は拾えない
            foreach (var display in FindObjectsOfType<MessageDisplayClassicStyle>(true))
            {
                if (display.GetType() != typeof(MessageDisplayClassicStyle)) continue;
                AdvWindowStyler.Attach(display, Settings, Fonts)?.Refresh();
            }
            foreach (var choices in FindObjectsOfType<ChoicesManager>(true))
            {
                ChoicesStyler.Attach(choices, Settings, Fonts)?.Refresh();
            }

            Settings.Changed += RefreshAll;
            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} を読み込みました");
        }

        private void Start()
        {
            try
            {
                GUIView.option = new GUIOption();
                var mainWindow = new MainWindow(_windowSettings, Config, Settings,
                    Path.Combine(Path.GetDirectoryName(Info.Location), FontFolderName));
                mainWindow.Closed = () => IsWindowShown = false;
                var manager = new WindowManager(_windowSettings, mainWindow);
                manager.Init();
                _windowManager = manager;
            }
            catch (Exception e)
            {
                Log.LogError($"設定ウィンドウを初期化できませんでした: {e}");
            }
        }

        private void Update()
        {
            try
            {
                if (Time.unscaledTime >= _nextConfigCheckTime)
                {
                    _nextConfigCheckTime = Time.unscaledTime + ConfigCheckIntervalSeconds;
                    if (Settings.ReloadIfFileChanged())
                        _windowManager?.MainWindow.DiscardPendingChanges();
                }
                if (_toggleKey.GetKeyDown())
                    IsWindowShown = !IsWindowShown;
                if (IsWindowShown)
                    _windowManager.Update();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnGUI()
        {
            if (!IsWindowShown)
                return;
            try
            {
                _windowManager.OnGUI();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _windowSettings.ToggleKey.SettingChanged -= OnToggleKeyChanged;
            try
            {
                _isWindowShown = false;
                _windowManager?.OnPluginDisable();
            }
            catch (Exception e)
            {
                Log.LogError($"設定ウィンドウを終了できませんでした: {e}");
            }
            GameInputGuard.Uninstall();
            Settings.Changed -= RefreshAll;
            Settings.Dispose();
            _harmony?.UnpatchSelf();
            foreach (var styler in FindObjectsOfType<AdvWindowStyler>(true))
            {
                // Destroy 任せにする形は採らない。破棄はフレーム末まで遅れ、その前にフォントを破棄すると文字が壊れたフォントを指す
                styler.Restore();
                Destroy(styler);
            }
            foreach (var styler in FindObjectsOfType<ChoicesStyler>(true))
            {
                styler.Restore();
                Destroy(styler);
            }
            Fonts.Dispose();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                if (scene.name == "SceneTitle")
                    IsWindowShown = false;
                _windowManager?.OnChangedSceneLevel(scene, mode);
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnToggleKeyChanged(object sender, EventArgs e)
        {
            _toggleKey = ParseToggleKey(_windowSettings.ToggleKey.Value);
        }

        internal static KeyBind ParseToggleKey(string text)
        {
            var bind = new KeyBind(text ?? "");
            if (IsUsableToggleKeyCode(bind.keyCode))
                return bind;
            Log.LogWarning($"開閉キーを読み取れないため {WindowSettings.DefaultToggleKey} を使います: {text}");
            return new KeyBind(WindowSettings.DefaultToggleKey);
        }

        internal static bool IsUsableToggleKeyCode(KeyCode keyCode)
        {
            switch (keyCode)
            {
                case KeyCode.None:
                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                case KeyCode.AltGr:
                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                case KeyCode.LeftShift:
                case KeyCode.RightShift:
                case KeyCode.LeftCommand:
                case KeyCode.RightCommand:
                case KeyCode.LeftWindows:
                case KeyCode.RightWindows:
                // Enter とマウスのボタンを通す形は採らない。ADV の文送りは InputManager の VirtualKeyCode を経ないので、開閉と同時に文が進む
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                case KeyCode.Mouse0:
                case KeyCode.Mouse1:
                case KeyCode.Mouse2:
                case KeyCode.Mouse3:
                case KeyCode.Mouse4:
                case KeyCode.Mouse5:
                case KeyCode.Mouse6:
                    return false;
                default:
                    return Enum.IsDefined(typeof(KeyCode), keyCode);
            }
        }

        private void CloseWindowOnError(Exception error)
        {
            Log.LogError($"ウィンドウの処理で例外が出たため閉じます: {error}");
            try
            {
                IsWindowShown = false;
            }
            catch (Exception e)
            {
                Log.LogError($"ウィンドウを閉じる処理に失敗しました: {e}");
            }
        }

        private static void WriteMteLog(MTEUtils.LogLevel level, string message, Exception e)
        {
            switch (level)
            {
                case MTEUtils.LogLevel.Exception:
                    Log.LogError($"ウィンドウ部品の処理で例外が出ました: {e}");
                    break;
                case MTEUtils.LogLevel.Error:
                    Log.LogError(message);
                    break;
                case MTEUtils.LogLevel.Warning:
                    Log.LogWarning(message);
                    break;
                case MTEUtils.LogLevel.Debug:
                    Log.LogDebug(message);
                    break;
                default:
                    Log.LogInfo(message);
                    break;
            }
        }

        private static void RefreshAll()
        {
            foreach (var styler in FindObjectsOfType<AdvWindowStyler>(true))
            {
                styler.Refresh();
            }
            foreach (var styler in FindObjectsOfType<ChoicesStyler>(true))
            {
                styler.Refresh();
            }
        }
    }
}
