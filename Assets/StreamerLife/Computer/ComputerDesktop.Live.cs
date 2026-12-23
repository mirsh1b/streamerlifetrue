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
            var stats=ui.Label(body,"Зрители и таймер",0,0,594,48,"",20,true);
            var funds=ui.Label(body,"Счёт арены",608,0,501,47,"",16,true,DeskPalette.Mint,TextAnchor.MiddleRight);
            bool contour=s.Draft.FormatId=="contour";
            Button play=null,mods=null,mode=null;
            if(contour){
                ui.Fill(body,"Игровое окно",0,54,688,448,DeskPalette.Panel);
                smallSight=Display(body,"КОНТУР • источник эфира",0,54,688,332,true,false);
                arenaStats=ui.Label(body,"Счёт матча",12,389,664,40,"",16,true,DeskPalette.White);
                play=ui.Button(body,"Войти в арену",12,440,217,47,"Войти в матч",EnterMatch,true);
                mods=ui.Button(body,"Модули",240,440,185,47,"Модули",()=>{showModsFromLive=true;Show(Page.Modules);});
                mode=ui.Button(body,"Следующее лобби",436,440,239,47,"Сменить лобби",()=>{
                    int cap=ArenaRules.MaxLobby(career.ArenaWins);
                    if(round!=null&&!round.Done||cap==0)return;
                    lobby=(lobby+1)%(cap+1);round=null;preview=null;matchNotice="";
                    Cue("click");RefreshArena();ArenaLabels();Hint("Лобби: "+ContourMap.Name(lobby));
                });
            }
            var chat=DeskWidgets.Box(body,"Чат",702,54,410,448);ui.Fill(chat,"Фон",0,0,410,448,DeskPalette.Base);
            Section(chat,"ЧАТ ЭФИРА",12,5,385);
            var feed=new StreamChatView(ui,chat,12,39,386,111);scrollPage=feed.Page;
            ui.Fill(chat,"Перегородка",12,158,386,1,DeskPalette.Rim);
            var qheader=ui.Label(chat,"Запрос",12,164,386,31,"",15,true,DeskPalette.Iris);
            var qtext=ui.Label(chat,"Вопрос",12,198,386,68,"",17,false,DeskPalette.White,TextAnchor.UpperLeft);
            var answer=ui.Button(chat,"Ответ в чат",12,277,386,42,"Ответить   ·   F",TryAnswer);
            var mix=BuildMixer(chat,12,337,386,false);
            // Shared controls register first. Optional app children can then clean their own
            // focus order during a task/page rebuild without disturbing chat or mic controls.
            if(contour){BuildFullAim();preferredFocus=play;}
            else BuildFormatSource(s.Draft.FormatId);
            updatePage=()=>{
                var active=career.ActiveSession;if(active==null)return;
                DeskWidgets.Set(stats,"Зрители: "+active.Viewers+"    /    "+Timecode(active.ElapsedSeconds)+" из "+Timecode(active.DurationSeconds));
                if(contour){
                    DeskWidgets.Set(funds,"КОНТУР   /   "+career.ArenaCredits+" кр.   /   Победы: "+career.ArenaWins);
                    bool inMatch=round!=null&&!round.Done;
                    var text=play.GetComponentInChildren<Text>();
                    DeskWidgets.Set(text,inMatch?"Вернуться в матч":round==null?"Войти в матч":"Новый матч");
                    play.interactable=!stageUnavailable&&(inMatch||active.DurationSeconds-active.ElapsedSeconds>=ArenaRules.RoundSeconds+RoundBuffer);
                    mods.interactable=!inMatch;mode.interactable=!inMatch&&ArenaRules.MaxLobby(career.ArenaWins)>0;
                    DeskWidgets.Set(mode.GetComponentInChildren<Text>(),ArenaRules.MaxLobby(career.ArenaWins)==0?"Лобби: от 3 побед":"Сменить лобби");
                }else{DeskWidgets.Set(funds,OptionName(BroadcastRules.Formats,active.Draft.FormatId));formatView?.Refresh();}
                feed.Sync(active.Chat);
                var q=active.ActiveQuestion;answer.interactable=q!=null;
                DeskWidgets.Set(qheader,q==null?"ЗАПРОС ЗРИТЕЛЯ":q.Nick+"  ·  "+Math.Max(0,(int)Math.Ceiling(q.SecondsLeft))+" с");
                DeskWidgets.Set(qtext,q==null?"Здесь появится вопрос зрителя.":q.Text);
                if(q!=null&&q.Id!=lastQuestion){lastQuestion=q.Id;Cue("question");}
                mix();if(contour)ArenaLabels();
            };
            footerDefault=contour?"WASD: движение   •   ЛКМ: импульс   •   R: заряд   •   F: чат   •   Tab: курсор   •   Esc: пауза":"F: ответить зрителю   •   Esc: пауза   •   F2: вид монитора.";
        }

        private void TryAnswer()
        {
            if(page!=Page.Live||suspended||career.ActiveSession?.ActiveQuestion==null)return;
            string response=career.ActiveSession.ActiveQuestion.Reply;
            if(!career.AnswerQuestion()){Fail();return;}
            Cue("answer");Hint("Ты: "+response,4);Refresh();
        }
    }
}
