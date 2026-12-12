using System.IO;
using TagGame.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TagGame.Editor
{
    public static class UIThemeSetup
    {
        private const string ResourcesDir = "Assets/Resources";
        private const string ThemeAssetPath = "Assets/Resources/UITheme.asset";

        [InitializeOnLoadMethod]
        private static void EnsureThemeAssetExists()
        {
            if (File.Exists(ThemeAssetPath)) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ThemeAssetPath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    CreateOrSelectThemeAsset(selectInInspector: false);
                }
            };
        }

        [MenuItem("Tools/Tag Arena/Select UI Theme Asset")]
        public static void SelectThemeMenu()
        {
            CreateOrSelectThemeAsset(selectInInspector: true);
        }

        [MenuItem("Tools/Tag Arena/Build TMP Fonts From Assets-Fonts")]
        public static void BuildTmpFontsFromFolder()
        {
            UITheme theme = CreateOrSelectThemeAsset(selectInInspector: false);
            if (!AssetDatabase.IsValidFolder("Assets/Fonts"))
            {
                AssetDatabase.CreateFolder("Assets", "Fonts");
                Debug.Log("[UIThemeSetup] Created Assets/Fonts/. Drop OFL .ttf/.otf fonts (e.g. Orbitron-Bold.ttf, Exo2-Regular.ttf) there and re-run this menu item.");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Font", new[] { "Assets/Fonts" });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[UIThemeSetup] No .ttf/.otf fonts found in Assets/Fonts/. Drop Orbitron / Rajdhani / Exo 2 (OFL) into Assets/Fonts/ and re-run.");
                return;
            }

            TMP_FontAsset display = null;
            TMP_FontAsset body = null;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Font src = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (src == null) continue;

                string outPath = Path.ChangeExtension(path, null) + "_SDF.asset";
                TMP_FontAsset tmpAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
                if (tmpAsset == null)
                {
                    tmpAsset = TMP_FontAsset.CreateFontAsset(src);
                    AssetDatabase.CreateAsset(tmpAsset, outPath);
                }

                string lower = src.name.ToLowerInvariant();
                if (display == null && (lower.Contains("orbitron") || lower.Contains("rajdhani") || lower.Contains("bold")))
                    display = tmpAsset;
                else if (body == null)
                    body = tmpAsset;
            }

            if (display == null) display = body;
            if (body == null) body = display;

            theme.displayFont = display;
            theme.bodyFont = body;
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Selection.activeObject = theme;
            Debug.Log($"[UIThemeSetup] Assigned TMP fonts to UITheme: display='{display?.name}', body='{body?.name}'.");
        }

        private static UITheme CreateOrSelectThemeAsset(bool selectInInspector)
        {
            if (!AssetDatabase.IsValidFolder(ResourcesDir))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UITheme>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[UIThemeSetup] Created editable UITheme asset at " + ThemeAssetPath);
            }

            if (selectInInspector)
            {
                Selection.activeObject = theme;
                EditorGUIUtility.PingObject(theme);
            }
            return theme;
        }
    }
}
