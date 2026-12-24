#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        void VerifyPlatformJourneys(Transform anchor,Camera cam)
        {
            var store=new CareerStore(Path.Combine(directory,"channel-app"));service=new CareerService(store);
            Check("isolated offline channel career",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            Click("Платформа Волна");
            Check("offline channel shows genuine status",TextContains("СЕЙЧАС НЕ В ЭФИРЕ"));
            Click("Платформа Каталог");Click("Категория 3");Click("Канал lenta");
            Check("directory displays a specific local creator",TextContains("Лента и паяльник"));
            int myFollowers=service.Profile.Subscribers;
            Click("Отслеживать выбранный канал");Click("Категория 4");Click("Канал lenta");
            Check("following a channel persists and does not grant friendship or own audience",new CareerService(store).Profile.FollowsCreator("lenta")&&!service.Profile.IsCreatorFriend("lenta")&&service.Profile.Subscribers==myFollowers);
            Click("Смотреть выбранный канал");desktop.ProbeRefresh();
            Check("watching local creator respects actual on-air schedule without starting own broadcast",!service.IsBroadcastLive&&TextContains(service.GetCreatorPresence("lenta")==CreatorPresence.Streaming?"ПРЯМОЙ ЭФИР":"Автор сейчас не в эфире."));
            Click("Вернуться к каталогу");Click("Канал lenta");Click("Отслеживать выбранный канал");
            Check("unfollowing removes creator from favorites without deleting another save",TextContains("Пока нет избранных каналов")&&!new CareerService(store).Profile.FollowsCreator("lenta"));
            Click("Платформа Аналитика");Check("new channel does not invent past streams",TextContains("Истории пока нет"));
            Click("Свернуть платформу");Click("Режиссёрская");Page("Director");
            Click("Размер кадра");Click("Частота кадров");Click("Битрейт");
            var restored=new CareerService(store);
            Check("actual encoder selections survive career reload",restored.Profile.EncoderHeight==540&&restored.Profile.EncoderFps==24&&restored.Profile.EncoderKbps==2500);
            Check("no installed camera, no invented live hardware",TextContains("Вебкамера не установлена"));
            Click("Пуск или остановка трансляции");Page("Director");
            var session=service.ActiveSession;Check("direct studio does not launch shooter or OS camera",session!=null&&session.IsFreeBroadcast&&!session.UsesFps);
            Click("Платформа Волна");Click("Платформа Канал");desktop.ProbeRefresh();
            Check("channel reads same broadcast",ReferenceEquals(session,service.ActiveSession)&&TextContains("ПРЯМОЙ ЭФИР"));
            Click("Платформа Чат");
            UnityEngine.UI.InputField hostInput=null;foreach(var field in desktop.ProbeCanvas.GetComponentsInChildren<UnityEngine.UI.InputField>())if(field.name=="Публичное сообщение ведущего")hostInput=field;
            Check("host has a specific public input inside the streaming app",hostInput!=null&&hostInput.interactable);
            hostInput.text="Привет, чат!";desktop.ProbeRefresh();int initialChat=session.Chat.Count;var originalQuestion=session.ActiveQuestion;
            Click("Отправить в эфир");Check("host posts exactly one public message, not a fake viewer answer",session.Chat.Count==initialChat+1&&session.Chat[session.Chat.Count-1].ViewerId==-1&&session.Chat[session.Chat.Count-1].Text=="Привет, чат!"&&ReferenceEquals(originalQuestion,session.ActiveQuestion));
            Check("public draft clears after successful send",hostInput.text.Length==0);
            int first=-1;
            for(int i=0;i<600&&first<0;i++){
                service.Advance(.5);
                for(int j=session.Chat.Count-1;j>=0;j--)if(session.Chat[j].ViewerId>=0){first=session.Chat[j].ViewerId;break;}
            }
            Check("actual viewer authored a message",first>=0);
            Click("Платформа Модерация");Click("Изменить блокировку 0");
            Check("moderator mutates and saves true viewer identity",service.Profile.IsChatBanned(first)&&new CareerService(store).Profile.IsChatBanned(first));
            foreach(var msg in session.Chat)Check("old blocked chat filtered by stable ID",msg.ViewerId!=first);
            Click("Изменить блокировку 0");Check("unban survives reload",!new CareerService(store).Profile.IsChatBanned(first));
            Click("Свернуть платформу");Check("closing platform never settles broadcast",ReferenceEquals(session,service.ActiveSession));
        }
    }
}
#endif
