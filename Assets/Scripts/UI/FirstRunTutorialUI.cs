using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TagGame.UI
{
    /// <summary>
    /// Stage 8: Skippable, one-time 4-step first-run tutorial overlay shown during the player's first match.
    /// Reads live custom keybindings from KeyBindings and saves completion to GameSettings.TutorialCompleted.
    /// </summary>
    public class FirstRunTutorialUI : MonoBehaviour
    {
        private GameObject cardRoot;
        private Text stepBadgeText;
        private Text promptText;
        private Text skipHintText;

        private int currentStep; // 0: Move, 1: Sprint, 2: Jump/Vault, 3: Objective
        private bool active;
        private Vector3 startPos;
        private float stepTimer;

        private void EnsureBuilt()
        {
            if (cardRoot != null) return;
            UITheme theme = UITheme.Current;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            cardRoot = UIKit.CreatePanel("FirstRunTutorialCard", transform,
                new Vector2(0.165f, 0.52f), new Vector2(360f, 148f),
                theme.surface, theme.primary, withShadow: true, withTopAccent: true);

            stepBadgeText = MakeText(cardRoot.transform, font, "TUTORIAL  •  STEP 1 / 4", 13, theme.primary,
                new Vector2(0.5f, 0.80f), new Vector2(320f, 22f));
            promptText = MakeText(cardRoot.transform, font, "", 17, theme.textPrimary,
                new Vector2(0.5f, 0.48f), new Vector2(320f, 54f));
            skipHintText = MakeText(cardRoot.transform, font, "Press [TAB] to skip tutorial", 12, theme.textMuted,
                new Vector2(0.5f, 0.14f), new Vector2(320f, 20f));

            cardRoot.SetActive(false);
        }

        public void BeginIfNeeded()
        {
            if (GameSettings.TutorialCompleted)
            {
                Hide();
                return;
            }
            EnsureBuilt();
            currentStep = 0;
            stepTimer = 0f;
            active = true;
            if (GameManager.Instance != null && GameManager.Instance.PlayerParticipant != null)
            {
                startPos = GameManager.Instance.PlayerParticipant.transform.position;
            }
            cardRoot.SetActive(true);
            RefreshPrompt();
        }

        public void Hide()
        {
            active = false;
            if (cardRoot != null) cardRoot.SetActive(false);
        }

        private void Update()
        {
            if (!active || GameManager.Instance == null) return;
            if (GameManager.Instance.State != GameState.Playing) return;

            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                CompleteTutorial();
                return;
            }

            stepTimer += Time.deltaTime;
            TagParticipant player = GameManager.Instance.PlayerParticipant;
            if (player == null) return;

            bool advance = false;
            if (currentStep == 0)
            {
                if (Vector3.Distance(player.transform.position, startPos) > 2.2f) advance = true;
            }
            else if (currentStep == 1)
            {
                if (KeyBindings.IsPressed(GameAction.Sprint) && stepTimer > 0.4f) advance = true;
            }
            else if (currentStep == 2)
            {
                if (KeyBindings.WasPressedThisFrame(GameAction.Jump)) advance = true;
            }
            else if (currentStep == 3)
            {
                if (GameManager.Instance.CurrentRoundCoins > 0 || stepTimer >= 7.0f) advance = true;
            }

            if (advance)
            {
                if (TagAudio.Instance != null) TagAudio.Instance.PlayUiToast();
                currentStep++;
                stepTimer = 0f;
                if (currentStep >= 4) CompleteTutorial();
                else RefreshPrompt();
            }
        }

        private void RefreshPrompt()
        {
            if (stepBadgeText != null) stepBadgeText.text = $"TUTORIAL  •  STEP {currentStep + 1} / 4";
            if (promptText == null) return;

            string moveKeys = $"{KeyBindings.GetDisplayName(GameAction.MoveForward)}/{KeyBindings.GetDisplayName(GameAction.MoveLeft)}/{KeyBindings.GetDisplayName(GameAction.MoveBack)}/{KeyBindings.GetDisplayName(GameAction.MoveRight)}";
            bool isChaser = GameManager.Instance != null && GameManager.Instance.PlayerParticipant != null
                && GameManager.Instance.PlayerParticipant.CurrentRole == PlayerRole.Chaser;

            switch (currentStep)
            {
                case 0: promptText.text = $"Use [{moveKeys}] to move around the arena."; break;
                case 1: promptText.text = $"Hold [{KeyBindings.GetDisplayName(GameAction.Sprint)}] while moving to sprint!"; break;
                case 2: promptText.text = $"Press [{KeyBindings.GetDisplayName(GameAction.Jump)}] to jump or vault over obstacles."; break;
                case 3:
                    promptText.text = isChaser
                        ? $"Close in and press [{KeyBindings.GetDisplayName(GameAction.TagCatch)}] when your reticle locks red!"
                        : "Collect gold coins & use ramps or Jump Pads to escape!";
                    break;
            }
        }

        private void CompleteTutorial()
        {
            GameSettings.TutorialCompleted = true;
            Hide();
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
