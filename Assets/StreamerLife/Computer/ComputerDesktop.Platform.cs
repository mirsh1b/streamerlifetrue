using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Floating application: source, stream timer and other windows are not rebuilt when opening it.
    public sealed partial class ComputerDesktop
    {
        RectTransform portal,portalContent;bool portalWanted;int portalTab,moderationPage;
        Vector2 portalPos=new Vector2(71,-54);
        Action drawPortal;
        static readonly string[] portalTabs={"Канал","Чат","Модерация","Аналитика","Каталог","Предложения","Зрители"};
        void OpenPortal()
        {
            if(!seated||suspended||page==Page.RetrySave)return;
            portalWanted=true;
            if(portal==null)BuildPortal();
            SyncPortal();portal.SetAsLastSibling();RefreshWindowGates();Cue("click");
        }
        void DetachPortal(){if(portal!=null)portal.SetParent(viewport,false);}
        void SyncPortal()
        {
            if(portal==null)return;
            if(portal.parent!=pageRoot)portal.SetParent(pageRoot,false);
            bool shown=portalWanted&&!captured&&page!=Page.RetrySave&&page!=Page.Pause;
            portal.gameObject.SetActive(shown);if(!shown)StopChannelMedia();PortalFocus(shown);
            if(shown){portal.SetAsLastSibling();drawPortal?.Invoke();}
            RefreshWindowGates();
        }
        void PortalFocus(bool add)
        {
            if(ui==null||portal==null)return;
            ui.FocusOrder.RemoveAll(v=>!v||v.transform.IsChildOf(portal));
            if(add)foreach(var c in portal.GetComponentsInChildren<Selectable>())if(c!=null)ui.Add(c);
        }
        void DropPortal()
        {
            StopChannelMedia();watchedCreator=-1;publicDraft="";publicChatOwner=null;
            if(portal!=null){PortalFocus(false);portal.gameObject.SetActive(false);Destroy(portal.gameObject);}
            portal=null;portalContent=null;drawPortal=null;portalWanted=false;portalTab=moderationPage=0;
        }
        void BuildPortal()
        {
            portal=BuildAppWindow(pageRoot,"ВОЛНА   /   ПЛАТФОРМА",portalPos.x,-portalPos.y,1010,490,false);
            portal.GetComponentInChildren<DeskWindowDrag>().Configure(portal,p=>portalPos=p,this);
            ChromeButton(portal,"Развернуть платформу",841,3,46,25,15,portal.GetComponent<DeskWindowPose>().Toggle);
            ChromeButton(portal,"Свернуть платформу",894,3,46,25,14,()=>{portalWanted=false;SyncPortal();});
            ChromeButton(portal,"Закрыть платформу",947,3,53,25,16,()=>{DropPortal();Deselect();RefreshWindowGates();});
            ui.Fill(portal,"Навигация",1,33,145,456,DeskPalette.Hex(0x201b27));
            ui.Label(portal,"Марка платформы",12,42,123,42,"ВОЛНА",22,true,DeskPalette.Hex(0xc8b3e8));
            ui.Fill(portal,"Линия раздела",13,89,119,1,DeskPalette.Rim);
            for(int i=0;i<portalTabs.Length;i++){
                int tab=i;
                ui.Button(portal,"Платформа "+portalTabs[i],9,96+i*50,127,43,i==5?"Партнёры":portalTabs[i],()=>{portalTab=tab;watchedCreator=-1;if(tab==5){OpenOffers();return;}RebuildPortal();});
            }
            RebuildPortal();
        }
        void RebuildPortal()
        {
            StopChannelMedia();if(portalContent!=null){PortalFocus(false);portalContent.gameObject.SetActive(false);Destroy(portalContent.gameObject);}
            portalContent=DeskWidgets.Box(portal,"Страница платформы",157,53,838,393);
            drawPortal=null;
            switch(portalTab){
                case 0:BuildOwnChannel();break;case 1:BuildChannelChat();break;case 2:BuildModeration();break;
                case 3:BuildPublicAnalytics();break;case 4:if(watchedCreator>=0)BuildWatchedChannel();else BuildChannelDirectory();break;case 5:BuildChannelPartnerships();break;default:BuildChannelCommunity();break;
            }
            drawPortal?.Invoke();PortalFocus(true);RefreshWindowGates();
        }
        void BuildOwnChannel()
        {
            var title=ui.Label(portalContent,"Название выпуска",2,0,825,42,"",25,true);
            var preview=ui.Fill(portalContent,"Публичная программа канала",3,51,480,270,DeskPalette.Ink);
            var note=ui.Label(preview.transform,"Состояние публичного видео",14,69,452,132,"",18,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
            var game=DeskWidgets.Box(preview.transform,"Игра в эфире канала",0,0,480,270).gameObject.AddComponent<RawImage>();game.raycastTarget=false;
            var host=DeskWidgets.Box(preview.transform,"Ведущий в эфире канала",0,0,480,270).gameObject.AddComponent<RawImage>();host.raycastTarget=false;
            var state=ui.Label(portalContent,"Статус канала",502,49,323,59,"",18,true,DeskPalette.Iris);
            var counts=ui.Label(portalContent,"Аудитория",502,112,323,116,"",16,true);
            var money=ui.Label(portalContent,"Донаты отдельно",502,230,323,89,"",16,false,DeskPalette.Soft);
            ui.Button(portalContent,"Открыть чат канала",3,333,346,46,"Читать чат",()=>{portalTab=1;RebuildPortal();});
            ui.Button(portalContent,"Открыть эфирный пульт",366,333,451,46,"Режиссёрская",()=>{portalWanted=false;SyncPortal();Show(Page.Director);});
            drawPortal=()=>{
                var s=career.ActiveSession;var p=career.Profile;SyncProgramImage(game,host,note,480,270,true);
                DeskWidgets.Set(title,s==null?"Мой канал":s.Draft.Title+(CoHost==null?"":"  ·  соведущий: "+CoHost));
                DeskWidgets.Set(state,s==null?"СЕЙЧАС НЕ В ЭФИРЕ":"ПРЯМОЙ ЭФИР   /   "+Timecode(s.ElapsedSeconds)+(s.HostAtDesk?(s.UsesFps?"  /  Игры":"  /  Студия"):"  /  Ведущий отошёл"));
                DeskWidgets.Set(counts,s==null?"Фолловеры: "+p.Subscribers+"\nПлатные подписки: "+p.PaidSubscribers:"Онлайн: "+s.Viewers+"\nПик: "+s.PeakViewers+"\nФолловеры: +"+s.NewSubscribers+"\nПлатные: "+s.PaidSubscribers);
                DeskWidgets.Set(money,s==null?"Баланс платформы: "+StreamRules.Rubles(p.PendingDonations):"Донаты: "+StreamRules.Rubles(s.GrossDonationsRubles)+"\nПлатные подписки: "+StreamRules.Rubles(s.GrossPaidSubscriptionsRubles)+" (до комиссии)");
            };
        }
        string publicDraft="";
        StreamSession publicChatOwner;
        void BuildChannelChat()
        {
            var feed=new StreamChatView(ui,portalContent,2,41,824,184);
            var info=ui.Label(portalContent,"Статус чата",2,1,824,36,"",19,true);
            var chatBody=portalContent.Find("Лента сообщений");
            var bg=ui.Fill(portalContent,"Публичное сообщение ведущего",2,239,623,44,DeskPalette.Deep);bg.raycastTarget=true;
            var txt=ui.Label(bg.transform,"Текст ведущего",9,1,605,42,"",17);txt.horizontalOverflow=HorizontalWrapMode.Overflow;
            var field=bg.gameObject.AddComponent<InputField>();field.textComponent=txt;field.targetGraphic=bg;field.lineType=InputField.LineType.SingleLine;
            field.characterLimit=160;field.customCaretColor=true;field.caretColor=DeskPalette.White;ui.Add(field);
            field.placeholder=ui.Label(bg.transform,"Пример публичной реплики",9,1,605,42,"Написать в чат канала…",17,false,DeskPalette.Soft);
            if(ReferenceEquals(publicChatOwner,career.ActiveSession))field.SetTextWithoutNotify(publicDraft);
            field.onValueChanged.AddListener(v=>publicDraft=v);
            var status=ui.Label(portalContent,"Обратная связь чата",2,286,824,32,"",14,false,DeskPalette.Soft);
            Action post=()=>{
                if(string.IsNullOrWhiteSpace(field.text))return;
                if(!career.SendChannelMessage(field.text)){DeskWidgets.Set(status,career.LastError);return;}
                field.text=publicDraft="";DeskWidgets.Set(status,"Сообщение опубликовано.");drawPortal?.Invoke();
            };
            var send=ui.Button(portalContent,"Отправить в эфир",637,239,189,44,"Отправить",post);
            field.onEndEdit.AddListener(_=>{if(!field.wasCanceled&&string.IsNullOrEmpty(Input.compositionString)&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)))post();});
            var reply=ui.Button(portalContent,"Ответ на вопрос платформы",2,329,406,46,"Ответить зрителю",TryAnswer);
            ui.Button(portalContent,"Перейти к банам",421,329,405,46,"Модерация",()=>{portalTab=2;RebuildPortal();});
            drawPortal=()=>{
                var live=career.ActiveSession;bool active=live!=null;
                if(!ReferenceEquals(live,publicChatOwner)){publicChatOwner=live;publicDraft="";field.SetTextWithoutNotify("");DeskWidgets.Set(status,"");}
                if(chatBody!=null)chatBody.gameObject.SetActive(active);
                DeskWidgets.Set(info,active?"Чат идёт в прямом эфире":"Чат закрыт: эфир ещё не идёт.");
                field.interactable=active;send.interactable=active&&!string.IsNullOrWhiteSpace(field.text);
                reply.interactable=CanAnswer(live);DeskWidgets.Set(reply.GetComponentInChildren<Text>(),AnswerCaption(live,"Ответить зрителю"));
                if(active)feed.Sync(live.Chat);
            };
        }
        readonly List<int> memberIds=new List<int>(64);
        void BuildModeration()
        {
            var title=ui.Label(portalContent,"Правила модерации",0,0,827,47,"",20,true);
            int[] rowIds={-1,-1,-1,-1};var labels=new Text[4];var actions=new Button[4];
            for(int i=0;i<4;i++){
                int index=i;var y=57+i*63;
                ui.Fill(portalContent,"Строка зрителя",1,y,823,57,DeskPalette.Base);
                labels[i]=ui.Label(portalContent,"Участник",14,y+4,545,49,"",18,true);
                actions[i]=ui.Button(portalContent,"Изменить блокировку "+i,568,y+8,247,41,"",()=>{
                    int id=rowIds[index];if(id<0)return;
                    if(!career.SetChatBan(id,!career.Profile.IsChatBanned(id))){Fail();return;}
                    drawPortal?.Invoke();refreshChat?.Invoke();RefreshCompanion();
                });
            }
            var prev=ui.Button(portalContent,"Предыдущие участники",1,330,210,43,"Назад",()=>{moderationPage=Math.Max(0,moderationPage-1);drawPortal?.Invoke();});
            var next=ui.Button(portalContent,"Следующие участники",217,330,210,43,"Дальше",()=>{moderationPage++;drawPortal?.Invoke();});
            drawPortal=()=>{
                memberIds.Clear();foreach(var b in career.Profile.BannedChatViewerIds)memberIds.Add(b);
                var s=career.ActiveSession;if(s!=null)for(int j=s.Chat.Count-1;j>=0;j--){int id=s.Chat[j].ViewerId;if(id>=0&&!memberIds.Contains(id))memberIds.Add(id);}
                int pages=Math.Max(1,(memberIds.Count+3)/4);moderationPage=Math.Min(moderationPage,pages-1);
                DeskWidgets.Set(title,memberIds.Count==0?"Пока нет авторов сообщений или блокировок.":"Авторы сообщений и заблокированные    /    "+(moderationPage+1)+" из "+pages);
                prev.interactable=moderationPage>0;next.interactable=moderationPage+1<pages;
                for(int i=0;i<4;i++){
                    int ix=moderationPage*4+i;int id=ix<memberIds.Count?memberIds[ix]:-1;rowIds[i]=id;
                    bool banned=id>=0&&career.Profile.IsChatBanned(id);actions[i].gameObject.SetActive(id>=0);
                    DeskWidgets.Set(labels[i],id<0?"":StreamRules.ViewerNickname(id)+(banned?"   /   заблокирован":""));
                    if(id>=0)DeskWidgets.Set(actions[i].GetComponentInChildren<Text>(),banned?"Снять блокировку":"Заблокировать");
                }
            };
        }
        void BuildPublicAnalytics()
        {
            ui.Label(portalContent,"Заголовок аналитики",1,0,825,57,"Аналитика канала",27,true);
            var ledger=DeskShellSkin.RoundedPanel(ui.Fill(portalContent,"Фактический журнал канала",2,67,405,230,DeskPalette.Base));
            var facts=ui.Label(ledger.transform,"Статистика карьеры",13,7,380,214,"",18,false,DeskPalette.White,TextAnchor.UpperLeft);
            var latest=DeskShellSkin.RoundedPanel(ui.Fill(portalContent,"Последний выпуск",419,67,405,230,DeskPalette.Base));
            var recent=ui.Label(latest.transform,"Наблюдаемые визиты",13,7,379,214,"",18,false,DeskPalette.White,TextAnchor.UpperLeft);
            ui.Button(portalContent,"Из платформы в дневник",1,305,825,47,"Открыть дневник эфиров",()=>{portalWanted=false;SyncPortal();Show(Page.Journal);});
            drawPortal=()=>{var p=career.Profile;var last=p.History.Count==0?null:p.History[0];
                DeskWidgets.Set(facts,string.Join("\n",new[]{"За карьеру","Эфиров: "+p.CompletedStreams,"В эфире: "+ClockHours(p.TotalStreamSeconds),"Донаты: "+StreamRules.Rubles(p.TotalGrossDonations),"Платные подписки: "+StreamRules.Rubles(p.TotalGrossPaidSubscriptions),"Прямые договоры: "+StreamRules.Rubles(p.DirectIncomeRubles)}));
                DeskWidgets.Set(recent,last==null?"Истории пока нет.":string.Join("\n",new[]{"ПОСЛЕДНИЙ ВЫПУСК №"+last.Id,"Пик: "+last.PeakViewers,"Визиты из рекомендаций: "+last.RecommendedVisits,"Фолловеры после визита: "+last.RecommendationFollows,"Визиты не равны числу уникальных людей."}));};
        }
        int category;int selectedCreator=-1;
        void BuildChannelDirectory()
        {
            var detail=ui.Label(portalContent,"Профиль автора",4,256,815,82,"",17,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            for(int i=0;i<5;i++){
                int which=i;
                ui.Button(portalContent,"Категория "+i,3+i*165,3,159,36,i==4?"Избранное":CreatorDirectory.Categories[i],()=>{category=which;selectedCreator=-1;RebuildPortal();},category==i);
            }
            var dm=ui.Button(portalContent,"Написать автору",4,346,263,38,"Личные сообщения",()=>{if(selectedCreator>=0)OpenMessenger(selectedCreator);});
            var follow=ui.Button(portalContent,"Отслеживать выбранный канал",277,346,266,38,"",()=>{
                var n=CreatorDirectory.ByIndex(selectedCreator);if(n==null)return;
                if(!career.SetFollowedCreator(n.Id,!career.Profile.FollowsCreator(n.Id))){Fail();return;}
                if(category==4&&!career.Profile.FollowsCreator(n.Id)){selectedCreator=-1;RebuildPortal();}else drawPortal?.Invoke();
            });
            var watch=ui.Button(portalContent,"Смотреть выбранный канал",550,346,270,38,"Открыть эфир",()=>{if(selectedCreator<0)return;watchedCreator=selectedCreator;RebuildPortal();});
            int row=0;
            foreach(var npc in CreatorDirectory.All){
                if(category==4?!career.Profile.FollowsCreator(npc.Id):category!=0&&category!=npc.Category)continue;
                var n=npc;
                int col=row%2,y=55+(row/2)*65;row++;
                ui.Button(portalContent,"Канал "+n.Id,4+col*415,y,400,55,n.Handle+"    ·    "+CreatorDirectory.Categories[n.Category],()=>{selectedCreator=n.Index;drawPortal?.Invoke();});
            }
            drawPortal=()=>{
                var n=CreatorDirectory.ByIndex(selectedCreator);dm.interactable=watch.interactable=follow.interactable=n!=null;
                DeskWidgets.Set(follow.GetComponentInChildren<Text>(),n!=null&&career.Profile.FollowsCreator(n.Id)?"Не отслеживать":"Отслеживать");
                DeskWidgets.Set(detail,n==null?(category==4&&row==0?"Пока нет избранных каналов. Выбери автора в каталоге и нажми «Отслеживать».":"Открой канал, чтобы посмотреть автора и его формат. Все авторы существуют внутри игры."):n.Handle+"   •   "+PresenceWord(career.GetCreatorPresence(n.Id))+"   /   "+n.Title+"\n"+n.Bio);};
        }
    }
    internal sealed class CreatorChannel
    {
        internal readonly string Id,Handle,Title,Bio;internal readonly int Category,Index;
        internal CreatorChannel(int ix,string id,string name,int category,string title,string bio){Index=ix;Id=id;Handle=name;Category=category;Title=title;Bio=bio;}
    }
    internal static class CreatorDirectory
    {
        internal static readonly string[] Categories={"Все","Игры","Общение","Техника"};
        internal static readonly CreatorChannel[] All={
            new CreatorChannel(0,"nika","Ника в кадре",2,"Будни на съёмной","У неё нет студии: стол, плед и тихие разговоры. Ценит соведущих, которые дают собеседнику договорить."),
            new CreatorChannel(1,"kub","Куб",1,"До третьей победы","Разбирает дуэли и повторяет неудачные раунды. Не любит, когда партнёр пропадает в середине матча."),
            new CreatorChannel(2,"sova","Сова на проводе",2,"Ночная смена","Неспешный разговорный канал. Отвечает не сразу, зато запоминает вопросы зрителей."),
            new CreatorChannel(3,"grom","Гром без клипа",1,"Один раунд, одна идея","Играет короткими сериями; в совместном эфире предпочитает сначала обсудить план."),
            new CreatorChannel(4,"lenta","Лента и паяльник",3,"Чиню старый сетап","Проверяет недорогую периферию и показывает ошибки настройки. Берёт партнёра на сравнительные тесты."),
            new CreatorChannel(5,"senya","Сеня на кухне",3,"Сборка на сдачу","Собирает компьютеры с барахолки. Любит точные цифры и не обещает чудес от дешёвых деталей.")};
        internal static CreatorChannel ByIndex(int ix)=>ix>=0&&ix<All.Length?All[ix]:null;
    }
}
