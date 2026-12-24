using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private string draftTitle,draftFormat,draftGoal;
        private bool resetDraftView=true,draftDirty;
        private Text draftCount,draftFormatNote,draftSummary;
        private InputField titleField;

        private void OpenDraft()
        {
            if(career.ActiveSession!=null)return;
            LoadDraft();Cue("click");Show(Page.Draft);
        }
        private void LoadDraft()
        {
            BroadcastDraft saved=career.Profile.BroadcastDraft;
            draftTitle=saved.Title;draftFormat=saved.FormatId;draftGoal=saved.GoalId;
            resetDraftView=false;draftDirty=false;
            if(!HasFormat(draftFormat)){draftFormat="contour";draftDirty=true;}
        }
        private bool CommitDraft()
        {
            if(resetDraftView)return true;
            if(!draftDirty)return true;
            if(!career.SetBroadcastDraft(draftTitle,draftFormat,draftGoal)){Fail();return false;}
            LoadDraft();return true;
        }
        private void StartDraft()
        {
            if(!CanUseFormat(draftFormat,out string reason)){Hint(reason,5);return;}
            if(!CommitDraft())return;
            BeginDeskStream(false);
        }
        private void StartQuickStream()=>BeginDeskStream(true);
        private void BeginDeskStream(bool free)
        {
            // Optional planning only: the player can always launch with the previously saved
            ///default title and no goal. Preparing an editorial draft is never a requirement.
            if(!free&&!CanUseFormat(career.Profile.BroadcastDraft.FormatId,out string reason)){OpenDraft();Hint(reason,5);return;}
            FlushGain();
            if(!(free?career.StartFreeStream(title:career.Profile.BroadcastDraft.Title):career.StartStream())){Fail();return;}
            liveGameOpen=!free&&career.ActiveSession.UsesFps;
            Cue("start");wasLive=true;lastQuestion=-1;ResetArena();Show(Page.Live);
        }
        private static string OptionName(System.Collections.Generic.IReadOnlyList<BroadcastOption> list,string id)
        {
            foreach(var option in list)if(option.Id==id)return option.Name;
            return "Формат прежней версии";
        }
        private static string OptionDescription(System.Collections.Generic.IReadOnlyList<BroadcastOption> list,string id)
        {
            foreach(var option in list)if(option.Id==id)return option.Description;
            return "Описание недоступно.";
        }
        private void BuildDraft()
        {
            if(resetDraftView)LoadDraft();
            Section(body,"РЕДАКЦИЯ  /  ЧЕРНОВИК №"+(career.Profile.CompletedStreams+1),0,0,734);
            Title(body,"Подготовка выпуска",0,25,738);
            ui.Button(body,"Черновик отменить",787,29,150,40,"Отменить",()=>{
                resetDraftView=true;draftDirty=false;Show(Page.Studio);Hint("Изменения не сохранены. Эфир не начат.");
            });
            ui.Button(body,"Черновик сохранить",948,29,164,40,"Сохранить",()=>{
                if(!CommitDraft())return;
                Show(Page.Studio);Hint("Черновик сохранён. Эфир ещё не начался.");
            });
            var left=DeskWidgets.Box(body,"План выпуска",0,88,653,410);
            ui.Fill(left,"Фон",0,0,653,410,DeskPalette.Base);
            Section(left,"01   /   НАЗВАНИЕ И ФОРМАТ",16,7,623);
            ui.Label(left,"Подпись названия",16,36,616,32,"Название эфира",17,true);
            var inputField=ui.Fill(left,"Название черновика",16,72,621,62,DeskPalette.Panel);
            inputField.raycastTarget=true;
            var text=ui.Label(inputField.transform,"Название",10,2,601,58,"",20,true,DeskPalette.White);
            text.horizontalOverflow=HorizontalWrapMode.Overflow;text.resizeTextForBestFit=false;
            titleField=inputField.gameObject.AddComponent<InputField>();titleField.textComponent=text;
            titleField.targetGraphic=inputField;titleField.lineType=InputField.LineType.SingleLine;
            titleField.characterLimit=BroadcastRules.MaxTitleLength;titleField.text=draftTitle;
            titleField.customCaretColor=true;titleField.caretColor=DeskPalette.White;
            var focus=inputField.gameObject.AddComponent<DeskFocusMark>();focus.Initialize(false);
            ui.Add(titleField);
            draftCount=ui.Label(left,"Длина заголовка",358,137,279,28,"",14,false,DeskPalette.Soft,TextAnchor.MiddleRight);
            titleField.onValueChanged.AddListener(value=>{draftTitle=value;draftDirty=true;UpdateDraftLabels();});
            Section(left,"ДОСТУПНЫЕ ФОРМАТЫ",16,164,618);
            int i=0;
            foreach(var option in BroadcastRules.Formats){
                if(!HasFormat(option.Id))continue;
                var choice=option;float x=16+(i%2)*315,y=200+(i/2)*34;
                bool available=CanUseFormat(option.Id,out string reason);
                var b=ui.Button(left,"Формат "+option.Id,x,y,306,31,available?option.Name:option.Name+" · нет данных",()=>{
                    if(!available){DeskWidgets.Set(draftFormatNote,reason);Hint(reason,5);return;}
                    if(draftFormat!=choice.Id){draftFormat=choice.Id;
                        if(!BroadcastRules.IsGoalAvailable(draftFormat,draftGoal))draftGoal="none";
                        draftDirty=true;Cue("click");Show(Page.Draft);}
                    
                },draftFormat==option.Id&&available);
                if(!available){var note=b.gameObject.AddComponent<DeskHoverInfo>();note.Reveal=()=>DeskWidgets.Set(draftFormatNote,reason);}
                b.interactable=true;i++;
            }
            draftFormatNote=ui.Label(left,"Описание формата",16,301,620,48,"",16,false,DeskPalette.Soft);
            var startButton=ui.Button(left,"Запустить черновик",16,354,621,45,"Начать эфир",StartDraft,true);
            startButton.interactable=CanUseFormat(draftFormat,out _);preferredFocus=startButton.interactable?(Selectable)startButton:back;

            var right=DeskWidgets.Box(body,"Цель выпуска",670,88,442,410);
            ui.Fill(right,"Фон",0,0,442,410,DeskPalette.Base);
            Section(right,"02   /   НЕОБЯЗАТЕЛЬНЫЙ ПЛАН",15,7,415);
            int row=0;
            foreach(var option in BroadcastRules.GoalsForFormat(draftFormat)){
                var choice=option;float y=43+row++*63;
                var b=ui.Button(right,"Цель "+option.Id,14,y,414,61,"",()=>{
                    if(draftGoal!=choice.Id){draftGoal=choice.Id;draftDirty=true;Cue("click");Show(Page.Draft);}
                });
                var tones=b.colors;tones.normalColor=choice.Id==draftGoal?DeskPalette.Deep:DeskPalette.Panel;b.colors=tones;
                ui.Label(b.transform,"Цель",16,0,384,23,option.Name,18,true);
                ui.Label(b.transform,"Условие",16,23,384,38,option.Description,14,false,DeskPalette.Soft);
                if(choice.Id==draftGoal)ui.Fill(b.transform,"Выбрана",0,0,3,61,DeskPalette.White);
            }
            draftSummary=ui.Label(right,"Отметка выбранной цели",15,363,411,39,"",15,false,DeskPalette.Soft);
            UpdateDraftLabels();
            footerDefault="План не обязателен и не даёт денег. Черновик можно сохранить и закрыть, не начиная эфир.";
        }
        private void UpdateDraftLabels()
        {
            DeskWidgets.Set(draftCount,(draftTitle?.Length??0)+" / "+BroadcastRules.MaxTitleLength);
            DeskWidgets.Set(draftFormatNote,CanUseFormat(draftFormat,out string reason)?OptionDescription(BroadcastRules.Formats,draftFormat):reason);
            DeskWidgets.Set(draftSummary,draftGoal=="none"?"Свободная игра, без задания.":"Личный план. Без наград и штрафов.");
        }
    }
}
