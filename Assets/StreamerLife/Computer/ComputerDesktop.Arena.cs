using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private ContourStage arenaStage;
        private ContourRound round,preview;
        private double arenaClock;
        private int lobby,roundCount,focusFrame;
        private bool posted,captured,stageUnavailable;
        private string matchNotice;
        private const double RoundBuffer=1.0;
        private readonly ContourLobbyFeed lobbyFeed=new ContourLobbyFeed();
        private Text lobbyComment;
        private RectTransform fullView;
        private Text fullStats,fullQuestion,arenaStats,fullEnergy;
        private ContourTelemetry fullMeter;
        private ContourReticle smallSight,fullSight;
        private bool showModsFromLive;
        private float lookSensitivity=1.8f;
        public void SetLookSensitivity(float value){lookSensitivity=Mathf.Clamp(value,.3f,4f);}
        public bool WantsPointerLock=>captured&&seated&&!suspended&&(page==Page.Live||InPractice);
        public event Action PointerLockChanged;

        private void Capture(bool on)
        {
            on=on&&seated&&!suspended&&(page==Page.Live||InPractice)&&round!=null&&!round.Done;
            if(captured==on)return;
            captured=on;focusFrame=Time.frameCount;UpdateArenaDemand();
            if(fullView!=null){fullView.gameObject.SetActive(on);if(on)fullView.SetAsLastSibling();}
            if(chatWindow!=null)SyncChatWindow();if(portal!=null)SyncPortal();if(messenger!=null)SyncMessenger();
            if(on)Deselect();
            PointerLockChanged?.Invoke();
        }
        private void ResetArena()
        {
            Capture(false);practiceRound=false;reportedPractice=false;invitedPlayer=null;invitedTicket=0;round=null;preview=null;lobbyFeed.Reset();arenaClock=0;roundCount=0;posted=false;matchNotice="";
            lobby=Mathf.Clamp(lobby,0,ArenaRules.MaxLobby(career.ArenaWins));
        }
        private string EquippedArenaPcId=>career?.Profile.EquippedEquipmentId(EquipmentCategory.PC)??EquipmentCatalog.StarterPc;
        private void UpdateArenaDemand()=>arenaStage?.SetSurfaceDemand(EquippedArenaPcId,captured,IsDirectMonitor&&!DirectSide,career?.Profile.GameQualityHeight??0);
        private bool ReadyStage()
        {
            if(arenaStage!=null){UpdateArenaDemand();return true;}
            if(stageUnavailable||!seated)return false;
            try{arenaStage=new ContourStage(transform,pcId:EquippedArenaPcId,requestedHeight:career?.Profile.GameQualityHeight??0);UpdateArenaDemand();return true;}
            catch(Exception e){stageUnavailable=true;Debug.LogError("Не удалось открыть КОНТУР: "+e.Message);return false;}
        }
        private ContourRound CurrentMap()
        {
            if(round!=null)return round;
            if(preview==null||preview.Map.Tier!=lobby)preview=new ContourRound(121,lobby,career.ArenaLevel);
            return preview;
        }
        private void EnterMatch()
        {
            if((page!=Page.Live&&!InPractice)||suspended)return;
            if(!ReadyStage()){Hint("Не удалось загрузить 3D-арену. Проверь ресурсы игры.",5);return;}
            var s=career.ActiveSession;if(s==null&&!InPractice)return;
            if(InPractice&&invitedPlayer!=null&&round!=null&&round.Done){SavePracticeReceipt();return;}
            if(InPractice&&invitedPlayer!=null&&(career.Profile.GetCreatorInvite(invitedPlayer)!=CreatorInviteStage.AcceptedPlay||
                career.Profile.CreatorInviteNumber(invitedPlayer)!=invitedTicket||!career.Profile.CreatorSessionStarted(invitedPlayer))){
                Hint("Совместная заявка уже не активна. Открой переписку.");return;
            }
            if(round==null||round.Done){
                if(s!=null&&s.DurationSeconds-s.ElapsedSeconds<ArenaRules.RoundSeconds+RoundBuffer){
                    Hint("До конца эфира меньше одного раунда. Новый матч можно начать в следующем эфире.",4);return;
                }
                lobby=Mathf.Clamp(lobby,0,ArenaRules.MaxLobby(career.ArenaWins));
                round=new ContourRound(unchecked((s==null?(int)(12527+invitedTicket):s.Seed)+4513*(++roundCount)),lobby,career.ArenaLevel,InPractice?invitedPlayer:null,InPractice?invitedTicket:0);
                lobbyFeed.Begin(round,lobby,InPractice?PracticePartnerName:null);
                posted=false;arenaClock=s?.ElapsedSeconds??0;matchNotice="";Cue("click");
            }
            Capture(true);RefreshArena();
        }

        // GameFlow advances the stream once. Consume its active-time change, never wall clock.
        private void TickArena(bool acceptInput=true)
        {
            var s=career.ActiveSession;
            if((s==null&&!InPractice)||suspended||page==Page.Pause||page==Page.RetrySave)return;
            bool playingHere=(page==Page.Live||InPractice)&&!appMinimized;
            bool previewHere=ArenaFrameRequested;
            // Keep logical actions tied to the real broadcast clock even with another app on top.
            // A hidden app never captures input or renders unless a visible program monitor needs it.
            if(InPractice&&!playingHere)return;
            var r=round;
            bool letGo=acceptInput&&Input.GetKeyDown(KeyCode.Tab)&&captured;
            if(letGo)Capture(false);
            if(r==null||(r.Done&&posted)){if(previewHere)RefreshArena();else arenaStage?.Sleep();return;}
            double elapsed=InPractice?Math.Min(.1,Time.unscaledDeltaTime):Math.Max(0,s.ElapsedSeconds-arenaClock);if(s!=null)arenaClock=s.ElapsedSeconds;
            if(acceptInput&&playingHere&&captured&&Time.frameCount!=focusFrame){
                r.Look(Input.GetAxisRaw("Mouse X")*lookSensitivity,Input.GetAxisRaw("Mouse Y")*lookSensitivity);
                if(Input.GetMouseButton(1))r.AssistFocus(Math.Min(.08,elapsed));
                if(Input.GetKeyDown(KeyCode.R))r.ReloadNow();
                if(Input.GetKeyDown(KeyCode.Space))r.Jump();
                double mx=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
                double mz=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
                r.Advance(elapsed,mx,mz);
                bool shot=Input.GetMouseButtonDown(0)||(r.Level(ArenaUpgrade.AutoPulse)>0&&Input.GetMouseButton(0));
                if(shot&&!r.Done){
                    var p=r.Fire();
                    if(p.Fired){
                        arenaStage?.Pulse(r,p,reduced);
                        bool recorded=InPractice||career.RecordFpsShot(p.Hit,p.Tagged,p.Precision);
                        if(!recorded)Debug.LogWarning("КОНТУР: запись импульса отклонена правилами студии.");
                        Cue(p.Hit?"tag":"pulse");
                        if(p.Hit){smallSight?.Hit(p.Tagged);fullSight?.Hit(p.Tagged);}
                        lobbyFeed.Pulse(r,p);
                    }
                }
            }else r.Advance(elapsed,0,0);
            if(r.Done&&!posted){
                if(InPractice){
                    posted=true;matchNotice=r.Teammate==null?(r.Won?"Победа":r.Tags==r.RivalTags?"Ничья":"Поражение")+"   "+r.Tags+":"+r.RivalTags:
                        (r.TeamWon?"Победа команды":r.TeamTags==r.RivalTags?"Ничья команды":"Команда уступила")+"  "+r.TeamTags+":"+r.RivalTags+"\nТы: "+r.PlayerTags+" · Союзник: "+r.FriendTags+" · Действий: "+r.PartnerActions;
                    SavePracticeReceipt();lobbyFeed.End(r);Capture(false);Cue(r.Won?"round-win":"round-loss");RefreshArena();return;
                }
                posted=true;int before=career.ArenaCredits,priorFinish=ArenaRules.UnlockedFinish(career.ArenaWins);bool ok=career.RecordFpsRound(r.Won,lobby);
                string outcome=r.Won?"Победа":r.Tags==r.RivalTags?"Ничья":"Поражение";
                matchNotice=ok?outcome+"   "+r.Tags+":"+r.RivalTags+"   /   +"+(career.ArenaCredits-before)+" кр.":"Раунд завершён без зачёта.";
                int afterFinish=ArenaRules.UnlockedFinish(career.ArenaWins);
                if(ok&&afterFinish>priorFinish)matchNotice+="   /   Открыто: "+FinishNames[afterFinish];
                lobbyFeed.End(r);Capture(false);Cue(r.Won?"round-win":"round-loss");Hint(matchNotice,5);
            }
            if(previewHere)RefreshArena();else arenaStage?.Sleep();
        }

        private void RefreshArena()
        {
            if(suspended||arenaStage==null)return;
            if(!ArenaFrameRequested||(!seated&&career.ActiveSession==null)){arenaStage.Sleep();return;}
            UpdateArenaDemand();
            var r=CurrentMap();arenaStage.SetFinish(career.ArenaFinish);arenaStage.Present(r,round==null,reduced,captured);
            if(smallSight!=null)smallSight.Sync(arenaStage,r,captured,reduced);
            if(fullSight!=null&&captured)fullSight.Sync(arenaStage,r,true,reduced);
        }
        private void ArenaLabels()
        {
            var s=career.ActiveSession;if(s==null&&!InPractice)return;
            string info=round==null?"Лобби: "+ContourMap.Name(lobby)+"   /   Боты: "+CurrentMap().Map.BotCount
                :round.Done?matchNotice:round.Teammate!=null?"Команда: "+round.TeamTags+":"+round.RivalTags+"   /   "+Mathf.CeilToInt((float)round.Remaining)+" с"+"\nТы: "+round.PlayerTags+" · Союзник: "+round.FriendTags+" · Действий: "+round.PartnerActions:
                "Счёт "+round.Tags+":"+round.RivalTags+"   /   "+Mathf.CeilToInt((float)round.Remaining)+" с   /   Заряд: "+round.Cells;
            DeskWidgets.Set(arenaStats,info);
            if(captured){
                DeskWidgets.Set(lobbyComment,lobbyFeed.Latest);
                DeskWidgets.Set(fullStats,round.Teammate!=null?"КОМАНДА   "+round.TeamTags+":"+round.RivalTags+"   ·   Ты: "+round.PlayerTags+"   ·   Друг: "+round.FriendTags+"   ·   "+Mathf.CeilToInt((float)round.Remaining)+" с":"КОНТУР    "+round.Tags+":"+round.RivalTags+"   /   "+Mathf.CeilToInt((float)round.Remaining)+" с"+(InPractice?"   /   Тренировка":"   /   Зрители: "+s.Viewers));
                fullMeter?.Sync(round);
                string energy=round.Reload>0?"Зарядка: "+round.Reload.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" с":round.Cells==0?"R: зарядить":"Заряд: "+round.Cells+"/"+round.CellCapacity;
                DeskWidgets.Set(fullEnergy,energy+"    /    Щит: "+round.Shield+"%");
                var q=s?.ActiveQuestion;
                DeskWidgets.Set(fullQuestion,InPractice?(round.Teammate==null?"Локальная игра без эфира.":PracticePartnerName+" · "+(round.Teammate.Active?"в игре, щит "+round.Teammate.Shield+"%":"возрождается")+" · Действий: "+round.PartnerActions):q==null?"Канал открыт. Здесь появится вопрос зрителя.":q.Nick+": "+q.Text+"   "+AnswerCaption(s,"[F] ответить"));
            }
        }
        private ContourReticle Display(Transform p,string name,float x,float y,float width,float height,bool clickable,bool overlayAim)
        {
            var holder=ui.Fill(p,name,x,y,width,height,DeskPalette.Ink);
            float w=Mathf.Min(width,height*(16f/9)),h=w*9f/16f;
            var box=DeskWidgets.Box(holder.transform,"Изображение", (width-w)*.5f,(height-h)*.5f,w,h);
            var view=box.gameObject.AddComponent<RawImage>();view.raycastTarget=clickable;
            if(ReadyStage()){view.texture=arenaStage.Surface;if(ArenaFrameRequested)arenaStage.Present(CurrentMap(),round==null,reduced);else arenaStage.Sleep();}
            else {
                view.color=DeskPalette.Base;
                if(stageUnavailable)ui.Label(box,"Нет 3D",10,8,w-20,h-16,"3D-арена недоступна: проверь ресурсы игры.",17,true);
            }
            if(clickable){var touch=box.gameObject.AddComponent<ContourScreenInput>();touch.Press=EnterMatch;}
            var gfx=DeskWidgets.Box(box,"Сетка",0,0,w,h).gameObject.AddComponent<ContourReticle>();
            gfx.raycastTarget=false;if(arenaStage!=null)gfx.Sync(arenaStage,CurrentMap(),overlayAim,reduced);
            return gfx;
        }
        private void BuildFullAim()
        {
            fullView=DeskWidgets.Box(pageRoot,"Игровой фокус",0,0,1152,648);
            ui.Fill(fullView,"Поглощение клика",0,0,1152,648,DeskPalette.Ink).raycastTarget=true;
            fullSight=Display(fullView,"Арена в фокусе",0,0,1152,648,false,true);
            ui.Fill(fullView,"Верхний индикатор",0,0,1152,46,new Color(.06f,.075f,.10f,.9f));
            fullStats=ui.Label(fullView,"Статистика матча",16,1,628,44,"",18,true);
            ui.Label(fullView,"Управление видом",655,1,477,44,"F2: вид монитора    Tab: курсор    Esc: пауза",15,true,DeskPalette.White,TextAnchor.MiddleRight);
            ui.Fill(fullView,"Реплика лобби",690,52,448,65,new Color(.06f,.075f,.10f,.76f));
            lobbyComment=ui.Label(fullView,"Бот лобби",696,53,433,61,"",15,false,DeskPalette.White,TextAnchor.MiddleRight);
            ui.Fill(fullView,"Полоса чата",0,580,1152,68,new Color(.06f,.075f,.10f,.90f));
            fullQuestion=ui.Label(fullView,"Запрос",18,582,646,64,"",17,true);
            fullEnergy=ui.Label(fullView,"Заряд и щит",701,581,430,30,"",15,true);
            fullMeter=DeskWidgets.Box(fullView,"Телеметрия инструмента",702,619,428,17).gameObject.AddComponent<ContourTelemetry>();fullMeter.raycastTarget=false;
            fullView.gameObject.SetActive(captured);
        }

        private void BuildModules()
        {
            bool live=career.ActiveSession!=null;
            Section(body,"КОНТУР  /  ВНУТРИИГРОВЫЕ МОДУЛИ",10,0,750);
            Title(body,"Модификаторы",10,25,685);
            ui.Button(body,"Коллекция",490,28,212,43,"Расцветки",()=>{previewFinish=career.ArenaFinish;Cue("click");Show(Page.Finishes);});
            ui.Label(body,"Кредиты",739,18,360,50,career.ArenaCredits+" кр. арены",20,true,DeskPalette.Mint,TextAnchor.MiddleRight);
            string[] notes={"ПКМ слегка подтягивает прицел к цели.","Увеличивает ширину игрового импульса.",
                "Показывает метки ближайших соперников.","Повышает скорость движения по карте.",
                "Удерживай ЛКМ для повторных импульсов.","Помечает соперника за близким укрытием."};
            bool safe=round==null||round.Done||!live;
            for(int i=0;i<ArenaRules.UpgradeCount;i++){
                var kind=(ArenaUpgrade)i;int rank=career.ArenaLevel(kind),cost=ArenaRules.UpgradeCost(kind,rank);
                float y=91+i*66;ui.Fill(body,"Строка "+i,0,y,1112,61,i%2==0?DeskPalette.Panel:DeskPalette.Base);
                ui.Label(body,"Модуль",12,y+2,238,57,ArenaRules.UpgradeName(kind),17,true);
                ui.Label(body,"Описание",258,y+1,489,57,notes[i],16,false,DeskPalette.Soft);
                ui.Label(body,"Ранг",752,y+1,86,57,rank+" / "+ArenaRules.MaxUpgradeLevel,16,true);
                bool can=safe&&cost>0&&career.ArenaCredits>=cost;
                var b=ui.Button(body,"Купить "+kind,843,y+8,254,45,cost<=0?"Максимум":cost+" кр.",()=>{
                    if(!career.PurchaseArenaUpgrade(kind)){Fail();return;}
                    Cue("upgrade");preview=null;Show(Page.Modules);Hint("Улучшено: "+ArenaRules.UpgradeName(kind));
                },can);
                b.interactable=can;
            }
            footerDefault="Кредиты дают за победы в арене. Это не рубли и не донаты. Доступные кнопки покупки подсвечены.";
        }
    }

    internal sealed class ContourScreenInput : MonoBehaviour,IPointerClickHandler
    {
        internal Action Press;
        public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)Press?.Invoke();}
    }
}
