using System;
using System.Collections;
using UnityEngine;
namespace FLow
{
    public sealed partial class FlowGame
    {
        internal static int RankSeed(string month)
        {
            int seed=0;
            foreach (char c in month??"") seed=(seed*31+c)%997;
            return seed%31;
        }

        internal bool HasPendingSeasonReward =>
            Live != null && Live.seasons != null &&
            Live.seasons.Exists(s => !s.collected && s.score > 0 && s.place >= 1 && s.place <= LeaderboardWorldRewards.Length);

        void ArchiveRank(string month,int score)
        {
            if(string.IsNullOrEmpty(month) || Live.seasons.Exists(s=>s.month==month) || Live.previousMonth==month)return;
            int place=1;
            for (int i=0;i<10;i++)
                if (OfflineRivalScore(month, i)>score) place++;
            Live.previousMonth=month;
            Live.previousPlace=place;
            Live.previousScore=score;
            int prize=score<=0 ? 0 : LeaderboardGoldForPlace(place);
            Live.seasons.Insert(0,new LiveProgress.Season{month=month,score=score,place=place,prize=prize});
            Live.monthlyPrize+=prize;
        }
        internal void ClaimSeason()
        {
            RefreshMonthlyLeaderboard();
            if (!HasPendingSeasonReward) return;
            int totalGold = 0;
            int seasonsClaimed = 0;
            foreach(var season in Live.seasons)
            {
                if (season.collected || season.score <= 0 || season.place < 1 || season.place > LeaderboardWorldRewards.Length) continue;
                var prizes = LeaderboardPrizesForPlace(season.place);
                GrantPrizes(prizes, savePacks: false);
                totalGold += LeaderboardGoldForPlace(season.place);
                season.collected = true;
                seasonsClaimed++;
            }
            Live.monthlyPrize = 0;
            Live.receipt = totalGold > 0
                ? $"Monthly rank  +{totalGold:N0} gold & boosters"
                : $"Monthly rank  {seasonsClaimed} booster reward(s) claimed";
            SaveEvents();
        }

        Prize[] CardOfferItems(int key)
        {
            var offer=Array.Find(packCatalog.offers,o=>o.key==key);
            return Array.ConvertAll(offer.prizes,p=>new Prize(p.type,p.amount));
        }

        internal string CardOfferLabel(int key) =>
            string.Join(" + ",Array.ConvertAll(CardOfferItems(key),p=>p.ToString()));

        internal bool IsRemoveAds => Live != null && (Live.offers & 2) != 0;

        // Exact 0.68 unlock levels from resources.assets & ARM64 (RIDs 13461, 13472, 13468, SpeedUpPack1).
        internal int OfferUnlockLevel(int index) => index switch
        {
            0 => 11, // StarterPack (RID 13461 cmp w0, #0xb)
            1 => 11, // NoAdsPack / NoAds (after first interstitial)
            2 => 80, // SpeedUpPack1/2 (resources.assets levelShow = 80)
            3 => 26, // ThanksGiving1/2/All (RID 13472 cmp w0, #0x1a)
            4 => 50, // SurveyOfferPopup (RID 13468 cmp w0, #0x32)
            5 or 6 => Schedule.cardCollectionLiveOps.levelShow,
            _ => 1
        };

