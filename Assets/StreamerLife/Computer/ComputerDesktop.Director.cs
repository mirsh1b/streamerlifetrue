using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        Transform studioLens,studioSubject;
        StudioRoomFeed virtualFeed;
        RawImage gameFeed,hostFeed;
        Text videoState,qualityState,studioCounts,sourceLabel,encodeMode;
        // Values are clamped again to the selected, installed game PC and camera at draw time.
        int encoderHeight=>career.Profile.EncoderHeight;
        int encoderFps=>career.Profile.EncoderFps;
        int encoderKbps=>career.Profile.EncoderKbps;
        void SetEncoder(int height,int fps,int kbps){if(!career.SetEncoderSettings(height,fps,kbps))Fail();else RefreshDirector();}
        public void SetStudioCamera(Transform lens,Transform subject=null)
        {
            if(studioLens!=lens){virtualFeed?.Dispose();virtualFeed=null;}
            studioLens=lens;studioSubject=subject;
        }
        bool LensReady=>studioLens!=null&&studioLens.gameObject.activeInHierarchy;
        static int NextChoice(int n,int[] choices){int at=Array.IndexOf(choices,n);return choices[(at+1)%choices.Length];}
        static readonly int[] heights={180,360,540},rates={10,15,24},bitrates={400,1200,2500,4500};
        private void BuildDirector()
        {
            var canvas=DeskWidgets.Box(body,"Программный выход студии",0,0,664,505);
            ui.Fill(canvas,"Базовый фон",0,0,664,505,DeskPalette.Base);
            Section(canvas,"ВЕЩАТЕЛЬНАЯ   /   ВИДЕОМИКШЕР",14,7,630);
            var monitor=DeskWidgets.Box(canvas,"Предпросмотр композиции",12,46,640,360);
            ui.Fill(monitor,"Чёрный фон",0,0,640,360,DeskPalette.Ink);
            videoState=ui.Label(monitor,"Отсутствие источника",24,138,592,84,"",20,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
            gameFeed=DeskWidgets.Box(monitor,"Локальный кадр арены",0,0,640,360).gameObject.AddComponent<RawImage>();gameFeed.raycastTarget=false;
            hostFeed=DeskWidgets.Box(monitor,"Виртуальная вебкамера",0,0,640,360).gameObject.AddComponent<RawImage>();hostFeed.raycastTarget=false;
            sourceLabel=ui.Label(canvas,"Текущие источники",14,414,620,32,"",16,true);
            studioCounts=ui.Label(canvas,"Сводка эфира",14,452,628,39,"",15,false,DeskPalette.Soft);
            var rack=DeskWidgets.Box(body,"Управление источниками",676,0,436,505);
            ui.Fill(rack,"Фон",0,0,436,505,DeskPalette.Base);
            Section(rack,"СЦЕНЫ   /   ВЫХОД",14,7,401);
            var scenes=new[]{BroadcastScene.Game,BroadcastScene.PictureInPicture,BroadcastScene.Room};
            var names=new[]{"Игра","Игра + камера","Ведущий"};
            for(int i=0;i<scenes.Length;i++){
                var scene=scenes[i];var btn=ui.Button(rack,"Режиссёрская сцена "+i,12+i*139,45,133,40,names[i],()=>{
                    if(scene!=BroadcastScene.Game&&!LensReady){Hint("Установи камеру на игровой монитор.");return;}
                    if(!career.SetScene(scene)){Fail();return;}RefreshDirector();
                });
                btn.interactable=scene==BroadcastScene.Game||(LensReady&&career.Profile.CameraFeed.Available);
            }
            encodeMode=ui.Label(rack,"Кодировщик",13,94,409,41,"",16,true);
            ui.Button(rack,"Размер кадра",12,140,133,37,"Размер",()=>SetEncoder(NextChoice(encoderHeight,heights),encoderFps,encoderKbps));
            ui.Button(rack,"Частота кадров",151,140,133,37,"Частота",()=>SetEncoder(encoderHeight,NextChoice(encoderFps,rates),encoderKbps));
            ui.Button(rack,"Битрейт",290,140,133,37,"Битрейт",()=>SetEncoder(encoderHeight,encoderFps,NextChoice(encoderKbps,bitrates)));
            qualityState=ui.Label(rack,"Выход устройства",13,181,409,56,"",15,false,DeskPalette.Soft);
            var mix=BuildMixer(rack,13,244,409,false);
            ui.Fill(rack,"Разделитель",13,371,409,1,DeskPalette.Rim);
            var action=ui.Button(rack,"Пуск или остановка трансляции",12,391,411,49,career.ActiveSession==null?"Начать прямой эфир":"Управлять эфиром",()=>{
                if(career.ActiveSession==null){StartQuickStream();if(career.ActiveSession!=null)Show(Page.Director);}
                else Show(Page.Live);
            },true);
            ui.Button(rack,"Вернуться в пульт",12,451,411,39,"Открыть пульт",()=>Show(career.ActiveSession!=null?Page.Live:Page.Studio));
            preferredFocus=action;updatePage=()=>{mix();RefreshDirector();};
            footerDefault="Камера и звук существуют только в игре. Реальные устройства и сеть не используются.";
        }
        void CameraOutput(out int w,out int h,out int fps)
        {
            var cap=career.Profile.CameraFeed;
            fps=cap.Available?Math.Min(cap.FramesPerSecond,encoderFps):0;
            h=cap.Available?Math.Min(cap.Height,encoderHeight):0;
            w=cap.Available?Math.Min(cap.Width,h*16/9):0;
            // Simulated local encoder: a constrained budget reduces its actual texture resolution.
            if(fps>0&&w>0){float budget=encoderKbps*1000f/(fps*w*h);if(budget<.18f){float ratio=Mathf.Sqrt(budget/.18f);w=(int)(w*ratio);h=(int)(h*ratio);}}
            w=w/2*2;h=h/2*2;
        }
        void TickStudioCamera()
        {
            if(!seated||suspended||page!=Page.Director||appMinimized||career==null||!LensReady||!career.Profile.CameraEnabled){virtualFeed?.Sleep();return;}
            CameraOutput(out int w,out int h,out int fps);if(w<2||h<2||fps<1){virtualFeed?.Sleep();return;}
            if(virtualFeed==null)virtualFeed=new StudioRoomFeed(transform);
            virtualFeed.Request(studioLens,studioSubject,roomCamera,w,h,fps);
        }
        void RefreshDirector()
        {
            var p=career.Profile;var live=career.ActiveSession;
            var scene=p.SceneSelection;bool cam=p.CameraEnabled&&LensReady&&p.CameraFeed.Available&&scene!=BroadcastScene.Game;
            var g=live!=null&&live.UsesFps&&liveGameOpen?arenaStage?.Surface:null;
            gameFeed.texture=g;gameFeed.enabled=g!=null&&scene!=BroadcastScene.Room;
            var h=cam?virtualFeed?.Frame:null;hostFeed.texture=h;hostFeed.enabled=h!=null;
            bool pip=scene==BroadcastScene.PictureInPicture;
            hostFeed.rectTransform.anchoredPosition=pip?new Vector2(461,-250):Vector2.zero;
            hostFeed.rectTransform.sizeDelta=pip?new Vector2(166,93):new Vector2(640,360);
            DeskWidgets.Set(videoState,scene==BroadcastScene.Room?(cam?"Ожидание кадра игровой камеры":"Вебкамера не подключена"):"Нет игрового сигнала. Раунд можно открыть позже.");
            DeskWidgets.Set(sourceLabel,scene==BroadcastScene.Game?"ПРОГРАММА   /   ИГРОВОЙ ИСТОЧНИК":pip?"ПРОГРАММА   /   ИГРА И КАМЕРА":"ПРОГРАММА   /   ВЕДУЩИЙ");
            DeskWidgets.Set(studioCounts,live==null?"ОФЛАЙН    •    Фолловеры: "+p.Subscribers:(CoHost==null?"В ЭФИРЕ":"СОВМЕСТНО   /   "+CoHost)+"   "+Timecode(live.ElapsedSeconds)+"   •   Зрители: "+live.Viewers+"   •   Донаты: "+StreamRules.Rubles(live.GrossDonationsRubles));
            DeskWidgets.Set(encodeMode,encoderHeight+"p   /   "+encoderFps+" кадр/с   /   "+encoderKbps+" кбит/с");
            CameraOutput(out int width,out int height,out int freq);
            DeskWidgets.Set(qualityState,cam?"Выход игровой камеры: "+width+" × "+height+"   /   до "+freq+" кадр/с":p.CameraFeed.Available?"Камера не выведена в программу.":"Вебкамера не установлена. Эфир без неё доступен.");
        }
    }
}
