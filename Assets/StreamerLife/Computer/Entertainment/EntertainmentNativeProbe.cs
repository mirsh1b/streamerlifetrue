#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class DesktopEntertainment
    {
        private static CareerService mountedProbeCareer;
        // The parent PC harness invokes this only in a separate disposable test career. Real UI clicks,
        // real immutable saved receipts and actual owned-item labels, never a fake wallet or mocked outcome.
        private static IEnumerator RunNativeProbe(Func<string,IEnumerator> click,Action<string> page,Func<bool> escape,Func<string> activePage)
        {
            yield return click("Приложения");yield return click("Открыть из меню Развлечения");page("Entertainment");
            var career=mountedProbeCareer;
            Need(career!=null&&career.HasSave&&career.ActiveSession==null,"fresh local app mounted");
            long initial=career.Profile.Balance;long id=career.Profile.NextEntertainmentId;
            Need(initial>=EntertainmentCatalog.CasePriceRubles+10,"isolated probe has enough fictional test rubles");
            yield return click("Выбрать условие");yield return click("Вариант red");yield return click("Игровая сумма 10");
            yield return click("Полные правила");Need(escape(),"full rules close in local navigation");page("Entertainment");
            yield return click("Проверить цену");
            Need(career.Profile.NextEntertainmentId==id&&career.Profile.Balance==initial,"checking terms cannot debit");
            yield return click("Отменить действие");
            Need(career.Profile.NextEntertainmentId==id&&career.Profile.Balance==initial,"cancel cannot debit");
            yield return click("Проверить цену");yield return click("Окончательное подтверждение");
            var first=career.Profile.EntertainmentHistory[0];
            Need(first.Id==id&&first.ProductId=="roulette"&&first.SelectionId=="red"&&first.StakeRubles==10,
                "wheel result uses the confirmed service receipt");
            Need(first.ReturnRubles==10*EntertainmentCatalog.RouletteMultiplier("red",first.RouletteNumber)&&
                career.Profile.Balance==initial-10+first.ReturnRubles&&career.Profile.NextEntertainmentId==id+1,
                "saved roulette values and wallet agree with actual rules");
            long afterFirst=career.Profile.Balance;
            yield return click("Раздел Кейсы");
            yield return click("Проверить цену");
            Need(career.Profile.Balance==afterFirst,"case confirmation is not a debit");
            yield return click("Окончательное подтверждение");
            var opened=career.Profile.EntertainmentHistory[0];
            Need(opened.Id==id+1&&opened.ProductId=="cases"&&opened.StakeRubles==EntertainmentCatalog.CasePriceRubles&&
                opened.ReturnRubles==0&&career.Profile.Balance==afterFirst-EntertainmentCatalog.CasePriceRubles,
                "real saved case purchase debits exactly the fixed fictional price");
            Need(opened.CosmeticId!=null&&opened.CosmeticCountAfter>=1,"actual cosmetic receipt");
            yield return click("Раздел Коллекция");
            bool rendered=false;
            foreach(var text in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude))
                if(text.name.StartsWith("Имя предмета ",StringComparison.Ordinal)&&text.text==opened.CosmeticName){rendered=true;break;}
            Need(rendered,"real awarded cosmetic is visible in the persisted collection");
            yield return click("Раздел Журнал");
            bool actualWheel=false,actualCase=false;
            foreach(var text in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude))
            {
                if(text.name!="Событие")continue;
                actualWheel|=text.text.EndsWith(first.OutcomeLabel,StringComparison.Ordinal);
                actualCase|=text.text.EndsWith(opened.OutcomeLabel,StringComparison.Ordinal);
            }
            Need(actualWheel&&actualCase,"actual saved ledger rows rendered");
            Need(escape(),"journal back returns to app home");page("Entertainment");
            Need(escape(),"home back closes the app");page("Studio");
            Need(activePage()=="Studio"&&career.Profile.NextEntertainmentId==id+2,"navigation never resolves or repeats an outcome");
        }
        private static void Need(bool condition,string context)
        {if(!condition)throw new InvalidOperationException("STL entertainment native probe: "+context);}
    }
}
#endif
