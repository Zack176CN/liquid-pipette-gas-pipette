using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace PrecisionPipette
{
    [HarmonyPatch(typeof(PlayerController), "OnPrefabInit")]
    internal static class RegisterTools
    {
        internal static void Postfix(PlayerController __instance)
        {
            var tools = new List<InterfaceTool>(__instance.tools);
            foreach (Phase mode in new[] { Phase.Gas, Phase.Liquid })
            {
                var obj = new GameObject(PipetteTool.NameOf(mode));
                obj.transform.SetParent(__instance.transform, false);
                var tool = obj.AddComponent<PipetteTool>();
                tool.Mode = mode;
                obj.SetActive(false);
                tools.Add(tool);
            }
            __instance.tools = tools.ToArray();
        }
    }

    [HarmonyPatch(typeof(ToolMenu), "CreateBasicTools")]
    internal static class Toolbar
    {
        internal static void Postfix(ToolMenu __instance)
        {
            foreach (Phase mode in new[] { Phase.Gas, Phase.Liquid })
            {
                string name = PipetteTool.NameOf(mode);
                if (!Assets.Sprites.ContainsKey(name)) Assets.Sprites[name] = Icon.Load(mode);
                string title = mode == Phase.Gas ? "移气管" : "移液管";
                string info = mode == Phase.Gas ? "气体  1 μg 至 5 kg" : "液体  1 g 至 10 kg";
                var action = (mode == Phase.Gas ? Entry.Gas : Entry.Liquid).GetKAction();
                __instance.basicTools.Add(ToolMenu.CreateToolCollection(title, name, action,
                    name, info + "\n按住左键拖放，可在普通建筑所在格取放。", false));
            }
        }
    }

    public sealed class PipetteTool : InterfaceTool
    {
        public Phase Mode { get; internal set; }
        public DosePanel Panel { get; private set; }
        private int start = -1, hoverCell = -1, id;
        private ColonyState colony;

        internal static string NameOf(Phase mode) => "PrecisionPipette_" + mode;

        protected override void OnActivateTool()
        {
            base.OnActivateTool();
            start = -1;
            colony = ColonyState.Current;
            Panel = DosePanel.Build(Mode, colony);
            Panel.OpenPanel();
        }

        protected override void OnDeactivateTool(InterfaceTool next)
        {
            start = hoverCell = -1;
            if (Panel != null) Panel.ClosePanel();
            base.OnDeactivateTool(next);
        }

        public override void OnFocus(bool focus)
        {
            base.OnFocus(focus);
            if (!focus && start != -1) Cancel();
        }

        public override void OnRightClickDown(Vector3 pos, KButtonEvent e)
        {
            Cancel();
            base.OnRightClickDown(pos, e);
        }

        private void Cancel()
        {
            start = -1;
            Report("已取消移动", false);
        }

        public override void OnLeftClickDown(Vector3 pos)
        {
            start = -1;
            if (colony.Busy) { Report("正在核对上次移动", false); return; }
            int cell = Grid.PosToCell(pos);
            if (ColonyState.StateAt(cell) != Mode || Grid.Mass[cell] <= 0)
            {
                Report(Mode == Phase.Gas ? "请从有气体的格子开始" : "请从有液体的格子开始", true);
                return;
            }
            start = cell;
            id = (int)Grid.Element[cell].id;
            Report(Grid.Element[cell].name + " · 拖至目标格松开", false);
        }

        public override void OnLeftClickUp(Vector3 pos)
        {
            if (start == -1) return;
            int a = start;
            start = -1;
            if (hasFocus) colony.Move(a, Grid.PosToCell(pos), id, Mode, colony.Amount(Mode), this);
            else Cancel();
        }

        public override void OnMouseMove(Vector3 pos)
        {
            base.OnMouseMove(pos);
            hoverCell = Grid.PosToCell(pos);
        }

        public override void GetOverlayColorData(out HashSet<ToolMenu.CellColorData> colors)
        {
            colors = null;
            if (!hasFocus || !Grid.IsValidCell(hoverCell) || !colony) return;
            bool valid = start < 0 ? ColonyState.StateAt(hoverCell) == Mode :
                colony.Validate(start, hoverCell, id, Mode, colony.Amount(Mode), out _) == null;
            colors = new HashSet<ToolMenu.CellColorData>();
            if (start >= 0) colors.Add(new ToolMenu.CellColorData(start, new Color(0.35f, 0.75f, 1, 0.45f)));
            if (start != hoverCell) colors.Add(new ToolMenu.CellColorData(hoverCell,
                valid ? new Color(0.25f, 1, 0.75f, 0.4f) : new Color(1, 0.3f, 0.3f, 0.35f)));
        }

        internal void Report(string message, bool error)
        {
            if (this && Panel != null) Panel.Status(message, error);
        }
    }

    internal static class Icon
    {
        // 两张透明图随 DLL 打包，避免依赖启动器的工作目录。
        public static Sprite Load(Phase mode)
        {
            string file = "PrecisionPipette." + mode + ".png";
            using (Stream input = typeof(Icon).Assembly.GetManifestResourceStream(file))
            using (var buffer = new MemoryStream())
            {
                if (input != null)
                {
                    input.CopyTo(buffer);
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (texture.LoadImage(buffer.ToArray()))
                    {
                        texture.name = file;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        texture.filterMode = FilterMode.Trilinear;
                        var rect = new Rect(0, 0, texture.width, texture.height);
                        return Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                    }
                    Object.Destroy(texture);
                }
            }
            Debug.LogWarning("[PrecisionPipette] Cannot load " + file);
            return Fallback(mode == Phase.Gas);
        }

        // 如果平台无法读取 PNG，仍保留可辨认的工具按钮。
        private static Sprite Fallback(bool gas)
        {
            var tex = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            var pixels = new Color32[96 * 96];
            var tint = gas ? new Color32(143, 217, 255, 255) : new Color32(54, 163, 245, 255);
            for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
            {
                float u = (x + y - 67) * .7071f, v = Mathf.Abs(x - y) * .7071f;
                bool tube = u > -10 && u < 34 && (v < 10 && (v > 5 || u < 4 || u > 28));
                bool bulb = (u > 32 && u < 40 && v < 17) ||
                    (u > 40 && u < 54 && v < 11) || ((u - 54) * (u - 54) + v * v < 120);
                bool tip = u > -17 && u <= -10 && v < 4;
                bool mark = gas ? Ring(x-12, y-22, 8) || Ring(x-29, y-9, 7) || Ring(x-9, y-7, 4) :
                    (x-17)*(x-17) + (y-12)*(y-12) <= 100 || (y > 12 && y < 30 && Mathf.Abs(x-17) < (30-y)*.6f);
                if (tube || tip) pixels[y*96+x] = Color.white;
                if (mark || (u > 4 && u <= 19 && v <= 5)) pixels[y*96+x] = tint;
                if (bulb) pixels[y*96+x] = gas ? tint : new Color32(217, 81, 70, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 96, 96), new Vector2(.5f, .5f));
        }

        private static bool Ring(int x, int y, int r) => x*x+y*y < r*r && x*x+y*y >= (r-4)*(r-4);
    }
}


