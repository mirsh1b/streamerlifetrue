namespace StreamerLifeTrue
{
    // Unfinished, personal, unrelated and duplicate matches cannot become social evidence.
    internal static class CreatorPracticeReceipt
    {
        internal static bool Record(CareerService career,string partner,long ticket,ContourRound round)
            =>career!=null&&career.ActiveSession==null&&round!=null&&round.Done&&!string.IsNullOrEmpty(partner)&&ticket>0
              &&career.RecordCreatorPracticeRound(partner,ticket,1,round.Won);
    }
}
