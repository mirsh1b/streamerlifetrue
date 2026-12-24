namespace StreamerLifeTrue
{
    // Unfinished, personal, unrelated and duplicate matches cannot become social evidence.
    internal static class CreatorPracticeReceipt
    {
        internal static bool Record(CareerService career,string partner,long ticket,ContourRound round)
            =>career!=null&&career.ActiveSession==null&&round!=null&&round.Done&&!string.IsNullOrEmpty(partner)&&ticket>0
              &&round.Teammate!=null&&round.FriendId==partner&&round.FriendInviteNumber==ticket&&round.PartnerActions>0
              &&career.RecordCreatorTeamRound(partner,ticket,1,round.TeamWon,round.PlayerTags,round.FriendTags,round.PartnerActions);
    }
}
