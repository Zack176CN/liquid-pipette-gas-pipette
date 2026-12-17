using HarmonyLib;
using KMod;
using PeterHan.PLib.Actions;
using PeterHan.PLib.Core;

[assembly: System.Reflection.AssemblyVersion("1.0.2.0")]

namespace PrecisionPipette
{
    public sealed class Entry : UserMod2
    {
        internal static PAction Gas, Liquid;

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            // PLib 在游戏载入翻译文件之前注册按键。使用本次启动选择的语言。
            string code = null;
            try { code = Localization.GetCurrentLanguageCode(); }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning("[PrecisionPipette] Cannot read game language. Using English. " + ex.Message);
            }
            PipetteText.SelectLanguage(code);
            PUtil.InitLibrary();
            var actions = new PActionManager();
            Gas = actions.CreateAction("PrecisionPipette.Gas", PipetteText.Gas, new PKeyBinding());
            Liquid = actions.CreateAction("PrecisionPipette.Liquid", PipetteText.Liquid, new PKeyBinding());
            UnityEngine.Debug.Log("[PrecisionPipette] 1.0.2 loaded, game language=" + code);
        }
    }
}
