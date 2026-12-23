using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private void BuildCareer()
        {
            var p=career.Profile;
            Section(body,"АНАЛИТИКА КАНАЛА",12,0,1085);
            Title(body,"Твой канал",12,25,1090);
            var card=DeskWidgets.Box(body,"Ступень канала",0,91,1112,406);
            ui.Fill(card,"Фон",0,0,1112,406,DeskPalette.Panel);
            Section(card,"ТЕКУЩАЯ СТУПЕНЬ  /  "+TierName(p.Tier).ToUpperInvariant(),19,11,1072);
            var next=AudienceProgression.NextRequirement(p.Tier);
            if(!next.HasValue){
                ui.Label(card,"Легенда",19,68,1068,94,"Высшая ступень: "+TierName(p.Tier),34,true);
                ui.Label(card,"Удержание",20,182,1042,131,"Аудитория и репутация продолжают меняться. Если показатели опустятся, канал может потерять ступень.",21,false,DeskPalette.Soft);
            } else {
                var goal=next.Value;
                ui.Label(card,"Следующая ступень",18,51,1063,63,"Дальше: "+TierName(goal.Tier),28,true);
                RankMetric(card,20,"Время в эфире",ClockHours(p.TotalStreamSeconds),ClockHours(goal.MinStreamSeconds),
                    p.TotalStreamSeconds,goal.MinStreamSeconds);
                RankMetric(card,386,"Подписчики",p.Subscribers.ToString(),goal.MinSubscribers.ToString(),
                    p.Subscribers,goal.MinSubscribers);
                RankMetric(card,750,"Репутация",Math.Floor(p.Reputation).ToString("0"),goal.MinReputation.ToString("0"),
                    p.Reputation,goal.MinReputation);
                ui.Fill(card,"Линия",20,267,1068,1,DeskPalette.Rim);
                ui.Label(card,"Пояснение",20,284,1053,99,
                    "Для новой ступени выполни все три условия. Засчитывается только время эфира. Подписчики и репутация могут снизиться.",18,false,DeskPalette.Soft);
            }
            preferredFocus=back;footerDefault="Показатели взяты из твоего сохранения. Ступень не гарантирует новых зрителей или донатов.";
        }
        private void RankMetric(Transform p,float x,string label,string current,string target,double progress,double need)
        {
            ui.Label(p,label,x,133,335,38,label,19,true);
            ui.Label(p,"Выполнено",x,179,334,46,current+" / "+target,20,false,DeskPalette.Soft);
            float value=Mathf.Clamp01((float)(progress/Math.Max(1,need)));
            ui.Fill(p,"Шкала",x,235,327,6,DeskPalette.Rim);
            if(value>0)ui.Fill(p,"Прогресс",x,235,327*value,6,value>=1?DeskPalette.Mint:DeskPalette.Iris);
        }
        private static string ClockHours(long seconds)
        {
            long minutes=Math.Max(0,seconds)/60;
            return minutes/60+" ч "+minutes%60+" мин";
        }
        private void BuildRetrySave()
        {
            Section(body,"ЭФИР ЗАВЕРШЁН  /  ЗАПИСЬ НА ДИСК",25,31,1040);
            ui.Label(body,"Ошибка",24,78,1058,85,"Не удалось записать итоги",36,true);
            ui.Label(body,"Действие",25,175,1043,126,
                (career.LastError??"Запись сохранения не удалась.")+
                " Освободи место или верни доступ к папке сохранений, затем повтори. Итоги остаются в памяти, пока игра открыта.",20,false,DeskPalette.Soft);
            preferredFocus=ui.Button(body,"Повторить сохранение",25,338,515,62,"Повторить сохранение",()=>{
                if(!career.FinishStream()){Fail();return;}
                int newest=NewestId();OnEnded(newest!=lastResultId);lastResultId=newest;
            },true);
            footerDefault="Таймер остановлен. Повтор записи не начисляет деньги дважды.";
        }
    }
}
