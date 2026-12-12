using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TagGame.UI
{
    /// <summary>
    /// Reusable themed cyber button with smooth hover scale+glow, press squash, selected, and disabled states.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        public Button Button { get; private set; }
        public Image Background { get; private set; }
        public Image GlowBorder { get; private set; }
        public TMP_Text Label { get; private set; }
        public Image Icon { get; private set; }

        private UIButtonVariant variant = UIButtonVariant.Secondary;
        private bool isHovered;
        private bool isPressed;
        private bool isSelected;
        private float currentScale = 1f;
        private float currentGlowAlpha = 0.35f;

        public void Initialize(Button btn, Image bg, Image border, TMP_Text label, Image icon, UIButtonVariant var)
        {
            Button = btn;
            Background = bg;
            GlowBorder = border;
            Label = label;
            Icon = icon;
            variant = var;
            ApplyInstantState();
        }

        public void SetVariant(UIButtonVariant newVariant)
        {
            variant = newVariant;
            ApplyInstantState();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            ApplyInstantState();
        }

        public void SetLabel(string text)
        {
            if (Label != null) Label.text = text;
        }

        public void SetInteractable(bool interactable)
        {
            if (Button != null) Button.interactable = interactable;
            if (!interactable)
            {
                isHovered = false;
                isPressed = false;
            }
            ApplyInstantState();
        }

        private void OnEnable()
        {
            isHovered = false;
            isPressed = false;
            currentScale = 1f;
            transform.localScale = Vector3.one;
            ApplyInstantState();
        }

        private void Update()
        {
            UITheme theme = UITheme.Current;
            bool interactable = Button == null || Button.interactable;

            float targetScale = 1f;
            if (interactable && !theme.reduceMotion)
            {
                if (isPressed) targetScale = theme.pressScale;
                else if (isHovered || isSelected) targetScale = theme.hoverScale;
            }

            float targetGlow = !interactable ? 0.14f : (isPressed ? 0.95f : (isHovered || isSelected ? 0.90f : 0.36f));
            float speed = 1f / Mathf.Max(0.03f, theme.buttonTransitionSeconds);
            float dt = Time.unscaledDeltaTime;

            currentScale = Mathf.MoveTowards(currentScale, targetScale, speed * 0.25f * dt);
            transform.localScale = new Vector3(currentScale, currentScale, 1f);

            currentGlowAlpha = Mathf.MoveTowards(currentGlowAlpha, targetGlow, speed * 1.5f * dt);
            if (GlowBorder != null)
            {
                Color accent = interactable ? theme.GetButtonAccent(variant) : theme.disabledTint;
                accent.a = currentGlowAlpha;
                GlowBorder.color = accent;
            }

            if (Background != null)
            {
                Color baseFill = interactable ? theme.GetButtonFill(variant) : theme.disabledTint;
                if (interactable && (isHovered || isSelected))
                {
                    baseFill = Color.Lerp(baseFill, theme.GetButtonAccent(variant), isSelected ? 0.26f : 0.14f);
                }
                Background.color = Color.Lerp(Background.color, baseFill, Mathf.Clamp01(dt * speed * 1.5f));
            }
        }

        private void ApplyInstantState()
        {
            UITheme theme = UITheme.Current;
            bool interactable = Button == null || Button.interactable;
            if (Background != null)
            {
                Color fill = interactable ? theme.GetButtonFill(variant) : theme.disabledTint;
                if (interactable && isSelected) fill = Color.Lerp(fill, theme.GetButtonAccent(variant), 0.26f);
                Background.color = fill;
            }
            if (GlowBorder != null)
            {
                Color accent = interactable ? theme.GetButtonAccent(variant) : theme.disabledTint;
                accent.a = interactable ? (isSelected ? 0.90f : 0.36f) : 0.14f;
                GlowBorder.color = accent;
            }
            if (Label != null)
            {
                Label.color = interactable ? theme.textPrimary : theme.textMuted;
            }
            if (Icon != null)
            {
                Icon.color = interactable ? theme.textPrimary : theme.textMuted;
            }
        }

        public void OnPointerEnter(PointerEventData eventData) { if (Button == null || Button.interactable) { isHovered = true; if (TagAudio.Instance != null) TagAudio.Instance.PlayUiHover(); } }
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) { if (Button == null || Button.interactable) isPressed = true; }
        public void OnPointerUp(PointerEventData eventData) { isPressed = false; }
        public void OnSelect(BaseEventData eventData) { if (Button == null || Button.interactable) isHovered = true; }
        public void OnDeselect(BaseEventData eventData) { isHovered = false; isPressed = false; }
    }

    /// <summary>
    /// Selectable themed card with hover raise, chamfered glow border, accent bar, icon, title, and subtitle.
    /// </summary>
    public class UICard : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        public Button Button { get; private set; }
        public Image Background { get; private set; }
        public Image GlowBorder { get; private set; }
        public Image AccentBar { get; private set; }
        public Image Icon { get; private set; }
        public TMP_Text TitleText { get; private set; }
        public TMP_Text SubtitleText { get; private set; }

        private Color accentColor;
        private Color idleFillColor;
        private bool isHovered;
        private bool isPressed;
        private bool isSelected;
        private float currentScale = 1f;

        public void Initialize(Button btn, Image bg, Image border, Image accentBar, Image icon, TMP_Text title, TMP_Text subtitle, Color accent, Color idleFill)
        {
            Button = btn;
            Background = bg;
            GlowBorder = border;
            AccentBar = accentBar;
            Icon = icon;
            TitleText = title;
            SubtitleText = subtitle;
            accentColor = accent;
            idleFillColor = idleFill;
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            if (Background != null)
            {
                Background.color = selected ? Color.Lerp(idleFillColor, accentColor, 0.24f) : idleFillColor;
            }
            if (GlowBorder != null)
            {
                Color c = accentColor;
                c.a = selected ? 0.95f : 0.35f;
                GlowBorder.color = c;
            }
        }

        private void OnEnable()
        {
            isHovered = false;
            isPressed = false;
            currentScale = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            UITheme theme = UITheme.Current;
            float targetScale = theme.reduceMotion ? 1f : (isPressed ? theme.pressScale : (isHovered ? theme.hoverScale : 1f));
            float speed = 1f / Mathf.Max(0.03f, theme.buttonTransitionSeconds);
            currentScale = Mathf.MoveTowards(currentScale, targetScale, speed * 0.25f * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(currentScale, currentScale, 1f);

            if (GlowBorder != null)
            {
                Color c = accentColor;
                c.a = isSelected ? 0.95f : (isHovered ? 0.85f : 0.35f);
                GlowBorder.color = Color.Lerp(GlowBorder.color, c, Time.unscaledDeltaTime * 12f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) { isHovered = true; }
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) { isPressed = true; }
        public void OnPointerUp(PointerEventData eventData) { isPressed = false; }
        public void OnSelect(BaseEventData eventData) { isHovered = true; }
        public void OnDeselect(BaseEventData eventData) { isHovered = false; isPressed = false; }
    }

    /// <summary>
    /// Animated cyber pill toggle switch.
    /// </summary>
    public class UIToggle : MonoBehaviour
    {
        public bool IsOn { get; private set; }
        public event Action<bool> OnValueChanged;

        private Image trackImage;
        private RectTransform knobRect;
        private TMP_Text stateText;
        private float knobT;

        public void Initialize(Button clickTarget, Image track, RectTransform knob, TMP_Text stateLbl, bool initialValue)
        {
            trackImage = track;
            knobRect = knob;
            stateText = stateLbl;
            IsOn = initialValue;
            knobT = initialValue ? 1f : 0f;
            if (clickTarget != null) clickTarget.onClick.AddListener(Toggle);
            ApplyVisual(1f);
        }

        public void SetValueWithoutNotify(bool value)
        {
            IsOn = value;
            knobT = value ? 1f : 0f;
            ApplyVisual(1f);
        }

        public void Toggle()
        {
            IsOn = !IsOn;
            OnValueChanged?.Invoke(IsOn);
        }

        private void Update()
        {
            float target = IsOn ? 1f : 0f;
            if (Mathf.Abs(knobT - target) > 0.001f)
            {
                knobT = Mathf.MoveTowards(knobT, target, Time.unscaledDeltaTime * 9f);
                ApplyVisual(Time.unscaledDeltaTime * 12f);
            }
        }

        private void ApplyVisual(float lerp)
        {
            UITheme theme = UITheme.Current;
            if (knobRect != null)
            {
                float x = Mathf.Lerp(0.24f, 0.76f, knobT);
                knobRect.anchorMin = knobRect.anchorMax = new Vector2(x, 0.5f);
            }
            if (trackImage != null)
            {
                Color targetColor = IsOn ? theme.primaryDark : theme.surfaceRaised;
                trackImage.color = Color.Lerp(trackImage.color, targetColor, Mathf.Clamp01(lerp));
            }
            if (stateText != null)
            {
                stateText.text = IsOn ? "ON" : "OFF";
                stateText.color = IsOn ? theme.primary : theme.textMuted;
            }
        }
    }

    /// <summary>
    /// Themed slider wrapper with live formatted TMP value display.
    /// </summary>
    public class UISlider : MonoBehaviour
    {
        public Slider Slider { get; private set; }
        public TMP_Text ValueText { get; private set; }
        private string valueFormat = "F2";
        private string valueSuffix = "";

        public void Initialize(Slider slider, TMP_Text valueText, string format = "F2", string suffix = "")
        {
            Slider = slider;
            ValueText = valueText;
            valueFormat = format;
            valueSuffix = suffix;
            if (Slider != null)
            {
                Slider.onValueChanged.AddListener(UpdateLabel);
                UpdateLabel(Slider.value);
            }
        }

        public void SetValueWithoutNotify(float val)
        {
            if (Slider != null) Slider.SetValueWithoutNotify(val);
            UpdateLabel(val);
        }

        private void UpdateLabel(float val)
        {
            if (ValueText != null) ValueText.text = val.ToString(valueFormat) + valueSuffix;
        }
    }

    /// <summary>
    /// Reusable +/- integer stepper component.
    /// </summary>
    public class UIStepper : MonoBehaviour
    {
        public int Value { get; private set; }
        public int MinValue { get; private set; }
        public int MaxValue { get; private set; }
        public event Action<int> OnValueChanged;

        private TMP_Text valueText;
        private UIButton minusBtn;
        private UIButton plusBtn;

        public void Initialize(UIButton minus, UIButton plus, TMP_Text valText, int initial, int min, int max)
        {
            minusBtn = minus;
            plusBtn = plus;
            valueText = valText;
            MinValue = min;
            MaxValue = max;
            Value = Mathf.Clamp(initial, min, max);

            if (minusBtn != null && minusBtn.Button != null) minusBtn.Button.onClick.AddListener(() => Step(-1));
            if (plusBtn != null && plusBtn.Button != null) plusBtn.Button.onClick.AddListener(() => Step(1));
            Refresh();
        }

        public void SetRange(int min, int max)
        {
            MinValue = min;
            MaxValue = Mathf.Max(min, max);
            Value = Mathf.Clamp(Value, MinValue, MaxValue);
            Refresh();
        }

        public void SetValueWithoutNotify(int value)
        {
            Value = Mathf.Clamp(value, MinValue, MaxValue);
            Refresh();
        }

        private void Step(int delta)
        {
            int next = Mathf.Clamp(Value + delta, MinValue, MaxValue);
            if (next == Value) return;
            Value = next;
            Refresh();
            OnValueChanged?.Invoke(Value);
        }

        private void Refresh()
        {
            if (valueText != null) valueText.text = Value.ToString();
            if (minusBtn != null) minusBtn.SetInteractable(Value > MinValue);
            if (plusBtn != null) plusBtn.SetInteractable(Value < MaxValue);
        }
    }

    /// <summary>
    /// Floating cyber toast pill with smooth fade/slide and auto-dismiss.
    /// </summary>
    public class UIToast : MonoBehaviour
    {
        private CanvasGroup canvasGroup;
        private TMP_Text messageText;
        private Image iconImage;
        private Image borderImage;
        private float timer;
        private bool showing;

        public void Initialize(CanvasGroup group, TMP_Text msg, Image icon, Image border)
        {
            canvasGroup = group;
            messageText = msg;
            iconImage = icon;
            borderImage = border;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        public void Show(string message, UIIconId icon = UIIconId.ReadyCheck, Color? accent = null, float duration = -1f)
        {
            UITheme theme = UITheme.Current;
            if (messageText != null) messageText.text = message;
            Color c = accent ?? theme.primary;
            if (borderImage != null) borderImage.color = c;
            if (iconImage != null)
            {
                Sprite sp = UISpriteFactory.GetIcon(icon);
                iconImage.gameObject.SetActive(sp != null);
                iconImage.sprite = sp;
                iconImage.color = c;
            }
            timer = duration > 0f ? duration : theme.toastDurationSeconds;
            showing = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (TagAudio.Instance != null) TagAudio.Instance.PlayUiToast();
        }

        private void Update()
        {
            if (!showing || canvasGroup == null) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0.25f)
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, Time.unscaledDeltaTime * 7f);
            }
            else if (timer > 0f)
            {
                canvasGroup.alpha = Mathf.Clamp01(timer / 0.25f);
            }
            else
            {
                canvasGroup.alpha = 0f;
                showing = false;
                gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Reusable themed modal dialog with darkened backdrop and pop-in animation.
    /// </summary>
    public class UIModal : MonoBehaviour
    {
        private CanvasGroup canvasGroup;
        private RectTransform cardRect;
        private TMP_Text titleText;
        private TMP_Text bodyText;
        private bool visible;

        public void Initialize(CanvasGroup group, RectTransform card, TMP_Text title, TMP_Text body)
        {
            canvasGroup = group;
            cardRect = card;
            titleText = title;
            bodyText = body;
            gameObject.SetActive(false);
        }

        public void Show(string title = null, string body = null)
        {
            if (title != null && titleText != null) titleText.text = title;
            if (body != null && bodyText != null) bodyText.text = body;
            visible = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (cardRect != null && !UITheme.Current.reduceMotion) cardRect.localScale = Vector3.one * 0.92f;
        }

        public void Hide()
        {
            visible = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!visible) return;
            float dt = Time.unscaledDeltaTime;
            if (canvasGroup != null) canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, dt * 7f);
            if (cardRect != null) cardRect.localScale = Vector3.Lerp(cardRect.localScale, Vector3.one, Mathf.Clamp01(dt * 16f));
        }
    }

    /// <summary>
    /// Global hover tooltip panel. Pair with UITooltipTrigger on any UI element.
    /// </summary>
    public class UITooltip : MonoBehaviour
    {
        public static UITooltip Active { get; private set; }

        private CanvasGroup canvasGroup;
        private RectTransform panelRect;
        private TMP_Text tipText;
        private bool visible;

        public void Initialize(CanvasGroup group, RectTransform rect, TMP_Text text)
        {
            Active = this;
            canvasGroup = group;
            panelRect = rect;
            tipText = text;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        public void Show(string text, Vector2 screenPos)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (tipText != null) tipText.text = text;
            visible = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PositionAt(screenPos);
        }

        public void Hide()
        {
            visible = false;
            gameObject.SetActive(false);
        }

        private void PositionAt(Vector2 screenPos)
        {
            if (panelRect == null) return;
            float clampedX = Mathf.Clamp(screenPos.x + 18f, 20f, Screen.width - 340f);
            float clampedY = Mathf.Clamp(screenPos.y - 26f, 40f, Screen.height - 60f);
            panelRect.position = new Vector3(clampedX, clampedY, 0f);
        }

        private void Update()
        {
            if (!visible || canvasGroup == null) return;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, Time.unscaledDeltaTime * 9f);
        }
    }

    public class UITooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string tooltipText;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (UITooltip.Active != null && !string.IsNullOrEmpty(tooltipText))
            {
                UITooltip.Active.Show(tooltipText, eventData.position);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (UITooltip.Active != null) UITooltip.Active.Hide();
        }

        private void OnDisable()
        {
            if (UITooltip.Active != null) UITooltip.Active.Hide();
        }
    }

    /// <summary>
    /// Lightweight hover-scale, press-squash, and border-glow motion driver for standard uGUI Buttons,
    /// reading timings and scales from UITheme.Current.
    /// </summary>
    public class UIButtonMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        private Button button;
        private Image glowBorder;
        private Color glowColor;
        private bool hovered;
        private bool pressed;
        private float currentScale = 1f;
        private float currentGlowAlpha = 0.32f;

        public void Configure(Button btn, Image border, Color accent)
        {
            button = btn;
            glowBorder = border;
            glowColor = accent;
        }

        private void OnEnable()
        {
            hovered = false;
            pressed = false;
            currentScale = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            UITheme theme = UITheme.Current;
            bool interactable = button == null || button.interactable;
            float targetScale = 1f;
            if (interactable && !theme.reduceMotion)
            {
                if (pressed) targetScale = theme.pressScale;
                else if (hovered) targetScale = theme.hoverScale;
            }

            float targetGlow = !interactable ? 0.12f : (pressed ? 0.95f : (hovered ? 0.88f : 0.32f));
            float speed = 1f / Mathf.Max(0.03f, theme.buttonTransitionSeconds);
            float dt = Time.unscaledDeltaTime;

            currentScale = Mathf.MoveTowards(currentScale, targetScale, speed * 0.25f * dt);
            transform.localScale = new Vector3(currentScale, currentScale, 1f);

            if (glowBorder != null)
            {
                currentGlowAlpha = Mathf.MoveTowards(currentGlowAlpha, targetGlow, speed * 1.6f * dt);
                Color c = interactable ? glowColor : theme.disabledTint;
                c.a = currentGlowAlpha;
                glowBorder.color = c;
            }
        }

        public void OnPointerEnter(PointerEventData eventData) { if (button == null || button.interactable) { hovered = true; if (TagAudio.Instance != null) TagAudio.Instance.PlayUiHover(); } }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { if (button == null || button.interactable) pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; }
        public void OnSelect(BaseEventData eventData) { if (button == null || button.interactable) hovered = true; }
        public void OnDeselect(BaseEventData eventData) { hovered = false; pressed = false; }
    }
}
