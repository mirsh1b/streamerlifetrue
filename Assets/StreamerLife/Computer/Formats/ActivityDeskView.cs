using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // The existing Live page owns the right-side actual chat, mixer, stream timer and settlement.
    // This view owns only the left-hand source area, 688x448, and never advances a simulation clock.
    internal sealed class ActivityDeskView : IDeskFormatView
    {
        private readonly string formatId;
        private DeskFormatContext context;
        private RectTransform root, taskRoot;
        private Text clock, result;
        private readonly Text[] captions=new Text[2],indicators=new Text[2];
        private readonly Button[] inspect=new Button[2],play=new Button[2],choose=new Button[2];
        private readonly Image[][] waveform=new Image[2][];
        private WorkshopAudioBank audio;
        private WorkshopPreviewSpeaker speaker;
        private int lastId=-1,shownInspect=-1,shownOutcomeCount=-1,lastRemaining=-1;
        private bool suspended,available,lastComplete;
        internal ActivityDeskView(string id){formatId=id;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            DeskFormatBridge.Register("sound_workshop",()=>new ActivityDeskView("sound_workshop"));
            DeskFormatBridge.Register("result_review",()=>new ActivityDeskView("result_review"));
            DeskFormatBridge.Register("channel_questions",()=>new ActivityDeskView("channel_questions"));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DeskFormatBridge.ProbeJourney=FormatProbeJourney.Run;
#endif
        }
        private IFormatActivity Activity=>context?.Career?.ActiveSession?.FormatActivity;
        private bool Interactive=>!suspended&&available&&context?.Interactive?.Invoke()==true;
        public void Mount(DeskFormatContext c)
        {
            context=c;root=DeskWidgets.Box(c.Host,"Локальный источник формата",0,0,688,448);
            c.UI.Fill(root,"Фон",0,0,688,448,DeskPalette.Base);
            string title=formatId=="sound_workshop"?"ЗВУКОВАЯ МАСТЕРСКАЯ":formatId=="result_review"?"РАЗБОР РЕЗУЛЬТАТА":"ВОПРОСЫ КАНАЛУ";
            c.UI.Label(root,"Название формата",12,4,490,28,title,17,true,DeskPalette.Iris);
            clock=c.UI.Label(root,"Окно ответа",490,4,185,28,"",15,true,DeskPalette.Soft,TextAnchor.MiddleRight);
            result=c.UI.Label(root,"Счёт решений",12,416,664,26,"",15,true,DeskPalette.Soft);
            try
            {
                if(formatId=="sound_workshop") {audio=new WorkshopAudioBank();if(!audio.AllClipsValid())throw new InvalidOperationException("Не импортирован полный набор учебных PCM звуков.");speaker=WorkshopPreviewSpeaker.Create(root);}
                available=true;
            }
            catch(InvalidOperationException ex)
            {
                available=false; c.Hint?.Invoke("Локальные материалы этой активности недоступны.");
                Debug.LogError(ex.Message);
            }
            Refresh();
        }
        private void ClearTask()
        {
            if(taskRoot)
            {
                // The parent's keyboard focus list must never accumulate stale task controls.
                foreach(var control in taskRoot.GetComponentsInChildren<Selectable>(true))context.UI.FocusOrder.Remove(control);
                taskRoot.gameObject.SetActive(false);UnityEngine.Object.Destroy(taskRoot.gameObject);
            }
            taskRoot=null;
            Array.Clear(captions,0,captions.Length);Array.Clear(indicators,0,indicators.Length);
            Array.Clear(inspect,0,inspect.Length);Array.Clear(play,0,play.Length);Array.Clear(choose,0,choose.Length);Array.Clear(waveform,0,waveform.Length);
        }
        private void BuildTask(FormatTask task)
        {
            speaker?.Stop();ClearTask();
            shownInspect=shownOutcomeCount=lastRemaining=-1;
            taskRoot=DeskWidgets.Box(root,"Действия формата",0,34,688,378);
            if(!available||task==null)
            {
                context.UI.Label(taskRoot,"Статус ожидания",16,65,652,175,
                    !available?"Нет локальных материалов. Заверши эфир через общую паузу.":
                    Activity?.IsComplete==true?"Активность завершена. Можно ответить в чате или закончить эфир через общую паузу.":
                    formatId=="channel_questions"?"Пока нет реального вопроса зрителя. Чат может оставаться пустым: аудитория небольшая.":"Нет открытого окна ответа.",21,true,DeskPalette.Soft,TextAnchor.MiddleCenter);
                return;
            }
            var ui=context.UI;
            ui.Label(taskRoot,"Суть момента",12,0,664,26,task.Title,19,true);
            ui.Label(taskRoot,"Задача",12,28,664,61,task.Prompt,17,false,DeskPalette.White,TextAnchor.UpperLeft);
            ui.Label(taskRoot,"Факты и критерий",12,89,664,55,task.Evidence,15,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            for(int i=0;i<2;i++)
            {
                int option=i;var item=task.Options[i];float x=i==0?12:350;
                ui.Fill(taskRoot,"Карточка выбора "+i,x,145,326,195,DeskPalette.Panel);
                bool sound=task.RequiresComparison&&!string.IsNullOrEmpty(item.ClipId);
                if(sound)
                {
                    ui.Label(taskRoot,"Имя варианта",x+8,148,310,25,item.Label,17,true);
                    waveform[i]=new Image[48];
                    for(int bin=0;bin<48;bin++)
                    {
                        waveform[i][bin]=ui.Fill(taskRoot,"Фактический PCM "+bin,x+10+bin*6.28f,199,4.2f,1,DeskPalette.Rim);
                    }
                    indicators[i]=ui.Label(taskRoot,"Измерения",x+8,211,310,37,"Сравнить по показателям",13,false,DeskPalette.Soft,TextAnchor.MiddleLeft);
                    captions[i]=ui.Label(taskRoot,"Подпись сигнала",x+8,248,310,46,"Описание откроется после прослушки или просмотра.",14,false,DeskPalette.White,TextAnchor.UpperLeft);
                    play[i]=ui.Button(taskRoot,"Послушать "+item.Label,x+7,299,157,36,"Послушать",()=>Inspect(task.Id,option,true));
                    inspect[i]=ui.Button(taskRoot,"Без звука "+item.Label,x+170,299,149,36,"Без звука",()=>Inspect(task.Id,option,false));
                }
                else
                {
                    ui.Label(taskRoot,"Ответ "+i,x+12,154,302,63,item.Label,18,true,DeskPalette.White,TextAnchor.UpperLeft);
                    ui.Label(taskRoot,"Подтверждённый контекст "+i,x+12,221,302,110,item.Evidence,15,false,DeskPalette.Soft,TextAnchor.UpperLeft);
                }
                choose[i]=ui.Button(taskRoot,"Выбрать "+item.Label,x,344,326,33,sound?"Выбрать "+(i==0?"A":"B"):"Выбрать ответ",()=>Choose(task.Id,option),true);
            }
        }
        private void Inspect(int task,int option,bool listen)
        {
            if(!Interactive||!context.Career.InspectFormatOption(task,option))return;
            var active=Activity;
            if(listen&&active?.Current?.Id==task)
            {
                var clip=audio?.Clip(active.Current.Options[option].ClipId);
                if(!speaker||!speaker.Play(clip))context.Hint?.Invoke("Звук недоступен или выключен. Измерения и подписи содержат то же задание.");
            }
            else speaker?.Stop();
            Refresh();
        }
        private void Choose(int task,int option)
        {
            if(!Interactive||!context.Career.ChooseFormatOption(task,option))return;
            speaker?.Stop();var a=Activity;
            if(a!=null&&a.Outcomes.Count>0)context.Hint?.Invoke(a.Outcomes[a.Outcomes.Count-1].Feedback);
            Refresh();
        }
        public void Refresh()
        {
            if(!root||context==null)return;var a=Activity;var task=a?.Current;
            int id=task?.Id??0;bool complete=a?.IsComplete??false;
            if(lastId!=id||lastComplete!=complete){lastId=id;lastComplete=complete;BuildTask(task);}
            if(a==null){DeskWidgets.Set(clock,"Эфир завершён");DeskWidgets.Set(result,"Окно источника закрыто.");speaker?.Stop();return;}
            int remaining=Math.Max(0,(int)Math.Ceiling(task==null?a.DurationSeconds-a.ElapsedSeconds:a.SecondsLeft));
            if(remaining!=lastRemaining){lastRemaining=remaining;DeskWidgets.Set(clock,a.IsComplete?"Источник завершён":task==null?"Ждём вопрос: "+remaining+" с":"Ответ: "+remaining+" с");}
            int outcomeCount=a.Outcomes.Count,mask=a.InspectedMask;
            if(outcomeCount!=shownOutcomeCount)
            {
                shownOutcomeCount=outcomeCount;
                DeskWidgets.Set(result,"Решений: "+a.Answered+"  ·  точных: "+a.Correct+"  ·  пропущено: "+a.Missed);
            }
            // In-place caption/waveform update, no object allocations or rebuilding the UI each frame.
            if(task!=null && shownInspect!=mask)
            {
                shownInspect=mask;
                for(int i=0;i<2;i++)if(captions[i])
                {
                    bool known=(mask&(1<<i))!=0;var m=audio?.Find(task.Options[i].ClipId);
                    DeskWidgets.Set(captions[i],known?task.Options[i].Evidence:"Сравни A и B: звук или измерения.");
                    DeskWidgets.Set(indicators[i],known&&m!=null?m.Readout():"Показатели пока скрыты");
                    for(int j=0;j<waveform[i].Length;j++)
                    {
                        float height=known&&m!=null?Mathf.Max(1f,Mathf.Clamp01(m.wave[j]/.62f)*30f):1f;
                        var bar=waveform[i][j];bar.color=known?DeskPalette.Soft:DeskPalette.Rim;
                        bar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
                        var position=bar.rectTransform.anchoredPosition;position.y=-195f+height*.5f;bar.rectTransform.anchoredPosition=position;
                    }
                }
            }
            bool live=Interactive,answered=false;
            if(task!=null&&a.Outcomes.Count>0)answered=a.Outcomes[a.Outcomes.Count-1].TaskId==task.Id;
            if(!live||answered)speaker?.Stop();
            for(int i=0;i<2;i++)
            {
                if(play[i])play[i].interactable=live&&!answered;
                if(inspect[i])inspect[i].interactable=live&&!answered;
                if(choose[i])choose[i].interactable=live&&a.CanChoose;
            }
        }
        public void SetSuspended(bool value){suspended=value;if(value)speaker?.Stop();Refresh();}
        public bool HandleEscape(){speaker?.Stop();return false;}
        public void Unmount(){speaker?.Stop();ClearTask();if(root){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}root=null;context=null;speaker=null;audio=null;}
    }
}
