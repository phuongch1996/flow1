using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    [Serializable] internal sealed class PackCatalog
    {
        [Serializable] internal sealed class Slot
        {
            public int rule;
            public int[] rarities;
            public CardDropConfig.SetRule[] sets;
        }
        [Serializable] internal sealed class Pack
        {
            public string id;
            public int productKey;
            public int[] ruleIds;
            [NonSerialized] public Slot[] slots;
        }
        [Serializable] internal sealed class Offer
        {
            public int key;
            public LiveSchedule.Item[] prizes;
        }
        public Offer[] offers;
        public Pack[] packs;
        public Slot[] rules;
        internal void Bind()
        {
            foreach(var pack in packs)
                pack.slots=Array.ConvertAll(pack.ruleIds,id=>Array.Find(rules,x=>x.rule==id)
                    ?? throw new InvalidOperationException("Missing album rule "+id));
        }
    }

    [Serializable] internal sealed class PendingAlbumPack
    {
        public string id;
        public int[] cards,bonuses;
    }

    public sealed partial class FlowGame
    {
        PackCatalog packCatalog;
        internal IReadOnlyList<PackCatalog.Pack> AlbumProducts=>packCatalog.packs;
        internal PendingAlbumPack OpenedPack {get;private set;}

        // RID 12364 and 12368 each construct their own System.Random.
        System.Random packRandom=new System.Random();
        System.Random dropRandom;

        static int PickAlbumWeight(double[] weights,System.Random random)
        {
            double total=0;
            foreach(double weight in weights)total+=weight;
            if(!(total>0) || double.IsInfinity(total))throw new InvalidOperationException("Invalid album weights");
            double sample=random.NextDouble()*total,cumulative=0;
            for(int i=0;i<weights.Length;i++)
            {
                cumulative+=weights[i];
                if(sample<cumulative)return i;
            }
            throw new InvalidOperationException("Card weights exhausted");
        }

        double RuleProgress(PackCatalog.Slot slot,LiveProgress state,int set)
        {
            int eligible=0,owned=0;
            for(int i=set*9;i<set*9+9;i++)
            {
                if(slot.rarities[Schedule.cards[i].stars-1]<=0)continue;
                eligible++;
                if(state.Has(i))owned++;
            }
            return eligible==0?1:(double)owned/eligible;
        }

        // Normal draws select rarity, set, card. Guaranteed draws skip the set roll.
        int DrawAlbumSlot(PackCatalog.Slot slot,LiveProgress state,System.Random random,int due=-1)
        {
            var rarity=new double[4];
            var sets=new double[6];
            var candidates=new double[54];
            for(int i=0;i<54;i++)
            {
                if(due>=0 && (i/9!=due || state.Has(i)))continue;
                int tier=Schedule.cards[i].stars-1;
                if(slot.sets[i/9].weight>0)rarity[tier]=slot.rarities[tier];
            }
            int selectedTier=PickAlbumWeight(rarity,random);
            if(due<0)
            {
                for(int i=0;i<54;i++)
                {
                    int set=i/9;
                    if(sets[set]>0 || Schedule.cards[i].stars-1!=selectedTier)continue;
                    var rule=slot.sets[set];
                    int misses=rule.missEnabled?state.cardMisses[set]:0;
                    sets[set]=rule.CalculateSetWeight(RuleProgress(slot,state,set),misses);
                }
            }
            int selectedSet=due>=0?due:PickAlbumWeight(sets,random);
            var chosen=slot.sets[selectedSet];
            for(int i=selectedSet*9;i<selectedSet*9+9;i++)
            {
                if(Schedule.cards[i].stars-1!=selectedTier || due>=0 && state.Has(i))continue;
                candidates[i]=due>=0?1:chosen.CardWeight(state.Has(i));
            }
            return PickAlbumWeight(candidates,random);
        }

        PendingAlbumPack ResolveAlbumPack(string id,LiveProgress state,System.Random random=null)
        {
            var pack=Array.Find(packCatalog.packs,x=>x.id==id);
            if(pack==null)throw new ArgumentException("Unknown pack "+id);
            var scratch=new LiveProgress {owned=state.owned,tokens=state.tokens};
            var result=new PendingAlbumPack {id=id,cards=new int[pack.slots.Length],bonuses=new int[pack.slots.Length]};
            for(int j=0;j<pack.slots.Length;j++)
            {
                int card=DrawAlbumSlot(pack.slots[j],scratch,random??packRandom);
                result.cards[j]=card;
                int value=Schedule.DuplicateTickets(card);
                if(scratch.Has(card) && scratch.tokens>int.MaxValue-value)throw new OverflowException("Ticket balance");
                result.bonuses[j]=scratch.Collect(card,value);
            }
            state.unseenCards|=scratch.unseenCards;
            state.owned=scratch.owned;
            foreach(int card in result.cards)state.EnsureOwnedTrophy(card);
            state.OpenAlbumOffers(EventNow);
            state.tokens=scratch.tokens;
            return result;
        }

        internal bool PreviewCardProduct(int key)
        {
            if(!TestMode || !CanCollect)return false;
            var pack=Array.Find(packCatalog.packs,p=>p.productKey==key);
            if(pack==null || key<=0)return false;
            GrantAlbumPack(pack.id);
            SaveEvents();
            return true;
        }

        void GrantAlbumPack(string id)
        {
            Live.pendingPacks??=new List<PendingAlbumPack>();
            Live.pendingPacks.Add(ResolveAlbumPack(id,Live));
            Live.packs++;
        }

        bool ValidReceipt(PendingAlbumPack item,bool single)
        {
            if(item?.cards==null || item.bonuses==null || item.cards.Length!=item.bonuses.Length)return false;
            int length=single?1:Array.Find(packCatalog.packs,p=>p.id==item.id)?.slots.Length??0;
            if(length==0 || item.cards.Length!=length || single && item.id!="Normal")return false;
            for(int i=0;i<length;i++){
                int card=item.cards[i];
                if(card<0 || card>=Schedule.cards.Length ||
                    item.bonuses[i]!=0 && item.bonuses[i]!=Schedule.DuplicateTickets(card))return false;
            }
            return true;
        }

        bool RepairAlbumQueue()
        {
            int bad=Live.pendingDraws?.RemoveAll(p=>!ValidReceipt(p,true))??0;
            int removed=Live.pendingPacks?.RemoveAll(p=>!ValidReceipt(p,false))??0;
            int count=Math.Max(Live.pendingPacks?.Count??0,Live.packs-removed);
            bool dirty=bad+removed>0 || count!=Live.packs;
            Live.packs=count;
            if(Live.revealingPack && !ValidReceipt(Live.activePack,false))
            {
                Live.revealingPack=false;
                Live.activePack=null;
                dirty=true;
            }
            return dirty;
        }

        internal bool HasCardPresentation => Live.revealingPack || Live.packs>0 || Live.pendingDraws?.Count>0;
        internal bool CompleteReveal(PendingAlbumPack receipt)
        {
            if(receipt==null || !CanCollect)return false;
            if(Live.revealingPack && ReferenceEquals(Live.activePack,receipt))
            {
                Live.activePack=null;
                Live.revealingPack=false;
            }
            else if(Live.pendingDraws?.Count>0 && ReferenceEquals(Live.pendingDraws[0],receipt))
                Live.pendingDraws.RemoveAt(0);
            else return false;
            SaveEvents();
            return true;
        }

        internal void AcknowledgeAlbumTutorial()
        {
            if(!CanCollect || Live.albumTutorial)return;
            Live.albumTutorial=true;
            SaveEvents();
        }

        internal int OpenEventPack()
        {
            if(!CanCollect)return -1;
            if(Live.revealingPack)
            {
                OpenedPack=Live.activePack;
                return OpenedPack.cards[OpenedPack.cards.Length-1];
            }
            if(Live.packs<=0)return -1;
            Live.pendingPacks??=new List<PendingAlbumPack>();
            // Earlier saves stored only a count of three-card packs. Resolve each once, before new receipts.
            if(Live.packs>Live.pendingPacks.Count)OpenedPack=ResolveAlbumPack("RarePack",Live);
            else
            {
                OpenedPack=Live.pendingPacks[0];
                Live.pendingPacks.RemoveAt(0);
            }
            Live.packs--;
            Live.activePack=OpenedPack;
            Live.revealingPack=true;
            var lines=new List<string>();
            for(int i=0;i<OpenedPack.cards.Length;i++)
            {
                int bonus=OpenedPack.bonuses[i];
                lines.Add(Schedule.cards[OpenedPack.cards[i]].title+(bonus>0?" +"+bonus+" tickets":" NEW"));
            }
            Live.cardReceipt=Live.receipt=string.Join(" / ",lines);
            SaveEvents();
            return OpenedPack.cards[OpenedPack.cards.Length-1];
        }
    }
}
