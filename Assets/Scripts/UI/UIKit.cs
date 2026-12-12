using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TagGame.UI
{
    /// <summary>
    /// High-level UI factory for Tag Arena's Design System.
    /// Builds consistent chamfered panels, TMP text, buttons, cards, toggles, sliders, steppers, toasts, modals, and tooltips from UITheme.
    /// </summary>
    public static class UIKit
    {
        public static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static GameObject CreateBackdrop(string name, Transform parent, Color? colorOverride = null)
        {
            UITheme theme = UITheme.Current;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = colorOverride ?? theme.backdrop;
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        public static GameObject CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 size, Color? surfaceColor = null, Color? borderColor = null, bool withShadow = true, bool withTopAccent = true)
        {
            UITheme theme = UITheme.Current;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            if (withShadow)
            {
                GameObject sh = new GameObject("Shadow");
                sh.transform.SetParent(root.transform, false);
                Image shImg = sh.AddComponent<Image>();
                shImg.sprite = UISpriteFactory.SoftShadow;
                shImg.type = Image.Type.Sliced;
                shImg.color = theme.shadowColor;
                shImg.raycastTarget = false;
                RectTransform shRt = sh.GetComponent<RectTransform>();
                shRt.anchorMin = Vector2.zero;
                shRt.anchorMax = Vector2.one;
                shRt.offsetMin = new Vector2(-18f, -22f);
                shRt.offsetMax = new Vector2(18f, 14f);
            }

            Image bg = root.AddComponent<Image>();
            bg.sprite = UISpriteFactory.ChamferedPanel;
            bg.type = Image.Type.Sliced;
            bg.color = surfaceColor ?? theme.surface;

            GameObject borderObj = new GameObject("GlowBorder");
            borderObj.transform.SetParent(root.transform, false);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = UISpriteFactory.ChamferedBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor ?? theme.borderGlow;
            borderImg.raycastTarget = false;
            StretchFull(borderObj.GetComponent<RectTransform>());

            if (withTopAccent)
            {
                GameObject accent = new GameObject("TopAccent");
                accent.transform.SetParent(root.transform, false);
                Image accentImg = accent.AddComponent<Image>();
                Color ac = borderColor ?? theme.primary;
                ac.a = 0.95f;
                accentImg.color = ac;
                accentImg.raycastTarget = false;
                RectTransform acRt = accent.GetComponent<RectTransform>();
                acRt.anchorMin = new Vector2(0.06f, 1f);
                acRt.anchorMax = new Vector2(0.94f, 1f);
                acRt.pivot = new Vector2(0.5f, 1f);
                acRt.sizeDelta = new Vector2(0f, 4f);
                acRt.anchoredPosition = new Vector2(0f, -1f);
            }

            return root;
        }

        public static TMP_Text CreateText(string name, Transform parent, string content, UITextStyle style, Vector2 anchor, Vector2 size, Color? colorOverride = null, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            UITheme.Current.ApplyTextStyle(tmp, style, colorOverride);
            tmp.text = content;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return tmp;
        }

        public static Image CreateIcon(string name, Transform parent, UIIconId iconId, Vector2 anchor, Vector2 size, Color? tint = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = UISpriteFactory.GetIcon(iconId);
            img.color = tint ?? UITheme.Current.textPrimary;
            img.preserveAspect = true;
            img.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return img;
        }

        public static UIButton CreateButton(string name, Transform parent, string label, UIButtonVariant variant, Vector2 anchor, Vector2 size, UIIconId iconId = UIIconId.None, float? fontSizeOverride = null, string tooltip = null)
        {
            UITheme theme = UITheme.Current;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.sprite = UISpriteFactory.ChamferedPanel;
            bg.type = Image.Type.Sliced;
            bg.color = theme.GetButtonFill(variant);

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None; // UIButton handles smooth cyber state transitions

            GameObject borderObj = new GameObject("GlowBorder");
            borderObj.transform.SetParent(go.transform, false);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = UISpriteFactory.ChamferedBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.raycastTarget = false;
            StretchFull(borderObj.GetComponent<RectTransform>());

            Image iconImg = null;
            bool hasIcon = iconId != UIIconId.None;
            if (hasIcon)
            {
                float iconDim = Mathf.Clamp(size.y * 0.48f, 18f, 30f);
                iconImg = CreateIcon("Icon", go.transform, iconId, new Vector2(0f, 0.5f), new Vector2(iconDim, iconDim), theme.textPrimary);
                RectTransform iconRt = iconImg.GetComponent<RectTransform>();
                iconRt.anchoredPosition = new Vector2(28f, 0f);
            }

            TMP_Text tmp = null;
            if (!string.IsNullOrEmpty(label))
            {
                tmp = CreateText("Label", go.transform, label, UITextStyle.Subheading, new Vector2(0.5f, 0.5f), size, theme.textPrimary);
                if (fontSizeOverride.HasValue) tmp.fontSize = fontSizeOverride.Value;
                if (hasIcon)
                {
                    RectTransform lrt = tmp.GetComponent<RectTransform>();
                    lrt.anchoredPosition = new Vector2(12f, 0f);
                }
            }

            UIButton uiBtn = go.AddComponent<UIButton>();
            uiBtn.Initialize(btn, bg, borderImg, tmp, iconImg, variant);

            if (!string.IsNullOrEmpty(tooltip))
            {
                UITooltipTrigger tt = go.AddComponent<UITooltipTrigger>();
                tt.tooltipText = tooltip;
            }

            return uiBtn;
        }

        public static UICard CreateCard(string name, Transform parent, string title, string subtitle, UIIconId iconId, Color accent, Vector2 anchor, Vector2 size)
        {
            UITheme theme = UITheme.Current;
            GameObject go = CreatePanel(name, parent, anchor, size, theme.surfaceRaised, accent, withShadow: true, withTopAccent: true);
            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            Image bg = go.GetComponent<Image>();
            Image border = go.transform.Find("GlowBorder")?.GetComponent<Image>();
            Image topBar = go.transform.Find("TopAccent")?.GetComponent<Image>();

            Image iconImg = null;
            if (iconId != UIIconId.None)
            {
                iconImg = CreateIcon("CardIcon", go.transform, iconId, new Vector2(0.5f, 0.74f), new Vector2(44f, 44f), accent);
            }

            float titleY = iconId != UIIconId.None ? 0.46f : 0.64f;
            float subY = iconId != UIIconId.None ? 0.22f : 0.30f;

            TMP_Text titleTmp = CreateText("CardTitle", go.transform, title, UITextStyle.Subheading,
                new Vector2(0.5f, titleY), new Vector2(size.x - 32f, 36f), theme.textPrimary);
            TMP_Text subTmp = CreateText("CardSubtitle", go.transform, subtitle, UITextStyle.Caption,
                new Vector2(0.5f, subY), new Vector2(size.x - 32f, 54f), theme.textMuted);

            UICard card = go.AddComponent<UICard>();
            card.Initialize(btn, bg, border, topBar, iconImg, titleTmp, subTmp, accent, theme.surfaceRaised);
            return card;
        }

        public static UIToggle CreateToggle(string name, Transform parent, bool initialValue, Vector2 anchor)
        {
            UITheme theme = UITheme.Current;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(118f, 34f);

            GameObject trackObj = new GameObject("Track");
            trackObj.transform.SetParent(go.transform, false);
            Image trackImg = trackObj.AddComponent<Image>();
            trackImg.sprite = UISpriteFactory.Pill;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = theme.surfaceRaised;
            RectTransform trackRt = trackObj.GetComponent<RectTransform>();
            trackRt.anchorMin = trackRt.anchorMax = new Vector2(0.32f, 0.5f);
            trackRt.sizeDelta = new Vector2(64f, 30f);

            Button btn = trackObj.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            GameObject knobObj = new GameObject("Knob");
            knobObj.transform.SetParent(trackObj.transform, false);
            Image knobImg = knobObj.AddComponent<Image>();
            knobImg.sprite = UISpriteFactory.Circle;
            knobImg.color = theme.textPrimary;
            knobImg.raycastTarget = false;
            RectTransform knobRt = knobObj.GetComponent<RectTransform>();
            knobRt.anchorMin = knobRt.anchorMax = new Vector2(0.24f, 0.5f);
            knobRt.sizeDelta = new Vector2(22f, 22f);

            TMP_Text stateLbl = CreateText("StateLbl", go.transform, initialValue ? "ON" : "OFF", UITextStyle.Caption,
                new Vector2(0.84f, 0.5f), new Vector2(44f, 28f), initialValue ? theme.primary : theme.textMuted);

            UIToggle toggle = go.AddComponent<UIToggle>();
            toggle.Initialize(btn, trackImg, knobRt, stateLbl, initialValue);
            return toggle;
        }

        public static UISlider CreateSlider(string name, Transform parent, float min, float max, float defaultVal, Vector2 anchor, Vector2 size, string format = "F2", string suffix = "")
        {
            UITheme theme = UITheme.Current;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            GameObject bgObj = new GameObject("TrackBg");
            bgObj.transform.SetParent(go.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = UISpriteFactory.Pill;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = theme.surfaceRaised;
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.30f);
            bgRt.anchorMax = new Vector2(1f, 0.70f);
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.30f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.70f);
            fillAreaRt.offsetMin = new Vector2(4f, 0f);
            fillAreaRt.offsetMax = new Vector2(-4f, 0f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = UISpriteFactory.Pill;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = theme.primary;
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.sizeDelta = new Vector2(8f, 0f);

            GameObject handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            StretchFull(handleAreaRt);
            handleAreaRt.offsetMin = new Vector2(10f, 0f);
            handleAreaRt.offsetMax = new Vector2(-10f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleArea.transform, false);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.sprite = UISpriteFactory.Circle;
            handleImg.color = theme.textPrimary;
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(22f, 22f);

            Slider slider = go.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defaultVal;

            UISlider uiSlider = go.AddComponent<UISlider>();
            uiSlider.Initialize(slider, null, format, suffix);
            return uiSlider;
        }

        public static UIStepper CreateStepper(string name, Transform parent, int initial, int min, int max, Vector2 anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(180f, 44f);

            UIButton minus = CreateButton("MinusBtn", go.transform, "−", UIButtonVariant.Secondary, new Vector2(0.16f, 0.5f), new Vector2(46f, 40f), fontSizeOverride: 24f);
            TMP_Text valText = CreateText("ValText", go.transform, initial.ToString(), UITextStyle.Subheading, new Vector2(0.50f, 0.5f), new Vector2(64f, 38f));
            UIButton plus = CreateButton("PlusBtn", go.transform, "+", UIButtonVariant.Secondary, new Vector2(0.84f, 0.5f), new Vector2(46f, 40f), fontSizeOverride: 24f);

            UIStepper stepper = go.AddComponent<UIStepper>();
            stepper.Initialize(minus, plus, valText, initial, min, max);
            return stepper;
        }

        public static UIToast CreateToast(Transform canvasRoot)
        {
            UITheme theme = UITheme.Current;
            GameObject panel = CreatePanel("UIToast", canvasRoot, new Vector2(0.5f, 0.08f), new Vector2(420f, 54f), theme.surfaceRaised, theme.primary, withShadow: true, withTopAccent: false);
            CanvasGroup cg = panel.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            Image border = panel.transform.Find("GlowBorder")?.GetComponent<Image>();
            Image icon = CreateIcon("ToastIcon", panel.transform, UIIconId.ReadyCheck, new Vector2(0.10f, 0.5f), new Vector2(24f, 24f), theme.primary);
            TMP_Text msg = CreateText("ToastMsg", panel.transform, "", UITextStyle.Body, new Vector2(0.56f, 0.5f), new Vector2(330f, 40f), theme.textPrimary);

            UIToast toast = panel.AddComponent<UIToast>();
            toast.Initialize(cg, msg, icon, border);
            return toast;
        }

        public static UITooltip CreateTooltip(Transform canvasRoot)
        {
            UITheme theme = UITheme.Current;
            GameObject panel = CreatePanel("UITooltip", canvasRoot, new Vector2(0f, 0f), new Vector2(310f, 54f), theme.surfaceRaised, theme.primary, withShadow: true, withTopAccent: false);
            CanvasGroup cg = panel.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0f, 1f);

            TMP_Text txt = CreateText("TooltipText", panel.transform, "", UITextStyle.Caption, new Vector2(0.5f, 0.5f), new Vector2(286f, 42f), theme.textPrimary);
            UITooltip tip = panel.AddComponent<UITooltip>();
            tip.Initialize(cg, rt, txt);
            return tip;
        }
    }
}
