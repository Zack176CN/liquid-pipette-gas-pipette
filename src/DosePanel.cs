using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrecisionPipette
{
    public sealed class DosePanel : KScreen
    {
        private static readonly Color Ink = new Color32(30, 33, 47, 255);
        private static readonly Color Slate = new Color32(65, 71, 94, 255);
        private static readonly Color Pearl = new Color32(239, 241, 250, 255);
        private static readonly Color Muted = new Color32(192, 199, 222, 255);
        private static readonly Color Rose = new Color32(139, 62, 96, 255);
        private Color Accent => mode == Phase.Gas ? new Color32(143, 217, 255, 255) : new Color32(54, 163, 245, 255);
        private readonly Image[] choices = new Image[4];
        private ColonyState data;
        private Phase mode;
        private TMP_FontAsset font;
        private TextMeshProUGUI note;
        private Slider slider;
        private long beforeEdit;
        public TMP_InputField Field { get; private set; }
        private long Value => data.Amount(mode);
        private int Unit => data.Unit(mode);
        private long Minimum => Dose.Min(mode);
        private long Maximum => Dose.Max(mode);

        public static DosePanel Build(Phase mode, ColonyState data)
        {
            var canvas = ToolMenu.Instance.GetComponentInParent<Canvas>().rootCanvas;
            var root = Box(canvas.transform, "PrecisionPipettePanel", 0, 0, 352, 224);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 0);
            root.anchoredPosition = new Vector2(-18, 139);
            var panel = root.gameObject.AddComponent<DosePanel>();
            panel.font = ToolMenu.Instance.GetComponentInChildren<LocText>(true).font;
            panel.mode = mode;
            panel.data = data;
            panel.Draw();
            return panel;
        }

        public void OpenPanel()
        {
            Activate();
            transform.SetAsLastSibling();
            Sync();
            Status(PipetteText.Hint, false);
        }

        public void ClosePanel()
        {
            if (Field.isFocused) Field.DeactivateInputField();
            SetIsEditing(false);
            Deactivate();
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private TextMeshProUGUI TextAt(Transform parent, string text, float x, float y, float w, float h,
            float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = false;
            label.raycastTarget = false;
            label.color = color;
            label.text = text;
            return label;
        }

        private Image ButtonAt(string label, float x, float y, float w, float h, System.Action clicked)
        {
            RectTransform rect = Box(transform, label, x, y, w, h);
            var face = Fill(rect, Slate);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f);
            colors.pressedColor = new Color(.72f, .72f, .72f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => clicked());
            TextAt(rect, label, 0, 0, w, h, 15, Pearl);
            return face;
        }

        private void Draw()
        {
            var panel = (RectTransform)transform;
            Fill(panel, new Color32(13, 16, 27, 255));
            Fill(Box(panel, "Body", 2, 2, 348, 220), Ink);
            Fill(Box(panel, "Header", 2, 2, 348, 35), Rose);
            var icon = Fill(Box(panel, "ToolIcon", 10, 5, 29, 29), Color.white);
            icon.sprite = Assets.GetSprite(PipetteTool.NameOf(mode));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TextAt(panel, PipetteText.Title(mode), 47, 2, 144, 35, 18, Pearl, TextAlignmentOptions.Left);
            TextAt(panel, Dose.Format(Minimum) + "  –  " + Dose.Format(Maximum), 195, 2, 140, 35, 14, Pearl, TextAlignmentOptions.Right);
            TextAt(panel, PipetteText.Amount, 15, 49, 60, 36, 15, Pearl, TextAlignmentOptions.Left);
            ButtonAt("−", 79, 49, 36, 36, () => Step(-1));
            ButtonAt("+", 298, 49, 38, 36, () => Step(1));

            var input = Box(panel, "Amount", 119, 49, 175, 36);
            var background = Fill(input, Pearl);
            var viewport = Box(input, "View", 6, 0, 163, 36);
            viewport.gameObject.AddComponent<RectMask2D>();
            var number = TextAt(viewport, "", 0, 0, 163, 36, 18, Ink);
            Field = input.gameObject.AddComponent<TMP_InputField>();
            Field.textViewport = viewport;
            Field.textComponent = number;
            Field.targetGraphic = background;
            Field.characterLimit = 16;
            Field.onFocusSelectAll = true;
            Field.onSelect.AddListener(_ => { beforeEdit = Value; SetIsEditing(true); });
            Field.onDeselect.AddListener(_ => SetIsEditing(false));
            Field.onValueChanged.AddListener(Edit);
            Field.onEndEdit.AddListener(_ => { beforeEdit = 0; SetIsEditing(false); Sync(); });
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                choices[i] = ButtonAt(Dose.Symbols[i], 15 + i * 81, 94, 78, 29, () => SetAmount(Value, index));
            }

            var track = Box(panel, "Scale", 15, 127, 321, 25);
            Fill(track, Color.clear);
            Fill(Box(track, "Track", 7, 10, 307, 5), Slate);
            var fillArea = Box(track, "FillArea", 7, 10, 307, 5);
            var fill = Box(fillArea, "Fill", 0, 0, 0, 0);
            Fill(fill, Accent);
            var slideArea = Box(track, "SlideArea", 7, 0, 307, 25);
            var knob = Box(slideArea, "Handle", 0, 0, 14, -4);
            knob.pivot = new Vector2(.5f, .5f);
            var thumb = Fill(knob, Pearl);
            slider = track.gameObject.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.targetGraphic = thumb;
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.onValueChanged.AddListener(f =>
            {
                double n = Minimum * Math.Pow((double)Maximum / Minimum, f);
                double step = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(n)) - 2));
                long ug = Math.Max(Minimum, Math.Min(Maximum, (long)(Math.Round(n / step) * step)));
                SetAmount(ug, BestUnit(ug));
            });
            long[] presets = mode == Phase.Gas ? new[] { 1L, 1000, 1000000, 100000000, 5000000000 } :
                new[] { 1000000L, 30000000, 100000000, 1000000000, 10000000000 };
            for (int i = 0; i < presets.Length; i++)
            {
                long ug = presets[i];
                ButtonAt(Dose.Format(ug), 15 + 65*i, 156, 61, 27, () => SetAmount(ug, BestUnit(ug)));
            }
            note = TextAt(panel, "", 8, 187, 336, 31, 14, Muted);
            note.fontSizeMin = 11;
            note.fontSizeMax = 14;
            note.enableAutoSizing = true;
            note.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static int BestUnit(long ug) => ug >= 1000000000 ? 3 : ug >= 1000000 ? 2 : ug >= 1000 ? 1 : 0;

        private void Edit(string text)
        {
            if (Dose.TryRead(text, Unit, mode, out long ug))
            {
                data.Set(mode, ug, Unit);
                SyncScale();
                Status(PipetteText.Current + Dose.Format(Value), false);
            }
            else
            {
                // 输入超限时，不要把输入到一半的数字误当作最终抽取量。
                if (beforeEdit != 0) data.Set(mode, beforeEdit, Unit);
                SyncScale();
                Status(PipetteText.Invalid + Dose.Format(Value), true);
            }
        }

        private void Step(int direction)
        {
            long ug = Value + direction * Dose.Scale[Unit];
            SetAmount(Math.Max(Minimum, Math.Min(Maximum, ug)), Unit);
        }

        private void SetAmount(long ug, int unit)
        {
            data.Set(mode, ug, unit);
            Sync();
            Status(PipetteText.Current + Dose.Format(Value), false);
        }

        private void SyncScale()
        {
            slider.SetValueWithoutNotify((float)(Math.Log((double)Value / Minimum) / Math.Log((double)Maximum / Minimum)));
        }

        private void Sync()
        {
            Field.SetTextWithoutNotify(Dose.Number(Value, Unit));
            for (int i = 0; i < choices.Length; i++)
                choices[i].color = i == Unit ? Rose : Slate;
            SyncScale();
        }

        public void Status(string text, bool error)
        {
            note.color = error ? new Color32(255, 166, 139, 255) : Muted;
            // 元素名称带百科链接，纯文本提示只保留可见文字。
            note.text = text.IndexOf('<') < 0 ? text :
                System.Text.RegularExpressions.Regex.Replace(text, "<[^<>]*>", string.Empty);
        }
    }
}

