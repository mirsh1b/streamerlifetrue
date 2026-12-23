using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private void BuildStudio()
        {
            Section(body,"ЭФИРНАЯ СТУДИЯ",12,0,500);Title(body,"Сегодня в эфире",12,25,640);
            if(DeskBrowserBridge.Create!=null)ui.Button(body,"Открыть браузер",397,26,201,43,"Браузер",OpenBrowser);
            var p=career.Profile;
            ui.Button(body,"Прогресс канала",721,1,374,39,"Канал: "+TierName(p.Tier),()=>{Cue("click");Show(Page.Career);});
            long minutes=p.TotalStreamSeconds/60;
            ui.Label(body,"Опыт",516,41,580,34,"Подписчики: "+p.Subscribers+"   /   В эфире: "+(minutes/60)+" ч "+(minutes%60)+" мин",15,false,DeskPalette.Soft,TextAnchor.MiddleRight);
            ui.Fill(body,"Обложка",0,91,648,406,DeskPalette.Panel);
            ui.Label(body,"Игра",20,101,605,55,"КОНТУР",31,true);
            ui.Label(body,"Правило",21,157,602,61,"Дуэль от первого лица против локального бота. Победы открывают новые лобби и дают кредиты на модули.",18,false,DeskPalette.Soft);
            Display(body,"Предпросмотр КОНТУРА",20,218,360,182,false,false);
            var mode=ui.Label(body,"Матч",394,219,232,69,"Карта: "+ContourMap.Name(lobby),18,true);
            ui.Label(body,"Правила",394,288,232,55,"Раунд: "+ArenaRules.RoundSeconds+" с",16,false,DeskPalette.Soft);
            ui.Button(body,"Модули арены",394,349,233,46,"Модули арены",()=>{showModsFromLive=false;Cue("click");Show(Page.Modules);});
            preferredFocus=ui.Button(body,"Начать эфир",20,421,268,56,"Начать эфир",()=>{
                FlushGain();
                if(!career.StartStream()){Fail();return;}
                Cue("start");wasLive=true;lastQuestion=-1;ResetArena();Show(Page.Live);
            },true);
            ui.Label(body,"Длительность",302,421,321,57,"Выпуск: "+Timecode(StreamRules.DurationSeconds),18,false,DeskPalette.Soft);
            var mic=DeskWidgets.Box(body,"Звуковая карта",665,91,447,406);
            ui.Fill(mic,"Фон",0,0,447,406,DeskPalette.Base);
            Section(mic,"ЗВУКОВАЯ КАРТА",18,11,410);
            bool upgraded=p.OrderStatus==OrderStatus.Installed;
            ui.Label(mic,"Модель",18,47,410,73,upgraded?"Студийный микрофон":"Настольный микрофон",23,true);
            var mix=BuildMixer(mic,18,135,409,true);
            ui.Label(mic,"Источник",19,327,410,68,
                "Проверка играет в студии. Настоящий микрофон выключен.",16,false,DeskPalette.Soft);
            updatePage=mix;
        }

        private float gainDue;
        private double? pendingGain;
        private void SetGain(float normalized)
        {
            pendingGain=Mathf.Clamp01(normalized);
            // Do not write a save for every mouse movement. Flush on release/idle, navigation and exit.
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
            return () => {
                if(pendingGain.HasValue&&Time.unscaledTime>=gainDue)FlushGain();
                double gain=pendingGain??career.Profile.MicGain;
                var q=StreamRules.EvaluateMic(gain,upgraded);
                double level=StreamRules.SignalLevel(gain,upgraded);
                if(career.ActiveSession!=null&&!pendingGain.HasValue) {
                    q=career.ActiveSession.MicQuality;level=career.ActiveSession.MicLevel;
                }
                slider.SetValueWithoutNotify(Mathf.RoundToInt((float)gain*100));
                DeskWidgets.Set(percent,Mathf.RoundToInt((float)gain*100)+"%");
                DeskWidgets.Set(status,q==MicQuality.Quiet?"Усиление: тихо":q==MicQuality.Clipping?"Усиление: перегруз":"Усиление: норма");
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
        private static string TierName(CareerTier tier)
        {
            switch(tier){
                case CareerTier.Regular:return "Постоянный автор";case CareerTier.Recognized:return "Узнаваемый";
                case CareerTier.Established:return "Известный";case CareerTier.Legend:return "Легенда";default:return "Новичок";
            }
        }
    }
}
