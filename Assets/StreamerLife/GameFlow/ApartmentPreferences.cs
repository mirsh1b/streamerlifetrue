using System;
using System.IO;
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
        string settingsRoot;
        bool explicitPortable;
        public bool IsPortable=>explicitPortable;
        public bool UsesFileSettings=>settingsRoot!=null;
        ApartmentPreferences(bool persist) { this.persist = persist; }
        public static ApartmentPreferences Isolated() => new ApartmentPreferences(false);
        public static ApartmentPreferences Read(string portableRoot=null,string ordinarySettingsRoot=null,Func<string> legacySettingsRoot=null)
        {
            // Explicit portable Save has absolute precedence. Ordinary installs also use a small
            // game-owned sidecar so changing the visible company/product later cannot erase prefs.
            var p=new ApartmentPreferences(true){settingsRoot=portableRoot??ordinarySettingsRoot,explicitPortable=portableRoot!=null};
            if(p.UsesFileSettings)
            {
                var data=PortablePresentation.Load(p.settingsRoot);
                if(data!=null){p.Use(data);LegacyWindowsPresentation.TraceSynthetic("source=existing-sidecar");return p;}
                if(!ContainsSettings(p.settingsRoot))
                {
                    // Exact ordinary/old file sources are optional and only consulted for the
                    // first new sidecar. Existing portable/current prefs always win.
                    if(p.ReadPrevious(ordinarySettingsRoot)){LegacyWindowsPresentation.TraceSynthetic("source=ordinary-sidecar");return p;}
                    if(legacySettingsRoot!=null&&p.ReadPrevious(legacySettingsRoot())){LegacyWindowsPresentation.TraceSynthetic("source=legacy-sidecar");return p;}
                }
            }
            p.Sensitivity = ReadFloat("look", p.Sensitivity, .3f, 4f);
            p.TextScale = ReadFloat("type", 1f, 1f, 1.3f);
            p.ReducedMotion = PlayerPrefs.GetInt(Key + "calm", 0) > 0;
            p.HighContrast = PlayerPrefs.GetInt(Key + "contrast", 0) > 0;
            p.ScreenMode = Mathf.Clamp(PlayerPrefs.GetInt(Key + "window", 0), 0, 1);
            p.Resolution = Mathf.Clamp(PlayerPrefs.GetInt(Key + "pixels", 0), 0, 2);
            p.FrameLimit = Mathf.Clamp(PlayerPrefs.GetInt(Key + "frames", 1), 0, 2);
            if(p.UsesFileSettings)
            {
                // Read exactly the known Unity settings while the original product name
                // is still active. Do not write/export PlayerPrefs or enumerate a registry hive.
                p.Master=ClampInput(PlayerPrefs.GetFloat("StreamerLife.Audio.master",.84f),.84f,0,1);
                p.Room=ClampInput(PlayerPrefs.GetFloat("StreamerLife.Audio.room",.76f),.76f,0,1);
                p.Interface=ClampInput(PlayerPrefs.GetFloat("StreamerLife.Audio.ui",.77f),.77f,0,1);
                if(!ContainsSettings(p.settingsRoot))
                {
                    LegacyWindowsPresentation.TraceSynthetic("source=playerprefs-and-legacy-registry");
                    LegacyWindowsPresentation.ReadMissing(p);
                    p.Save();
                }
            }
            return p;
        }
        bool ReadPrevious(string source)
        {
            if(source==null||SameDirectory(settingsRoot,source))return false;
            var old=PortablePresentation.Load(source);
            if(old==null)return false;Use(old);Save();return true;
        }
        static bool SameDirectory(string a,string b)=>string.Equals(Path.GetFullPath(a),Path.GetFullPath(b),
            Path.DirectorySeparatorChar=='\\'?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal);
        static bool ContainsSettings(string root)
        {
            string primary=Path.Combine(root,"settings.json"),backup=primary+".bak";
            PortableCareerPaths.RejectLink(primary);PortableCareerPaths.RejectLink(backup);
            // Even a damaged existing pair is not silently replaced by a different source.
            return File.Exists(primary)||File.Exists(backup)||Directory.Exists(primary)||Directory.Exists(backup);
        }
        void Use(PortablePresentation d)
        {
            Sensitivity=d.Look;TextScale=d.Scale;Master=d.Master;Room=d.Room;Interface=d.Ui;
            HighContrast=d.Contrast;ReducedMotion=d.Calm;ScreenMode=d.Screen;Resolution=d.Pixels;FrameLimit=d.Frames;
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
            if(UsesFileSettings)
            {
                var d=new PortablePresentation{Look=Sensitivity,Scale=TextScale,Master=Master,Room=Room,Ui=Interface,
                    Calm=ReducedMotion,Contrast=HighContrast,Screen=ScreenMode,Pixels=Resolution,Frames=FrameLimit};
                if(!d.Write(settingsRoot))Debug.LogWarning("Не удалось сохранить настройки рядом с игрой.");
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
