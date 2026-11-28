using AdvSystem;
using HarmonyLib;
using UnityEngine;
using WfSystem.Sound;

namespace CRC3D3.AdvWindowCustom
{
    /// <summary>
    /// ゲームがウィンドウや選択肢を作る・色や濃さや並びを上書きする箇所と、テキスト送りの効果音を鳴らす箇所に割り込む。
    /// CharaSpeechWindow などの派生クラスも同じメソッドを通るので、型がちょうど一致するものだけを扱う。
    /// </summary>
    internal static class Patches
    {
        private const string AdvanceSoundName = "se011a";

        private static bool _processingMessageInput;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MessageManager), nameof(MessageManager.ProcessInput))]
        private static void BeforeMessageProcessInput()
        {
            _processingMessageInput = true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(MessageManager), nameof(MessageManager.ProcessInput))]
        private static void AfterMessageProcessInput()
        {
            _processingMessageInput = false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.PlaySystem))]
        private static bool BeforePlaySystem(string fileName, ref bool __result)
        {
            // ファイル名だけでの判定は採らない。同じ音をほかの画面が鳴らしたときまで消える
            // ProcessInput 中の音をすべて止める案は採らない。送った先のスクリプトがその場で鳴らす音まで消える
            if (!_processingMessageInput || fileName != AdvanceSoundName) return true;
            if (!Plugin.Settings.Enabled || Plugin.Settings.AdvanceSound) return true;

            __result = false;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MessageDisplayClassicStyle), nameof(MessageDisplayClassicStyle.Awake))]
        private static void AfterAwake(MessageDisplayClassicStyle __instance)
        {
            if (!IsTarget(__instance)) return;
            AdvWindowStyler.Attach(__instance, Plugin.Settings, Plugin.Fonts)?.Refresh();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MessageDisplayClassicStyle), nameof(MessageDisplayClassicStyle.messageTextColor), MethodType.Setter)]
        private static void BeforeSetMessageTextColor(MessageDisplayClassicStyle __instance, ref Color32 value)
        {
            if (TryGetAppliedStyler(__instance, out var styler)) value = styler.ResolveMessageColor(value);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MessageDisplayClassicStyle), nameof(MessageDisplayClassicStyle.charaNameTextColor), MethodType.Setter)]
        private static void BeforeSetCharaNameTextColor(MessageDisplayClassicStyle __instance, ref Color32 value)
        {
            if (TryGetAppliedStyler(__instance, out var styler)) value = styler.ResolveNameColor(value);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MessageDisplayClassicStyle), nameof(MessageDisplayClassicStyle.ApplyMessageBackgroundTransparency))]
        private static void AfterApplyBackgroundTransparency(MessageDisplayClassicStyle __instance)
        {
            if (!TryGetAppliedStyler(__instance, out var styler)) return;

            var background = __instance._messageBackground;
            if (background == null) return;
            var color = background.color;
            color.a *= styler.BandAlphaScale;
            background.color = color;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ChoicesManager), nameof(ChoicesManager.Awake))]
        private static void AfterChoicesAwake(ChoicesManager __instance)
        {
            ChoicesStyler.Attach(__instance, Plugin.Settings, Plugin.Fonts)?.Refresh();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ChoicesManager), nameof(ChoicesManager.SetPage))]
        private static void AfterChoicesSetPage(ChoicesManager __instance)
        {
            if (__instance.TryGetComponent<ChoicesStyler>(out var styler)) styler.Layout();
        }

        private static bool IsTarget(MessageDisplayClassicStyle display)
        {
            return display.GetType() == typeof(MessageDisplayClassicStyle);
        }

        private static bool TryGetAppliedStyler(MessageDisplayClassicStyle display, out AdvWindowStyler styler)
        {
            styler = null;
            return IsTarget(display) && display.TryGetComponent(out styler) && styler.IsApplied;
        }
    }
}
