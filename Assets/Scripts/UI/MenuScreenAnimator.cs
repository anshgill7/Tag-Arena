using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TagGame.UI
{
    /// <summary>
    /// Smooth fade + slide screen transition and optional staggered child button entrance.
    /// Automatically respects UITheme.Current.reduceMotion and focuses the default selectable for keyboard/gamepad navigation.
    /// </summary>
    public class MenuScreenAnimator : MonoBehaviour
    {
        private CanvasGroup canvasGroup;
        private RectTransform animatedTarget;
        private Vector2 restPosition;
        private GameObject defaultFocusObject;

        private readonly List<RectTransform> staggerItems = new List<RectTransform>();
        private readonly List<Vector2> staggerRestPos = new List<Vector2>();
        private readonly List<CanvasGroup> staggerGroups = new List<CanvasGroup>();

        private float elapsed;
        private bool animating;

        public void Configure(RectTransform target, GameObject defaultFocus = null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            animatedTarget = target;
            if (animatedTarget != null) restPosition = animatedTarget.anchoredPosition;
            defaultFocusObject = defaultFocus;
        }

        public void RegisterStaggerItem(RectTransform item)
        {
            if (item == null) return;
            CanvasGroup cg = item.GetComponent<CanvasGroup>();
            if (cg == null) cg = item.gameObject.AddComponent<CanvasGroup>();
            staggerItems.Add(item);
            staggerRestPos.Add(item.anchoredPosition);
            staggerGroups.Add(cg);
        }

        private void OnEnable()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            elapsed = 0f;
            animating = true;

            bool reduce = UITheme.Current != null && UITheme.Current.reduceMotion;
            if (canvasGroup != null) canvasGroup.alpha = reduce ? 1f : 0f;
            if (animatedTarget != null && !reduce)
            {
                animatedTarget.anchoredPosition = restPosition + new Vector2(0f, -18f);
            }

            for (int i = 0; i < staggerItems.Count; i++)
            {
                if (!reduce)
                {
                    staggerItems[i].anchoredPosition = staggerRestPos[i] + new Vector2(-28f, 0f);
                    staggerGroups[i].alpha = 0f;
                }
                else
                {
                    staggerItems[i].anchoredPosition = staggerRestPos[i];
                    staggerGroups[i].alpha = 1f;
                }
            }

            if (defaultFocusObject != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(defaultFocusObject);
            }
        }

        private void Update()
        {
            if (!animating) return;
            UITheme theme = UITheme.Current;
            float dur = theme != null ? Mathf.Max(0.08f, theme.screenTransitionSeconds) : 0.24f;
            bool reduce = theme != null && theme.reduceMotion;

            elapsed += Time.unscaledDeltaTime;
            float t = reduce ? 1f : Mathf.Clamp01(elapsed / dur);
            float ease = 1f - Mathf.Pow(1f - t, 3f); // Ease-out cubic

            if (canvasGroup != null) canvasGroup.alpha = ease;
            if (animatedTarget != null)
            {
                animatedTarget.anchoredPosition = reduce
                    ? restPosition
                    : Vector2.Lerp(restPosition + new Vector2(0f, -18f), restPosition, ease);
            }

            bool allStaggerDone = true;
            for (int i = 0; i < staggerItems.Count; i++)
            {
                float delay = i * 0.045f;
                float st = reduce ? 1f : Mathf.Clamp01((elapsed - delay) / dur);
                float sEase = 1f - Mathf.Pow(1f - st, 3f);
                staggerGroups[i].alpha = sEase;
                staggerItems[i].anchoredPosition = reduce
                    ? staggerRestPos[i]
                    : Vector2.Lerp(staggerRestPos[i] + new Vector2(-28f, 0f), staggerRestPos[i], sEase);
                if (st < 1f) allStaggerDone = false;
            }

            if (t >= 1f && allStaggerDone)
            {
                animating = false;
            }
        }
    }
}
