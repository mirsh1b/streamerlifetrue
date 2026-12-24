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
        readonly bool persist;
        string portableRoot;
        public bool IsPortable=>portableRoot!=null;
        ApartmentPreferences(bool persist) { this.persist=persist; }
        public static ApartmentPreferences Isolated() => new ApartmentPreferences(false);
        public static ApartmentPreferences Read(string portableRoot=null)
        {
            var p = new ApartmentPreferences(true){portableRoot=portableRoot};
            if(p.IsPortable)
            {
                var d=PortablePresentation.Load(portableRoot);
                if(d!=null)
                {
                    p.Sensitivity=d.Look;p.TextScale=d.Scale;p.Master=d.Master;p.Room=d.Room;p.Interface=d.Ui;
                    p.HighContrast=d.Contrast;p.ReducedMotion=d.Calm;p.ScreenMode=d.Screen;p.Resolution=d.Pixels;p.FrameLimit=d.Frames;
                    return p;
                }
            }
            p.Sensitivity = ReadFloat("look", p.Sensitivity, .3f, 4f);
            p.TextScale = ReadFloat("type", 1f, 1f, 1.3f);
            p.ReducedMotion = PlayerPrefs.GetInt(Key + "calm", 0) > 0;
            p.HighContrast = PlayerPrefs.GetInt(Key + "contrast", 0) > 0;
            p.ScreenMode = Mathf.Clamp(PlayerPrefs.GetInt(Key + "window", 0), 0, 1);
            p.Resolution = Mathf.Clamp(PlayerPrefs.GetInt(Key + "pixels", 0), 0, 2);
            p.FrameLimit = Mathf.Clamp(PlayerPrefs.GetInt(Key + "frames", 1), 0, 2);
            if(p.IsPortable)
            {
                // One-way import of only known presentation/audio keys on the first portable launch.
                p.Master=ClampInput(PlayerPrefs.GetFloat("StreamerLife.Audio.master",.84f),.84f,0,1);
                p.Room=ClampInput(PlayerPrefs.GetFloat("StreamerLife.Audio.room",.76f),.76f,0,1);
                p.Interface=ClampInput(PlayerPrefs.GetFloat("StreamerLife.Audio.ui",.77f),.77f,0,1);
                if(!System.IO.File.Exists(System.IO.Path.Combine(portableRoot,"settings.json")))p.Save();
            }
            return p;
        }
        static float ClampInput(float value,float fallback,float low,float high)=>float.IsNaN(value)||float.IsInfinity(value)?fallback:Mathf.Clamp(value,low,high);
        static float ReadFloat(string field, float fallback, float low, float high)
        {
            var value = PlayerPrefs.GetFloat(Key + field, fallback);
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, low, high);
        }
        public void Save()
        {
            if(!persist)return;
            if(IsPortable)
            {
                var d=new PortablePresentation{Look=Sensitivity,Scale=TextScale,Master=Master,Room=Room,Ui=Interface,
                    Calm=ReducedMotion,Contrast=HighContrast,Screen=ScreenMode,Pixels=Resolution,Frames=FrameLimit};
                if(!d.Write(portableRoot))Debug.LogWarning("Не удалось сохранить настройки рядом с игрой.");
                return;
            }
            PlayerPrefs.SetFloat(Key + "look", Sensitivity);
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
            if(!persist)return;
            // With VSync disabled an explicit 30 or 60 fps limit works on 75/144 Hz displays too.
            QualitySettings.vSyncCount = FrameLimit == 2 ? 1 : 0;
            Application.targetFrameRate = FrameLimit == 0 ? 30 : FrameLimit == 1 ? 60 : -1;
        }
        public void ApplyDisplay()
        {
            if(!persist)return;
            int maxWidth = Display.main.systemWidth, maxHeight = Display.main.systemHeight;
            if (maxWidth < 320 || maxHeight < 240) return;
            int width = Resolution == 0 ? maxWidth : Mathf.Min(maxWidth, Resolution == 1 ? 1280 : 1920);
            int height = Resolution == 0 ? maxHeight : Mathf.Min(maxHeight, Resolution == 1 ? 720 : 1080);
            Screen.SetResolution(width, height, ScreenMode == 0 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
