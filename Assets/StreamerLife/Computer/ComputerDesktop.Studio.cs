using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private void BuildStudio()
        {
            var p=career.Profile;
            Section(body,"РАБОЧЕЕ МЕСТО  /  РЕЖИССЁРСКИЙ ПУЛЬТ",0,0,665);
            ui.Label(body,"Заголовок",0,28,508,51,"Эфирная студия",31,true);
            if(DeskBrowserBridge.Create!=null)ui.Button(body,"Открыть браузер",507,32,151,35,"Браузер",OpenBrowser);
            ui.Button(body,"Прогресс канала",692,2,420,32,"Канал: "+TierName(p.Tier),()=>{Cue("click");Show(Page.Career);});
            long minutes=p.TotalStreamSeconds/60;
            ui.Label(body,"Опыт",690,36,422,35,p.Subscribers+" "+AudienceNoun(p.Subscribers)+"   /   "+(minutes/60)+" ч "+(minutes%60)+" мин в эфире",16,false,DeskPalette.Soft,TextAnchor.MiddleRight);
            var program=DeskWidgets.Box(body,"Окно источника",0,85,668,407);
            ui.Fill(program,"Подложка",0,0,668,407,DeskPalette.Base);
            ui.Fill(program,"Индекс источника",0,0,668,30,DeskPalette.Panel);
            ui.Label(program,"Источник",13,0,333,30,"01   /   ИГРОВОЙ ЗАХВАТ",13,true,DeskPalette.White);
            ui.Label(program,"Локальная сцена",354,0,301,30,"ПРЕДПРОСМОТР",12,true,DeskPalette.Soft,TextAnchor.MiddleRight);
            bool contour=p.BroadcastDraft.FormatId=="contour"||!HasFormat(p.BroadcastDraft.FormatId);
            if(contour) {
                Display(program,"Предпросмотр КОНТУРА",0,30,494,277.875f,false,false);
                var sidebar=DeskWidgets.Box(program,"Паспорт игры",499,30,169,278);
                ui.Label(sidebar,"Игра",8,5,157,48,"КОНТУР",22,true);
                ui.Label(sidebar,"Карточка источника",8,53,152,91,"Дуэль с ботом. Победа даёт кредиты.",16,false,DeskPalette.Soft,TextAnchor.UpperLeft);
                ui.Fill(sidebar,"Деление",9,148,146,1,DeskPalette.Rim);
                ui.Label(sidebar,"Раунд",8,158,150,55,"Раунд: "+ArenaRules.RoundSeconds+" с",17,true);
                ui.Button(sidebar,"Модули арены",6,217,152,44,"Модули",()=>{showModsFromLive=false;Cue("click");Show(Page.Modules);});
            }else{
                Section(program,"СОХРАНЁННЫЙ ФОРМАТ",18,51,625);
                ui.Label(program,"Формат",18,91,625,72,OptionName(BroadcastRules.Formats,p.BroadcastDraft.FormatId),28,true);
                ui.Label(program,"Назначение",18,169,625,111,OptionDescription(BroadcastRules.Formats,p.BroadcastDraft.FormatId),19,false,DeskPalette.Soft);
            }
            ui.Fill(program,"Таймлайн",0,309,668,1,DeskPalette.Rim);
            ui.Label(program,"Выпуск",12,316,260,72,"Эфир "+Timecode(StreamRules.DurationSeconds)+"   /   "+(contour?ContourMap.Name(lobby):"другой формат"),18,true);
            ui.Button(program,"Подготовить черновик",282,328,147,53,"Черновик",OpenDraft);
            preferredFocus=ui.Button(program,"Начать эфир",438,328,213,53,"Начать эфир",StartQuickStream,true);
            var mic=DeskWidgets.Box(body,"Звуковая карта",685,85,427,407);
            ui.Fill(mic,"Фон",0,0,427,407,DeskPalette.Base);
            ui.Fill(mic,"Шапка",0,0,427,30,DeskPalette.Panel);
            ui.Label(mic,"Номер канала",12,0,397,30,"02   /   АУДИОКАНАЛ",13,true);
            bool upgraded=p.OrderStatus==OrderStatus.Installed;
            ui.Label(mic,"Модель",16,42,397,47,upgraded?"Студийный микрофон":"Настольный микрофон",23,true);
            ui.Label(mic,"Микрофонный вход",16,90,397,46,upgraded?"МК–02   /   установлен в квартире":"Встроенный тракт   /   рабочий стол",15,false,DeskPalette.Soft);
            var mix=BuildMixer(mic,16,146,395,true);
            ui.Label(mic,"Источник",16,346,396,47,"Проверка воспроизводит местный сигнал, без доступа к микрофону.",15,false,DeskPalette.Soft);
            updatePage=mix;
        }

        private float gainDue;
        private double? pendingGain;
        private void SetGain(float normalized)
        {
            normalized=Mathf.Clamp01(normalized);
            // Live gain is transactional in the active session, not a disk write. Apply it in
            // this input frame so a stream settling while the slider moves cannot miss the setting.
            if(career?.ActiveSession!=null){
                pendingGain=null;if(!career.SetMicGain(normalized))Fail();return;
            }
            pendingGain=normalized;
            // Idle gain writes the actual profile; coalesce mouse motion and flush on navigation.
            gainDue=Time.unscaledTime+.15f;
        }
        private void FlushGain()
        {
            if(!pendingGain.HasValue || career==null)return;
            var next=pendingGain.Value;pendingGain=null;
            if(!career.SetMicGain(next))Fail();
        }

        // A single control represents the same physical gain everywhere. Coloured ranges use the
        // simulation's calibrated thresholds; the fill represents the simulated signal, not mic input.
        private Action BuildMixer(Transform p,float x,float y,float width,bool tall)
        {
            bool upgraded=career.Profile.OrderStatus==OrderStatus.Installed;
            var root=DeskWidgets.Box(p,"Регулятор усиления",x,y,width,tall?192:111);
            var status=ui.Label(root,"Состояние",0,0,width-67,34,"",tall?20:17,true);
            var percent=ui.Label(root,"Процент",width-66,0,66,34,"",16,true,DeskPalette.Soft,TextAnchor.MiddleRight);
            int meterY=tall?48:37;
            ui.Fill(root,"Основа индикатора",0,meterY,width,8,DeskPalette.Rim);
            var signal=ui.Fill(root,"Тестовый уровень",0,meterY,1,8,DeskPalette.Mint);
            for(int i=1;i<20;i++)ui.Fill(root,"Риска "+i,width*i/20f,meterY,1,8,DeskPalette.Base);
            var slider=ui.Gain(root,0,meterY+16,width,SetGain);
            ui.Fill(root,"Рабочий диапазон",10+(width-20)*(float)StreamRules.MicLow(upgraded),meterY+50,
                (width-20)*(float)(StreamRules.MicHigh(upgraded)-StreamRules.MicLow(upgraded)),3,DeskPalette.Mint);
            if(tall) {
                ui.Label(root,"Памятка",0,112,width,32,"Светлая черта: рабочий диапазон",15,false,DeskPalette.Soft);
                ui.Button(root,"Проверить микрофон",0,145,width,43,"Послушать проверку",()=>{
                    FlushGain();
                    ApartmentAudio.Instance?.PlayMicTest(upgraded,(float)career.Profile.MicGain);
                    Hint("Встроенная проверка звука. Реальный микрофон не включается.");
                });
            }
            int shownPercent=-1;MicQuality? shownQuality=null;
            return () => {
                if(pendingGain.HasValue&&Time.unscaledTime>=gainDue)FlushGain();
                double gain=DeskSignalProjection.Gain(career,pendingGain);
                var q=StreamRules.EvaluateMic(gain,upgraded);
                double level=StreamRules.SignalLevel(gain,upgraded);
                if(career.ActiveSession!=null&&!pendingGain.HasValue) {
                    q=career.ActiveSession.MicQuality;level=career.ActiveSession.MicLevel;
                }
                int displayPercent=Mathf.RoundToInt((float)gain*100);
                if(displayPercent!=shownPercent||Mathf.Abs(slider.value-displayPercent)>.01f){
                    slider.SetValueWithoutNotify(displayPercent);DeskWidgets.Set(percent,displayPercent+"%");shownPercent=displayPercent;
                }
                if(shownQuality!=q){DeskWidgets.Set(status,q==MicQuality.Quiet?"Усиление: тихо":q==MicQuality.Clipping?"Усиление: перегруз":"Усиление: норма");shownQuality=q;}
                if(tall&&ApartmentAudio.Instance!=null&&ApartmentAudio.Instance.IsMicTestPlaying) level=ApartmentAudio.Instance.MicTestMeter;
                var tone=q==MicQuality.Normal?DeskPalette.Mint:q==MicQuality.Clipping?DeskPalette.Salmon:DeskPalette.Peach;
                status.color=tone;signal.color=tone;
                signal.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Max(1f,(float)level*width));
            };
        }

        private void BuildPause()
        {
            Section(body,"УПРАВЛЕНИЕ ЭФИРОМ",33,33,820);
            ui.Label(body,"Пауза",31,79,1008,100,"Эфир на паузе",44,true);
            ui.Label(body,"Пояснение",34,198,1000,90,
                "Матч, чат и таймер остановлены. Можно продолжить с этого момента или записать итоги уже сыгранной части.",22,false,DeskPalette.Soft);
            preferredFocus=ui.Button(body,"Продолжить эфир",34,337,330,58,"Вернуться в эфир",()=>{Cue("click");Show(Page.Live);},true);
            ui.Button(body,"Закончить эфир",382,337,330,58,"Завершить эфир",()=>{
                if(!career.FinishStream()){Fail();return;}
                int newest=NewestId();
                OnEnded(newest!=lastResultId);lastResultId=newest;
            });
            footerDefault="Время на паузе не входит в итоги эфира.";
        }
        private static string AudienceNoun(int value)
        {
            int tens=value%100,unit=value%10;
            return tens>=11&&tens<=14?"подписчиков":unit==1?"подписчик":unit>=2&&unit<=4?"подписчика":"подписчиков";
        }
        private static string TierName(CareerTier tier)
        {
            switch(tier){
                case CareerTier.Regular:return "Постоянный автор";case CareerTier.Recognized:return "Узнаваемый";
                case CareerTier.Established:return "Известный";case CareerTier.Legend:return "Легенда";default:return "Новичок";
            }
        }
    }
}
