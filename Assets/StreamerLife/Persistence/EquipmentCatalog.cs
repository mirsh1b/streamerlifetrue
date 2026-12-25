using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    public enum EquipmentCategory { PC=0, Camera=1, Microphone=2, Controller=3, Monitor=4 }
    public enum BroadcastScene { Game=0, PictureInPicture=1, Room=2 }

    public readonly struct StudioVideoSettings
    {
        internal StudioVideoSettings(int width,int height,int fps)
        {Width=width;Height=height;FramesPerSecond=fps;}
        public int Width { get; }
        public int Height { get; }
        public int FramesPerSecond { get; }
        public bool Available=>Width>0&&Height>0&&FramesPerSecond>0;
    }

    /// <summary>Fictional studio equipment; market-comparable price and actual virtual source capabilities.
    /// The local display/render caps are intentionally far below hardware's advertised native output:
    /// they control the embedded game's RenderTexture, not the user's real PC or OS camera.</summary>
    public sealed class EquipmentProduct
    {
        internal EquipmentProduct(string id,string name,EquipmentCategory category,int tier,int price,
            string description,string specs,bool purchasable=true,int width=0,int height=0,int fps=0,
            int gameWidth=0,int gameHeight=0,int gameFps=0,double micLow=0,double micHigh=0,
            double micClarity=0,double micSignalScale=0)
        {
            Id=id;Name=name;Category=category;Tier=tier;PriceRubles=price;Description=description;
            Specs=specs;IsPurchasable=purchasable;RenderWidth=width;RenderHeight=height;FramesPerSecond=fps;
            GameRenderWidth=gameWidth;GameRenderHeight=gameHeight;GameFramesPerSecond=gameFps;
            MicLow=micLow;MicHigh=micHigh;MicClarity=micClarity;MicSignalScale=micSignalScale;
        }
        public string Id { get; }
        public string Name { get; }
        public EquipmentCategory Category { get; }
        public int Tier { get; } // product class, never career requirement
        public int PriceRubles { get; }
        public string Description { get; }
        public string Specs { get; }
        public bool IsPurchasable { get; }
        public int RenderWidth { get; }
        public int RenderHeight { get; }
        public int FramesPerSecond { get; }
        public int GameRenderWidth { get; }
        public int GameRenderHeight { get; }
        public int GameFramesPerSecond { get; }
        public double MicLow { get; }
        public double MicHigh { get; }
        public double MicClarity { get; }
        public double MicSignalScale { get; }
    }

    public static class EquipmentCatalog
    {
        public const string StarterPc="pc_starter", StarterMic="mic_budget",
            LegacyMic=StreamRules.MicrophoneProductId, NoCamera="camera_none", NoController="controller_none", NoMonitor="monitor_none", SecondMonitor="monitor_second_21";
        public static IReadOnlyList<EquipmentProduct> Items { get; }=Array.AsReadOnly(new[]
        {
            new EquipmentProduct(StarterPc,"Старый компьютер",EquipmentCategory.PC,0,0,
                "Исходный ПК. Можно играть и вести простой эфир; локальный видеопоток ограничен.",
                "Старый компьютер; встроенное игровое окно до 768×432 / 30 к/с; виртуальная камера до 256×144 / 15 к/с.",
                false,256,144,15,768,432,30),
            new EquipmentProduct("pc_creator","ПК Creator",EquipmentCategory.PC,1,119900,
                "Свежая бюджетная сборка для игр и трансляций. Больше разрешение локального окна.",
                "Core i5-12400F-класс · RTX 5060-класс 8 ГБ · 16 ГБ RAM · SSD 1 ТБ.",
                true,320,180,20,960,540,45),
            new EquipmentProduct("pc_performance","ПК Performance",EquipmentCategory.PC,2,327500,
                "Мощная игровая сборка. Более чёткое локальное окно и больше кадров при доступной мощности.",
                "Ryzen 7 7800X3D-класс · RTX 5070 Ti-класс 16 ГБ · 32 ГБ DDR5 · SSD 1 ТБ.",
                true,384,216,24,1280,720,60),
            new EquipmentProduct("pc_studio_ultra","ПК Studio Ultra",EquipmentCategory.PC,3,499900,
                "Игровая станция с 64 ГБ памяти. Выше предел локальных игровых и камерных источников; зрителей покупка не выдаёт.",
                "Ryzen 7 9800X3D-класс · RTX 5080-класс 16 ГБ · 64 ГБ DDR5 · SSD 2 ТБ.",
                true,448,252,27,1440,810,60),
            new EquipmentProduct("pc_flagship","ПК Flagship",EquipmentCategory.PC,4,2049900,
                "Флагманская станция с большим запасом возможностей виртуальной студии; покупки не дают гарантии аудитории.",
                "Ryzen 9 9950X3D-класс · RTX 5090-класс 32 ГБ · 96 ГБ RAM.",
                true,512,288,30,1600,900,60),

            new EquipmentProduct(NoCamera,"Без камеры",EquipmentCategory.Camera,0,0,
                "Видеовход отключён. Игровая сцена доступна.","Нет установленной камеры.",false),
            new EquipmentProduct("camera_hd","Веб-камера HD",EquipmentCategory.Camera,1,6990,
                "Компактная камера, крепление к монитору. Показывает только виртуальную комнату.",
                "Full HD-класс / 30 к/с; локальный источник до 256×144 / 15 к/с.",
                true,256,144,15),
            new EquipmentProduct("camera_4k","Веб-камера 4K",EquipmentCategory.Camera,2,16990,
                "Более детальная виртуальная картинка при достаточном ПК.",
                "4K-класс; локальный источник до 384×216 / 24 к/с.",
                true,384,216,24),
            new EquipmentProduct("camera_cinema","Камера Cinema",EquipmentCategory.Camera,3,99900,
                "Камера со сменной оптикой, настольное крепление и устройство захвата в комплекте.",
                "APS-C-класс · объектив · захват; локальный источник до 512×288 / 30 к/с.",
                true,512,288,30),

            new EquipmentProduct(StarterMic,"Стартовый микрофон",EquipmentCategory.Microphone,0,0,
                "Старое устройство. Узкий нормальный диапазон; при правильной настройке можно вести эфир.",
                "Вымышленный тестовый сигнал; нормальное усиление 46–66%.",
                false,micLow:.46,micHigh:.66,micClarity:.90,micSignalScale:1.28),
            new EquipmentProduct(LegacyMic,"Настольный МК-02",EquipmentCategory.Microphone,1,StreamRules.MicrophonePrice,
                "Бюджетный настольный USB-микрофон; широкий нормальный диапазон.",
                "USB-класс; нормальное усиление 31–80%.",
                true,micLow:.31,micHigh:.80,micClarity:1.0,micSignalScale:1.1),
            new EquipmentProduct("mic_broadcast","Микрофон Broadcast",EquipmentCategory.Microphone,2,39900,
                "Динамический микрофон для речи с более широким диапазоном настройки; качество зависит от игрока.",
                "USB/XLR-класс, кардиоидный; нормальное усиление 22–86%.",
                true,micLow:.22,micHigh:.86,micClarity:1.0,micSignalScale:1.02),

            new EquipmentProduct(NoController,"Без пульта",EquipmentCategory.Controller,0,0,
                "Сцены можно переключать программно; отдельного физического пульта нет.","Программные кнопки студии.",false),
            new EquipmentProduct(NoMonitor,"Один монитор",EquipmentCategory.Monitor,0,0,
                "На столе остаётся основной монитор.","Дополнительный экран не установлен.",false),
            new EquipmentProduct(SecondMonitor,"Дополнительный монитор 21,5″",EquipmentCategory.Monitor,1,6490,
                "Вынесите чат или окно студии на отдельный экран.","21,5″ • 16:9 • отдельный вход ПК; не влияет на доход."),
            new EquipmentProduct("controller_compact","Пульт Compact",EquipmentCategory.Controller,1,18900,
                "Три клавиши: игра, игра с камерой и ведущий. В режиме осмотра стола наведи взгляд на клавишу и нажми ЛКМ. Те же сцены бесплатно доступны в режиссёрской.",
                "15 клавиш-класс; быстрое переключение Game / PIP / Room.")
        });

        public static EquipmentProduct Get(string id)
        {foreach(var product in Items)if(product.Id==id)return product;return null;}
        public static string DefaultId(EquipmentCategory category)
        {
            switch(category)
            {
                case EquipmentCategory.PC:return StarterPc;
                case EquipmentCategory.Camera:return NoCamera;
                case EquipmentCategory.Microphone:return StarterMic;
                case EquipmentCategory.Controller:return NoController;
                case EquipmentCategory.Monitor:return NoMonitor;
                default:return null;
            }
        }
        public static bool IsDefault(string id)=>id==StarterPc||id==StarterMic||id==NoCamera||id==NoController||id==NoMonitor;
        public static StudioVideoSettings CameraFeed(string pcId,string cameraId)
        {
            var pc=Get(pcId);var camera=Get(cameraId);
            if(pc==null||pc.Category!=EquipmentCategory.PC||camera==null||camera.Category!=EquipmentCategory.Camera)
                return default;
            return new StudioVideoSettings(Math.Min(pc.RenderWidth,camera.RenderWidth),Math.Min(pc.RenderHeight,camera.RenderHeight),
                Math.Min(pc.FramesPerSecond,camera.FramesPerSecond));
        }
    }
}
