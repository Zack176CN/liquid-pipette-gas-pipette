using HarmonyLib;
using KMod;
using PeterHan.PLib.Actions;
using PeterHan.PLib.Core;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace PrecisionPipette
{
    public sealed class Entry : UserMod2
    {
        internal static PAction Gas, Liquid;

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            PUtil.InitLibrary();
            var actions = new PActionManager();
            Gas = actions.CreateAction("PrecisionPipette.Gas", "移气管", new PKeyBinding());
            Liquid = actions.CreateAction("PrecisionPipette.Liquid", "移液管", new PKeyBinding());
            UnityEngine.Debug.Log("[PrecisionPipette] 1.0.0 loaded");
        }
    }
}
