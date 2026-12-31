using System;
using System.Collections.Concurrent;
using UnityEngine;
using MonthlyRow=FLow.LiveProgress.Season;

namespace FLow
{
    internal enum LeaderboardRewardStatus { Loading, PendingResult, NotEligible, Ready, Requesting, Requested, Error }

    public sealed partial class FlowGame
    {
        readonly ConcurrentQueue<Action> rankReplies=new();
        MonthlyRow requestingRank;
        double rankDeadline,nextRankTick;
        int rankGeneration;
        internal int RankRewardRevision {get;private set;}

        static bool HasRankJournal(MonthlyRow row)=>row.walletBefore!=null && row.walletBefore.Length>0;
        bool RankOwner(MonthlyRow row)=>IsRankPreview(row) || (!QaSandboxActive && !row.preview &&
            !string.IsNullOrWhiteSpace(row.ownerUid) && row.ownerUid==MonthlyOwner());
        internal MonthlyRow PendingRankPresentation=>Live?.seasons?.Find(r=>r.collected && r.awaitingPresentation && RankOwner(r));
        internal MonthlyRow NextRankReward=>Live?.seasons?.Find(CanClaimSeason);
        internal bool IsRankReceiptOwner(string id)=>Live?.seasons?.Exists(r=>
            r.collected && r.rewardRequestId==id && RankOwner(r))==true;

        internal static LeaderboardRewardStatus ClassifyRank(MonthlyWorldResult r)
        {
            if(r==null || !r.processed || !r.finalized)return LeaderboardRewardStatus.PendingResult;
            if((r.rewardRequested || r.alreadyRequested) && !string.IsNullOrWhiteSpace(r.rewardRequestId))
                return LeaderboardRewardStatus.Requested;
            if(!r.isTop10 || r.rank<1 || r.rank>10 || !r.canRequestReward || r.rewardRequested || r.alreadyRequested)
                return LeaderboardRewardStatus.NotEligible;
            return LeaderboardRewardStatus.Ready;
        }

        bool AcceptRankResult(MonthlyRow row,MonthlyWorldResult result)
        {
            if(requestingRank==row)return false;
            var status=ClassifyRank(result);
            if(row.rewardState==LeaderboardRewardStatus.Error && status==LeaderboardRewardStatus.Ready)return false;
            if(row.rewardState==status && string.IsNullOrEmpty(row.error))return false;
            row.rewardState=status;
            row.error="";
            RankRewardRevision++;
            return true;
        }

        void RankReadFailed(MonthlyRow row,string error)
        {
            row.rewardState=LeaderboardRewardStatus.Error;
            row.error=error;
            RankRewardRevision++;
            SaveEvents();
        }

        internal bool MarkRankPresented(string requestId)
        {
            var row=PendingRankPresentation;
            if(row==null || string.IsNullOrWhiteSpace(requestId) || row.rewardRequestId!=requestId)return false;
            row.awaitingPresentation=false;
            RankRewardRevision++;
            SaveEvents();
            return true;
        }

        internal bool ClaimSeason(MonthlyRow expected=null)
        {
            RefreshMonthlyLeaderboard();
            if(PendingRankPresentation!=null || Live.seasons.Exists(HasRankJournal))return false;
            var row=NextRankReward;
            if(row==null || (expected!=null && row!=expected))return false;
            if(IsRankPreview(row))row.rewardRequestId="QA-"+Guid.NewGuid().ToString("N");
            return GrantRank(row);
        }

        int[] RankWallet()=>new[]{gold,BoosterUses(BoosterKind.Slot),BoosterUses(BoosterKind.SweetPick),
            BoosterUses(BoosterKind.Ufo),BoosterUses(BoosterKind.Blaster)};

        static int[] RankTarget(int[] before,int place)
        {
            var after=(int[])before.Clone();
            foreach(var item in LeaderboardPrizesForPlace(place))
            {
                int index=item.Type==1?0:item.Type-7;
                if(index<0 || index>=after.Length || item.Amount<0)throw new InvalidOperationException("Invalid rank prize");
                after[index]=(int)Math.Min(int.MaxValue,(long)after[index]+item.Amount);
            }
            return after;
        }

