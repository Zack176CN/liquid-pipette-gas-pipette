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
            Element element = Grid.Element[cell];
            if (Grid.IsSolidCell(cell) || element.IsSolid ||
                (element.id != SimHashes.Vacuum && !element.IsGas && !element.IsLiquid)) return true;
            var obj = Grid.Objects[cell, (int)ObjectLayer.Building];
            // 门打开时仍有地基标记。网格砖和透气砖则始终算方块。
            if (Grid.HasDoor[cell])
            {
                var door = obj == null ? null : obj.GetComponent<Door>();
                return door == null || !door.IsOpen();
            }
            if (Grid.Foundation[cell] || Grid.Objects[cell, (int)ObjectLayer.FoundationTile] != null) return true;
            if (obj == null) return false;
            // 建造完成后的几帧内，建筑层和模拟层的占格标记可能尚未同步。
            var building = obj.GetComponent<Building>();
            if (building != null && building.Def.IsFoundation) return true;
            var occupier = obj.GetComponent<SimCellOccupier>();
            return occupier != null && occupier.doReplaceElement;
        }

        public static bool Open(int cell) => Accessible(cell) && !Occupied(cell);

        public static Phase StateAt(int cell)
        {
            if (!Open(cell)) return Phase.Blocked;
            if (Grid.Element[cell].id == SimHashes.Vacuum) return Phase.Empty;
            if (Grid.IsGas(cell)) return Phase.Gas;
            return Grid.IsLiquid(cell) ? Phase.Liquid : Phase.Blocked;
        }

        private Sample Read(int cell, int incomingId)
        {
            var phase = StateAt(cell);
            int id = (int)Grid.Element[cell].id;
            return new Sample(phase, id, Grid.Mass[cell], Grid.Temperature[cell],
                Grid.DiseaseCount[cell], Grid.DiseaseIdx[cell], Extra(cell, phase == Phase.Empty ? incomingId : id));
        }

        public string Validate(int start, int end, int id, Phase phase, long ug, out Transfer plan) =>
            Prepare(start, end, id, phase, ug, out plan, out _, out _);

        private string Prepare(int start, int end, int id, Phase phase, long ug, out Transfer plan,
            out Sample source, out Sample target)
        {
            plan = default;
            source = target = default;
            if (start == end) return PipetteText.Cancelled;
            if (!Accessible(start) || !Accessible(end) || Grid.WorldIdx[start] != Grid.WorldIdx[end]) return PipetteText.Unavailable;
            if (Occupied(end) || Occupied(start)) return PipetteText.Blocked;
            source = Read(start, id);
            if (source.Id != id || source.Phase != phase) return PipetteText.SourceChanged;
            target = Read(end, id);
            if (target.Phase == Phase.Empty || target.Id == id)
                return Transfer.Plan(source, target, ug, out plan);
            if (target.Phase == Phase.Blocked || !target.Valid) return PipetteText.InvalidTarget;
            return Transfer.Plan(source, Vacated(end, id), ug, out plan);
        }

        private Sample Vacated(int cell, int id) =>
            new Sample(Phase.Empty, (int)SimHashes.Vacuum, 0, 0, remainder: Extra(cell, id));

        // 只在松手后的提交阶段搜索，鼠标悬停时不遍历地图。
        private readonly Queue<int> frontier = new Queue<int>();
        private readonly HashSet<int> visited = new HashSet<int>();

        private void Visit(int cell, int world)
        {
            if (Grid.IsValidCellInWorld(cell, world) && visited.Add(cell) && Open(cell))
                frontier.Enqueue(cell);
        }

        private int FindSpace(int start, int end, bool emptied, Sample displaced,
            out Sample previous, out Sample final)
        {
            int world = Grid.WorldIdx[end];
            frontier.Clear();
            visited.Clear();
            visited.Add(end);
            frontier.Enqueue(end);
            while (frontier.Count > 0)
            {
                int cell = frontier.Dequeue();
                if (cell != end && (cell != start || emptied))
                {
                    previous = cell == start ? Vacated(start, displaced.Id) : Read(cell, displaced.Id);
                    // 避免把被挤开的整格液体叠进已经满载的格子，导致液压损坏附近墙砖。
                    bool overfill = previous.Phase == Phase.Liquid && previous.Id == displaced.Id &&
                        previous.Total + displaced.Total > Grid.Element[cell].maxMass;
                    if (!overfill && Transfer.TryReceive(displaced, previous, out final)) return cell;
                }
                Visit(Grid.CellAbove(cell), world);
                Visit(Grid.CellLeft(cell), world);
                Visit(Grid.CellRight(cell), world);
                Visit(Grid.CellBelow(cell), world);
            }
            previous = final = default;
            return Grid.InvalidCell;
        }

        private static bool Writable(int cell, Sample value)
        {
            if (!Open(cell)) return false;
            if (value.Phase == Phase.Empty) return value.Kg == 0 && value.Germs == 0;
            var element = ElementLoader.FindElementByHash((SimHashes)value.Id);
            return element != null && !element.IsSolid && value.Valid &&
                ((value.Phase == Phase.Gas && element.IsGas) || (value.Phase == Phase.Liquid && element.IsLiquid));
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
            StartCoroutine(Commit(a, b, id, phase, ug, tool, Grid.Element[b].id));
        }

        private struct Change
        {
            public readonly int Cell;
            public readonly Sample Before, After;
            public Change(int cell, Sample before, Sample after)
            {
                Cell = cell;
                Before = before;
                After = after;
            }
        }

        private static Sprite emptyIcon;
        private static void ShowReplacement(int cell)
        {
            if (PopFXManager.Instance == null) return;
            // 原版浮字在图标为 null 时会显示白块，复用透明像素以免影响其他浮字。
            if (!emptyIcon)
            {
                var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                texture.SetPixel(0, 0, Color.clear);
                texture.Apply(false, true);
                emptyIcon = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.one * .5f,
                    100, 0, SpriteMeshType.FullRect);
            }
            PopFXManager.Instance.SpawnFX(emptyIcon, PipetteText.Replacement, null,
                Grid.CellToPosCCC(cell, Grid.SceneLayer.Move) + Vector3.up * .55f, 2f);
        }

        private IEnumerator Commit(int a, int b, int id, Phase phase, long ug, PipetteTool tool, SimHashes expected)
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
                string reason = Prepare(a, b, id, phase, ug, out Transfer plan, out Sample source, out Sample target);
                if (reason != null) { tool.Report(reason, true); yield break; }
                if (target.Id != (int)expected) { tool.Report(PipetteText.TargetChanged, true); yield break; }
                bool displace = target.Phase != Phase.Empty && target.Id != id;
                int receiver = Grid.InvalidCell;
                Sample old = default, relocated = default;
                if (displace)
                    receiver = FindSpace(a, b, plan.From.Phase == Phase.Empty, target, out old, out relocated);
                bool replace = displace && receiver == Grid.InvalidCell;
                // 全部取空时，原物质也可以进源格。每个格子只写一次。
                var changes = new Change[receiver != Grid.InvalidCell && receiver != a ? 3 : 2];
                changes[0] = new Change(a, source, receiver == a ? relocated : plan.From);
                changes[1] = new Change(b, target, plan.To);
                if (changes.Length == 3) changes[2] = new Change(receiver, old, relocated);
                // 整组预检，连回滚也不允许把固体列为待写入的元素。
                foreach (var change in changes)
                    if (!Writable(change.Cell, change.After) || !Matches(change.Cell, change.Before))
                    {
                        tool.Report(PipetteText.CellChanged, true);
                        yield break;
                    }
                foreach (var change in changes) Write(change.Cell, change.After);
                for (int i = 0; i < 8; i++)
                {
                    yield return null;
                    bool done = true;
                    foreach (var change in changes)
                        if (!Matches(change.Cell, change.After)) { done = false; break; }
                    if (done)
                    {
                        foreach (var change in changes)
                        {
                            if (change.Before.Phase != Phase.Empty)
                                Remember(change.Cell, change.Before.Id, 0);
                            if (change.After.Phase != Phase.Empty)
                                Remember(change.Cell, change.After.Id, change.After.Remainder);
                        }
                        long moved = plan.Moved == (double)(float)(ug / 1e9)
                            ? ug : Math.Min(ug, (long)Math.Round(plan.Moved * 1e9));
                        tool.Report(PipetteText.Moved + (moved < 1 ? PipetteText.LessThanOne : Dose.Format(moved)), false);
                        if (replace) ShowReplacement(b);
                        yield break;
                    }
                }
                // 仅在所有格子仍是这次操作的原值或提交值时撤回部分写入。
                if (clock && clock.IsPaused && Time.timeScale == 0 && !Game.IsQuitting())
                {
                    bool safe = true;
                    foreach (var change in changes)
                        if (!Writable(change.Cell, change.Before) || !(Matches(change.Cell, change.Before) || Matches(change.Cell, change.After)))
                            safe = false;
                    if (safe)
                        foreach (var change in changes)
                            if (!Matches(change.Cell, change.Before)) Write(change.Cell, change.Before);
                    for (int i = 0; i < 3; i++) yield return null;
                }
                Debug.LogWarning("[PrecisionPipette] Grid confirmation failed for " + a + " -> " + b);
                tool.Report(PipetteText.Unconfirmed, true);
            }
            finally
            {
                Busy = false;
                if (resume && clock && clock.IsPaused && !Game.IsQuitting()) clock.Unpause(false);
            }
        }
    }
}
