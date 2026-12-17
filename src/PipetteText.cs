using System;

namespace PrecisionPipette
{
    // 只保存游戏语言，存档不记录界面语言。
    internal static class PipetteText
    {
        private static bool chinese;
        internal static void SelectLanguage(string code)
        {
            code = code?.Trim();
            chinese = string.Equals(code, "zh", StringComparison.OrdinalIgnoreCase) ||
                (code != null && (code.StartsWith("zh_", StringComparison.OrdinalIgnoreCase) ||
                                   code.StartsWith("zh-", StringComparison.OrdinalIgnoreCase)));
        }

        private static string Pick(string en, string zh) => chinese ? zh : en;
        internal static string SourceChanged => Pick("Source cell changed", "源格已变化");
        internal static string Gas => Pick("Gas Pipette", "移气管");
        internal static string Liquid => Pick("Liquid Pipette", "移液管");
        internal static string GasRange => Pick("Gas  1 μg to 5 kg", "气体  1 μg 至 5 kg");
        internal static string LiquidRange => Pick("Liquid  1 g to 10 kg", "液体  1 g 至 10 kg");
        internal static string Tooltip => Pick("Left-drag from one cell to another.\nWorks in cells with ordinary buildings.", "按住左键拖放，可在普通建筑所在格取放。");
        internal static string Hint => Pick("Left-drag to move gas or liquid", "按住左键拖放，可在普通建筑格取放");
        internal static string Amount => Pick("Amount", "抽取量");
        internal static string Current => Pick("Amount  ", "当前抽取量  ");
        internal static string Invalid => Pick("Invalid amount. Still using ", "数值无效，仍使用 ");
        internal static string Cancelled => Pick("Transfer cancelled", "已取消移动");
        internal static string Busy => Pick("Checking the last transfer", "正在核对上次移动");
        internal static string NeedGas => Pick("Start in a cell with gas", "请从有气体的格子开始");
        internal static string NeedLiquid => Pick("Start in a cell with liquid", "请从有液体的格子开始");
        internal static string Drag => Pick(" · Release at the destination", " · 拖至目标格松开");
        internal static string Unavailable => Pick("Cannot transfer here", "无法在这里移动");
        internal static string Blocked => Pick("Tiles and closed doors block transfers", "不能在方块或关闭的门上取放");
        internal static string InvalidTarget => Pick("Cannot use this destination", "目标格无法移动");
        internal static string TargetChanged => Pick("Destination cell changed", "目标格已变化");
        internal static string CellChanged => Pick("Cell changed. Transfer cancelled", "格子已变化，已取消移动");
        internal static string Moved => Pick("Transferred ", "已移动 ");
        internal static string LessThanOne => Pick("less than 1 μg", "不足 1 μg");
        internal static string Replacement => Pick("Forced Replacement", "触发强制替换");
        internal static string Unconfirmed => Pick("Transfer unconfirmed. Check nearby cells", "模拟结果有变，请检查附近格子");
        internal static string OutOfRange => Pick("Amount out of range", "抽取量超出范围");
        internal static string Residue => Pick("Material remains in the destination", "目标格有残留物");
        internal static string CannotMerge => Pick("These materials cannot mix", "无法合并目标格的物质");
        internal static string DifferentGerms => Pick("Incompatible germ types", "两格病菌种类不同");
        internal static string Pressure => Pick("Destination pressure too high", "目标格压力过高");
        internal static string GermLimit => Pick("Germ count exceeds the limit", "病菌数超出上限");
        internal static string SourceTooSmall => Pick("Too little material in the source", "源格质量过小");
        internal static string UnsafeTarget => Pick("Cannot safely fill the destination", "无法安全写入目标格");

        internal static string Title(Phase phase) => phase == Phase.Gas ? Gas : Liquid;
        internal static string Description(Phase phase) =>
            (phase == Phase.Gas ? GasRange : LiquidRange) + "\n" + Tooltip;
    }
}
