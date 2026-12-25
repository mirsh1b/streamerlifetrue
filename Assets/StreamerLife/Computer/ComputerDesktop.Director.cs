using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        Transform studioLens;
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
            // The optional subject is retained for existing workstation integrations; it
            // must not become a moving look-at target for an already installed camera.
            studioLens=lens;
        }
        bool LensReady=>studioLens!=null&&studioLens.gameObject.activeInHierarchy;
        static int NextChoice(int n,int[] choices){int at=Array.IndexOf(choices,n);return choices[(at+1)%choices.Length];}
        static readonly int[] heights={180,360,540},rates={10,15,24},bitrates={400,1200,2500,4500};
        private void BuildDirector()
        {
            var canvas=DeskWidgets.Box(body,"Программный выход студии",0,0,664,505);
            DeskShellSkin.RoundedPanel(ui.Fill(canvas,"Базовый фон",0,0,664,505,DeskPalette.Hex(0x191e23)));
            Section(canvas,"ВЕЩАТЕЛЬНАЯ   /   ПРОГРАММНЫЙ ВЫХОД",14,7,490);
            ui.Label(canvas,"Индикатор программы",493,5,157,34,"ПРОГРАММА",14,true,DeskPalette.Peach,TextAnchor.MiddleRight);
            var monitor=DeskWidgets.Box(canvas,"Предпросмотр композиции",12,46,640,360);
            ui.Fill(monitor,"Чёрный фон",0,0,640,360,DeskPalette.Ink);
            videoState=ui.Label(monitor,"Отсутствие источника",24,138,592,84,"",20,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
            gameFeed=DeskWidgets.Box(monitor,"Локальный кадр арены",0,0,640,360).gameObject.AddComponent<RawImage>();gameFeed.raycastTarget=false;
            hostFeed=DeskWidgets.Box(monitor,"Виртуальная вебкамера",0,0,640,360).gameObject.AddComponent<RawImage>();hostFeed.raycastTarget=false;
            sourceLabel=ui.Label(canvas,"Текущие источники",14,414,620,32,"",16,true);
            studioCounts=ui.Label(canvas,"Сводка эфира",14,452,628,39,"",15,false,DeskPalette.Soft);
            var rack=DeskWidgets.Box(body,"Управление источниками",676,0,436,505);
            DeskShellSkin.RoundedPanel(ui.Fill(rack,"Фон",0,0,436,505,DeskPalette.Hex(0x23282e)));
            ui.Fill(rack,"Маркер режиссёрской",0,8,3,30,DeskPalette.Hex(0xc7d4da));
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
        bool PrimaryFrameInView=>!DirectSide&&MonitorFrameDemand.PotentiallyVisible(roomCamera,screenAnchor,.578f,.325125f,IsDirectMonitor);
        bool SideFrameInView=>HasSide&&(!IsDirectMonitor||DirectSide)&&MonitorFrameDemand.PotentiallyVisible(roomCamera,sideAnchor,.43928f,.247095f,DirectSide);
        bool ArenaFrameRequested=>(PrimaryFrameInView&&!appMinimized&&(captured||InPractice||page==Page.Live&&liveGameOpen||page==Page.Studio&&career.Profile.BroadcastDraft.FormatId=="contour"))||ProgramGameRequested;
        bool OwnChannelVisible=>portalWanted&&portal!=null&&portal.gameObject.activeInHierarchy&&portalTab==0&&!CoveredRect(portal)&&PrimaryFrameInView&&career?.ActiveSession!=null;
        bool ProgramVisible=>(page==Page.Director&&!appMinimized&&PrimaryFrameInView&&!CoveredRect(appWindow))||OwnChannelVisible||(SideFrameInView&&sideTab==2&&sideCanvas!=null&&sideCanvas.gameObject.activeInHierarchy&&career?.ActiveSession!=null);
        bool ProgramGameRequested=>!suspended&&ProgramVisible&&career.Profile.SceneSelection!=BroadcastScene.Room;
        void SyncProgramImage(RawImage game,RawImage host,Text notice,float w,float h,bool requireLive)
        {
            var p=career.Profile;var live=career.ActiveSession;
            bool on=!requireLive||live!=null;
            var scene=p.SceneSelection;
            Texture sceneImage=on&&live!=null&&live.UsesFps&&liveGameOpen&&scene!=BroadcastScene.Room?arenaStage?.Surface:null;
            Texture hostImage=on&&scene!=BroadcastScene.Game&&p.CameraEnabled&&LensReady&&p.CameraFeed.Available?virtualFeed?.Frame:null;
            game.texture=sceneImage;game.enabled=sceneImage!=null;
            host.texture=hostImage;host.enabled=hostImage!=null;
            bool inset=scene==BroadcastScene.PictureInPicture;
            host.rectTransform.sizeDelta=inset?new Vector2(w*.26f,h*.26f):new Vector2(w,h);
            host.rectTransform.anchoredPosition=inset?new Vector2(w*.72f,-h*.70f):Vector2.zero;
            DeskWidgets.Set(notice,!on?"Канал сейчас не в эфире.":scene==BroadcastScene.Room?(hostImage!=null?"":LensReady?"Ожидание кадра игровой камеры.":"Вебкамера не подключена."):(sceneImage!=null?"":"Нет игрового сигнала. Раунд можно открыть позже."));
        }
        void TickStudioCamera()
        {
            if(suspended||career==null||!ProgramVisible||!LensReady||!career.Profile.CameraEnabled||career.Profile.SceneSelection==BroadcastScene.Game){virtualFeed?.Sleep();return;}
            CameraOutput(out int w,out int h,out int fps);if(w<2||h<2||fps<1){virtualFeed?.Sleep();return;}
            if(virtualFeed==null)virtualFeed=new StudioRoomFeed(transform);
            virtualFeed.Request(studioLens,roomCamera,w,h,fps);
        }
        void RefreshDirector()
        {
            var p=career.Profile;var live=career.ActiveSession;
            var scene=p.SceneSelection;bool cam=p.CameraEnabled&&LensReady&&p.CameraFeed.Available&&scene!=BroadcastScene.Game;
            bool pip=scene==BroadcastScene.PictureInPicture;
            SyncProgramImage(gameFeed,hostFeed,videoState,640,360,false);
            DeskWidgets.Set(sourceLabel,scene==BroadcastScene.Game?"ПРОГРАММА   /   ИГРОВОЙ ИСТОЧНИК":pip?"ПРОГРАММА   /   ИГРА И КАМЕРА":"ПРОГРАММА   /   ВЕДУЩИЙ");
            DeskWidgets.Set(studioCounts,live==null?"ОФЛАЙН    •    Фолловеры: "+p.Subscribers:(CoHost==null?"В ЭФИРЕ":"СОВМЕСТНО   /   "+CoHost)+"   "+Timecode(live.ElapsedSeconds)+"   •   Зрители: "+live.Viewers+"   •   Донаты: "+StreamRules.Rubles(live.GrossDonationsRubles));
            DeskWidgets.Set(encodeMode,encoderHeight+"p   /   "+encoderFps+" кадр/с   /   "+encoderKbps+" кбит/с");
            CameraOutput(out int width,out int height,out int freq);
            DeskWidgets.Set(qualityState,cam?"Выход игровой камеры: "+width+" × "+height+"   /   до "+freq+" кадр/с":p.CameraFeed.Available?"Камера не выведена в программу.":"Вебкамера не установлена. Эфир без неё доступен.");
        }
    }
}
