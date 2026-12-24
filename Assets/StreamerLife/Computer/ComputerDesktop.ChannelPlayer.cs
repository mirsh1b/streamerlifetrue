using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        int watchedCreator=-1,lastShowcase=-1;float watchNext;
        ContourStage guestArena;EquipmentPreviewStage guestBench;LocalChannelMatch guestMatch;
        bool watchUnavailable;
        static readonly string[] benchProducts={"camera_hd","mic_broadcast","controller_compact","camera_4k","monitor_second_21","pc_creator"};
        static readonly string[] subjectsNika={"Почему я оставила первый микрофон","Нужен ли второй монитор, когда только начинаешь?","Что первым менять в съёмной комнате?","Как сказать чату, что сегодня будет короткий эфир?"};
        static readonly string[] subjectsSova={"Как вернуть режим после ночного эфира?","Первый эфир без камеры","Когда чат молчит, нужно ли заполнять паузу?","История о первом зрителе"};
        void StopChannelMedia(){guestArena?.Dispose();guestArena=null;guestBench?.Dispose();guestBench=null;guestMatch=null;lastShowcase=-1;watchNext=0;watchUnavailable=false;}
        void BuildWatchedChannel()
        {
            var n=CreatorDirectory.ByIndex(watchedCreator);if(n==null){watchedCreator=-1;BuildChannelDirectory();return;}
            var header=ui.Label(portalContent,"Автор открытого эфира",2,0,604,50,n.Handle,27,true);
            ui.Button(portalContent,"Вернуться к каталогу",628,2,196,39,"Все каналы",()=>{watchedCreator=-1;RebuildPortal();});
            var mat=ui.Fill(portalContent,"Проигрыватель внутреннего канала",3,58,560,315,DeskPalette.Ink);
            var picture=DeskWidgets.Box(mat.transform,"Захват внутриигровой программы",0,0,560,315).gameObject.AddComponent<RawImage>();picture.raycastTarget=false;
            var notice=ui.Label(mat.transform,"Текст ведущего или состояние",18,76,522,162,"",22,true,DeskPalette.White,TextAnchor.MiddleCenter);
            var state=ui.Label(portalContent,"Статус передачи",581,63,238,46,"",17,true,DeskPalette.Mint);
            var topic=ui.Label(portalContent,"Что в эфире",581,118,239,162,"",18,false,DeskPalette.White,TextAnchor.UpperLeft);
            var fav=ui.Button(portalContent,"Отслеживать открытый канал",581,301,237,56,"",()=>{if(!career.SetFollowedCreator(n.Id,!career.Profile.FollowsCreator(n.Id)))Fail();else drawPortal?.Invoke();});
            drawPortal=()=>{
                bool live=career.GetCreatorPresence(n.Id)==CreatorPresence.Streaming;
                DeskWidgets.Set(fav.GetComponentInChildren<Text>(),career.Profile.FollowsCreator(n.Id)?"Не отслеживать":"Отслеживать");
                if(!live){StopChannelMedia();picture.enabled=false;DeskWidgets.Set(notice,"Автор сейчас не в эфире.");DeskWidgets.Set(state,"ОФЛАЙН");DeskWidgets.Set(topic,n.Title);return;}
                if(!seated||suspended||captured||!portalWanted||CoveredRect(portal)||!PrimaryFrameInView){guestArena?.Sleep();return;}
                if(Time.unscaledTime<watchNext)return;watchNext=Time.unscaledTime+(reduced ? .30f : .15f);
                DeskWidgets.Set(state,"ПРЯМОЙ ЭФИР");double minute=career.WorldMinutes;
                if(n.Category==1){
                    if(!watchUnavailable&&guestArena==null){try{guestArena=new ContourStage(transform,true);guestArena.SetSurfaceDemand(false,false);guestMatch=new LocalChannelMatch();}catch(Exception e){watchUnavailable=true;Debug.LogWarning("Канал: предпросмотр арены недоступен: "+e.Message);}}
                    if(guestArena==null){picture.enabled=false;DeskWidgets.Set(notice,"3D-предпросмотр недоступен.");DeskWidgets.Set(topic,n.Title);return;}
                    guestMatch.Observe(n.Index,minute);var match=guestMatch.Match;
                    if(match==null){picture.enabled=false;return;}
                    guestArena.Present(match,false,reduced);picture.texture=guestArena.Surface;picture.enabled=true;
                    DeskWidgets.Set(notice,"");DeskWidgets.Set(topic,"КОНТУР\n"+n.Title+"\n\nСчёт: "+match.Tags+":"+match.RivalTags+"\n"+(match.Done?"Раунд завершён.":"Раунд продолжается."));
                }else if(n.Category==3){
                    int seq=(int)((long)Math.Floor(minute/4)+n.Index)%benchProducts.Length;
                    if(lastShowcase!=seq){guestBench?.Dispose();guestBench=null;lastShowcase=seq;
                        try{guestBench=EquipmentPreviewStage.TryCreate(transform,benchProducts[seq],true);}catch(Exception e){Debug.LogWarning("Канал: модель недоступна: "+e.Message);}}
                    var item=EquipmentCatalog.Get(benchProducts[seq]);picture.texture=guestBench?.Surface;picture.enabled=picture.texture!=null;
                    DeskWidgets.Set(notice,picture.enabled?"":"Предпросмотр модели недоступен.");DeskWidgets.Set(topic,"СТОЛ АВТОРА\n"+(item?.Name??"Техника")+"\n\n"+(item?.Description??""));
                }else{
                    var notes=n.Id=="nika"?subjectsNika:subjectsSova;int choice=(int)((long)Math.Floor(minute/3)%notes.Length);
                    picture.enabled=false;DeskWidgets.Set(notice,notes[choice]);DeskWidgets.Set(topic,"ТЕКСТОВЫЙ ЭФИР\n"+n.Title+"\n\nКамера выключена. На экране тема разговора.");
                }
            };
        }
    }
}
