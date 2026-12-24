using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StreamerLifeTrue;
internal static partial class SimulationSmoke
{
    static void ReturningViewerChecks()
    {
        string path=Path.Combine(Path.GetTempPath(),"streamer-regulars-"+Guid.NewGuid().ToString("N"));var store=new CareerStore(path);var c=new CareerService(store);
        Check(c.StartNewCareer(false)&&c.Profile.RegularViewers.Count==0,"empty channel has no invented regulars");
        var answers=new HashSet<string>();int recalled=0;bool loaded=false;int lastPlayed=0;
        for(int k=0;k<64;k++)
        {
            int id=c.Profile.CompletedStreams+1;Check(c.StartFreeStream(5225+k*859),"real show for remembered audience");
            c.SetMicGain(.55);c.SetFreeStreamGame(true);
            HashSet<int> observed=new HashSet<int>();var prior=c.Profile.RegularViewers.Select(r=>r.ViewerId).ToList();
            for(int i=0;i<180;i+=2)
            {
                c.Advance(2);var s=c.ActiveSession;if(s.ActiveQuestion!=null){var q=s.ActiveQuestion;if(s.AnswerQuestion())answers.Add(id+":"+q.Viewer);}
                if(i==34)c.SetMicGain(1);if(i==40)c.SetMicGain(.55);
                if(i==58)c.RecordFpsShot(true,true);if(i==80)c.RecordFpsRound(true);
                foreach(var msg in s.Chat)
                {
                    if(!observed.Add(msg.Id)||msg.ViewerId<0||!msg.Text.Contains("№"))continue;
                    if(prior.Contains(msg.ViewerId)){int start=msg.Text.IndexOf("№",StringComparison.Ordinal)+1;int stop=start;while(stop<msg.Text.Length&&char.IsDigit(msg.Text[stop]))stop++;
                        if(stop>start&&int.TryParse(msg.Text.Substring(start,stop-start),out int remembered)&&remembered<id)recalled++;}
                }
            }
            Check(c.FinishStream(),"remembered notes in same successful save");
            foreach(var r in c.Profile.RegularViewers)
            {
                Check(r.Notes.Count>0&&r.Notes.Count<=3&&r.Nick==StreamRules.ViewerNickname(r.ViewerId),"bounded stable real-person memory");
                foreach(var n in r.Notes)if(n.Kind==ViewerMemoryKind.AnsweredMe)Check(answers.Contains(n.BroadcastId+":"+r.ViewerId),"the same ID actually received an answer in the cited broadcast");
            }
            if(!loaded&&c.Profile.RegularViewers.Count>=2){var before=string.Join(",",c.Profile.RegularViewers.Select(r=>r.ViewerId));c=new CareerService(store);
                Check(c.HasSave&&before==string.Join(",",c.Profile.RegularViewers.Select(r=>r.ViewerId)),"actual identified participants survive reload");loaded=true;}
            lastPlayed=id;if(c.Profile.RegularViewers.Count==4&&recalled>0)break;
        }
        Check(loaded&&recalled>0&&c.Profile.RegularViewers.Count==4&&c.Profile.RegularViewers.Select(r=>r.Interest).Distinct().Count()==4,"four separate voices and at least one organic recollection only on returning to chat");
        var missing=new ChannelRegular(39999,0);missing.Note(1,ViewerMemoryKind.AnsweredMe);
        var absent=new AudienceModel(123,0,20,0,Array.Empty<int>(),Array.Empty<int>(),startEmpty:true);
        var bank=new RegularJournal(2,new[]{missing});bank.Witness(absent,ViewerMemoryKind.SawRoundWin);bank.ActualReply(39999,absent);
        Check(bank.Snapshot().Single().Notes.Count==1&&bank.Recall(39999).Contains("№1"),"absent regular does not remember a win or a fake answer");
        Console.WriteLine("4 real returning viewers after "+lastPlayed+" shows; observed "+recalled+" actual recalled lines.");
    }
}
