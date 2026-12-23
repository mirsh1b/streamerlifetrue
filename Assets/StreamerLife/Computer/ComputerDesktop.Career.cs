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
            var card=DeskWidgets.Box(body,"Показатели канала",0,91,1112,406);
            ui.Fill(card,"Фон",0,0,1112,406,DeskPalette.Base);
            Section(card,"ФАКТИЧЕСКИЕ ПОКАЗАТЕЛИ",19,11,1072);
            Metric(card,20,53,330,"Время в эфире",ClockHours(p.TotalStreamSeconds));
            Metric(card,386,53,330,"Подписчики",p.Subscribers.ToString());
            Metric(card,750,53,330,"Эфиры",p.CompletedStreams.ToString());
            ui.Fill(card,"Граница",20,160,1072,1,DeskPalette.Rim);
            Metric(card,20,177,330,"Подписались за карьеру",p.LifetimeFollows.ToString());
            Metric(card,386,177,330,"Отписались за карьеру",p.LifetimeUnfollows.ToString());
            Metric(card,750,177,330,"Оценка зрителей",Math.Floor(p.Reputation).ToString("0"));
            ui.Fill(card,"Граница",20,284,1072,1,DeskPalette.Rim);
            ui.Label(card,"Свободная игра",20,304,1072,82,
                "Свободная игра. Здесь нет обязательных ступеней или финальной цели: можно тренироваться, общаться и выходить в эфир в своём темпе.",19,false,DeskPalette.Soft);
            preferredFocus=back;footerDefault="Показатели берутся из сохранения и могут меняться. Доход от эфиров не гарантирован.";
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