        // Exact 0.68 offer reward tables decoded from resources.assets (0x3618720..0x3618b20) & libil2cpp.so (0xc22200).
        internal static Prize[] OfferPackItems(int index, int choice = 0) => index switch
        {
            // StarterPack ($1.99): 2000 Gold + 30m Infinite Hearts + 30m Speed 2x
            0 => new[] { new Prize(1, 2000), new Prize(3, 30), new Prize(17, 30) },
            // NoAdsPack ($9.99) vs NoAds ($7.99)
            1 => choice == 1
                ? Array.Empty<Prize>()
                : new[] { new Prize(1, 2000), new Prize(3, 30), new Prize(8, 2), new Prize(9, 2), new Prize(10, 2), new Prize(11, 2), new Prize(17, 30) },
            // SpeedUpPack1 (7d Unlimited Speed 2x) vs SpeedUpPack2 (30d + 2000 Gold + 2x all boosters)
            2 => choice == 1
                ? new[] { new Prize(17, 30 * 1440), new Prize(1, 2000), new Prize(8, 2), new Prize(9, 2), new Prize(10, 2), new Prize(11, 2) }
                : new[] { new Prize(17, 7 * 1440) },
            // ThanksGiving1 ($9.99), ThanksGiving2 ($14.99), ThanksGivingAll ($19.99)
            3 => choice switch
            {
                1 => new[] { new Prize(15, 25), new Prize(1, 2000), new Prize(3, 1440), new Prize(17, 60) },
                2 => new[] { new Prize(16, 10), new Prize(8, 5), new Prize(9, 5), new Prize(10, 5), new Prize(11, 5) },
                _ => new[] { new Prize(15, 25), new Prize(16, 10), new Prize(1, 2000), new Prize(3, 1440), new Prize(17, 60), new Prize(8, 5), new Prize(9, 5), new Prize(10, 5), new Prize(11, 5) }
            },
            // SurveyOfferPopup (RID 14275, 0xc22200): 1,000 Gold
            4 => new[] { new Prize(1, 1000) },
            _ => Array.Empty<Prize>()
        };

        internal static string OfferPackLabel(int index, int choice = 0)
        {
            var items = OfferPackItems(index, choice);
            string joined = items.Length > 0 ? string.Join(" + ", Array.ConvertAll(items, p => p.ToString())) : "";
            if (index == 1) return string.IsNullOrEmpty(joined) ? "Remove Ads" : "Remove Ads + " + joined;
            return joined;
        }

        // No billing callbacks are synthesized in release builds.
        internal long OfferDeadline(int index)=>index==5?Live.kitEnd:index==6?Live.pickEnd:Live.offersEnd;

        internal bool PreviewOffer(int index,int choice=0)
        {
            if (!TestMode || index<0 || index>6 || EventNow>=OfferDeadline(index) ||
                (index>=5 && !CanCollect)) return false;
            int bit=1<<index;
            if(index==5 && choice!=0)
            {
                if(choice<1 || choice>2 || (Live.offers&32)==0)return false;
                bit=1<<(6+choice);
            }
            if(index==3)
            {
                // ThanksGivingPopup (RID 14283): Pack 1 (1), Pack 2 (2), All (0 or 3) unlocks both.
                int tgBit = choice == 1 ? 1 : choice == 2 ? 2 : 7;
                if ((Live.thanksgivingMask & 4) != 0) return false;
                if (choice == 1 && (Live.thanksgivingMask & 1) != 0) return false;
                if (choice == 2 && (Live.thanksgivingMask & 2) != 0) return false;
                if ((choice == 0 || choice == 3) && (Live.thanksgivingMask & 3) == 3) return false;
                GrantPrizes(OfferPackItems(3, choice), savePacks: false);
                Live.thanksgivingMask |= tgBit;
                if ((Live.thanksgivingMask & 3) == 3) Live.thanksgivingMask |= 4;
                if ((Live.thanksgivingMask & 4) != 0) Live.offers |= bit;
                Live.receipt = "Preview saved • No charge";
                SaveEvents();
                return true;
            }
            if((Live.offers&bit)!=0)return false;
            switch(index)
            {
                case 0: GrantPrizes(OfferPackItems(0, 0), savePacks: false); break;
                case 1:
                    if (choice < 0 || choice > 1) return false;
                    GrantPrizes(OfferPackItems(1, choice), savePacks: false);
                    break;
                case 2:
                    if (choice < 0 || choice > 1) return false;
                    GrantPrizes(OfferPackItems(2, choice), savePacks: false);
                    break;
                case 4:
                    if(choice<1 || choice>3)return false;
                    Live.surveyAnswer=choice;
                    GrantPrizes(OfferPackItems(4, choice), savePacks: false);
                    break;
                case 5: GrantPrizes(CardOfferItems(choice==0?30:choice),savePacks:false); break;
                case 6:
                    if(choice<1 || choice>3)return false;
                    GrantPrizes(CardOfferItems(30+choice),savePacks:false);
                    break;
            }
            if(index==6)Live.offerChoice=choice;
            Live.offers|=bit;
            Live.receipt="Preview saved • No charge";
            SaveEvents();
            return true;
        }

    }
}
