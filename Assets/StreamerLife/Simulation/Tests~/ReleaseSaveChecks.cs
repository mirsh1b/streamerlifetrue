using System;
using System.IO;
using System.Linq;
using System.Globalization;
using StreamerLifeTrue;
internal static partial class SimulationSmoke
{
    static void ReleaseSaveChecks(string source)
    {
        // Ignore normal user slots. This probe operates only on a COPY of a generated, labelled fixture.
        var e=File.ReadAllLines(Path.Combine(source,"historical.expected"));if(e.Length!=20||e[0]!="SYNTHETIC-STREAMER-LIFE-RELEASE-SAVE-V1"||
            e[1]!="game-0.1.0"&&e[1]!="game-0.1.1")throw new Exception("Synthetic released fixture expected");
        string dir=Path.Combine(Path.GetTempPath(),"streamer-migration-copy-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        string old=Path.Combine(source,"career.json");byte[] original=File.ReadAllBytes(old);
        var store=new CareerStore(dir);File.WriteAllBytes(store.SavePath,original);
        var c=new CareerService(store);var p=c.Profile;
        Check(c.HasSave&&c.LoadStatus==CareerLoadStatus.Loaded&&p.IsValid()&&p.Version==CareerProfile.CurrentVersion,"actual released file passes current validation/migration");
        Check(p.CareerId==e[3]&&p.Revision==long.Parse(e[4])&&p.CompletedStreams==int.Parse(e[5])&&p.Balance==int.Parse(e[6])&&p.PendingDonations==int.Parse(e[7]),"same career, revision, episodes, pocket and platform wallet");
        Check(p.TotalCashTransferred==long.Parse(e[8])&&p.LifetimeFollows==long.Parse(e[9])&&p.OrderStatus.ToString()==e[10]&&p.UpgradedMicrophone&&p.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.LegacyMic,"real old withdrawals, followers, paid and installed microphone retained");
        Check(p.WallPaintIndex==int.Parse(e[11])&&p.DeskFinishIndex==int.Parse(e[12])&&Math.Abs(p.MicGain-double.Parse(e[13],CultureInfo.InvariantCulture))<1e-9,"saved preferences do not reset");
        Check(p.ArenaWins==int.Parse(e[15])&&p.ArenaCredits==int.Parse(e[16])&&p.History[0].Id==int.Parse(e[17])&&p.History[0].PayoutRubles==int.Parse(e[18])&&Math.Abs(p.Reputation-double.Parse(e[19],CultureInfo.InvariantCulture))<1e-9,"actual last episode, reputation, arena wins and arena credits are preserved");
        if(e[14]!="")Check(p.IsDeskMatOwned(e[14])&&p.EquippedDeskMatId==e[14],"paid physical desk mat preserved, not recreated");
        Check(p.CurrentHomeId=="comfort"&&!p.IsEquipmentPurchased(EquipmentCatalog.SecondMonitor)&&p.PaidSubscribers==0&&p.RegularViewers.Count==0&&p.DirectIncomeRubles==0&&p.StudioOffer==null,"old apartment retained; no invented memberships, gear, deals, fans");
        long wallet=p.Balance;int episodes=p.CompletedStreams;long revision=p.Revision;
        var stale=new CareerService(store);
        Check(c.SetTestHome("dorm")&&c.SetEncoderSettings(540,24,4500)&&c.TakeFridgePortion()&&c.EatHeldPortion()&&c.SetFollowedCreator("nika",true)&&c.AddCreatorFriend("nika"),"legacy slot can use new home, food, encoder, followed creator and local friends");
        Check(!stale.SetTestHome("dorm"),"concurrent old instance cannot overwrite an advanced revision");
        Check(c.StartFreeStream(212,"Продолжение")&&c.SendChannelMessage("На связи")&&c.SetFreeStreamGame(true),"new independent free broadcast from actual legacy career");
        c.Advance(50);c.RecordFpsShot(true,true);c.RecordFpsRound(true);c.Advance(10);
        Check(c.FinishStream()&&!c.FinishStream()&&c.Profile.CompletedStreams==episodes+1&&c.Profile.Balance==wallet,"one genuine new settlement; no re-credit of historical cash");
        var persisted=new CareerService(store);Check(persisted.HasSave&&persisted.Profile.CareerId==p.CareerId&&persisted.Profile.Revision>revision&&persisted.Profile.History[0].Id==episodes+1&&
            persisted.Profile.CurrentHomeId=="dorm"&&persisted.Profile.FoodEaten==1&&persisted.Profile.EncoderHeight==540&&persisted.Profile.FollowsCreator("nika")&&persisted.Profile.IsCreatorFriend("nika"),"mixed new/old domain state round trips");
        long goodRevision=persisted.Profile.Revision;
        File.WriteAllText(store.SavePath,"truncated test primary; only isolated copy");
        var recovered=new CareerService(store);
        Check(recovered.HasSave&&recovered.LoadStatus==CareerLoadStatus.Recovered&&recovered.Profile.CareerId==p.CareerId&&recovered.Profile.Revision<goodRevision&&recovered.Profile.Balance==wallet,"backup recovers same valid career without depositing twice");
        Check(File.ReadAllBytes(old).SequenceEqual(original),"actual tagged input was read-only");
        Console.WriteLine(e[1]+": schema "+e[2]+" -> "+p.Version+"; "+episodes+" completed old shows, old wallet "+wallet+" RUB, original paid mic, stored finishes, new slot actions and backup recovery PASS");
    }
}
