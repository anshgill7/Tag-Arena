using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TagGame
{
    public class PokiBridge : MonoBehaviour
    {
        public static PokiBridge Instance { get; private set; }

        private Action pendingAdCallback;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void Poki_Init();
        [DllImport("__Internal")] private static extern void Poki_GameplayStart();
        [DllImport("__Internal")] private static extern void Poki_GameplayStop();
        [DllImport("__Internal")] private static extern void Poki_CommercialBreak(string goName, string callbackMethod);
        [DllImport("__Internal")] private static extern void Poki_HappyTime();
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

#if UNITY_WEBGL && !UNITY_EDITOR
            Poki_Init();
#endif
        }

        public void GameplayStart()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Poki_GameplayStart();
#endif
        }

        public void GameplayStop()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Poki_GameplayStop();
#endif
        }

        public void HappyTime()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Poki_HappyTime();
#endif
        }

        public void ShowCommercialBreak(Action onComplete)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            pendingAdCallback = onComplete;
            AudioListener.pause = true;
            Time.timeScale = 0f;
            Poki_CommercialBreak(gameObject.name, nameof(OnCommercialBreakFinished));
#else
            if (onComplete != null) onComplete.Invoke();
#endif
        }

        public void OnCommercialBreakFinished()
        {
            AudioListener.pause = false;
            Time.timeScale = 1f;
            Action cb = pendingAdCallback;
            pendingAdCallback = null;
            if (cb != null) cb.Invoke();
        }
    }
}
