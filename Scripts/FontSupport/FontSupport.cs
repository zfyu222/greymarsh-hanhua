using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GreymarshChinese
{
    public static class FontSupport
    {
        private static TMP_FontAsset fallback;

        public static void Install()
        {
            try
            {
                if (fallback == null)
                {
                    string fontPath = Path.Combine(Application.dataPath, "GreymarshChinese.ttf");
                    fallback = TMP_FontAsset.CreateFontAsset(fontPath, 0, 48, 6, GlyphRenderMode.SDFAA, 2048, 2048);
                    if (fallback == null)
                        throw new InvalidOperationException("Could not load the Chinese font.");
                    fallback.name = "Greymarsh Chinese";
                    fallback.hideFlags = HideFlags.HideAndDontSave;
                    List<TMP_FontAsset> global = TMP_Settings.fallbackFontAssets;
                    if (global != null)
                        global.Insert(0, fallback);
                }
                var fonts = new HashSet<TMP_FontAsset>();
                var labels = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
                var story = Array.Find(labels, label => label.name == "CurrentSituationItemText");
                foreach (TextMeshProUGUI label in labels)
                {
                    var original = label.font;
                    if (original != null && fonts.Add(original))
                    {
                        var list = original.fallbackFontAssetTable ?? new List<TMP_FontAsset>();
                        if (!list.Contains(fallback))
                            list.Insert(0, fallback);
                        original.fallbackFontAssetTable = list;
                    }
                    label.SetAllDirty();
                }
                ReadingLayout.Install(labels, story);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }

    }
}
