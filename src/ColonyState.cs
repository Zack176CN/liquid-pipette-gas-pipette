using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace PrecisionPipette
{
    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    internal static class ColonySetup
    {
        internal static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<ColonyState>();
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class ColonyState : KMonoBehaviour, ISaveLoadable
    {
        [Serialize] private Dictionary<long, double> extra = new Dictionary<long, double>();
        [Serialize] private long gas = 10;
        [Serialize] private long liquid = 30000000;
        [Serialize] private int gasUnit = 0;
        [Serialize] private int liquidUnit = 2;

        public static ColonyState Current => SaveGame.Instance.GetComponent<ColonyState>();
        public bool Busy { get; private set; }
        public long Amount(Phase phase) => phase == Phase.Gas ? gas : liquid;
        public int Unit(Phase phase) => phase == Phase.Gas ? gasUnit : liquidUnit;

        public void Set(Phase phase, long ug, int unit)
        {
            if (ug < Dose.Min(phase) || ug > Dose.Max(phase) || unit < 0 || unit > 3) return;
            if (phase == Phase.Gas) { gas = ug; gasUnit = unit; }
            else { liquid = ug; liquidUnit = unit; }
        }

        // 余量按格子和元素分开，防止氧气的尾数转入氢气。
        private static long Key(int cell, int id) => ((long)cell << 32) | (uint)id;

        public double Extra(int cell, int id) =>
            extra.TryGetValue(Key(cell, id), out double value) ? value : 0d;

        private void Remember(int cell, int id, double value)
        {
            if (value > 0) extra[Key(cell, id)] = value;
            else extra.Remove(Key(cell, id));
        }

        private static bool Accessible(int cell) => Grid.IsWorldValidCell(cell) && Grid.IsActiveWorld(cell)
            && Grid.IsVisible(cell) && Grid.Element[cell] != null;

        private static bool Occupied(int cell)
        {
            // 网格砖、透气砖和打开的门可以含气体，不能只看模拟里的元素和质量。
            if (Grid.IsSolidCell(cell) || Grid.Element[cell].IsSolid || Grid.Foundation[cell] || Grid.HasDoor[cell])
                return true;
            if (Grid.Objects[cell, (int)ObjectLayer.FoundationTile] != null) return true;
            var building = Grid.Objects[cell, (int)ObjectLayer.Building];
            return building != null && (building.GetComponent<SimCellOccupier>() != null ||
                building.GetComponent<Door>() != null);
        }

        public static bool Open(int cell) => Accessible(cell) && !Occupied(cell);

        public static Phase StateAt(int cell)
        {
            if (!Open(cell)) return Phase.Blocked;
            if (Grid.Element[cell].id == SimHashes.Vacuum) return Phase.Empty;
            if (Grid.IsGas(cell)) return Phase.Gas;
            return Grid.IsLiquid(cell) ? Phase.Liquid : Phase.Blocked;
        }

        private Sample Read(int cell, int movingId)
        {
            var phase = StateAt(cell);
            return new Sample(phase, (int)Grid.Element[cell].id, Grid.Mass[cell], Grid.Temperature[cell],
                Grid.DiseaseCount[cell], Grid.DiseaseIdx[cell], Extra(cell, movingId));
        }

        public string Validate(int start, int end, int id, Phase phase, long ug, out Transfer plan)
        {
            plan = default;
            if (start == end) return "已取消移动";
            if (!Accessible(start) || !Accessible(end) || Grid.WorldIdx[start] != Grid.WorldIdx[end]) return "无法在这里移动";
            if (Occupied(end)) return "目标格已被方块或门占用";
            if (Occupied(start)) return "源格已被方块或门占用";
            var source = Read(start, id);
            if (source.Id != id || source.Phase != phase) return "源格已变化";
            return Transfer.Plan(source, Read(end, id), ug, out plan);
        }

        private static void Write(int cell, Sample value)
        {
            var hash = value.Phase == Phase.Empty ? SimHashes.Vacuum : (SimHashes)value.Id;
            SimMessages.ReplaceElement(cell, hash, CellEventLogger.Instance.SandBoxTool,
                value.Kg, value.Kelvin, value.Strain, value.Germs);
        }

        private static bool Matches(int cell, Sample value)
        {
            // 提交后即使玩家切换了小行星，仍要核实刚才写入的两格。
            if (!Grid.IsWorldValidCell(cell) || Grid.Element[cell] == null) return false;
            if (value.Phase == Phase.Empty) return Grid.Element[cell].id == SimHashes.Vacuum && Grid.Mass[cell] == 0;
            return (int)Grid.Element[cell].id == value.Id && Grid.Mass[cell] == value.Kg
                && Grid.DiseaseCount[cell] == value.Germs && (value.Germs == 0 || Grid.DiseaseIdx[cell] == value.Strain)
                && Mathf.Abs(Grid.Temperature[cell] - value.Kelvin) < 0.001f;
        }

        internal void Move(int a, int b, int id, Phase phase, long ug, PipetteTool tool)
        {
            if (Busy) return;
            string reason = Validate(a, b, id, phase, ug, out _);
            if (reason != null) { tool.Report(reason, true); return; }
            StartCoroutine(Commit(a, b, id, phase, ug, tool));
        }

        private IEnumerator Commit(int a, int b, int id, Phase phase, long ug, PipetteTool tool)
        {
            Busy = true;
            var clock = SpeedControlScreen.Instance;
            bool resume = !clock.IsPaused;
            try
            {
                // 模拟写入晚于 UI。让已排队的帧完成，重新读取两格，再一起提交。
                if (resume) clock.Pause(false);
                for (int i = 0; i < 3; i++) yield return null;
                if (!clock || !clock.IsPaused || Time.timeScale != 0 || Game.IsQuitting()) yield break;
                string reason = Validate(a, b, id, phase, ug, out Transfer plan);
                if (reason != null) { tool.Report(reason, true); yield break; }
                Sample beforeA = Read(a, id), beforeB = Read(b, id);
                Write(a, plan.From);
                Write(b, plan.To);
                for (int i = 0; i < 8; i++)
                {
                    yield return null;
                    if (Matches(a, plan.From) && Matches(b, plan.To))
                    {
                        Remember(a, id, plan.From.Remainder);
                        Remember(b, id, plan.To.Remainder);
                        long moved = plan.Moved == (double)(float)(ug / 1e9)
                            ? ug : Math.Min(ug, (long)Math.Round(plan.Moved * 1e9));
                        tool.Report("已移动 " + (moved < 1 ? "不足 1 μg" : Dose.Format(moved)), false);
                        yield break;
                    }
                }
                // 只在另一格仍为原值时回滚本次写入，不覆盖外部更改。
                if (clock && clock.IsPaused && Time.timeScale == 0 && !Game.IsQuitting())
                {
                    if (Open(a) && Matches(a, plan.From) && Matches(b, beforeB)) Write(a, beforeA);
                    else if (Open(b) && Matches(b, plan.To) && Matches(a, beforeA)) Write(b, beforeB);
                    for (int i = 0; i < 3; i++) yield return null;
                }
                Debug.LogWarning("[PrecisionPipette] Grid confirmation failed for " + a + " -> " + b);
                tool.Report("模拟结果有变，请检查两格", true);
            }
            finally
            {
                Busy = false;
                if (resume && clock && clock.IsPaused && !Game.IsQuitting()) clock.Unpause(false);
            }
        }
    }
}
