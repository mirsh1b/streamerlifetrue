using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private ParcelConveyorGraphic belt;
        private void BuildStudio()
        {
            Section(body,"ЭФИРНАЯ СТУДИЯ",12,0,500);Title(body,"Сегодня в эфире",12,25,640);
            var p=career.Profile;
            ui.Label(body,"Карьера",522,0,574,36,TierName(p.Tier)+"   /   Подписчики: "+p.Subscribers,18,true,DeskPalette.White,TextAnchor.MiddleRight);
            long minutes=p.TotalStreamSeconds/60;
            ui.Label(body,"Опыт",516,41,580,34,"Репутация: "+Mathf.RoundToInt((float)p.Reputation)+" из 100   /   В эфире: "+(minutes/60)+" ч "+(minutes%60)+" мин",15,false,DeskPalette.Soft,TextAnchor.MiddleRight);
            ui.Fill(body,"Обложка",0,91,648,406,DeskPalette.Panel);
            ui.Label(body,"Игра",20,101,605,55,"Ночная сортировка",29,true);
            ui.Label(body,"Правило",21,157,602,61,"Дождись передней посылки под скобой и направь её в жёлоб с такой же меткой.",18,false,DeskPalette.Soft);
            var preview=DeskWidgets.Box(body,"Демонстрация ленты",20,225,607,108).gameObject.AddComponent<ParcelConveyorGraphic>();
            preview.raycastTarget=false;preview.ReducedMotion=true;
            var shapes=new[]{ParcelShape.Circle,ParcelShape.Triangle,ParcelShape.Square};
            for(int i=0;i<3;i++) {
                float x=20+i*203;
                var icon=DeskWidgets.Box(body,"Метка "+i,x+1,346,26,26).gameObject.AddComponent<DeskSymbol>();
                icon.Set(shapes[i]);ui.Label(body,"Жёлоб "+i,x+35,342,164,34,(i+1)+"  "+ShapeName(shapes[i]),16,true);
            }
            preferredFocus=ui.Button(body,"Начать эфир",20,421,268,56,"Начать эфир",()=>{
                FlushGain();
                if(!career.StartStream()){Fail();return;}
                Cue("start");wasLive=true;lastQuestion=-1;Show(Page.Live);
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
                "Лента, чат и таймер остановлены. Можно продолжить с этого момента или записать итоги уже сыгранной части.",22,false,DeskPalette.Soft);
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
        private static string ShapeName(ParcelShape shape)=>shape==ParcelShape.Circle?"Круг":shape==ParcelShape.Triangle?"Треугольник":"Квадрат";
    }

    internal sealed class DeskSymbol : MaskableGraphic
    {
        private ParcelShape shape;
        internal void Set(ParcelShape value){shape=value;raycastTarget=false;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();Rect r=GetPixelAdjustedRect();
            var g=new DeskMesh(v,r);g.Mark(r.width*.5f,r.height*.5f,Mathf.Min(r.width,r.height)*.40f,shape);
        }
    }
}
