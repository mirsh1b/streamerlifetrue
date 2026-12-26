using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private int lastQuestion=-1;
        private void BuildLive()
        {
            var s=career.ActiveSession;
            if(s==null){Show(Page.Studio);return;}
            var stats=ui.Label(body,"Зрители и таймер",0,0,410,48,"",19,true);
            var funds=ui.Label(body,"Счёт арены",412,0,274,47,"",15,true,DeskPalette.Mint,TextAnchor.MiddleRight);
            bool free=s.IsFreeBroadcast;
            bool contour=free||s.UsesFps;
            bool gameVisible=s.UsesFps&&liveGameOpen;
            Button play=null,mods=null,mode=null;
            if(gameVisible){
                ui.Fill(body,"Игровое окно",0,54,688,448,DeskPalette.Panel);
                smallSight=Display(body,"КОНТУР • источник эфира",0,54,688,332,true,false);
                arenaStats=ui.Label(body,"Счёт матча",12,389,664,40,"",16,true,DeskPalette.White);
                play=ui.Button(body,"Войти в арену",12,440,178,47,"Войти в матч",EnterMatch,true);
                mods=ui.Button(body,"Модули",198,440,115,47,"Модули",()=>{showModsFromLive=true;Show(Page.Modules);});
                ui.Button(body,"Графика в эфире",321,440,139,47,"Графика",OpenGameGraphics);
                mode=ui.Button(body,"Следующее лобби",468,440,207,47,"Сменить лобби",()=>{
                    int cap=ArenaRules.MaxLobby(career.ArenaWins);
                    if(round!=null&&!round.Done||cap==0)return;
                    lobby=(lobby+1)%(cap+1);round=null;preview=null;matchNotice="";
                    Cue("click");RefreshArena();ArenaLabels();Hint("Лобби: "+ContourMap.Name(lobby));
                });
            } else if(contour) {
                ui.Fill(body,"Свободный эфир",0,54,688,448,DeskPalette.Base);
                ui.Fill(body,"Метка эфира",17,73,4,36,DeskPalette.Salmon);
                Section(body,"В ЭФИРЕ   /   "+s.Draft.Title,32,79,630);
                ui.Label(body,"Источник",28,136,631,80,"Общение со зрителями",30,true);
                ui.Label(body,"Пояснение",30,218,620,114,"Можно читать чат, общаться и открыть игру позже. Матч не начинается сам по себе.",19,false,DeskPalette.Soft);
                preferredFocus=ui.Button(body,"Открыть КОНТУР",28,398,632,56,"Открыть КОНТУР",OpenLiveGame,true);
                arenaStage?.Sleep();
            }
            if(gameVisible){
                if(free)ui.Button(body,"Убрать игровой источник",504,58,177,30,"Убрать игру",()=>{
                    if(round!=null&&!round.Done){Hint("Сначала закончи раунд, чтобы сохранить его результат.");return;}
                    if(!career.SetFreeStreamGame(false)){Fail();return;}
                    liveGameOpen=false;Capture(false);arenaStage?.Sleep();Show(Page.Live);
                });
                BuildFullAim();preferredFocus=play;
            }
            else if(!contour)BuildFormatSource(s.Draft.FormatId);
            updatePage=()=>{
                var active=career.ActiveSession;if(active==null)return;
                DeskWidgets.Set(stats,"Зрители: "+active.Viewers+"    /    "+Timecode(active.ElapsedSeconds)+(active.IsFreeBroadcast?"":" из "+Timecode(active.DurationSeconds)));
                if(gameVisible){
                    DeskWidgets.Set(funds,"КОНТУР   /   "+career.ArenaCredits+" кр.   /   Победы: "+career.ArenaWins);
                    bool inMatch=round!=null&&!round.Done;
                    var text=play.GetComponentInChildren<Text>();
                    DeskWidgets.Set(text,inMatch?"Вернуться в матч":round==null?"Войти в матч":"Новый матч");
                    play.interactable=!stageUnavailable&&(inMatch||active.DurationSeconds-active.ElapsedSeconds>=ArenaRules.RoundSeconds+RoundBuffer);
                    mods.interactable=!inMatch;mode.interactable=!inMatch&&ArenaRules.MaxLobby(career.ArenaWins)>0;
                    DeskWidgets.Set(mode.GetComponentInChildren<Text>(),ArenaRules.MaxLobby(career.ArenaWins)==0?"Лобби: от 3 побед":"Сменить лобби");
                }else{DeskWidgets.Set(funds,active.IsFreeBroadcast?"ОБЩЕНИЕ  /  БЕЗ ТАЙМЕРА":OptionName(BroadcastRules.Formats,active.Draft.FormatId));formatView?.Refresh();}
                if(gameVisible)ArenaLabels();
            };
            footerDefault=gameVisible?"WASD: движение   •   ЛКМ: импульс   •   R: заряд   •   F: чат   •   Tab: курсор   •   Esc: пауза":"F: ответить зрителю   •   Esc: пауза   •   F2: вид монитора.";
        }

        static string AnswerCaption(StreamSession live,string normal)
            =>live!=null&&!live.HostAtDesk?"Ведущий отошёл":live!=null&&live.ActiveQuestion!=null&&live.HostAnswerWaitSeconds>0?"Ответ через "+Math.Ceiling(live.HostAnswerWaitSeconds)+" с":normal;
        static bool CanAnswer(StreamSession live)=>live?.ActiveQuestion!=null&&live.HostAtDesk&&live.HostAnswerWaitSeconds<=0;
        private void TryAnswer()
        {
            if(!seated||suspended||StreamPaused||career.ActiveSession?.ActiveQuestion==null)return;
            if(!CanAnswer(career.ActiveSession)){Hint(AnswerCaption(career.ActiveSession,"Ответить"),3);return;}
            string response=career.ActiveSession.ActiveQuestion.Reply;
            if(!career.AnswerQuestion()){Fail();return;}
            Cue("answer");Hint("Ты: "+response,4);Refresh();
        }
    }
}
