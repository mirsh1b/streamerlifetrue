using System;
using System.Collections.Generic;
using System.Linq;
using StreamerLifeTrue;

internal static class FormatChecks
{
    static int checks;
    static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException(message);checks++;}
    static string Recipe(int seed)
    {
        var run=new SoundWorkshopRun(seed);var choices=new List<string>();
        for(int i=0;i<4;i++){run.AdvanceTo(i*18);choices.Add(string.Join("|",run.Current.Options.Select(o=>o.ClipId)));}
        return string.Join("/",choices);
    }
    public static void Main()
    {
        Check(new SoundWorkshopRun(42).DurationSeconds==72,"duration");
        var unique=new HashSet<string>();var correctSlots=new HashSet<int>();var actualScenarios=new HashSet<string>();
        for(int seed=1;seed<=256;seed++)
        {
            Check(Recipe(seed)==Recipe(seed),"same seed reproducible");unique.Add(Recipe(seed));var r=new SoundWorkshopRun(seed);var kinds=new HashSet<string>();
            for(int i=0;i<4;i++)
            {
                r.AdvanceTo(i*18);var q=r.Current;Check(q!=null&&q.RequiresComparison&&q.Options.Count==2,"four comparison windows");
                kinds.Add(q.Title);actualScenarios.Add(q.Options[0].ClipId.Split('_')[0]);
                int right=q.Options[0].Appropriate?0:1;correctSlots.Add(right);
                Check(q.Options[right].Appropriate&&!q.Options[1-right].Appropriate&&q.Options[0].ClipId!=q.Options[1].ClipId,"exact pair quality");
                Check(!r.Choose(q.Id,right),"cannot choose before both comparisons");
                Check(!r.Inspect(q.Id+1,0)&&!r.Choose(q.Id+1,right)&&!r.Inspect(q.Id,2),"stale or invalid option rejected");
                Check(r.Inspect(q.Id,0)&&r.Inspect(q.Id,0)&&r.InspectedMask==1&&!r.CanChoose,"replay no additional action");
                Check(r.Inspect(q.Id,1)&&r.CanChoose,"no-sound inspection equivalent");
                Check(r.Choose(q.Id,right)&&!r.Choose(q.Id,1-right)&&!r.Inspect(q.Id,1),"one answer per task only");
                Check(r.Outcomes.Last().Correct&&r.Outcomes.Last().Option==right,"actual outcome");
            }
            r.AdvanceTo(72);Check(r.IsComplete&&r.Current==null&&r.Answered==4&&r.Correct==4&&r.Missed==0&&kinds.Count==4,"full real tasks/complete");
        }
        Check(unique.Count>150&&correctSlots.Count==2&&actualScenarios.Count==8,"seeds vary actual scenarios and correct selection");
        var low=new SoundWorkshopRun(3);low.AdvanceTo(36.001);Check(low.Missed==2&&low.Outcomes.Count==2&&low.Current.Id==3,"one long real active step closes earlier windows");
        double time=low.ElapsedSeconds;low.AdvanceTo(0);low.AdvanceTo(double.NaN);low.AdvanceTo(double.PositiveInfinity);low.AdvanceTo(time);Check(low.ElapsedSeconds==time&&low.Missed==2,"invalid/paused/repeated input no progress");
        var task=low.Current;low.Inspect(task.Id,0);low.Inspect(task.Id,1);Check(low.Choose(task.Id,task.Options[0].Appropriate?1:0)&&low.Correct==0&&low.Answered==1,"bad selection scored once");
        low.Freeze();low.AdvanceTo(200);Check(low.Current==null&&low.Missed==2&&low.Answered==1&&!low.Choose(task.Id,0),"partial final result immutable; future tasks not fabricated");
        var early=new SoundWorkshopRun(11);early.AdvanceTo(3);early.Freeze();Check(early.Answered==0&&early.Missed==0&&early.Outcomes.Count==0,"early exit records nothing fictitious");
        var full=new SoundWorkshopRun(99);full.AdvanceTo(10000);Check(full.ElapsedSeconds==72&&full.Missed==4&&full.Answered==0&&full.Outcomes.Select(o=>o.TaskId).Distinct().Count()==4,"skipped windows exactly once");
        Console.WriteLine($"PASS {checks} pure format activity checks; {unique.Count} distinct decks, eight substantive scenarios across four categories. No Unity or audio playback claim.");
    }
}
