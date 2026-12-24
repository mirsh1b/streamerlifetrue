#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator VerifyPlatformJourneys(Transform anchor,Camera cam)
        {
            var store=new CareerStore(Path.Combine(directory,"channel-app"));service=new CareerService(store);
            Check("isolated offline channel career",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Платформа Волна");
            Check("offline channel shows genuine status",TextContains("СЕЙЧАС НЕ В ЭФИРЕ"));
            yield return Click("Платформа Каталог");yield return Click("Категория 3");yield return Click("Канал lenta");
            Check("directory displays a specific local creator",TextContains("Лента и паяльник"));
            int myFollowers=service.Profile.Subscribers;
            yield return Click("Отслеживать выбранный канал");yield return Click("Категория 4");yield return Click("Канал lenta");
            Check("following a channel persists and does not grant friendship or own audience",new CareerService(store).Profile.FollowsCreator("lenta")&&!service.Profile.IsCreatorFriend("lenta")&&service.Profile.Subscribers==myFollowers);
            yield return Click("Смотреть выбранный канал");desktop.ProbeRefresh();
            Check("watching local creator respects actual on-air schedule without starting own broadcast",!service.IsBroadcastLive&&TextContains(service.GetCreatorPresence("lenta")==CreatorPresence.Streaming?"ПРЯМОЙ ЭФИР":"Автор сейчас не в эфире."));
            yield return Click("Вернуться к каталогу");yield return Click("Канал lenta");yield return Click("Отслеживать выбранный канал");
            Check("unfollowing removes creator from favorites without deleting another save",TextContains("Пока нет избранных каналов")&&!new CareerService(store).Profile.FollowsCreator("lenta"));
            yield return Click("Платформа Аналитика");Check("new channel does not invent past streams",TextContains("Истории пока нет"));
            yield return Click("Свернуть платформу");yield return Click("Режиссёрская");Page("Director");
            yield return Click("Размер кадра");yield return Click("Частота кадров");yield return Click("Битрейт");
            var restored=new CareerService(store);
            Check("actual encoder selections survive career reload",restored.Profile.EncoderHeight==540&&restored.Profile.EncoderFps==24&&restored.Profile.EncoderKbps==2500);
            Check("no installed camera, no invented live hardware",TextContains("Вебкамера не установлена"));
            yield return Click("Пуск или остановка трансляции");Page("Director");
            var session=service.ActiveSession;Check("direct studio does not launch shooter or OS camera",session!=null&&session.IsFreeBroadcast&&!session.UsesFps);
            yield return Click("Платформа Волна");yield return Click("Платформа Канал");desktop.ProbeRefresh();
            Check("channel reads same broadcast",ReferenceEquals(session,service.ActiveSession)&&TextContains("ПРЯМОЙ ЭФИР"));
            int first=-1;
            for(int i=0;i<600&&first<0;i++){
                service.Advance(.5);
                for(int j=session.Chat.Count-1;j>=0;j--)if(session.Chat[j].ViewerId>=0){first=session.Chat[j].ViewerId;break;}
            }
            Check("actual viewer authored a message",first>=0);
            yield return Click("Платформа Модерация");yield return Click("Изменить блокировку 0");
            Check("moderator mutates and saves true viewer identity",service.Profile.IsChatBanned(first)&&new CareerService(store).Profile.IsChatBanned(first));
            foreach(var msg in session.Chat)Check("old blocked chat filtered by stable ID",msg.ViewerId!=first);
            yield return Click("Изменить блокировку 0");Check("unban survives reload",!new CareerService(store).Profile.IsChatBanned(first));
            yield return Click("Свернуть платформу");Check("closing platform never settles broadcast",ReferenceEquals(session,service.ActiveSession));
        }
    }
}
#endif
