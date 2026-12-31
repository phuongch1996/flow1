using System;
using UnityEngine;

namespace FLow
{
    [Serializable] internal sealed class CardDropConfig
    {
        [Serializable] internal sealed class SetRule
        {
            public int weight,limit,priority;
            public float early,finish,power,miss,fresh;
            public bool earlyEnabled,finishEnabled,missEnabled,newEnabled,guarantee;
            internal double CardWeight(bool owned)=>newEnabled && !owned?fresh:1;
            internal double CalculateSetWeight(double progress,int misses)
            {
                // RID 11815, 0x1fb2978 returns base weight for a completed eligible set.
                if(progress>=1d)return weight;
                double result=weight;
                if(earlyEnabled)result*=1+early*(1-progress);
                if(finishEnabled)result*=1+finish*Math.Pow(progress,power);
                // RID 11815 multiplies the miss coefficient in single precision.
                if(missEnabled)result*=1d+(double)(float)(miss*misses);
                return result;
            }
        }
        public int[] rates;
        public PackCatalog.Slot normal;
        public int fallback,maximum;
    }

    public sealed partial class FlowGame
    {
        CardDropConfig cardDrop;
        internal int VictoryCard {get;private set;}=-1;
        internal int VictoryTickets {get;private set;}

        // RID 10716 reads GameplayManager.isLevelStarted and CardCollectionStorage.hasCardDrop.
        // StartCardAttempt clears dropAwaitingStart. EndAttempt settles the drop only after all guards.
        internal bool WarnCardExit => Live!=null && Live.inAttempt && Live.cardAttempt &&
            !Live.dropAwaitingStart && Live.dropReady;

        void StartCardAttempt()
        {
            if(!Live.inAttempt || !Live.cardAttempt || !Live.dropAwaitingStart)return;
            Live.dropAwaitingStart=false;
            SaveEvents();
        }

        void PrepareCardDrop(int level,int? roll=null)
        {
            if(Live.dropSeasonId!=Schedule.cardCollectionLiveOps.season)
                Live.cardMisses=null;
            if(Live.dropAttempts<=0 || Live.dropLevel!=level || Live.dropSeasonId!=Schedule.cardCollectionLiveOps.season)
            {
                Live.dropSeasonId=Schedule.cardCollectionLiveOps.season;
                Live.dropLevel=level;
                Live.dropAttempts=Live.dropTimes=0;
                Live.dropBanned=false;
            }
            int attempt=Math.Max(0,Live.dropAttempts);
            Live.dropAttempts=attempt==int.MaxValue?attempt:attempt+1;
            Live.dropReady=false;
            if(Live.dropBanned || Live.dropTimes>=cardDrop.maximum)return;
            int rate=attempt<cardDrop.rates.Length ? cardDrop.rates[attempt] : cardDrop.fallback;
            if(rate>=100 || rate>0 && (roll??UnityEngine.Random.Range(0,100))<rate)
            {
                Live.dropTimes++;
                Live.dropReady=true;
            }
            else if(attempt==1)Live.dropBanned=true;
        }

        int DueSet()
        {
            int best=-1;
            for(int i=0;i<cardDrop.normal.sets.Length;i++)
            {
                var a=cardDrop.normal.sets[i];
                int missed=Live.cardMisses[i];
                if(!a.guarantee || missed<a.limit || RuleProgress(cardDrop.normal,Live,i)>=1)continue;
                if(best<0){best=i;continue;}
                var b=cardDrop.normal.sets[best];
                int other=Live.cardMisses[best];
                int compare=((decimal)a.priority*missed*b.limit).CompareTo((decimal)b.priority*other*a.limit);
                if(compare==0)compare=a.priority.CompareTo(b.priority);
                if(compare==0)compare=missed.CompareTo(other);
                // Equal candidates retain the first ordinal set ID.
                if(compare>0)best=i;
            }
            return best;
        }

        static int NextCardMisses(int previous,bool freshInSet,double progress)
        {
            if(freshInSet || progress>=1d)return 0;
            return previous==int.MaxValue?previous:previous+1;
        }

        int DrawLevelCard(System.Random random=null)
        {
            if(Live.cardMisses==null || Live.cardMisses.Length!=6)Live.cardMisses=new int[6];
            int due=DueSet();
            int card=DrawAlbumSlot(cardDrop.normal,Live,random??(dropRandom??=new System.Random()),due);
            int chosen=card/9;
            bool fresh=!Live.Has(card);
            int value=Schedule.DuplicateTickets(card);
            if(!fresh && Live.tokens>int.MaxValue-value)return -1;
            VictoryTickets=Live.Collect(card,value);
            for(int i=0;i<6;i++)
            {
                Live.cardMisses[i]=NextCardMisses(Live.cardMisses[i],fresh && i==chosen,
                    RuleProgress(cardDrop.normal,Live,i));
            }
            Live.cardReceipt=Schedule.cards[card].title+(fresh?" NEW":" +"+value+" tickets");
            return card;
        }
    }
}
