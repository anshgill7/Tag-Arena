using UnityEngine;
using UnityEngine.UI;

namespace TagGame.UI
{
    /// <summary>
    /// Plays a brief "MATCH FOUND" → "YOU ARE THE CHASER / RUNNER" color-flash reveal overlay
    /// at the start of an online match without altering countdown or network timing.
    /// </summary>
    public class OnlineRoleRevealUI : MonoBehaviour
    {
        private GameObject root;
        private CanvasGroup canvasGroup;
        private Image flashBackdrop;
        private Image roleIcon;
        private Text bannerLabel;
        private Text roleTitleText;
        private Text roleTipText;
        private RectTransform cardRect;

        private bool playing;
        private float elapsed;
        private const float MatchFoundDuration = 0.50f;
        private const float TotalDuration = 2.05f;
        private PlayerRole revealedRole;

        private void EnsureBuilt()
        {
            if (root != null) return;
            UITheme theme = UITheme.Current;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            root = new GameObject("OnlineRoleRevealOverlay");
            root.transform.SetParent(transform, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            UIKit.StretchFull(rt);
            canvasGroup = root.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;

            flashBackdrop = root.AddComponent<Image>();
            flashBackdrop.color = new Color(0.02f, 0.05f, 0.10f, 0.78f);

            GameObject card = UIKit.CreatePanel("RoleRevealCard", root.transform,
                new Vector2(0.5f, 0.5f), new Vector2(780f, 340f),
                theme.surface, theme.primary, withShadow: true, withTopAccent: true);
            cardRect = card.GetComponent<RectTransform>();

            roleIcon = UIKit.CreateIcon("RevealIcon", card.transform, UIIconId.Runner,
                new Vector2(0.5f, 0.74f), new Vector2(68f, 68f), theme.primary);

            bannerLabel = MakeText(card.transform, font, "MATCH FOUND", 20, theme.primary,
                new Vector2(0.5f, 0.52f), new Vector2(700f, 34f));

            roleTitleText = MakeText(card.transform, font, "YOU ARE A RUNNER", 48, theme.textPrimary,
                new Vector2(0.5f, 0.34f), new Vector2(720f, 62f));

            roleTipText = MakeText(card.transform, font, "Survive the chaser & collect coins!", 19, theme.textMuted,
                new Vector2(0.5f, 0.14f), new Vector2(680f, 32f));

            root.SetActive(false);
        }

        public void PlayReveal(PlayerRole role)
        {
            EnsureBuilt();
            revealedRole = role;
            elapsed = 0f;
            playing = true;
            root.SetActive(true);
            root.transform.SetAsLastSibling();

            UITheme theme = UITheme.Current;
            if (bannerLabel != null) { bannerLabel.text = "MATCH FOUND"; bannerLabel.color = theme.primary; }
            if (roleTitleText != null) { roleTitleText.text = "ASSIGNING ROLES..."; roleTitleText.color = theme.textPrimary; }
            if (roleTipText != null) roleTipText.text = "Get ready for countdown!";
            if (roleIcon != null) { roleIcon.sprite = UISpriteFactory.GetIcon(UIIconId.Sonar); roleIcon.color = theme.primary; }
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (cardRect != null) cardRect.localScale = Vector3.one * (theme.reduceMotion ? 1f : 0.90f);
        }

        public void HideImmediate()
        {
            playing = false;
            if (root != null) root.SetActive(false);
        }

        private void Update()
        {
            if (!playing || root == null) return;
            UITheme theme = UITheme.Current;
            bool reduce = theme.reduceMotion;

            elapsed += Time.unscaledDeltaTime;

            if (elapsed >= MatchFoundDuration && roleTitleText != null && roleTitleText.text == "ASSIGNING ROLES...")
            {
                bool isChaser = revealedRole == PlayerRole.Chaser;
                Color accent = isChaser ? theme.chaser : theme.runner;

                if (bannerLabel != null) { bannerLabel.text = "ROLE ASSIGNED"; bannerLabel.color = accent; }
                roleTitleText.text = isChaser ? "YOU ARE THE CHASER" : "YOU ARE A RUNNER";
                roleTitleText.color = accent;
                if (roleTipText != null)
                {
                    roleTipText.text = isChaser
                        ? "Hunt down every Runner and tag them!"
                        : "Outrun the Chaser, collect coins & stay free!";
                }
                if (roleIcon != null)
                {
                    roleIcon.sprite = UISpriteFactory.GetIcon(isChaser ? UIIconId.Chaser : UIIconId.Runner);
                    roleIcon.color = accent;
                }
                if (cardRect != null && !reduce) cardRect.localScale = Vector3.one * 1.07f;
            }

            if (cardRect != null)
            {
                cardRect.localScale = Vector3.Lerp(cardRect.localScale, Vector3.one, Time.unscaledDeltaTime * 10f);
            }

            // Color flash on role reveal (gentle when reduceMotion is on)
            if (flashBackdrop != null)
            {
                Color accent = revealedRole == PlayerRole.Chaser ? theme.chaser : theme.runner;
                float flashAlpha = 0f;
                if (!reduce && !GameSettings.ReduceFlashing && elapsed >= MatchFoundDuration && elapsed < MatchFoundDuration + 0.45f)
                {
                    float ft = 1f - (elapsed - MatchFoundDuration) / 0.45f;
                    flashAlpha = ft * 0.34f;
                }
                flashBackdrop.color = Color.Lerp(new Color(0.02f, 0.04f, 0.09f, 0.72f), new Color(accent.r, accent.g, accent.b, 0.85f), flashAlpha);
            }

            // Fade out cleanly near end
            if (canvasGroup != null)
            {
                if (elapsed > TotalDuration - 0.35f)
                    canvasGroup.alpha = Mathf.Clamp01((TotalDuration - elapsed) / 0.35f);
                else
                    canvasGroup.alpha = 1f;
            }

            if (elapsed >= TotalDuration)
            {
                playing = false;
                root.SetActive(false);
            }
        }

        private static Text MakeText(Transform parent, Font font, string content, int size, Color color, Vector2 anchor, Vector2 dims)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = dims;
            return t;
        }
    }
}