        bool GrantRank(MonthlyRow row)
        {
            if(!RankOwner(row) || row.collected || string.IsNullOrWhiteSpace(row.rewardRequestId) ||
                row.place<1 || row.place>10 || Live.seasons.Exists(other=>other!=row && other.collected &&
                (other.month==row.month || other.rewardRequestId==row.rewardRequestId)))return false;
            try
            {
                if(!HasRankJournal(row))
                {
                    if(!CanClaimSeason(row))return false;
                    var before=RankWallet();
                    row.walletAfter=RankTarget(before,row.place);
                    row.walletBefore=before;
                    row.rewardState=LeaderboardRewardStatus.Requested;
                    SaveEvents(); // Persist authorization and exact deltas before modifying any inventory.
                }
                var current=RankWallet();
                if(row.walletBefore.Length!=5 || row.walletAfter?.Length!=5)
                    throw new InvalidOperationException("Invalid rank journal");
                var target=RankTarget(row.walletBefore,row.place);
                for(int i=0;i<5;i++)
                {
                    if(target[i]!=row.walletAfter[i] || row.walletBefore[i]<0)
                        throw new InvalidOperationException("Rank reward changed");
                    if(target[i]!=row.walletBefore[i] && current[i]!=row.walletBefore[i] && current[i]!=target[i])
                        throw new InvalidOperationException("Rank wallet conflict");
                }
                for(int i=0;i<5;i++)
                {
                    if(target[i]==row.walletBefore[i] || current[i]==target[i])continue;
                    if(i==0)SetGold(target[i]);
                    else PlayerPrefs.SetInt(BoosterUsesKey((BoosterKind)(i-1)),target[i]);
                }
                PlayerPrefs.Save();
                row.collected=true;
                row.awaitingPresentation=true;
                row.rewardState=LeaderboardRewardStatus.Requested;
                row.error="";
                row.walletBefore=row.walletAfter=null;
                Live.monthlyPrize=Math.Max(0,Live.monthlyPrize-row.prize);
                Live.receipt="World #"+row.place+"  "+LeaderboardRewardSummary(row.place);
                RankRewardRevision++;
                SaveEvents();
                return true;
            }
            catch(Exception ex)
            {
                RankReadFailed(row,ex is InvalidOperationException?ex.Message:"Unable to save reward");
                return false;
            }
        }

        internal MonthlyRow RankError=>Live?.seasons?.Find(r=>!r.collected && RankOwner(r) && r.rewardState==LeaderboardRewardStatus.Error);
        internal void RetryRankReward()
        {
            var row=RankError;
            if(row==null)return;
            if(HasRankJournal(row)){GrantRank(row);return;}
            row.rewardState=LeaderboardRewardStatus.Loading;
            row.error="";
            RefreshSeasonResults();
            SaveEvents();
            nextRankTick=0;
        }

        void TickMonthlyRewards()
        {
            if(Live?.seasons==null)return;
            while(rankReplies.TryDequeue(out var action))action();
            double now=Time.realtimeSinceStartupAsDouble;
            if(now<nextRankTick)return;
            nextRankTick=now+.5;
            if(requestingRank!=null)
            {
                if(!Live.seasons.Contains(requestingRank) || !RankOwner(requestingRank))
                { requestingRank=null; rankGeneration++; }
                else if(now>=rankDeadline)
                {
                    var failed=requestingRank;
                    requestingRank=null;
                    rankGeneration++;
                    RankReadFailed(failed,"Reward request timed out");
                }
                return;
            }
            if(PendingRankPresentation!=null)return;
            var journal=Live.seasons.Find(HasRankJournal);
            if(journal!=null)
            {
                if(journal.rewardState!=LeaderboardRewardStatus.Error && RankOwner(journal))GrantRank(journal);
                return;
            }
            if(playing || QaSandboxActive || !(LeaderboardBackend is IMonthlyRewardBackend backend))return;
            var row=Live.seasons.Find(r=>!r.collected && RankOwner(r) && r.rewardState==LeaderboardRewardStatus.Ready);
            if(row==null || !TryWorldResult(row,out var r) || r.rank!=row.place || ClassifyRank(r)!=LeaderboardRewardStatus.Ready)return;
            SendRankRequest(backend,row,now);
        }

        void SendRankRequest(IMonthlyRewardBackend backend,MonthlyRow row,double now)
        {
            int version=++rankGeneration,rank=row.place;
            string owner=row.ownerUid,month=row.month;
            if(string.IsNullOrEmpty(row.requestToken))row.requestToken=Guid.NewGuid().ToString("N");
            requestingRank=row;
            rankDeadline=now+30;
            row.rewardState=LeaderboardRewardStatus.Requesting;
            RankRewardRevision++;
            SaveEvents();
            void Done(MonthlyWorldResult reply)=>rankReplies.Enqueue(()=>
            {
                if(version!=rankGeneration || requestingRank!=row)return;
                requestingRank=null;
                if(LeaderboardBackend!=backend || !Live.seasons.Contains(row) || !RankOwner(row))return;
                if(reply==null || reply.ownerUid!=owner || reply.seasonId!=month || reply.rank!=rank ||
                   row.month!=month || row.place!=rank || row.ownerUid!=owner ||
                   !reply.processed || !reply.finalized || !reply.isTop10 || !reply.rewardRequested ||
                   string.IsNullOrWhiteSpace(reply.rewardRequestId))
                { RankReadFailed(row,"Invalid reward response");return; }
                row.rewardRequestId=reply.rewardRequestId;
                row.rewardState=LeaderboardRewardStatus.Requested;
                RankRewardRevision++;
                if(!reply.alreadyRequested && reply.grantAuthorized && CanClaimSeason(row))
                    GrantRank(row);
                else SaveEvents();
            });
            try {backend.RequestWorldReward(month,owner,rank,row.requestToken,Done);}
            catch(Exception){Done(null);}
        }
    }
}
