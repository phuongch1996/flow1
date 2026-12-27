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
        public int duplicateTickets, slot, sourceSubPoolId, rewardPoolCycleBefore, rewardPoolCycleAfter, cost;
        public bool rewardPoolChanged;
        public SpinPresentation presentationMode;
    }

    // Absolute targets allow replay after a stop between inventory and event saves.
    [Serializable] internal sealed class SpinJournal
    {
        public LiveProgress after;
        public int type, beforeBalance, targetBalance;
        public long expectedRevision;
    }

    public sealed partial class FlowGame
    {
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

        bool RecoverSpin()
        {
            if(!PlayerPrefs.HasKey(SpinKey))return true;
            var tx=JsonUtility.FromJson<SpinJournal>(PlayerPrefs.GetString(SpinKey));
            if(tx?.after==null || tx.after.spinRevision!=tx.expectedRevision+1)return false;
            if(Live.spinRevision==tx.expectedRevision)return ApplySpin(tx);
            if(Live.spinRevision!=tx.after.spinRevision)return false;
            // The event save already succeeded. Never credit again.
            ClearSpinJournal();
            return true;
        }

        static void ClearSpinJournal()
        {
            PlayerPrefs.DeleteKey(SpinKey);
            PlayerPrefs.Save();
        }

        bool ApplySpin(SpinJournal tx)
        {
            if(Live.spinRevision!=tx.expectedRevision)return false;
            var previous=Live;
            try
            {
                Live=tx.after;
                if(tx.type!=52)
                {
                    int current=SpinBalance(tx.type);
                    if(current==tx.beforeBalance)WriteSpinBalance(tx.type,tx.targetBalance);
                    else if(current!=tx.targetBalance)
                    {
                        Live=previous;
                        return false;
                    }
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
                if(tx.type!=52 && SpinBalance(tx.type)==tx.targetBalance)
                    WriteSpinBalance(tx.type,tx.beforeBalance);
                SaveEvents();
                ClearSpinJournal();
                Debug.LogWarning("Spin rolled back: "+ex.Message);
                return false;
            }
            ClearSpinJournal();
            return true;
        }

        internal bool TryGetSpinResult(string request,out SpinRecord result)
        {
            result=null;
            if(Live.spinHistory==null || string.IsNullOrWhiteSpace(request))return false;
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

        internal int SpinEvent(string request)
        {
            if(spinBusy || string.IsNullOrWhiteSpace(request))return -1;
            spinBusy=true;
            try
            {
                if(!RecoverSpin())return -1;
                if(TryGetSpinResult(request,out var replay))return replay.slot;
                if(!CanCollect || Live.tokens<SpinPrice)return -1;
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
                var tx=new SpinJournal {after=next,type=reward.type,expectedRevision=Live.spinRevision};
                next.tokens-=SpinPrice;
                int duplicateTickets=0;
                if(reward.type==52)
                {
                    int card=reward.card-1;
                    if(card<0 || card>=Schedule.cards.Length)return -1;
                    int value=Schedule.DuplicateTickets(card);
                    if(next.Has(card) && next.tokens>int.MaxValue-value)return -1;
                    duplicateTickets=next.Collect(card,value);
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
                    duplicateTickets=duplicateTickets,requestId=request,slot=slot,cost=SpinPrice,receipt=next.receipt,
                    rewardPoolId=pool.id,selectedEntryId=reward.id,sourceSubPoolId=reward.group,
                    orderedRemainingEntryIdsBeforeSpin=remaining.ToArray(),
                    presentationMode=remaining.Count==1 ? SpinPresentation.ImmediateReceive : SpinPresentation.TraverseAndLand,
                    rewardPoolCycleBefore=Live.spinCycle,rewardPoolCycleAfter=next.spinCycle,
                    rewardPoolChanged=next.spinPool!=Live.spinPool,
                    activeRewardPoolIdAfter=Schedule.spin.pools[next.spinPool].id
                });
                if(next.spinHistory.Count>20)next.spinHistory.RemoveAt(0);
                next.spinRevision++;
                PlayerPrefs.SetString(SpinKey,JsonUtility.ToJson(tx));
                PlayerPrefs.Save();
                return ApplySpin(tx) ? slot : -1;
            }
            finally { spinBusy=false; }
        }
    }
}
