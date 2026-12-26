using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        string invitedPlayer;
        long invitedTicket;
        bool practiceRound,reportedPractice;
        bool InPractice=>page==Page.Practice&&career?.ActiveSession==null;
        void OpenOfflinePractice(string partner=null,long ticket=0)
        {
            if(career.ActiveSession!=null){Hint("Открой игровой источник текущего эфира.");return;}
            if(partner==null&&practiceRound&&invitedPlayer!=null&&!reportedPractice&&
                career.Profile.GetCreatorInvite(invitedPlayer)==CreatorInviteStage.AcceptedPlay&&career.Profile.CreatorInviteNumber(invitedPlayer)==invitedTicket&&career.Profile.CreatorSessionStarted(invitedPlayer))
            {partner=invitedPlayer;ticket=invitedTicket;}
            if(!practiceRound||partner!=invitedPlayer||ticket!=invitedTicket){
                Capture(false);round=null;preview=null;lobbyFeed.Reset();
                invitedPlayer=partner;invitedTicket=ticket;practiceRound=true;reportedPractice=false;posted=false;matchNotice="";
            }
            Show(Page.Practice);
        }
        string PracticePartnerName
        {
            get{foreach(var c in CreatorDirectory.All)if(c.Id==invitedPlayer)return c.Handle;return null;}
        }
        void BuildPractice()
        {
            Section(body,"КОНТУР   /   ЛОКАЛЬНАЯ ТРЕНИРОВКА",3,2,1100);
            ui.Label(body,"Соперник тренировки",4,39,1096,49,PracticePartnerName==null?"Свободная игра без трансляции":"Команда: ты и "+PracticePartnerName,26,true);
            smallSight=Display(body,"Локальная тренировочная арена",4,94,620,348,true,false);
            var panel=DeskWidgets.Box(body,"Условия практики",640,94,468,348);
            ui.Fill(panel,"Фон",0,0,468,348,DeskPalette.Base);
            ui.Label(panel,"Правила",14,8,436,87,PracticePartnerName==null?"Тренировка без эфира. Денег и зрителей за неё не начисляют.":"Каждый союзник двигается и набирает очки сам. Побеждает общий счёт, без ₽ и зрителей.",17,false,DeskPalette.Soft);
            arenaStats=ui.Label(panel,"Результат практики",14,100,437,98,"",17,true);
            var button=ui.Button(panel,"Начать тренировочный раунд",13,203,439,49,"Войти в матч",EnterMatch,true);
            var receipt=ui.Button(panel,"Сохранить совместный результат",13,271,439,44,"Повторить сохранение",SavePracticeReceipt);
            ui.Label(body,"Лимит тренировочной графики",4,452,620,41,"Настройки влияют на локальное игровое окно, не на результат раунда.",15,false,DeskPalette.Soft);
            ui.Button(body,"Графика тренировки",640,452,468,41,"Настройки графики",OpenGameGraphics);
            BuildFullAim();preferredFocus=button;
            updatePage=()=>{bool done=round!=null&&round.Done;bool closed=done&&invitedPlayer!=null&&reportedPractice;
                button.interactable=!closed&&!stageUnavailable;
                DeskWidgets.Set(button.GetComponentInChildren<UnityEngine.UI.Text>(),closed?"Совместный матч завершён":done?"Ещё раунд":round==null?"Войти в матч":"Вернуться в матч");
                receipt.gameObject.SetActive(done&&invitedPlayer!=null&&!reportedPractice);ArenaLabels();};
            footerDefault="WASD: движение   •   ЛКМ: игровой импульс   •   Tab: курсор   •   Esc: вернуться к столу.";
        }
        void SavePracticeReceipt()
        {
            if(!InPractice||round==null||!round.Done||invitedPlayer==null||reportedPractice)return;
            if(!CreatorPracticeReceipt.Record(career,invitedPlayer,invitedTicket,round)){Fail();return;}
            reportedPractice=true;Hint("Совместный результат сохранён в переписке.",5);
        }
    }
}
