using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    public sealed partial class FlowGame
    {
        const string AlbumJournalKey=LiveKey+".album.claim";
        [Serializable] sealed class AlbumClaim
        {
            public int season,oldSets,sets,cosmetics;
            public int[] before,target;
            public long oldExpiry,expiry;
            public string receipt;
            public bool final;
        }

        int[] AlbumBalances()=>new[]{gold,BoosterUses(BoosterKind.Slot),BoosterUses(BoosterKind.SweetPick),
            BoosterUses(BoosterKind.Ufo),BoosterUses(BoosterKind.Blaster)};

        bool CommitAlbumClaim(List<Prize> items,int sets,int unlocks,bool final)
        {
            if(PlayerPrefs.HasKey(AlbumJournalKey) || HasSpinJournal || HasSpinPopup)return false;
            var tx=new AlbumClaim{season=Live.dropSeasonId,oldSets=Live.sets,sets=sets,cosmetics=unlocks,
                before=AlbumBalances(),oldExpiry=doubleSpeedExpiryTicks,expiry=doubleSpeedExpiryTicks,
                final=final,receipt=string.Join(" + ",items)};
            tx.target=(int[])tx.before.Clone();
            foreach(var item in items)
            {
                if(item.Type==17)
                {
                    long start=Math.Max(DateTime.UtcNow.Ticks,tx.expiry);
                    tx.expiry=Math.Min(DateTime.MaxValue.Ticks,start+TimeSpan.FromMinutes(item.Amount).Ticks);
                }
                else if(item.Type==1 || item.Type>=8 && item.Type<=11)
                {
                    int i=item.Type==1?0:item.Type-7;
                    tx.target[i]=(int)Math.Min(int.MaxValue,(long)tx.target[i]+item.Amount);
                }
            }
            PlayerPrefs.SetString(AlbumJournalKey,JsonUtility.ToJson(tx));
            PlayerPrefs.Save();
            return RecoverAlbumClaim();
        }

        bool RecoverAlbumClaim()
        {
            if(!PlayerPrefs.HasKey(AlbumJournalKey))return true;
            AlbumClaim tx;
            try { tx=JsonUtility.FromJson<AlbumClaim>(PlayerPrefs.GetString(AlbumJournalKey)); }
            catch(ArgumentException){return false;}
            if(tx==null || tx.season!=Live.dropSeasonId || tx.before?.Length!=5 || tx.target?.Length!=5 ||
                (Live.sets!=tx.oldSets && Live.sets!=tx.sets))return false;
            var now=AlbumBalances();
            for(int i=0;i<5;i++)
                if(tx.before[i]!=tx.target[i] && now[i]!=tx.before[i] && now[i]!=tx.target[i])return false;
            if(tx.expiry!=tx.oldExpiry && doubleSpeedExpiryTicks!=tx.oldExpiry && doubleSpeedExpiryTicks!=tx.expiry)return false;
            if(now[0]==tx.before[0] && now[0]!=tx.target[0])SetGold(tx.target[0]);
            for(int i=1;i<5;i++)
                if(now[i]==tx.before[i] && now[i]!=tx.target[i])PlayerPrefs.SetInt(BoosterUsesKey((BoosterKind)(i-1)),tx.target[i]);
            if(tx.oldExpiry!=tx.expiry)
            {
                doubleSpeedExpiryTicks=tx.expiry;
                PlayerPrefs.SetString(DoubleSpeedExpiryKey,tx.expiry.ToString());
            }
            Live.sets=tx.sets;
            Live.albumCosmetics|=tx.cosmetics;
            Live.albumPrize|=tx.final;
            Live.cardReceipt=Live.receipt=tx.receipt;
            SaveEvents();
            PlayerPrefs.DeleteKey(AlbumJournalKey);
            PlayerPrefs.Save();
            return true;
        }

        // Album only. The authenticated transport must validate identity and remote revision.
        [Serializable] internal sealed class AlbumSnapshot
        {
            public int schemaVersion;
            public AlbumState state;
        }

        internal string CreateAlbumSnapshot()
        {
            var state=JsonUtility.FromJson<AlbumState>(JsonUtility.ToJson(Live));
            return JsonUtility.ToJson(new AlbumSnapshot{schemaVersion=4,state=state});
        }

        internal bool TryApplyAlbumSnapshot(string json,string expectedLocal)
        {
            if(string.IsNullOrEmpty(json) || HasCardPresentation || playing || Live.inAttempt || spinBusy ||
                PlayerPrefs.HasKey(AlbumJournalKey) || HasSpinJournal || HasSpinPopup ||
                expectedLocal!=CreateAlbumSnapshot())return false;
            AlbumSnapshot snapshot;
            try { snapshot=JsonUtility.FromJson<AlbumSnapshot>(json); }
            catch(ArgumentException){return false;}
            if(snapshot==null || snapshot.schemaVersion!=4 || snapshot.state==null)return false;
            var s=snapshot.state;
            if(s.dropSeasonId!=Live.dropSeasonId || s.dropSeasonId!=Schedule.cardCollectionLiveOps.season ||
                s.serverRevision<Live.serverRevision || s.spinRevision<Live.spinRevision || s.spinPool<0 || s.spinPool>=Schedule.spin.pools.Length ||
                s.spins<0 || s.tokens<0 || s.packs<0 || s.sets<0 || s.sets>63 ||
                (s.owned>>54)!=0 || (s.unseenCards&~s.owned)!=0 || (Live.owned&~s.owned)!=0 ||
                (Live.sets&~s.sets)!=0 || Live.albumPrize && !s.albumPrize ||
                s.albumPrize && s.sets!=63 || s.dropTimes<0 || s.dropTimes>cardDrop.maximum ||
                s.dropAttempts<0 || s.cardMisses!=null && s.cardMisses.Length!=0 &&
                    (s.cardMisses.Length!=6 || Array.Exists(s.cardMisses,v=>v<0)) ||
                s.pendingDraws?.Exists(v=>!ValidReceipt(v,true))==true ||
                s.pendingPacks?.Exists(v=>!ValidReceipt(v,false))==true ||
                s.packs!=(s.pendingPacks?.Count??0) || s.revealingPack && !ValidReceipt(s.activePack,false))return false;
            if(!TryPrepareLuckySpin(s))return false;
            // JsonUtility can materialize an empty inline class for an inactive pack.
            if(!s.revealingPack)s.activePack=null;
            for(int i=0;i<6;i++)
                if((s.sets&(1<<i))!=0 && ((s.owned>>(9*i))&511)!=511)return false;
            if(Live.hasExpiredAlbum && (!s.hasExpiredAlbum || s.expiredAlbumSeason<Live.expiredAlbumSeason))return false;
            s.albumCosmetics|=Live.albumCosmetics;
            s.albumTutorial|=Live.albumTutorial;
            // A same-season sync must not remove trophies from an older device.
            s.ownedAlbumCardIds??=new List<string>();
            var archive=new HashSet<string>(s.ownedAlbumCardIds);
            if(Live.ownedAlbumCardIds!=null)
                foreach(var id in Live.ownedAlbumCardIds)
                    if(archive.Add(id))s.ownedAlbumCardIds.Add(id);
            var next=JsonUtility.FromJson<LiveProgress>(JsonUtility.ToJson(Live));
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(s),next);
            PlayerPrefs.SetString(LiveKey+".previousSync",expectedLocal);
            for(int i=0;i<54;i++)if(next.Has(i))next.EnsureOwnedTrophy(i);
            Live=next;
            Live.OpenAlbumOffers(EventNow);
            OpenedPack=null;
            SaveEvents();
            return true;
        }
    }
}
