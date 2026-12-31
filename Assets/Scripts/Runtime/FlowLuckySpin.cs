using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    internal enum SpinPresentation { TraverseAndLand, ImmediateReceive }

    [Serializable] internal sealed class SpinRecord
    {
        public string requestId, rewardPoolId, selectedEntryId, activeRewardPoolIdAfter, receipt;
        public string[] orderedRemainingEntryIdsBeforeSpin;
        // Archived presentation only. Never use client-saved reward JSON to grant items.
        public string awardedEntry;
        public int duplicateTickets, slot, sourceSubPoolId, rewardPoolCycleBefore, rewardPoolCycleAfter, cost;
        public bool rewardPoolChanged;
        public SpinPresentation presentationMode;
    }

    // RID 12647, SGRewardContext.Create. The popup owns presentation.
    [Serializable] internal sealed class SpinRewardContext
    {
        public string sourceType="LuckySpin",sourceId,transactionId,presentationKey="lucky_spin_result";
        public bool suppressPresentation=true;
        public int balanceAfterDebit;
    }

    // Absolute targets allow replay after a stop between inventory and event saves.
    [Serializable] internal sealed class SpinPopupReceipt
    {
        public long revision;
        public int season;
        public SpinRecord record;
        public LiveSchedule.SpinEntry prize;
    }

    [Serializable] internal sealed class SpinJournal
    {
        public LiveProgress after;
        public int journalVersion;
        public SpinRewardContext context;
        public bool rollingBack;
        public int type, beforeBalance, targetBalance;
        public long expectedRevision;
    }

    // The serialized layout binds positional stock to stable IDs, including across app upgrades.
    [Serializable] internal sealed class SpinPoolLayout
    {
        public string rewardPoolId,configHash;
        public string[] entryIds;
    }

    public sealed partial class FlowGame
    {
        const int SpinSaveSchema=1;
        static readonly string[] OriginalSpinHashes={
            "C0931B821396B2D2","0790944C9EF5AC96","BEC1B2E92949DD11","39A141E882567DE2"};
        static string SpinNumber(int value)=>value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // RID 12453/12454: UTF-16 code units, delimiter 0xff per field, invariant X16.
        string BuildConfigHash(LiveSchedule.Pool pool,string[] order)
        {
            ulong hash=0xcbf29ce484222325UL;
            void Append(string value)
            {
                foreach(char c in value??"")hash=unchecked((hash^c)*0x100000001b3UL);
                hash=unchecked((hash^255UL)*0x100000001b3UL);
            }
            Append(Schedule.luckySpinId);
            Append(SpinNumber(Schedule.spinContentRevision));
            Append(pool.id);
            Append(SpinNumber(pool.repeat));
            foreach(int group in pool.order)Append(SpinNumber(group));
            foreach(string id in order)
            {
                var e=Array.Find(pool.entries,x=>x.id==id);
                if(e==null)return null;
                Append(e.id);
                Append(SpinNumber(e.group));
                Append(e.enabled==1?"1":"0");
                Append(SpinNumber(e.quantity));
                Append(SpinNumber(e.weight));
                Append(SpinNumber(e.type));
                Append(((float)e.amount).ToString(System.Globalization.CultureInfo.InvariantCulture));
                Append(e.type==52?SpinNumber(e.card):"");
            }
            return hash.ToString("X16",System.Globalization.CultureInfo.InvariantCulture);
        }

        static bool SpinId(string id)=>!string.IsNullOrWhiteSpace(id) && id.Trim()==id;

        // This board supports the four 12-slot, single-stock pools of 0.68.
        bool TryValidateSpinRoot()
        {
            var wheel=Schedule?.spin;
            if(wheel?.pools?.Length!=4 || wheel.prices?.Length!=12 || !SpinId(Schedule.luckySpinId) ||
                Schedule.spinContentRevision<1 || Array.Exists(wheel.prices,x=>x<=0) ||
                wheel.passes<=0 || wheel.passes>1000 || !(wheel.step>0) || float.IsInfinity(wheel.step) ||
                !(wheel.slowdown>=1) || float.IsInfinity(wheel.slowdown))return false;
            var ids=new HashSet<string>();
            for(int i=0;i<wheel.pools.Length;i++)
            {
                var pool=wheel.pools[i];
                if(pool?.entries?.Length!=12 || pool.order==null || !SpinId(pool.id) || !ids.Add(pool.id) ||
                    pool.repeat!=(i==3?1:0))return false;
                var groups=new HashSet<int>(pool.order);
                if(groups.Count!=pool.order.Length || groups.Count==0)return false;
                var used=new HashSet<int>();
                var entries=new HashSet<string>();
                foreach(var e in pool.entries)
                {
                    if(e==null || !SpinId(e.id) || !entries.Add(e.id) || !groups.Contains(e.group) ||
                        e.enabled!=1 || e.quantity!=1 || e.weight<=0 || e.amount<=0)return false;
                    used.Add(e.group);
                    if(e.type==52)
                    {
                        if(e.amount!=1 || Schedule.cards==null || e.card<1 || e.card>Schedule.cards.Length ||
                            Schedule.cards[e.card-1]==null)return false;
                        int stars=Schedule.cards[e.card-1].stars;
                        if(stars<1 || Schedule.duplicateTicketsByStars==null ||
                            stars>Schedule.duplicateTicketsByStars.Length || Schedule.DuplicateTickets(e.card-1)<0)return false;
                    }
                    else if(e.card!=0 || (e.type!=1 && (e.type<8 || e.type>11)))return false;
                }
                if(!groups.SetEquals(used))return false;
            }
            return true;
        }

        static void ResetSpinLayout(AlbumState s)
        {
            s.spinSchema=s.spinContentRevision=0;
            s.luckySpinId=s.activeRewardPoolId=null;
            s.spinLayouts=null;
            s.completedOneTimeRewardPoolIds=null;
            s.spinPrices=null;
        }

        void StampSpinLayout(AlbumState s)
        {
            var pools=Schedule.spin.pools;
            s.spinSchema=SpinSaveSchema;
            s.luckySpinId=Schedule.luckySpinId;
            s.spinContentRevision=Schedule.spinContentRevision;
            s.spinPrices=(int[])Schedule.spin.prices.Clone();
            s.activeRewardPoolId=pools[s.spinPool].id;
            s.completedOneTimeRewardPoolIds=new string[s.spinPool];
            for(int i=0;i<s.spinPool;i++)s.completedOneTimeRewardPoolIds[i]=pools[i].id;
            s.spinLayouts=Array.ConvertAll(pools,p=>{
                var ids=Array.ConvertAll(p.entries,e=>e.id);
                return new SpinPoolLayout{rewardPoolId=p.id,entryIds=ids,configHash=BuildConfigHash(p,ids)};
            });
        }

        static bool ReachableSpinMask(LiveSchedule.Pool pool,int mask)
        {
            bool earlierRemaining=false;
            foreach(int group in pool.order)
            {
                bool remaining=false;
                for(int j=0;j<pool.entries.Length;j++)
                {
                    if(pool.entries[j].group!=group)continue;
                    if((mask&(1<<j))==0)remaining=true;
                    else if(earlierRemaining)return false;
                }
                earlierRemaining|=remaining;
            }
            return earlierRemaining;
        }

        bool ValidSpinRecord(SpinRecord record,out int index,out int mask)
        {
            mask=4095;
            index=-1;
            if(record==null || !SpinId(record.requestId) || record.orderedRemainingEntryIdsBeforeSpin==null)return false;
            var pools=Schedule.spin.pools;
            int n=Array.FindIndex(pools,p=>p.id==record.rewardPoolId);
            if(n<0)return false;
            var pool=pools[n];
            index=Array.FindIndex(pool.entries,e=>e.id==record.selectedEntryId);
            var ids=record.orderedRemainingEntryIdsBeforeSpin;
            if(index<0 || ids.Length<1 || ids.Length>12 || record.sourceSubPoolId!=pool.entries[index].group ||
                record.cost!=Schedule.spin.prices[12-ids.Length] || record.rewardPoolCycleBefore<0 ||
                (n<3 && record.rewardPoolCycleBefore!=0))return false;
            foreach(string id in ids)
            {
                int slot=Array.FindIndex(pool.entries,e=>e.id==id);
                if(slot<0 || (mask&(1<<slot))==0)return false;
                mask&=~(1<<slot);
            }
            bool change=ids.Length==1 && pool.repeat==0;
            if((mask&(1<<index))!=0 || !ReachableSpinMask(pool,mask) ||
                (ids.Length>1 && !ReachableSpinMask(pool,mask|(1<<index))) ||
                change!=record.rewardPoolChanged || record.activeRewardPoolIdAfter!=pools[change?n+1:n].id ||
                record.rewardPoolCycleAfter!=record.rewardPoolCycleBefore+(ids.Length==1 && !change?1:0))return false;
            var entry=pool.entries[index];
            return record.duplicateTickets==0 || (entry.type==52 && record.duplicateTickets==Schedule.DuplicateTickets(entry.card-1));
        }

        // Validate first, mutate only after every pool, receipt and stock value has passed.
        bool TryPrepareLuckySpin(AlbumState s)
        {
            if(s==null || !TryValidateSpinRoot() || s.spinRevision<0 || s.spinCycle<0 ||
                s.spinPool<0 || s.spinPool>=4 || s.spins<0 || s.spins>=12 ||
                (s.spinPool!=3 && s.spinCycle!=0) || (s.spinMask&~4095)!=0 ||
                s.spinHistory?.Count>20 || s.spinStock?.Length>0 && s.spinStock.Length!=12)return false;
            var pools=Schedule.spin.pools;
            bool legacy=s.spinSchema==0;
            bool fresh=legacy && s.spins==0 && s.spinMask==0 && s.spinPool==0 && s.spinCycle==0 &&
                !(s.spinHistory?.Count>0) && !(s.spinStock?.Length>0);
            if(legacy)
            {
                if(!string.IsNullOrEmpty(s.luckySpinId) || s.spinContentRevision!=0 ||
                    !string.IsNullOrEmpty(s.activeRewardPoolId) || s.spinLayouts?.Length>0 ||
                    s.completedOneTimeRewardPoolIds?.Length>0 || s.spinPrices?.Length>0)return false;
            }
            else if(s.spinSchema!=SpinSaveSchema || s.luckySpinId!=Schedule.luckySpinId ||
                s.spinContentRevision!=Schedule.spinContentRevision || s.spinLayouts?.Length!=4 ||
                s.activeRewardPoolId!=pools[s.spinPool].id || s.spinPrices?.Length!=12 ||
                (s.completedOneTimeRewardPoolIds?.Length??0)!=s.spinPool)return false;
            for(int i=0;i<12;i++)
                if(!fresh && Schedule.spin.prices[i]!=(legacy?50*(i+1):s.spinPrices[i]))return false;

            int mask=0,used=0;
            var stock=new int[12];
            bool changed=legacy;
            for(int i=0;i<4;i++)
            {
                var pool=pools[i];
                var layout=legacy?null:s.spinLayouts[i];
                if(!legacy && (layout?.rewardPoolId!=pool.id || layout.entryIds?.Length!=12 ||
                    new HashSet<string>(layout.entryIds).Count!=12 || !SpinId(layout.configHash) ||
                    i<s.spinPool && s.completedOneTimeRewardPoolIds[i]!=pool.id))return false;
                var oldIds=layout?.entryIds??new string[12];
                if(legacy)for(int j=0;j<12;j++)oldIds[j]=SpinNumber(j+1);
                if(!fresh && BuildConfigHash(pool,oldIds)!=(legacy?OriginalSpinHashes[i]:layout.configHash))return false;
                for(int j=0;j<12;j++)
                {
                    int slot=fresh?j:Array.FindIndex(pool.entries,e=>e.id==oldIds[j]);
                    if(slot<0)return false;
                    changed|=j!=slot;
                    if(i!=s.spinPool)continue;
                    bool claimed=(s.spinMask&(1<<j))!=0;
                    if(s.spinStock?.Length==12 && s.spinStock[j]!=(claimed?0:1))return false;
                    stock[slot]=claimed?0:1;
                    if(claimed){mask|=1<<slot;used++;}
                }
            }
            if(used!=s.spins || !ReachableSpinMask(pools[s.spinPool],mask))return false;
            var requests=new HashSet<string>(StringComparer.Ordinal);
            // Walk backwards from the board. A truncated history can start mid-pool.
            int previousMask=mask,previousCycle=s.spinCycle;
            string previousPool=pools[s.spinPool].id;
            if(s.spinHistory?.Count>s.spinRevision)return false;
            for(int i=(s.spinHistory?.Count??0)-1;i>=0;i--)
            {
                var record=s.spinHistory[i];
                if(!ValidSpinRecord(record,out int slot,out int before) || !requests.Add(record.requestId) ||
                    record.activeRewardPoolIdAfter!=previousPool || record.rewardPoolCycleAfter!=previousCycle)return false;
                int after=before|(1<<slot);
                if((after==4095?0:after)!=previousMask)return false;
                previousPool=record.rewardPoolId;
                previousCycle=record.rewardPoolCycleBefore;
                previousMask=before;
            }
            if(s.spinHistory!=null)
                foreach(var record in s.spinHistory)
                {
                    var pool=Array.Find(pools,p=>p.id==record.rewardPoolId);
                    record.slot=Array.FindIndex(pool.entries,e=>e.id==record.selectedEntryId);
                    record.presentationMode=record.orderedRemainingEntryIdsBeforeSpin.Length==1?
                        SpinPresentation.ImmediateReceive:SpinPresentation.TraverseAndLand;
                }
            s.spinMask=mask;
            s.spinStock=used==0?null:stock;
            if(changed)StampSpinLayout(s);
            return true;
        }

        const string SpinKey=LiveKey+".spin.pending";
        bool spinBusy;

        static ulong SpinHash(string key)
        {
            ulong h=0xcbf29ce484222325UL;
            foreach(char c in key) h=unchecked((h^c)*0x100000001b3UL);
            return h;
        }

        static ulong SpinSample(ulong seed,ulong bound)
        {
            unchecked
            {
                ulong threshold=(0UL-bound)%bound;
                while(true)
                {
                    ulong z=seed+=0x9e3779b97f4a7c15UL;
                    z=(z^(z>>30))*0xbf58476d1ce4e5b9UL;
                    z=(z^(z>>27))*0x94d049bb133111ebUL;
                    z^=z>>31;
                    if(z>=threshold)return z%bound;
                }
            }
        }

        // Kernel.BuildGroupPath + BuildSlotPath, first action/group/slot, selector RuntimeKey.
        static ulong SpinSeed(string request)
        {
            string stream="request/"+request.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+request+
                "/action/4:spin/0/group/10:spin_group/0/slot/9:spin_slot/0/selector/flat_weighted";
            ulong hash=0xcbf29ce484222325UL;
            foreach(byte b in System.Text.Encoding.UTF8.GetBytes(stream))
                hash=unchecked((hash^b)*0x100000001b3UL);
            return SpinHash(request)^hash;
        }

        static int PickSpin(LiveSchedule.Pool pool,int[] stock,string request)
        {
            foreach(int group in pool.order)
            {
                ulong sum=0;
                for(int i=0;i<stock.Length;i++)
                {
                    var e=pool.entries[i];
                    if(e.group==group && stock[i]>0 && e.enabled!=0 && e.weight>0)
                        sum+=(ulong)e.weight;
                }
                if(sum==0)continue;
                ulong roll=SpinSample(SpinSeed(request),sum);
                for(int i=0;i<stock.Length;i++)
                {
                    var e=pool.entries[i];
                    if(e.group!=group || stock[i]<=0 || e.enabled==0 || e.weight<=0)continue;
                    if(roll<(ulong)e.weight)return i;
                    roll-=(ulong)e.weight;
                }
            }
            return -1;
        }

        int SpinBalance(int type) => type==1 ? gold : BoosterUses((BoosterKind)(type-8));

        void WriteSpinBalance(int type,int value)
        {
            if(type==1)SetGold(value);
            else PlayerPrefs.SetInt(BoosterUsesKey((BoosterKind)(type-8)),value);
        }

        const string SpinMirror=SpinKey+".backup";
        internal bool HasSpinJournal=>PlayerPrefs.HasKey(SpinKey) || PlayerPrefs.HasKey(SpinMirror);
        internal string SpinRecoveryIssue {get;private set;}
        internal bool HasSpinPopup=>Live!=null && !string.IsNullOrEmpty(Live.pendingSpinPopup);

        [Serializable] sealed class SpinEnvelope
        {
            public string payload,checksum;
        }

        // Detect partial PlayerPrefs writes. This is not an authentication mechanism.
        static string SpinChecksum(string value)
        {
            using var sha=System.Security.Cryptography.SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(value)));
        }

        static void WriteSpinJournal(SpinJournal tx)
        {
            string payload=JsonUtility.ToJson(tx);
            string raw=JsonUtility.ToJson(new SpinEnvelope{payload=payload,checksum=SpinChecksum(payload)});
            PlayerPrefs.SetString(SpinKey,raw);
            PlayerPrefs.SetString(SpinMirror,raw);
        }

        static SpinJournal ReadSpinJournal(string raw)
        {
            if(string.IsNullOrWhiteSpace(raw))return null;
            try
            {
                var envelope=JsonUtility.FromJson<SpinEnvelope>(raw);
                bool wrapped=!string.IsNullOrEmpty(envelope?.payload);
                if(wrapped && SpinChecksum(envelope.payload)!=envelope.checksum)return null;
                var tx=JsonUtility.FromJson<SpinJournal>(wrapped?envelope.payload:raw);
                if(tx?.after==null || tx.expectedRevision<0 || tx.expectedRevision==long.MaxValue ||
                    tx.after.spinRevision!=tx.expectedRevision+1 || tx.after.tokens<0 ||
                    tx.journalVersion<0 || tx.journalVersion>2 || (!wrapped && tx.journalVersion>=2) ||
                    (tx.type!=52 && tx.type!=1 && (tx.type<8 || tx.type>11)) ||
                    tx.beforeBalance<0 || tx.targetBalance<tx.beforeBalance)return null;
                if(tx.journalVersion==0)tx.context=null;
                else if(tx.context==null || !SpinId(tx.context.transactionId))return null;
                return tx;
            }
            catch(ArgumentException){return null;}
        }

        bool BlockSpin(string reason)
        {
            if(SpinRecoveryIssue!=reason)Debug.LogWarning("Lucky Spin recovery paused: "+reason);
            SpinRecoveryIssue=reason;
            return false;
        }

        bool RecoverSpin()
        {
            if(!HasSpinJournal){SpinRecoveryIssue=null;return true;}
            string raw=PlayerPrefs.GetString(SpinKey,""),backup=PlayerPrefs.GetString(SpinMirror,"");
            var tx=ReadSpinJournal(raw);
            if(raw!=backup)
            {
                var other=ReadSpinJournal(backup);
                if(tx!=null && other!=null)return BlockSpin("Conflicting transaction copies");
                tx??=other;
            }
            if(tx==null)return BlockSpin("Incomplete transaction data");
            if(tx.after.dropSeasonId!=Live.dropSeasonId)return BlockSpin("Transaction season mismatch");
            if(Live.spinRevision==tx.after.spinRevision)
            {
                // A finished save is authoritative, even if the catalog changed since then.
                if(tx.rollingBack || tx.context!=null && (!(Live.spinHistory?.Count>0) ||
                    Live.spinHistory[Live.spinHistory.Count-1]?.requestId!=tx.context.transactionId))
                    return BlockSpin("Committed request mismatch");
                ClearSpinJournal();
                return true;
            }
            if(Live.spinRevision!=tx.expectedRevision)return BlockSpin("Spin revision mismatch");
            if(tx.context!=null && Live.tokens!=tx.context.balanceAfterDebit)
                return BlockSpin("Ticket balance conflict");
            if(tx.rollingBack)
            {
                if(tx.context!=null && !ValidRollbackContext(tx))return BlockSpin("Invalid rollback context");
                return RestoreDebitedSpin(tx,Live) || BlockSpin("Rollback balance conflict");
            }
            if(!TryPrepareLuckySpin(tx.after) || tx.context!=null && !ValidSpinContext(tx))
                return BlockSpin("Incompatible reward configuration");
            if(tx.context!=null)
            {
                if(!TryPrepareLuckySpin(Live) || Live.activeRewardPoolId!=tx.context.sourceId)
                    return BlockSpin("Board changed");
                var last=tx.after.spinHistory[tx.after.spinHistory.Count-1];
                if(!ValidSpinRecord(last,out _,out int mask) || mask!=Live.spinMask ||
                    last.rewardPoolCycleBefore!=Live.spinCycle || Live.spinHistory?.Exists(r=>r.requestId==last.requestId)==true)
                    return BlockSpin("Previous draw mismatch");
                if(tx.type==52)
                {
                    var entry=CurrentPool.entries[last.slot];
                    if(Live.Has(entry.card-1)!=(last.duplicateTickets>0))
                        return BlockSpin("Card ownership conflict");
                }
            }
            if(tx.type!=52 && SpinBalance(tx.type)!=tx.beforeBalance && SpinBalance(tx.type)!=tx.targetBalance)
                return BlockSpin("Reward balance conflict");
            bool applied=ApplySpin(tx);
            return applied || !HasSpinJournal || BlockSpin("Grant not confirmed");
        }

        void ClearSpinJournal()
        {
            PlayerPrefs.DeleteKey(SpinKey);
            PlayerPrefs.DeleteKey(SpinMirror);
            PlayerPrefs.Save();
            SpinRecoveryIssue=null;
        }

        // Rebase just the board. A pending draw must never roll back another event's save.
        LiveProgress CommitSpinBoard(SpinJournal tx)
        {
            var board=tx.after;
            var result=JsonUtility.FromJson<LiveProgress>(JsonUtility.ToJson(Live));
            result.spinRevision=board.spinRevision;
            result.spinMask=board.spinMask;
            result.spinStock=board.spinStock;
            result.spinCycle=board.spinCycle;
            result.spinPool=board.spinPool;
            result.spins=board.spins;
            result.spinHistory=board.spinHistory;
            result.receipt=board.receipt;
            result.spinReceipt=board.spinReceipt;
            StampSpinLayout(result);
            return result;
        }

        internal bool ReadSpinPopup(out SpinRecord record,out LiveSchedule.SpinEntry prize,bool currentBoard=false)
        {
            record=null;
            prize=null;
            if(!HasSpinPopup)return false;
            try
            {
                var popup=JsonUtility.FromJson<SpinPopupReceipt>(Live.pendingSpinPopup);
                if(popup?.record==null || !SpinId(popup.record.requestId) || popup.revision!=Live.spinRevision ||
                    popup.prize==null || popup.prize.id!=popup.record.selectedEntryId)return false;
                if(currentBoard && (popup.season!=Live.dropSeasonId || popup.record.slot<0 || popup.record.slot>=12 ||
                    popup.prize.type==52 && (popup.prize.card<1 || popup.prize.card>Schedule.cards.Length)))return false;
                record=popup.record;
                prize=popup.prize;
                return true;
            }
            catch(ArgumentException){return false;}
        }

        internal bool FinishSpinPopup(string request)
        {
            if(!ReadSpinPopup(out var record,out _) || record.requestId!=request)return false;
            Live.pendingSpinPopup=null;
            SaveEvents();
            return true;
        }

        static bool ValidRollbackContext(SpinJournal tx)
        {
            if(!(tx.after.spinHistory?.Count>0))return false;
            var last=tx.after.spinHistory[tx.after.spinHistory.Count-1];
            return last!=null && last.requestId==tx.context.transactionId &&
                last.rewardPoolId==tx.context.sourceId && tx.context.balanceAfterDebit==tx.after.tokens;
        }

        bool ValidSpinContext(SpinJournal tx)
        {
            var c=tx.context;
            if(c.sourceType!="LuckySpin" || c.presentationKey!="lucky_spin_result" || !c.suppressPresentation ||
                c.balanceAfterDebit<0 || c.balanceAfterDebit!=tx.after.tokens || !(tx.after.spinHistory?.Count>0))return false;
            var record=tx.after.spinHistory[tx.after.spinHistory.Count-1];
            if(record.requestId!=c.transactionId || record.rewardPoolId!=c.sourceId)return false;
            var pool=Array.Find(Schedule.spin.pools,p=>p.id==record.rewardPoolId);
            var entry=pool.entries[record.slot];
            return tx.type==entry.type && (tx.type==52 ||
                tx.beforeBalance>=0 && tx.targetBalance==Math.Min(int.MaxValue,(long)tx.beforeBalance+entry.amount));
        }

        bool RestoreDebitedSpin(SpinJournal tx,LiveProgress debited)
        {
            if(debited.spinRevision!=tx.expectedRevision)return false;
            if(tx.type!=52)
            {
                int current=SpinBalance(tx.type);
                if(current!=tx.beforeBalance && current!=tx.targetBalance)return false;
                if(current!=tx.beforeBalance)WriteSpinBalance(tx.type,tx.beforeBalance);
            }
            Live=debited;
            SaveEvents();
            ClearSpinJournal();
            return true;
        }

        bool ApplySpin(SpinJournal tx)
        {
            if(Live.spinRevision!=tx.expectedRevision)return false;
            var previous=Live;
            try
            {
                // The journal commits the new board first. Never mutate its recovery image.
                Live=tx.context==null?JsonUtility.FromJson<LiveProgress>(JsonUtility.ToJson(tx.after)):CommitSpinBoard(tx);
                if(tx.type==52 && tx.context!=null)
                {
                    var record=Live.spinHistory[Live.spinHistory.Count-1];
                    var pool=Array.Find(Schedule.spin.pools,p=>p.id==tx.context.sourceId);
                    int card=pool.entries[record.slot].card-1;
                    if(Live.Collect(card,Schedule.DuplicateTickets(card))!=record.duplicateTickets)
                        throw new InvalidOperationException("Spin card receipt mismatch");
                }
                else if(tx.type!=52)
                {
                    int current=SpinBalance(tx.type);
                    if(current==tx.beforeBalance)WriteSpinBalance(tx.type,tx.targetBalance);
                    else if(current!=tx.targetBalance)
                    {
                        Live=previous;
                        return false;
                    }
                }
                if(tx.context!=null)
                {
                    var paid=Live.spinHistory[Live.spinHistory.Count-1];
                    var pool=Array.Find(Schedule.spin.pools,p=>p.id==paid.rewardPoolId);
                    Live.pendingSpinPopup=JsonUtility.ToJson(new SpinPopupReceipt{
                        revision=Live.spinRevision,season=Live.dropSeasonId,record=paid,prize=pool.entries[paid.slot]});
                }
#if UNITY_EDITOR && FLOW_EVENT_CHECKS
                if(failSpinGrant)throw new InvalidOperationException("Test grant failure");
#endif
                SaveEvents();
            }
            catch(Exception ex)
            {
                if(Live.spinRevision!=tx.expectedRevision+1)return false;
                Live=previous;
                tx.rollingBack=true;
                WriteSpinJournal(tx);
                PlayerPrefs.Save();
                if(!RestoreDebitedSpin(tx,previous))return false;
                Debug.LogWarning("Spin rolled back: "+ex.Message);
                return false;
            }
            ClearSpinJournal();
            return true;
        }

        internal bool TryGetSpinResult(string request,out SpinRecord result)
        {
            result=null;
            if(!SpinId(request))return false;
            if(TryPrepareLuckySpin(Live))return FindSpinResult(request,out result);
            // A catalog update can retire the original slot. A receipt is still readable.
            if(Live?.spinHistory==null || Live.spinHistory.Count>20 ||
                Live.spinHistory.FindAll(r=>r!=null && r.requestId==request).Count!=1)return false;
            var saved=Live.spinHistory.Find(r=>r!=null && r.requestId==request);
            if(string.IsNullOrEmpty(saved.awardedEntry) || string.IsNullOrWhiteSpace(saved.receipt))return false;
            try
            {
                var prize=JsonUtility.FromJson<LiveSchedule.SpinEntry>(saved.awardedEntry);
                if(prize==null || prize.id!=saved.selectedEntryId || prize.group!=saved.sourceSubPoolId)return false;
                result=JsonUtility.FromJson<SpinRecord>(JsonUtility.ToJson(saved));
                result.slot=-1;
                result.presentationMode=SpinPresentation.ImmediateReceive;
                return true;
            }
            catch(ArgumentException){return false;}
        }

        bool FindSpinResult(string request,out SpinRecord result)
        {
            result=null;
            if(Live.spinHistory==null)return false;
            for(int i=Live.spinHistory.Count-1;i>=0;i--)
            {
                var old=Live.spinHistory[i];
                if(!string.Equals(request,old.requestId,StringComparison.Ordinal))continue;
                result=JsonUtility.FromJson<SpinRecord>(JsonUtility.ToJson(old));
                if(result.orderedRemainingEntryIdsBeforeSpin?.Length==1)
                    result.presentationMode=SpinPresentation.ImmediateReceive;
                return true;
            }
            return false;
        }

        internal int SpinEvent()=>SpinEvent(Guid.NewGuid().ToString("N"));

        internal int SpinEvent(string request,Action<int> showDebit=null)
        {
            if(spinBusy || !SpinId(request))return -1;
            spinBusy=true;
            try
            {
                if(!RecoverSpin() || !TryPrepareLuckySpin(Live))return -1;
                if(FindSpinResult(request,out var replay))return replay.slot;
                if(HasSpinPopup || !CanCollect || Live.tokens<SpinPrice || Live.spinRevision==long.MaxValue ||
                    Live.spinCycle==int.MaxValue && Live.spins==11)return -1;
                // RID 12514 debits CardToken before TrySpin. RID 12686 only restores the wheel.
                int price=SpinPrice;
                Live.tokens-=price;
                showDebit?.Invoke(Live.tokens);
                return TrySpinDebited(request,price);
            }
            finally {spinBusy=false;}
        }

        int TrySpinDebited(string request,int price)
        {
            var pool=CurrentPool;
            var next=JsonUtility.FromJson<LiveProgress>(JsonUtility.ToJson(Live));
            int count=pool.entries.Length;
            if(next.spinStock==null || next.spinStock.Length!=count)
            {
                next.spinStock=new int[count];
                for(int i=0;i<count;i++)
                {
                    var e=pool.entries[i];
                    if(e.enabled!=0 && e.weight>0 && (next.spinMask&(1<<i))==0)
                        next.spinStock[i]=Math.Max(0,e.quantity);
                }
            }
            int slot=PickSpin(pool,next.spinStock,request);
            if(slot<0)return -1;
            var reward=pool.entries[slot];
            var remaining=new List<string>();
            for(int i=0;i<count;i++)if(next.spinStock[i]>0)remaining.Add(pool.entries[i].id);
            var tx=new SpinJournal {journalVersion=2,after=next,type=reward.type,expectedRevision=Live.spinRevision,
                context=new SpinRewardContext{sourceId=pool.id,transactionId=request,balanceAfterDebit=Live.tokens}};
            int duplicateTickets=0;
            if(reward.type==52)
            {
                int card=reward.card-1;
                if(card<0 || card>=Schedule.cards.Length)return -1;
                int value=Schedule.DuplicateTickets(card);
                if(next.Has(card) && next.tokens>int.MaxValue-value)return -1;
                duplicateTickets=next.Has(card)?value:0;
                int bonus=duplicateTickets;
                next.receipt=Schedule.cards[card].title+(bonus>0 ? "  +"+bonus+" ticket" : "  NEW");
            }
            else
            {
                if(reward.amount<=0 || (reward.type!=1 && (reward.type<8 || reward.type>11)))return -1;
                tx.beforeBalance=SpinBalance(reward.type);
                tx.targetBalance=(int)Math.Min(int.MaxValue,(long)tx.beforeBalance+reward.amount);
                next.receipt=new Prize(reward.type,reward.amount).ToString();
            }
            next.spinReceipt=next.receipt;
            if(--next.spinStock[slot]==0)next.spinMask|=1<<slot;
            next.spins++;
            if(!Array.Exists(next.spinStock,n=>n>0))
            {
                next.spins=next.spinMask=0;
                next.spinStock=null;
                if(pool.repeat!=0)next.spinCycle++;
                else if(next.spinPool+1<Schedule.spin.pools.Length)
                {
                    next.spinPool++;
                    next.spinCycle=0;
                }
                else return -1;
            }
            next.spinHistory??=new List<SpinRecord>();
            next.spinHistory.Add(new SpinRecord {
                awardedEntry=JsonUtility.ToJson(reward),
                duplicateTickets=duplicateTickets,requestId=request,slot=slot,cost=price,receipt=next.receipt,
                rewardPoolId=pool.id,selectedEntryId=reward.id,sourceSubPoolId=reward.group,
                orderedRemainingEntryIdsBeforeSpin=remaining.ToArray(),
                presentationMode=remaining.Count==1 ? SpinPresentation.ImmediateReceive : SpinPresentation.TraverseAndLand,
                rewardPoolCycleBefore=Live.spinCycle,rewardPoolCycleAfter=next.spinCycle,
                rewardPoolChanged=next.spinPool!=Live.spinPool,
                activeRewardPoolIdAfter=Schedule.spin.pools[next.spinPool].id
            });
            if(next.spinHistory.Count>20)next.spinHistory.RemoveAt(0);
            if(next.spinRevision==long.MaxValue || next.spinCycle<0)return -1;
            next.spinRevision++;
            if(next.spinPool!=Live.spinPool)StampSpinLayout(next);
            if(!TryPrepareLuckySpin(next) || !ValidSpinContext(tx))return -1;
            WriteSpinJournal(tx);
            // Persist the debit and the pending board in the same PlayerPrefs flush.
            SaveEvents();
#if UNITY_EDITOR && FLOW_EVENT_CHECKS
            if(interruptSpinAfterDebit)return -1;
#endif
            return ApplySpin(tx) ? slot : -1;
        }
    }
}
