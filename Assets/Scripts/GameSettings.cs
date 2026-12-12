using TagGame.UI;
using UnityEngine;

namespace TagGame
{
    public enum ColorblindMode
    {
        Off = 0,
        Deuteranopia = 1,
        Protanopia = 2,
        Tritanopia = 3
    }

    /// <summary>
    /// Persistent user preferences for Controls, Audio, Video, and Gameplay settings.
    /// Applies immediately without altering game rules, scoring, or networking.
    /// </summary>
    public static class GameSettings
    {
        private const string PrefMasterVol = "Tag_MasterVol";
        private const string PrefMusicVol = "Tag_MusicVol";
        private const string PrefSfxVol = "Tag_SfxVol";
        private const string PrefFov = "Tag_Fov";
        private const string PrefInvertY = "Tag_InvertY";
        private const string PrefShake = "Tag_CameraShake";
        private const string PrefColorblind = "Tag_Colorblind";
        private const string PrefReduceMotion = "Tag_ReduceMotion";
        private const string PrefMapBestPrefix = "Tag_MapBest_";

        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, 1f));
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefMasterVol, v);
                AudioListener.volume = v;
                PlayerPrefs.Save();
            }
        }

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVol, 0.7f));
            set { PlayerPrefs.SetFloat(PrefMusicVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 0.9f));
            set { PlayerPrefs.SetFloat(PrefSfxVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float FieldOfView
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(PrefFov, 75f), 60f, 105f);
            set { PlayerPrefs.SetFloat(PrefFov, Mathf.Clamp(value, 60f, 105f)); PlayerPrefs.Save(); }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(PrefInvertY, 0) == 1;
            set { PlayerPrefs.SetInt(PrefInvertY, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static float CameraShakeIntensity
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefShake, 1f));
            set { PlayerPrefs.SetFloat(PrefShake, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static ColorblindMode Colorblind
        {
            get => (ColorblindMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefColorblind, 0), 0, 3);
            set { PlayerPrefs.SetInt(PrefColorblind, (int)value); PlayerPrefs.Save(); }
        }

        public static bool ReduceMotion
        {
            get => PlayerPrefs.GetInt(PrefReduceMotion, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefReduceMotion, value ? 1 : 0);
                if (UITheme.Current != null) UITheme.Current.reduceMotion = value;
                PlayerPrefs.Save();
            }
        }

        public static int GetMapBestScore(ArenaMap map)
        {
            return PlayerPrefs.GetInt(PrefMapBestPrefix + map, 0);
        }

        public static void RecordMapScore(ArenaMap map, int score)
        {
            if (score > GetMapBestScore(map))
            {
                PlayerPrefs.SetInt(PrefMapBestPrefix + map, score);
                PlayerPrefs.Save();
            }
        }

        public static void ApplyAllOnStartup()
        {
            AudioListener.volume = MasterVolume;
            if (UITheme.Current != null) UITheme.Current.reduceMotion = ReduceMotion;
        }

        public static void ResetAllToDefaults()
        {
            KeyBindings.ResetAllToDefaults();
            MasterVolume = 1f;
            MusicVolume = 0.7f;
            SfxVolume = 0.9f;
            FieldOfView = 75f;
            InvertY = false;
            CameraShakeIntensity = 1f;
            Colorblind = ColorblindMode.Off;
            ReduceMotion = false;
        }
    }
}
