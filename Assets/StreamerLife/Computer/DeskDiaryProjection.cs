using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    internal readonly struct DiaryPageSlice
    {
        internal readonly int Page,Pages,Start,End;
        internal DiaryPageSlice(int total,int requested,int width)
        {
            total=Math.Max(0,total);width=Math.Max(1,width);
            Pages=total==0?1:1+(total-1)/width;
            Page=Math.Clamp(requested,0,Pages-1);Start=Page*width;
            End=Start+Math.Min(width,total-Start);
        }
    }

    // Presentation projects existing immutable results. These helpers never start or settle anything.
    internal static class DeskDiaryProjection
    {
        internal static string WeekSettlement(BroadcastWeek week)
        {
            // Values are the recorded platform ledger, not a fresh calculation or a wallet transfer.
            return "Донаты: "+StreamRules.Rubles(week.GrossDonationsRubles)+"\n"+
                "Платные подписки: "+StreamRules.Rubles(week.GrossPaidSubscriptionsRubles)+"\n"+
                "Комиссия платформы: "+StreamRules.Rubles(week.PlatformFeeRubles)+"\n"+
                "Начислено на счёт: "+StreamRules.Rubles(week.PayoutRubles);
        }
        internal static string WeekKnownVisits(BroadcastWeek week)
        {
            return "Визиты известных зрителей: "+(week.ViewerHistoryComplete?"новые ":"впервые учтённые ")+
                week.NewViewerVisits+", повторные "+week.ReturningViewerVisits+"."+
                (week.HasHistoricalGap?" Часть старых записей отсутствует.":"");
        }
        internal static StreamResult LatestSource(IReadOnlyList<StreamResult> history,int week)
        {
            foreach(var entry in history)
                if(entry.Recap!=null&&entry.Recap.WeekIndex==week)return entry;
            return null;
        }
        internal static int EvidencePage(BroadcastRecap recap,int width)
        {
            if(recap==null||recap.InsightEventId<0)return 0;
            for(int i=0;i<recap.Events.Count;i++)
                if(recap.Events[i].Id==recap.InsightEventId)return i/Math.Max(1,width);
            return 0;
        }
    }
}
