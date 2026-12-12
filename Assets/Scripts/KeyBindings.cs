using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TagGame
{
    public enum GameAction
    {
        MoveForward,
        MoveBack,
        MoveLeft,
        MoveRight,
        Sprint,
        Jump,
        TagCatch,
        AbilityInteract,
        FrostDash,
        GlobalSonar,
        Pause
    }

    public static class KeyBindings
    {
        private const string PrefPrefix = "Tag_KeyBind_";
        private const string SensitivityPrefKey = "Tag_MouseSensitivity";

        public static readonly GameAction[] AllActions =
        {
            GameAction.MoveForward,
            GameAction.MoveBack,
            GameAction.MoveLeft,
            GameAction.MoveRight,
            GameAction.Sprint,
            GameAction.Jump,
            GameAction.TagCatch,
            GameAction.AbilityInteract,
            GameAction.FrostDash,
            GameAction.GlobalSonar,
            GameAction.Pause
        };

        private static readonly Dictionary<GameAction, string> DefaultCodes = new Dictionary<GameAction, string>
        {
            { GameAction.MoveForward, "Key:W" },
            { GameAction.MoveBack, "Key:S" },
            { GameAction.MoveLeft, "Key:A" },
            { GameAction.MoveRight, "Key:D" },
            { GameAction.Sprint, "Key:LeftShift" },
            { GameAction.Jump, "Key:Space" },
            { GameAction.TagCatch, "Mouse:Right" },
            { GameAction.AbilityInteract, "Key:E" },
            { GameAction.FrostDash, "Key:Q" },
            { GameAction.GlobalSonar, "Key:F" },
            { GameAction.Pause, "Key:P" }
        };

        private static readonly Dictionary<GameAction, string> CurrentCodes = new Dictionary<GameAction, string>();
        private static bool loaded;

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            foreach (var kv in DefaultCodes)
            {
                string saved = PlayerPrefs.GetString(PrefPrefix + kv.Key, kv.Value);
                CurrentCodes[kv.Key] = string.IsNullOrEmpty(saved) ? kv.Value : saved;
            }
        }

        public static float GetSavedSensitivity(float fallback = 0.14f)
        {
            return Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityPrefKey, fallback), 0.03f, 0.50f);
        }

        public static void SaveSensitivity(float sensitivity)
        {
            PlayerPrefs.SetFloat(SensitivityPrefKey, Mathf.Clamp(sensitivity, 0.03f, 0.50f));
            PlayerPrefs.Save();
        }

        public static string GetActionLabel(GameAction action)
        {
            switch (action)
            {
                case GameAction.MoveForward: return "Move Forward";
                case GameAction.MoveBack: return "Move Back";
                case GameAction.MoveLeft: return "Move Left";
                case GameAction.MoveRight: return "Move Right";
                case GameAction.Sprint: return "Sprint";
                case GameAction.Jump: return "Jump / Vault";
                case GameAction.TagCatch: return "Tag / Freeze";
                case GameAction.AbilityInteract: return "Ability / Interact";
                case GameAction.FrostDash: return "Frost Dash";
                case GameAction.GlobalSonar: return "Global Sonar";
                case GameAction.Pause: return "Pause Menu";
                default: return action.ToString();
            }
        }

        public static string GetBindingCode(GameAction action)
        {
            EnsureLoaded();
            return CurrentCodes.TryGetValue(action, out string code) ? code : DefaultCodes[action];
        }

        public static string GetDisplayName(GameAction action)
        {
            string code = GetBindingCode(action);
            if (code == "Mouse:Left") return "LEFT CLICK";
            if (code == "Mouse:Right") return "RIGHT CLICK";
            if (code == "Mouse:Middle") return "MIDDLE CLICK";

            if (code.StartsWith("Key:"))
            {
                string keyName = code.Substring(4);
                switch (keyName)
                {
                    case "LeftShift": return "LEFT SHIFT";
                    case "RightShift": return "RIGHT SHIFT";
                    case "LeftCtrl": return "LEFT CTRL";
                    case "RightCtrl": return "RIGHT CTRL";
                    case "LeftAlt": return "LEFT ALT";
                    case "RightAlt": return "RIGHT ALT";
                    case "Space": return "SPACE";
                    default: return keyName.ToUpperInvariant();
                }
            }
            return code.ToUpperInvariant();
        }

        public static void SetBinding(GameAction action, string bindingCode)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(bindingCode)) return;
            CurrentCodes[action] = bindingCode;
            PlayerPrefs.SetString(PrefPrefix + action, bindingCode);
            PlayerPrefs.Save();
        }

        public static void ResetAllToDefaults()
        {
            EnsureLoaded();
            foreach (var kv in DefaultCodes)
            {
                CurrentCodes[kv.Key] = kv.Value;
                PlayerPrefs.SetString(PrefPrefix + kv.Key, kv.Value);
            }
            PlayerPrefs.SetFloat(SensitivityPrefKey, 0.14f);
            PlayerPrefs.Save();
        }

        public static bool IsPressed(GameAction action)
        {
            string code = GetBindingCode(action);
            if (code.StartsWith("Mouse:"))
            {
                Mouse m = Mouse.current;
                if (m == null) return false;
                if (code == "Mouse:Left") return m.leftButton.isPressed;
                if (code == "Mouse:Right") return m.rightButton.isPressed;
                if (code == "Mouse:Middle") return m.middleButton.isPressed;
                return false;
            }
            if (code.StartsWith("Key:") && Enum.TryParse(code.Substring(4), out Key key))
            {
                Keyboard kb = Keyboard.current;
                return kb != null && kb[key].isPressed;
            }
            return false;
        }

        public static bool WasPressedThisFrame(GameAction action)
        {
            string code = GetBindingCode(action);
            if (code.StartsWith("Mouse:"))
            {
                Mouse m = Mouse.current;
                if (m == null) return false;
                if (code == "Mouse:Left") return m.leftButton.wasPressedThisFrame;
                if (code == "Mouse:Right") return m.rightButton.wasPressedThisFrame;
                if (code == "Mouse:Middle") return m.middleButton.wasPressedThisFrame;
                return false;
            }
            if (code.StartsWith("Key:") && Enum.TryParse(code.Substring(4), out Key key))
            {
                Keyboard kb = Keyboard.current;
                return kb != null && kb[key].wasPressedThisFrame;
            }
            return false;
        }

        /// <summary>
        /// Captures the next keyboard key or mouse button pressed this frame for rebinding.
        /// Returns true if a valid binding was captured, or sets cancelled=true if Escape was pressed.
        /// </summary>
        public static bool TryCaptureNextInput(out string bindingCode, out bool cancelled)
        {
            bindingCode = null;
            cancelled = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    cancelled = true;
                    return false;
                }

                var keys = kb.allKeys;
                for (int i = 0; i < keys.Count; i++)
                {
                    KeyControl kc = keys[i];
                    if (kc != null && kc.wasPressedThisFrame && kc.keyCode != Key.None && kc.keyCode != Key.Escape)
                    {
                        bindingCode = "Key:" + kc.keyCode;
                        return true;
                    }
                }
            }

            Mouse m = Mouse.current;
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame) { bindingCode = "Mouse:Left"; return true; }
                if (m.rightButton.wasPressedThisFrame) { bindingCode = "Mouse:Right"; return true; }
                if (m.middleButton.wasPressedThisFrame) { bindingCode = "Mouse:Middle"; return true; }
            }

            return false;
        }
    }
}
