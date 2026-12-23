using UnityEngine;

namespace StreamerLifeTrue
{
    // Separate from the single career slot: starting a new game never clears these preferences.
    public sealed class ApartmentPreferences
    {
        const string Key = "afterSix.presentation.v1.";
        public float Sensitivity = 1.8f, Master = .8f, Room = .7f, Interface = .8f;
        public float TextScale = 1f;
        public bool ReducedMotion, HighContrast;
        public int ScreenMode, Resolution, FrameLimit = 1;
        public static ApartmentPreferences Read()
        {
            var p = new ApartmentPreferences();
            p.Sensitivity = ReadFloat("look", p.Sensitivity, .3f, 4f);
            p.Master = ReadFloat("master", p.Master, 0, 1);
            p.Room = ReadFloat("room", p.Room, 0, 1);
            p.Interface = ReadFloat("ui", p.Interface, 0, 1);
            p.TextScale = ReadFloat("type", 1f, 1f, 1.3f);
            p.ReducedMotion = PlayerPrefs.GetInt(Key + "calm", 0) > 0;
            p.HighContrast = PlayerPrefs.GetInt(Key + "contrast", 0) > 0;
            p.ScreenMode = Mathf.Clamp(PlayerPrefs.GetInt(Key + "window", 0), 0, 1);
            p.Resolution = Mathf.Clamp(PlayerPrefs.GetInt(Key + "pixels", 0), 0, 2);
            p.FrameLimit = Mathf.Clamp(PlayerPrefs.GetInt(Key + "frames", 1), 0, 2);
            return p;
        }
        static float ReadFloat(string field, float fallback, float low, float high)
        {
            var value = PlayerPrefs.GetFloat(Key + field, fallback);
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, low, high);
        }
        public void Save()
        {
            PlayerPrefs.SetFloat(Key + "look", Sensitivity);
            PlayerPrefs.SetFloat(Key + "master", Master);
            PlayerPrefs.SetFloat(Key + "room", Room);
            PlayerPrefs.SetFloat(Key + "ui", Interface);
            PlayerPrefs.SetFloat(Key + "type", TextScale);
            PlayerPrefs.SetInt(Key + "calm", ReducedMotion ? 1 : 0);
            PlayerPrefs.SetInt(Key + "contrast", HighContrast ? 1 : 0);
            PlayerPrefs.SetInt(Key + "window", ScreenMode);
            PlayerPrefs.SetInt(Key + "pixels", Resolution);
            PlayerPrefs.SetInt(Key + "frames", FrameLimit);
            PlayerPrefs.Save();
        }
        public void ApplyFrameBudget()
        {
            // With VSync disabled an explicit 30 or 60 fps limit works on 75/144 Hz displays too.
            QualitySettings.vSyncCount = FrameLimit == 2 ? 1 : 0;
            Application.targetFrameRate = FrameLimit == 0 ? 30 : FrameLimit == 1 ? 60 : -1;
        }
        public void ApplyDisplay()
        {
            int maxWidth = Display.main.systemWidth, maxHeight = Display.main.systemHeight;
            if (maxWidth < 320 || maxHeight < 240) return;
            int width = Resolution == 0 ? maxWidth : Mathf.Min(maxWidth, Resolution == 1 ? 1280 : 1920);
            int height = Resolution == 0 ? maxHeight : Mathf.Min(maxHeight, Resolution == 1 ? 720 : 1080);
            Screen.SetResolution(width, height, ScreenMode == 0 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
