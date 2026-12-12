using TMPro;
using UnityEngine;

namespace TagGame.UI
{
    public enum UITextStyle
    {
        Title,
        Heading,
        Subheading,
        Body,
        Caption,
        HudNumber
    }

    public enum UIButtonVariant
    {
        Primary,
        Secondary,
        Success,
        Danger,
        Runner,
        Chaser,
        Freeze,
        Ghost
    }

    /// <summary>
    /// Single data-driven Design System theme for Tag Arena.
    /// Edit the asset at Assets/Resources/UITheme.asset to re-skin colors, fonts, spacing, and timings without code changes.
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "Tag Arena/UI Theme")]
    public class UITheme : ScriptableObject
    {
        private static UITheme cachedInstance;
        private static TMP_FontAsset runtimeFallbackFont;

        public static UITheme Current
        {
            get
            {
                if (cachedInstance == null)
                {
                    cachedInstance = Resources.Load<UITheme>("UITheme");
                    if (cachedInstance == null)
                    {
                        cachedInstance = CreateInstance<UITheme>();
                        cachedInstance.name = "UITheme (Runtime Default)";
                    }
                }
                return cachedInstance;
            }
        }

        [Header("Palette — Brand & Roles (WCAG AA Checked)")]
        public Color primary = new Color(0.133f, 0.898f, 1.000f, 1f);          // #22E5FF Cyber Cyan
        public Color primaryDark = new Color(0.055f, 0.431f, 0.529f, 1f);      // #0E6E87 Deep Teal
        public Color runner = new Color(0.165f, 0.722f, 1.000f, 1f);           // #2AB8FF Runner Blue
        public Color chaser = new Color(1.000f, 0.302f, 0.239f, 1f);           // #FF4D3D Chaser Red-Orange
        public Color freezeAccent = new Color(0.545f, 0.420f, 1.000f, 1f);     // #8B6BFF Tag Freeze Violet
        public Color success = new Color(0.133f, 0.820f, 0.478f, 1f);          // #22D17A Emerald
        public Color warning = new Color(1.000f, 0.722f, 0.188f, 1f);          // #FFB830 Amber
        public Color danger = new Color(0.941f, 0.243f, 0.306f, 1f);           // #F03E4E Crimson

        [Header("Palette — Surfaces & Text")]
        public Color surface = new Color(0.043f, 0.067f, 0.118f, 0.88f);       // #0B111E Translucent Navy
        public Color surfaceRaised = new Color(0.078f, 0.118f, 0.200f, 0.94f); // #141E33 Raised Slate Navy
        public Color backdrop = new Color(0.020f, 0.035f, 0.071f, 0.58f);      // #050912 Darkened 3D Backdrop
        public Color borderGlow = new Color(0.149f, 0.863f, 1.000f, 0.48f);    // #26DCFF Subtle Inner Glow
        public Color shadowColor = new Color(0.000f, 0.008f, 0.024f, 0.65f);   // Soft Drop Shadow
        public Color textPrimary = new Color(0.949f, 0.969f, 1.000f, 1f);      // #F2F7FF (~16:1 contrast on surface)
        public Color textMuted = new Color(0.620f, 0.702f, 0.800f, 1f);        // #9EB3CC (~7.8:1 contrast on surface)
        public Color disabledTint = new Color(0.32f, 0.36f, 0.44f, 0.65f);

        [Header("Typography (TextMeshPro)")]
        [Tooltip("Assign an OFL sci-fi display TMP_FontAsset (e.g. Orbitron or Rajdhani). Leave empty for automatic fallback.")]
        public TMP_FontAsset displayFont;
        [Tooltip("Assign a clean readable body TMP_FontAsset (e.g. Exo 2 or Inter). Leave empty for automatic fallback.")]
        public TMP_FontAsset bodyFont;

        [Header("Type Scale")]
        public float titleSize = 56f;
        public float headingSize = 34f;
        public float subheadingSize = 22f;
        public float bodySize = 18f;
        public float captionSize = 14f;
        public float hudNumberSize = 38f;
        public float titleCharacterSpacing = 6f;
        public float headingCharacterSpacing = 3f;

        [Header("Layout & Spacing")]
        public float panelPadding = 24f;
        public float elementSpacing = 14f;
        public float buttonHeightLarge = 62f;
        public float buttonHeightMedium = 50f;
        public float buttonHeightSmall = 38f;

        [Header("Animation Timings")]
        [Range(0.05f, 0.30f)] public float buttonTransitionSeconds = 0.12f;
        [Range(0.10f, 0.50f)] public float screenTransitionSeconds = 0.24f;
        [Range(1.00f, 1.10f)] public float hoverScale = 1.035f;
        [Range(0.90f, 1.00f)] public float pressScale = 0.96f;
        public float toastDurationSeconds = 2.2f;

        [Header("Accessibility")]
        public bool reduceMotion;

        public TMP_FontAsset GetDisplayFont()
        {
            if (displayFont != null) return displayFont;
            return GetOrCreateFallbackFont();
        }

        public TMP_FontAsset GetBodyFont()
        {
            if (bodyFont != null) return bodyFont;
            return GetOrCreateFallbackFont();
        }

        public float GetFontSize(UITextStyle style)
        {
            switch (style)
            {
                case UITextStyle.Title: return titleSize;
                case UITextStyle.Heading: return headingSize;
                case UITextStyle.Subheading: return subheadingSize;
                case UITextStyle.Body: return bodySize;
                case UITextStyle.Caption: return captionSize;
                case UITextStyle.HudNumber: return hudNumberSize;
                default: return bodySize;
            }
        }

        public void ApplyTextStyle(TMP_Text tmp, UITextStyle style, Color? colorOverride = null)
        {
            if (tmp == null) return;
            bool isDisplay = style == UITextStyle.Title || style == UITextStyle.Heading || style == UITextStyle.HudNumber;
            tmp.font = isDisplay ? GetDisplayFont() : GetBodyFont();
            tmp.fontSize = GetFontSize(style);
            tmp.color = colorOverride ?? (style == UITextStyle.Caption ? textMuted : textPrimary);
            tmp.fontStyle = isDisplay || style == UITextStyle.Subheading ? FontStyles.Bold : FontStyles.Normal;
            tmp.characterSpacing = style == UITextStyle.Title ? titleCharacterSpacing : (style == UITextStyle.Heading ? headingCharacterSpacing : 0.5f);
        }

        public Color GetButtonFill(UIButtonVariant variant)
        {
            switch (variant)
            {
                case UIButtonVariant.Primary: return new Color(0.07f, 0.44f, 0.52f, 0.96f);
                case UIButtonVariant.Success: return new Color(0.08f, 0.54f, 0.34f, 0.96f);
                case UIButtonVariant.Danger: return new Color(0.62f, 0.16f, 0.22f, 0.96f);
                case UIButtonVariant.Runner: return new Color(0.08f, 0.40f, 0.66f, 0.96f);
                case UIButtonVariant.Chaser: return new Color(0.68f, 0.20f, 0.18f, 0.96f);
                case UIButtonVariant.Freeze: return new Color(0.28f, 0.20f, 0.60f, 0.96f);
                case UIButtonVariant.Ghost: return new Color(0.10f, 0.14f, 0.22f, 0.72f);
                default: return surfaceRaised;
            }
        }

        public Color GetButtonAccent(UIButtonVariant variant)
        {
            switch (variant)
            {
                case UIButtonVariant.Primary: return primary;
                case UIButtonVariant.Success: return success;
                case UIButtonVariant.Danger: return danger;
                case UIButtonVariant.Runner: return runner;
                case UIButtonVariant.Chaser: return chaser;
                case UIButtonVariant.Freeze: return freezeAccent;
                case UIButtonVariant.Ghost: return textMuted;
                default: return borderGlow;
            }
        }

        private static TMP_FontAsset GetOrCreateFallbackFont()
        {
            if (runtimeFallbackFont != null) return runtimeFallbackFont;

            if (TMP_Settings.defaultFontAsset != null)
            {
                runtimeFallbackFont = TMP_Settings.defaultFontAsset;
                return runtimeFallbackFont;
            }

            Font builtIn = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtIn == null) builtIn = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (builtIn != null)
            {
                runtimeFallbackFont = TMP_FontAsset.CreateFontAsset(builtIn);
                if (runtimeFallbackFont != null) runtimeFallbackFont.name = "TagArena_FallbackTMP";
            }
            return runtimeFallbackFont;
        }
    }
}
