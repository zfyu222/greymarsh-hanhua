using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GreymarshChinese
{
    internal static class ReadingLayout
    {
        internal static void Install(TextMeshProUGUI[] labels, TextMeshProUGUI story)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var label in labels.Where(label => label.gameObject.scene.IsValid()))
            {
                var rect = label.rectTransform;
                var parent = rect.parent;
                if (parent == null) continue;
                if (parent.Find("IndicatingCurrentLocation") != null && label.text.Any(IsHan))
                {
                    FitMapLabel(label);
                }
                else if (parent.name.StartsWith("OptionButton", StringComparison.Ordinal)
                    && label.name == "Text (TMP)")
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(8, 5);
                    rect.offsetMax = new Vector2(-8, -5);
                    label.margin = Vector4.zero;
                    label.verticalAlignment = VerticalAlignmentOptions.Middle;
                    label.lineSpacing = 24;
                    Fit(label, 14, TextWrappingModes.Normal);
                }
                else if (label.name == parent.name + "Text"
                    && (parent.name == "HP" || parent.name == "Strength"
                        || parent.name == "Fighting" || parent.name == "Armor"))
                {
                    SeparateHudColumns(label, parent.Find(parent.name + "Stat")?.GetComponent<TextMeshProUGUI>());
                }
                else if (parent.name == "VolumeSliders" && label.name.EndsWith("VolumeText", StringComparison.Ordinal))
                {
                    var slider = parent.Find(label.name.Substring(0, label.name.Length - 4) + "Slider") as RectTransform;
                    if (slider != null)
                    {
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, slider.anchoredPosition.y);
                        label.margin = Vector4.zero;
                        label.verticalAlignment = VerticalAlignmentOptions.Middle;
                        Fit(label, 14, TextWrappingModes.NoWrap);
                    }
                }
                else if (label.name == "PixelResolutionText")
                {
                    var first = parent.Find("800_450_Button") as RectTransform;
                    if (first == null) continue;
                    rect.sizeDelta = new Vector2(160, 28);
                    rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, first.anchoredPosition.y + 33);
                    label.margin = Vector4.zero;
                    label.verticalAlignment = VerticalAlignmentOptions.Middle;
                    Fit(label, 14, TextWrappingModes.NoWrap);
                }
                else if (label.name == "StatsDetailed" || label.name == "StatsDetailedNumbers")
                {
                    AlignStatsRows(label);
                }
                else if (label.name == "Stats")
                {
                    AlignCombatStats(label, parent.Find("StatsNumbers")?.GetComponent<TextMeshProUGUI>());
                }
                else if (parent.name == "Texts" && label.name.EndsWith("Description", StringComparison.Ordinal))
                {
                    label.lineSpacing = 34;
                    Fit(label, 15, TextWrappingModes.Normal);
                }
                else if (label.name == "ItemText" && parent.name.StartsWith("Carried", StringComparison.Ordinal))
                {
                    Fit(label, label.fontSize * 0.65f, TextWrappingModes.NoWrap);
                }
                else if (label.text.Length <= 18 && label.text.Any(IsHan)
                    && label.text.IndexOfAny(new[] { '\r', '\n', '<' }) < 0
                    && label.margin.y == 0 && label.margin.w == 0)
                {
                    Fit(label, label.fontSize * 0.64f, TextWrappingModes.NoWrap);
                }
            }
            if (story != null)
            {
                var book = story.transform.parent.parent;
                var firstOption = book.Find("Options/Buttons/OptionButton1") as RectTransform;
                if (firstOption == null) return;
                var rect = story.rectTransform;
                float bottom = rect.InverseTransformPoint(
                    firstOption.TransformPoint(new Vector3(0, firstOption.rect.yMax, 0))).y + 14;
                var margin = story.margin;
                margin.y += 24;
                if (bottom >= rect.rect.yMax - margin.y) return;
                margin.w = bottom - rect.rect.yMin;
                story.margin = margin;
                story.verticalAlignment = VerticalAlignmentOptions.Top;
                story.lineSpacing = 42;
                story.paragraphSpacing = 0;
                Fit(story, 14, TextWrappingModes.Normal);
            }
        }

        private static bool IsHan(char value) => value >= '\u3400' && value <= '\u9fff';

        private static void Fit(TextMeshProUGUI label, float minimum, TextWrappingModes wrapping)
        {
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.Min(label.fontSize, minimum);
            label.textWrappingMode = wrapping;
            label.lineSpacingAdjustment = 0;
            label.enableAutoSizing = true;
        }

        private static void FitMapLabel(TextMeshProUGUI label)
        {
            var rect = label.rectTransform;
            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4, 3);
            rect.offsetMax = new Vector2(-4, -3);
            label.margin = Vector4.zero;
            label.alignment = TextAlignmentOptions.Midline;
            label.lineSpacing = 16;
            label.paragraphSpacing = 0;

            // English line breaks can leave a lone Chinese character between rows.
            var name = label.text.Replace("\r", "").Replace("\n", "");
            if (name.Length >= 5 && rect.rect.width < name.Length * 10 && rect.rect.height >= 30
                && !name.EndsWith("街", StringComparison.Ordinal))
            {
                // Keep the suffix (酒馆, 宅邸, 南段, etc.) together on the second row.
                name = name.Insert(name.Length - 2, "\n");
            }
            label.text = name;
            Fit(label, 7, TextWrappingModes.NoWrap);
        }

        private static void SeparateHudColumns(TextMeshProUGUI label, TextMeshProUGUI value)
        {
            if (value == null) return;
            var rect = label.rectTransform;
            var valueRect = value.rectTransform;
            float left = rect.anchoredPosition.x + rect.rect.xMin + label.margin.x;
            float right = valueRect.anchoredPosition.x + valueRect.rect.xMax - value.margin.z;
            const float gap = 8;
            float valueWidth = label.name == "HPText" ? 78 : 48;
            float labelRight = right - valueWidth - gap;
            if (labelRight <= left) return;

            label.text = label.text.TrimEnd('\r', '\n');
            SetHudCell(label, left, labelRight, rect.anchoredPosition.y, TextAlignmentOptions.MidlineLeft);
            SetHudCell(value, right - valueWidth, right, rect.anchoredPosition.y, TextAlignmentOptions.MidlineRight);
        }

        private static void SetHudCell(TextMeshProUGUI label, float left, float right, float y,
            TextAlignmentOptions alignment)
        {
            var rect = label.rectTransform;
            rect.sizeDelta = new Vector2(right - left, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2((left + right) / 2, y);
            label.margin = Vector4.zero;
            label.alignment = alignment;
            Fit(label, 12, TextWrappingModes.NoWrap);
        }

        private static void AlignStatsRows(TextMeshProUGUI label)
        {
            var rect = label.rectTransform;
            var lines = rect.parent.GetComponentsInChildren<Image>(true)
                .Where(image => image.name.StartsWith("spracklig", StringComparison.Ordinal))
                .Select(image => rect.InverseTransformPoint(image.rectTransform.TransformPoint(
                    image.rectTransform.rect.center)).y)
                .OrderByDescending(y => y).ToArray();
            var dividers = lines.Where((y, i) => i == 0 || lines[i - 1] - y > 2).ToArray();
            if (dividers.Length != 6) return;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            var centers = new float[dividers.Length + 1];
            centers[0] = dividers[0] + (dividers[0] - dividers[1]) / 2;
            for (int i = 1; i < dividers.Length; i++)
                centers[i] = (dividers[i - 1] + dividers[i]) / 2;
            centers[dividers.Length] = dividers[dividers.Length - 1]
                - (dividers[dividers.Length - 2] - dividers[dividers.Length - 1]) / 2;
            label.OnPreRenderText += info => CenterRows(info, centers);
            label.SetVerticesDirty();
        }

        private static void CenterRows(TMP_TextInfo info, float[] centers)
        {
            if (info.lineCount != centers.Length) return;
            for (int row = 0; row < info.lineCount; row++)
            {
                var line = info.lineInfo[row];
                float center = InkCenter(info, line);
                if (float.IsNaN(center)) continue;
                float offset = centers[row] - center;
                for (int i = line.firstCharacterIndex; i <= line.lastCharacterIndex; i++)
                {
                    var character = info.characterInfo[i];
                    if (!character.isVisible) continue;
                    var vertices = info.meshInfo[character.materialReferenceIndex].vertices;
                    for (int corner = 0; corner < 4; corner++)
                        vertices[character.vertexIndex + corner].y += offset;
                }
            }
        }

        private static float InkCenter(TMP_TextInfo info, TMP_LineInfo line)
        {
            float top = float.NegativeInfinity;
            float bottom = float.PositiveInfinity;
            for (int i = line.firstCharacterIndex; i <= line.lastCharacterIndex; i++)
            {
                var character = info.characterInfo[i];
                if (!character.isVisible) continue;
                top = Mathf.Max(top, character.topLeft.y);
                bottom = Mathf.Min(bottom, character.bottomLeft.y);
            }
            return (top + bottom) / 2;
        }

        private static void AlignCombatStats(TextMeshProUGUI labels, TextMeshProUGUI numbers)
        {
            if (numbers == null) return;
            labels.textWrappingMode = TextWrappingModes.NoWrap;
            float[] centers = Array.Empty<float>();
            labels.OnPreRenderText += info => CenterRows(info, centers);
            numbers.OnPreRenderText += info =>
            {
                var rows = info.lineInfo.Take(info.lineCount).Select(line => InkCenter(info, line))
                    .Where(center => !float.IsNaN(center)).ToArray();
                if (rows.Length != 4) return;
                centers = rows.Select(center => labels.rectTransform.InverseTransformPoint(
                    numbers.rectTransform.TransformPoint(new Vector3(0, center, 0))).y)
                    .ToArray();
                labels.ForceMeshUpdate();
            };
        }
    }
}
