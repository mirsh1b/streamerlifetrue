using System;
using System.Globalization;
using System.IO;
using System.Linq;
using StreamerLifeTrue;
// Compiled twice against separate trees. Never discovers or opens a real player profile.
internal static class Qualified012Probe {
 private static int checks;
 static void Must(bool condition,string step){if(!condition)throw new Exception(step);checks++;}
 static string[] Values(CareerService c){
  var p=c.Profile;var e=p.History[0];
  return new object[]{p.CareerId,p.Revision,p.Balance,p.PendingDonations,p.TotalCashTransferred,p.TotalGrossDonations,p.TotalGrossPaidSubscriptions,
   p.TotalPlatformFees,p.CompletedStreams,p.TotalStreamTicks,p.LifetimeFollows,p.Subscribers,p.PaidSubscribers,p.Reputation,p.CurrentHomeId,p.FoodSpentRubles,
   p.FoodPurchases,p.FoodEaten,p.FridgePortions,p.HoldingFood,c.WorldMinutes,c.Hunger01,c.Energy01,p.DeskFinishIndex,p.WallPaintIndex,p.FloorFinishIndex,
   p.CeilingPaintIndex,p.CurtainFinishIndex,p.DeliveryProductId,p.PendingDeskMatId,p.EquippedDeskMatId,p.MicGain,p.EncoderHeight,p.EncoderFps,p.EncoderKbps,
   p.IsCreatorFriend("nika"),p.FollowsCreator("nika"),string.Join("|",p.CreatorMessages("nika").Select(x=>x.FromPlayer+":"+x.Text)),e.Id,e.PayoutRubles,e.Recap.Title,e.Recap.DistinctViewers,p.BroadcastWeeks.Count,p.BroadcastWeeks[0].PayoutRubles}
   .Select(x=>Convert.ToString(x,CultureInfo.InvariantCulture)).ToArray();}
 static void Main(string[] args){
  CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;var dir=args[0];var store=new CareerStore(dir);string file=Path.Combine(dir,"snapshot.txt");
#if OLD
  if(Directory.Exists(dir))throw new Exception("new synthetic slot only");
  var c=new CareerService(store);Must(c.StartNewCareer(false)&&c.Profile.Version==5,"frozen 0.1.2 RC / schema 5");
  Must(c.SetTestHome("comfort")&&c.SetInteriorPaint(3,4,1,2,5)&&c.SetEncoderSettings(540,24,4500),"room/paint/encoder");
  Must(c.SetFollowedCreator("nika",true)&&c.AddCreatorFriend("nika")&&c.SendCreatorMessage("nika","Сохраняем запись из старого эфира."),"friend and message");
  Must(c.PurchaseDeskMat("mat_small_ink")&&c.PickUpDelivery(),"actual paid unpacked desk mat, not installed");
  Must(c.BuyFridgePortion(1)&&c.TakeFridgePortion()&&c.EatHeldPortion(),"actual food money and stock");
  Must(c.StartFreeStream(4813,"Проверка старой комнаты")&&c.SetMicGain(.55)&&c.SetFreeStreamGame(true),"independent stream");
  for(int i=0;i<300;i+=2){c.Advance(2);c.AdvanceWorldTime(2);if(i%6==0)c.RecordFpsShot(true,true);if(i>0&&i%40==0)c.RecordFpsRound(true);if(c.ActiveSession.ActiveQuestion!=null)c.AnswerQuestion();}
  Must(c.FinishStream()&&!c.FinishStream()&&c.TakeFridgePortion()&&c.FlushWorldTime(),"actual finish and held portion");
  c=new CareerService(store);var vals=Values(c);File.WriteAllLines(file,vals);
  Console.WriteLine($"RC4 source wrote {vals.Length} expected fields, schema 5, cash={c.Profile.Balance}, paid for food={c.Profile.FoodSpentRubles}, held={c.Profile.HoldingFood}, mat={c.Profile.DeliveryProductId}.");
#else
  var expected=File.ReadAllLines(file);var c=new CareerService(store);Must(c.HasSave&&c.Profile.Version==6,"actual RC4 save read by post");
  var actual=Values(c);Must(actual.Length==expected.Length,"shape");for(int i=0;i<actual.Length;i++)Must(actual[i]==expected[i],"field "+i+": "+expected[i]+" -> "+actual[i]);
  var cash=c.Profile.Balance;var due=c.Profile.PendingDonations;var food=c.Profile.FoodEaten;var episodes=c.Profile.CompletedStreams;var next=c.Profile.NextFoodPurchaseId;
  Must(c.Profile.RegularViewers.Count==0&&c.Profile.StudioOffer==null&&c.Profile.DirectIncomeRubles==0,"no manufactured paid partnerships or regulars");
  Must(c.EatHeldPortion()&&!c.EatHeldPortion()&&c.InstallDelivery()&&c.Profile.IsDeskMatOwned("mat_small_ink")&&c.Profile.Balance==cash&&c.Profile.FoodEaten==food+1,"one old delivery, one old portion, no second debit");
  Must(c.BuyFridgePortion(next)&&c.BuyFridgePortion(next)&&c.Profile.Balance==cash-85,"only one charge on retry");
  Must(c.SetTestHome("dorm")&&c.SetTestHome("comfort")&&c.Profile.PendingDonations==due&&c.Profile.CompletedStreams==episodes,"free two-way migration preserves ledger");
  c=new CareerService(store);Must(c.HasSave&&c.Profile.IsCreatorFriend("nika")&&c.Profile.CurrentHomeId=="comfort"&&c.Profile.FoodEaten==food+1&&c.Profile.EquippedDeskMatId=="mat_small_ink","post-migration save reload");
  Console.WriteLine($"RC4 -> post schema 6: {checks} checks across {actual.Length} exact historical fields + physical continuation; new debit 85 RUB once.");
#endif
 }
}
