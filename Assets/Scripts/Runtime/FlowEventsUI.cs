using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        enum EventPage { Home, Climb, Rush, Cards, Spin, Offers, History }
        RectTransform eventsArea,eventsPanel,eventSheet,spinSheet,eventQaArea;
        Button eventBadge,cardsHomeBtn,spinHomeBtn,climbHomeBtn,rushHomeBtn,offersHomeBtn;
        Text cardsHomeTag,spinHomeTag,climbHomeTag,rushHomeTag,offersHomeTag,eventClock,qaStatusText;
        int activeOfferIndex = -1;
        Text activeOfferClock;
        RectTransform shopOverlay;
        Image rushHomeIcon;
        Text rushHomeNotice;
        FlowWheelIcon spinHomeWheel;
        int albumPage,spinResult=-1;
        long eventTick;
        EventPage currentEvent;
        readonly Dictionary<string,Sprite> liveSprites=new Dictionary<string,Sprite>();
        readonly string[] collectionNames={"Sweets","Decorations","Gifts","Winter","Christmas Eve","Santa"};
        LiveProgress progress => game.Live;
        Sprite EventSprite(string key)
        {
            if (!liveSprites.TryGetValue(key,out var art))
                liveSprites[key]=art=LoadFlowSprite("Events/"+key);
            return art;
        }
        Image EventArt(Transform p,string id,float l,float b,float r,float t)
        {
            var pic=FoodPicture(p,id,EventSprite(id),l,b,r,t);
            pic.raycastTarget=false;
            return pic;
        }
        void BuildLiveEvents()
        {
            // Dedicated 1-tap Home buttons following original Food Hunt 0.68 left/right vertical rails.
            // Left rail: Daily (.825), Video (.720), Pass (.615), Cards (.510), Lucky Spin (.405).
            cardsHomeBtn = AddHomeControl(home, "Home Cards", null, "", .04f, .510f, .22f, .600f, HomeTone.Violet, () => ShowEvents(EventPage.Cards));
            EventArt(cardsHomeBtn.transform, "Pack", .16f, .34f, .84f, .96f);
            cardsHomeTag = ProfileText(cardsHomeBtn.transform, "Cards caption", "Cards", .03f, .04f, .97f, .38f, 20);

            spinHomeBtn = AddHomeControl(home, "Home Lucky Spin", null, "", .04f, .405f, .22f, .495f, HomeTone.Orange, () => ShowEvents(EventPage.Spin));
            var wheelRect = NewRect("Home Wheel", spinHomeBtn.transform);
            Place(wheelRect, .14f, .32f, .86f, .98f);
            spinHomeWheel = wheelRect.gameObject.AddComponent<FlowWheelIcon>();
            spinHomeWheel.Play("Idle");
            spinHomeTag = ProfileText(spinHomeBtn.transform, "Spin caption", "Spin", .03f, .04f, .97f, .38f, 20);

            // Right rail: Food Streak (.825), Tree Climb (.720), Food Rush (.615), Offers (.510), Slimes (.405).
            climbHomeBtn = AddHomeControl(home, "Home Tree Climb", null, "", .78f, .720f, .96f, .810f, HomeTone.Lime, () => ShowEvents(EventPage.Climb));
            EventArt(climbHomeBtn.transform,"ClimbSlot",.02f,.11f,.98f,1);
            climbIdle=RaceClip(climbHomeBtn.transform, "TreeIcon", "Idle", .5f, .64f, .62f, 200);
            EventArt(climbHomeBtn.transform,"ClimbTag",0,0,1,.38f);
            climbHomeTag = ProfileText(climbHomeBtn.transform, "Climb caption", "Climb", .03f, .04f, .97f, .38f, 20);

            rushHomeBtn = AddHomeControl(home, "Home Food Rush", null, "", .78f, .615f, .96f, .705f, HomeTone.Orange, () => ShowEvents(EventPage.Rush));
            rushHomeIcon=EventArt(rushHomeBtn.transform, "Rush", .14f, .34f, .86f, .96f);
            rushHomeNotice=ProfileText(rushHomeBtn.transform,"Rush alert","!",.73f,.60f,.99f,1,30);
            rushHomeNotice.color=FromHex("FFED66");
            rushHomeTag = ProfileText(rushHomeBtn.transform, "Rush caption", "Rush", .03f, .04f, .97f, .38f, 20);

            offersHomeBtn = AddHomeControl(home, "Home Offers", null, "", .78f, .510f, .96f, .600f, HomeTone.Blue, () => ShowEvents(EventPage.Offers));
            if (Resources.Load<TextAsset>("Flow/Events/OfferStarterIdle") != null)
            {
                var offerSpine = NewRect("Offer Home Spine", offersHomeBtn.transform);
                Place(offerSpine, .16f, .34f, .84f, .96f);
                offerSpine.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/OfferStarter", "Idle", 160f);
            }
            else EventArt(offersHomeBtn.transform, "Starter", .16f, .34f, .84f, .96f);
            offersHomeTag = ProfileText(offersHomeBtn.transform, "Offers caption", "Offers", .03f, .04f, .97f, .38f, 18);

            // Compact Events Hub pill on top-center bar (next to Rank, clear of Hearts/Gold).
            eventBadge = AddHomeControl(home, "Live Events", null, "Events", .31f, .936f, .48f, .992f, HomeTone.Orange, () => ShowEvents(EventPage.Home));

            eventsPanel = ProfilePanel("Events", CloseFeatures, out eventsArea);
            climbTitle=EventArt(eventsPanel,"ClimbTitle",.12f,.835f,.86f,1.008f);
            climbTitle.gameObject.SetActive(false);
            eventSheet = NewRect("Schedule", eventsPanel);
            Place(eventSheet, .055f, .045f, .945f, .805f);
            if (game.TestMode) BuildEventQaPanel();
            UpdateEventBadge();
        }

        void BuildEventQaPanel()
        {
            var qaPanel = ProfilePanel("QA Event Tester", CloseFeatures, out eventQaArea);
            var body = NewRect("QA buttons", qaPanel);
            Place(body, .05f, .04f, .95f, .82f);
            qaStatusText = ProfileText(body, "Hint", "", .02f, .90f, .98f, .99f, 16);
            void QaBtn(int row, int col, string label, HomeTone tone, Action onClick)
            {
                float x = col == 0 ? .01f : .51f;
                float top = .88f - row * .125f;
                AddHomeControl(body, "QA " + label, null, label, x, top - .112f, x + .48f, top, tone, () =>
                {
                    onClick();
                    RefreshQaStatus();
                    RefreshGold();
                    RefreshHomeRewards();
                });
            }
            QaBtn(0, 0, "Unlock All (Lv 80)", HomeTone.Lime, () =>
            {
                game.QaUnlockAllEvents();
                homeLevel.text = "Level " + game.LevelNumber;
                CloseFeatures();
            });
            QaBtn(0, 1, "Daily Login (9 Baskets)", HomeTone.Blue, () =>
            {
                game.QaResetDailyLogin();
                CloseFeatures();
                openDaily?.Invoke();
            });
            QaBtn(1, 0, "Leaderboard #1 Reward", HomeTone.Orange, () =>
            {
                game.QaTriggerLeaderboardReward();
                ShowEvents(EventPage.History);
            });
            QaBtn(1, 1, "Open Leaderboard", HomeTone.Blue, () =>
            {
                game.QaOpenLeaderboard();
                OpenRank();
            });
            QaBtn(2, 0, "Pass + 5,000 Bank", HomeTone.Violet, () =>
            {
                game.QaFillBattlePassBank();
                CloseFeatures();
                openPass?.Invoke();
            });
            QaBtn(2, 1, "Food Streak (×25)", HomeTone.Orange, () =>
            {
                game.QaBoostFoodStreak();
                OpenFoodStreak();
            });
            QaBtn(3, 0, "+500 Tkt +2 Packs", HomeTone.Lime, () =>
            {
                game.QaGrantAlbumResources();
                ShowEvents(EventPage.Cards);
            });
            QaBtn(3, 1, "Open Lucky Spin", HomeTone.Orange, () =>
            {
                game.QaOpenLuckySpin();
                ShowEvents(EventPage.Spin);
            });
            QaBtn(4, 0, "Tree Climb (Chest!)", HomeTone.Lime, () =>
            {
                game.QaOpenTreeClimb();
                ShowEvents(EventPage.Climb);
            });
            QaBtn(4, 1, "Food Rush (Fresh)", HomeTone.Orange, () =>
            {
                game.QaOpenFoodRush();
                ShowEvents(EventPage.Rush);
            });
            QaBtn(5, 0, "Offers, Shop & Fail", HomeTone.Blue, () =>
            {
                game.QaOpenAllOffers();
                ShowEvents(EventPage.Offers);
            });
            QaBtn(5, 1, "Survey 0.68 (Lv 50 US)", HomeTone.Violet, () =>
            {
                game.QaOpenSurvey068();
                ShowEvents(EventPage.Offers);
                ChooseOffer(4);
            });
            QaBtn(6, 0, "Gun Tut (Lv7) / IAP", HomeTone.Lime, () =>
            {
                game.QaResetGunTutorial();
                CloseFeatures();
                game.Open(7);
            });
            QaBtn(6, 1, "Restore Real Save", HomeTone.White, () =>
            {
                game.EndQaSandbox();
                CloseFeatures();
            });
            RefreshQaStatus();
        }

        void RefreshQaStatus()
        {
            if (qaStatusText == null) return;
            qaStatusText.text = game.QaSandboxActive
                ? "QA SANDBOX ACTIVE • Real save protected (auto-restores on exit)"
                : "Sandbox auto-snapshots your real save before testing any event";
            qaStatusText.color = FromHex(game.QaSandboxActive ? "1E6B1E" : "5F331B");
        }

        void OpenEventQaPanel()
        {
            if (!game.TestMode || eventQaArea == null) return;
            RefreshQaStatus();
            OpenFeature(eventQaArea);
        }
        // Exact 0.68 HomeFlowOrder.Create (RID 13196) priority order (all 23 steps decoded from libil2cpp.so).
        internal enum HomeFlowStepKind
        {
            None,
            DailyLogin,
            PendingIapReward,
            LeaderboardReward,
            CardCollectionReward,
            FoodPassEnd,
            FoodStreakProgress,
            FoodRushResult,
            TreeClimbReward,
            NoAdsOffer,
            StarterOffer,
            ThanksgivingOffer,
            SpeedUpOffer,
            CardCollectionOffers,
            Survey,
            FoodRushTutorial,
            FoodPassTutorial,
            FoodStreakTutorial,
            TreeClimbTutorial,
            CardCollectionTutorial,
            LeaderboardTutorial,
            FoodRushReminder,
            CardCollectionDeepLink,
            FoodRushDeepLink
        }

        bool homeFlowEntryPrepared;
        uint homeFlowShownMask;
        bool homeFlowSessionActive;

        internal void ResetHomeFlowEntry()
        {
            homeFlowEntryPrepared = false;
            homeFlowShownMask = 0;
            homeFlowSessionActive = false;
        }

        // Exact 0.68 strict ARM64 Home offer gate resolution (RID 13441, 13461, 13472-13473, 13456, 13468).
        internal HomeFlowStepKind ResolveStrictHomeOfferStep(long now)
        {
            if (!game.HomeUnlocked) return HomeFlowStepKind.None;
            if (game.CanShowNoAdsOfferStep) return HomeFlowStepKind.NoAdsOffer;
            if (game.CanShowStarterOfferStep) return HomeFlowStepKind.StarterOffer;
            if (game.HighestLevelForHomeFlow >= 26 && !progress.isThanksGivingShown && game.IsThanksGivingActive(now))
                return HomeFlowStepKind.ThanksgivingOffer;
            if (game.IsSpeedUpPackActive(now) && !progress.isSpeedUpPackShown)
                return HomeFlowStepKind.SpeedUpOffer;
            if (game.CanCollect &&
                ((progress.kitEnd > now && (progress.offers & 32) == 0 && (progress.shownOfferSteps & 32) == 0) ||
                 (progress.pickEnd > now && (progress.offers & 64) == 0 && (progress.shownOfferSteps & 64) == 0)))
                return HomeFlowStepKind.CardCollectionOffers;
            if (game.CanRunSurveyStep) return HomeFlowStepKind.Survey;
            return HomeFlowStepKind.None;
        }

        internal HomeFlowStepKind ResolveHomeFlowStep(string link, bool includeOffers = false)
        {
            if (!game.HomeUnlocked) return HomeFlowStepKind.None;
            if (game.DailyPopupDue) return HomeFlowStepKind.DailyLogin;
            if (game.HasPendingIapReward) return HomeFlowStepKind.PendingIapReward;
            if (game.RankUnlocked && game.HasPendingSeasonReward) return HomeFlowStepKind.LeaderboardReward;
            if (game.HasSpinPopup)return HomeFlowStepKind.CardCollectionReward;
            if (game.CanCollect && (game.HasCardPresentation || game.NextAlbumReward() >= 0)) return HomeFlowStepKind.CardCollectionReward;
            if (game.PassUnlocked && game.HasSeasonSummary) return HomeFlowStepKind.FoodPassEnd;
            if (game.HasPendingFoodStreakPresentation) return HomeFlowStepKind.FoodStreakProgress;
            if (game.CanRace && (progress.raceNotice || progress.racePresenting || game.PendingRaceResult)) return HomeFlowStepKind.FoodRushResult;
            if (game.CanClimb && progress.treePending != 0) return HomeFlowStepKind.TreeClimbReward;
            if (!includeOffers && !game.TestMode)
            {
                var strictOffer = ResolveStrictHomeOfferStep(FlowGame.EventNow);
                if (strictOffer != HomeFlowStepKind.None) return strictOffer;
            }
            if (includeOffers && FlowGame.EventNow < progress.offersEnd)
            {
                if (game.HighestLevelForHomeFlow >= game.OfferUnlockLevel(1) && !game.IsRemoveAds && (progress.shownOfferSteps & 2) == 0) return HomeFlowStepKind.NoAdsOffer;
                if (game.HighestLevelForHomeFlow >= 11 && (progress.offers & 1) == 0 && (progress.shownOfferSteps & 1) == 0)
                    return HomeFlowStepKind.StarterOffer;
                if (game.HighestLevelForHomeFlow >= 26 && (progress.thanksgivingMask & 4) == 0 && (progress.shownOfferSteps & 8) == 0)
                    return HomeFlowStepKind.ThanksgivingOffer;
                if (game.HighestLevelForHomeFlow >= 80 && (progress.offers & 4) == 0 && (progress.shownOfferSteps & 4) == 0)
                    return HomeFlowStepKind.SpeedUpOffer;
            }
            // Kit and Pick One use their own deadlines, including after the general offer window.
            if (includeOffers && game.CanCollect &&
                    ((progress.kitEnd > FlowGame.EventNow && (progress.offers & 32) == 0 && (progress.shownOfferSteps & 32) == 0) ||
                     (progress.pickEnd > FlowGame.EventNow && (progress.offers & 64) == 0 && (progress.shownOfferSteps & 64) == 0)))
                return HomeFlowStepKind.CardCollectionOffers;
            if (includeOffers && FlowGame.EventNow < progress.offersEnd)
            {
                if (game.HighestLevelForHomeFlow >= 50 && (progress.offers & 16) == 0 && (progress.shownOfferSteps & 16) == 0)
                    return HomeFlowStepKind.Survey;
            }
            if (!progress.raceTutorial && game.RaceReminderDue(FlowGame.EventNow))
                return HomeFlowStepKind.FoodRushTutorial;
            if (game.PassUnlocked && !game.PassTutorialSeen) return HomeFlowStepKind.FoodPassTutorial;
            if (game.FoodUnlocked && !game.FoodStreakTutorialSeen) return HomeFlowStepKind.FoodStreakTutorial;
            if (game.CanClimb && link == null && !progress.treeTutorial) return HomeFlowStepKind.TreeClimbTutorial;
            if (game.CanCollect && !progress.albumTutorial) return HomeFlowStepKind.CardCollectionTutorial;
            if (game.RankUnlocked && !game.LeaderboardTutorialSeen) return HomeFlowStepKind.LeaderboardTutorial;
            if (progress.raceTutorial && game.RaceReminderDue(FlowGame.EventNow))
                return HomeFlowStepKind.FoodRushReminder;
            if (game.MatchesAlbumLink(link) && game.CanCollect)
                return HomeFlowStepKind.CardCollectionDeepLink;
            if (FlowGame.FoodRushUseDeepLink && link == "foodhunt://event/foodrush" && game.CanRace &&
                !progress.raceExpired && FlowGame.EventNow < progress.rushEnd)
                return HomeFlowStepKind.FoodRushDeepLink;
            return HomeFlowStepKind.None;
        }

        internal HomeFlowStepKind ResolveNextUnshownHomeStep(string link, bool includeOffers, uint shownMask)
        {
            // Temporarily evaluate candidates while skipping any step already recorded in this HomeFlowContext entry (RID 13294).
            var first = ResolveHomeFlowStep(link, includeOffers);
            if (first == HomeFlowStepKind.None || (shownMask & (1u << (int)first)) == 0) return first;
            // If the top candidate was already shown and dismissed without consuming its underlying state
            // (e.g., user closed DailyLogin or Tutorial via X), check remaining non-repeating candidates.
            if (first == HomeFlowStepKind.DailyLogin && game.HasPendingIapReward && (shownMask & (1u << (int)HomeFlowStepKind.PendingIapReward)) == 0)
                return HomeFlowStepKind.PendingIapReward;
            if (game.RankUnlocked && game.HasPendingSeasonReward && (shownMask & (1u << (int)HomeFlowStepKind.LeaderboardReward)) == 0)
                return HomeFlowStepKind.LeaderboardReward;
            if ((game.HasSpinPopup || (game.CanCollect && (game.HasCardPresentation || game.NextAlbumReward() >= 0))) &&
                (shownMask & (1u << (int)HomeFlowStepKind.CardCollectionReward)) == 0)
                return HomeFlowStepKind.CardCollectionReward;
            if (game.PassUnlocked && game.HasSeasonSummary && (shownMask & (1u << (int)HomeFlowStepKind.FoodPassEnd)) == 0)
                return HomeFlowStepKind.FoodPassEnd;
            if (game.HasPendingFoodStreakPresentation && (shownMask & (1u << (int)HomeFlowStepKind.FoodStreakProgress)) == 0)
                return HomeFlowStepKind.FoodStreakProgress;
            if (game.CanRace && (progress.raceNotice || progress.racePresenting || game.PendingRaceResult) &&
                (shownMask & (1u << (int)HomeFlowStepKind.FoodRushResult)) == 0)
                return HomeFlowStepKind.FoodRushResult;
            if (game.CanClimb && progress.treePending != 0 && (shownMask & (1u << (int)HomeFlowStepKind.TreeClimbReward)) == 0)
                return HomeFlowStepKind.TreeClimbReward;
            if (!game.TestMode || includeOffers)
            {
                var strict = ResolveStrictHomeOfferStep(FlowGame.EventNow);
                if (strict != HomeFlowStepKind.None && (shownMask & (1u << (int)strict)) == 0) return strict;
            }
            if (!progress.raceTutorial && game.RaceReminderDue(FlowGame.EventNow) && (shownMask & (1u << (int)HomeFlowStepKind.FoodRushTutorial)) == 0)
                return HomeFlowStepKind.FoodRushTutorial;
            if (game.PassUnlocked && !game.PassTutorialSeen && (shownMask & (1u << (int)HomeFlowStepKind.FoodPassTutorial)) == 0)
                return HomeFlowStepKind.FoodPassTutorial;
            if (game.FoodUnlocked && !game.FoodStreakTutorialSeen && (shownMask & (1u << (int)HomeFlowStepKind.FoodStreakTutorial)) == 0)
                return HomeFlowStepKind.FoodStreakTutorial;
            if (game.CanClimb && link == null && !progress.treeTutorial && (shownMask & (1u << (int)HomeFlowStepKind.TreeClimbTutorial)) == 0)
                return HomeFlowStepKind.TreeClimbTutorial;
            if (game.CanCollect && !progress.albumTutorial && (shownMask & (1u << (int)HomeFlowStepKind.CardCollectionTutorial)) == 0)
                return HomeFlowStepKind.CardCollectionTutorial;
            if (game.RankUnlocked && !game.LeaderboardTutorialSeen && (shownMask & (1u << (int)HomeFlowStepKind.LeaderboardTutorial)) == 0)
                return HomeFlowStepKind.LeaderboardTutorial;
            if (progress.raceTutorial && game.RaceReminderDue(FlowGame.EventNow) && (shownMask & (1u << (int)HomeFlowStepKind.FoodRushReminder)) == 0)
                return HomeFlowStepKind.FoodRushReminder;
            if (game.MatchesAlbumLink(link) && game.CanCollect && (shownMask & (1u << (int)HomeFlowStepKind.CardCollectionDeepLink)) == 0)
                return HomeFlowStepKind.CardCollectionDeepLink;
            if (FlowGame.FoodRushUseDeepLink && link == "foodhunt://event/foodrush" && game.CanRace &&
                !progress.raceExpired && FlowGame.EventNow < progress.rushEnd &&
                (shownMask & (1u << (int)HomeFlowStepKind.FoodRushDeepLink)) == 0)
                return HomeFlowStepKind.FoodRushDeepLink;
            return HomeFlowStepKind.None;
        }

        internal HomeFlowStepKind NextHomeStep()
        {
            var link=game.PendingLink;
            if(link!=null && link!="foodhunt://event/foodrush" && !game.MatchesAlbumLink(link))
            {
                game.ConsumeLink();
                link=null;
            }
            var step=ResolveHomeFlowStep(link,includeOffers:game.TestMode);
            if(step==HomeFlowStepKind.CardCollectionDeepLink || step==HomeFlowStepKind.FoodRushDeepLink)
                game.ConsumeLink();
            return step;
        }

        internal void OpenRushResult()=>ShowEvents(EventPage.Rush);

        internal void AdvanceHomeFlowAfterDismiss()
        {
            if (!homeFlowSessionActive || visibleScreen != homeCanvas || game.IsSpeedAdPending || IsScreenTransitioning) return;
            foreach (var feature in featurePanels)
                if (feature.gameObject.activeSelf) return;
            if (rankRewardOverlay != null && rankRewardOverlay.gameObject.activeInHierarchy) return;
            ShowPendingEvent();
        }

        void ShowPendingEvent()
        {
            if (!game.HomeUnlocked) return;
            game.RefreshEvents();
            // HomeStartManager.StartCheckShowPopup (RID 13577): run PrepareForEntry once per Home entry, never on follow-ups.
            if (!homeFlowEntryPrepared)
            {
                homeFlowEntryPrepared = true;
                // Mirrors SurveyOfferPopup.Start (RID 14262) crash-recovery if app closed during 2.0s reward delay.
                if (game.TryRecoverPendingSurveyReward())
                {
                    game.Audio.EventSound("ui_ShowReward");
                    RefreshGold();
                }
                // Mirrors StarterOfferStep.PrepareForEntry (RID 13460).
                game.PrepareStarterOfferForEntry();
            }
            // HomeFlowFlyStep (FoodPassFlyContributor + TreeClimbFlyContributor) runs alongside Home presentation.
            if (game.CanClimb && progress.treeFly && !climbFlying && climbHomeBtn != null)
                game.StartCoroutine(FlyClimbPoint(progress.treeEnd,progress.altitude));
            if (game.PassUnlocked && passButton != null && game.ConsumePassFlyKeys() > 0)
            {
                game.StartCoroutine(FlyPassKeys());
            }
            var link = game.PendingLink;
            if (link != null && link != "foodhunt://event/foodrush" && !game.MatchesAlbumLink(link))
            {
                game.ConsumeLink();
                link = null;
            }
            var step = ResolveNextUnshownHomeStep(link, includeOffers: game.TestMode, homeFlowShownMask);
            if (step == HomeFlowStepKind.CardCollectionDeepLink || step == HomeFlowStepKind.FoodRushDeepLink)
                game.ConsumeLink();
            if (step == HomeFlowStepKind.None)
            {
                homeFlowSessionActive = false;
                return;
            }
            homeFlowShownMask |= 1u << (int)step;
            homeFlowSessionActive = true;
            switch (step)
            {
                case HomeFlowStepKind.NoAdsOffer:
                case HomeFlowStepKind.StarterOffer:
                case HomeFlowStepKind.SpeedUpOffer:
                case HomeFlowStepKind.ThanksgivingOffer:
                case HomeFlowStepKind.CardCollectionOffers:
                case HomeFlowStepKind.Survey:
                    int index = step switch
                    {
                        HomeFlowStepKind.NoAdsOffer => 1,
                        HomeFlowStepKind.StarterOffer => 0,
                        HomeFlowStepKind.SpeedUpOffer => 2,
                        HomeFlowStepKind.ThanksgivingOffer => 3,
                        HomeFlowStepKind.Survey => 4,
                        _ => progress.kitEnd > FlowGame.EventNow &&
                            ((progress.offers | progress.shownOfferSteps) & 32) == 0 ? 5 : 6
                    };
                    if (step == HomeFlowStepKind.StarterOffer) game.ActivateStarterOffer(FlowGame.EventNow);
                    else if (step == HomeFlowStepKind.NoAdsOffer) game.ActivateNoAdsOffer(FlowGame.EventNow);
                    ShowEvents(EventPage.Offers);
                    ChooseOffer(index);
                    game.MarkHomeOfferShown(index);
                    return;
                case HomeFlowStepKind.DailyLogin:
                    if (game.DailyUnlockDue) OpenFeature(dailyUnlockArea);
                    else openDaily();
                    return;
                case HomeFlowStepKind.PendingIapReward:
                    if (game.ClaimPendingIapReward(out _))
                    {
                        game.Audio.EventSound("ui_ShowReward");
                        RefreshGold();
                        ShowEvents(EventPage.Home);
                    }
                    return;
                case HomeFlowStepKind.LeaderboardReward:
                    if (game.PendingRankPresentation != null)
                        ShowStandaloneRankRewardPopup(game.PendingRankPresentation);
                    else
                        ShowEvents(EventPage.History);
                    return;
                case HomeFlowStepKind.LeaderboardTutorial:
                    OpenRank();
                    return;
                case HomeFlowStepKind.CardCollectionTutorial:
                    FocusAlbumButton();
                    return;
                case HomeFlowStepKind.CardCollectionReward:
                    if(game.HasSpinPopup){ShowEvents(EventPage.Spin);return;}
                    goto case HomeFlowStepKind.CardCollectionDeepLink;
                case HomeFlowStepKind.CardCollectionDeepLink:
                    albumPage = Math.Max(0, game.NextAlbumSet());
                    ShowEvents(EventPage.Cards);
                    return;
                case HomeFlowStepKind.FoodPassEnd:
                case HomeFlowStepKind.FoodPassTutorial:
                    openPass?.Invoke();
                    return;
                case HomeFlowStepKind.FoodStreakProgress:
                    PresentPendingFoodStreakOnHome();
                    return;
                case HomeFlowStepKind.FoodRushResult:
                case HomeFlowStepKind.FoodRushTutorial:
                case HomeFlowStepKind.FoodRushReminder:
                case HomeFlowStepKind.FoodRushDeepLink:
                    ShowEvents(EventPage.Rush);
                    return;
                case HomeFlowStepKind.TreeClimbReward:
                case HomeFlowStepKind.TreeClimbTutorial:
                    ShowEvents(EventPage.Climb);
                    return;
                case HomeFlowStepKind.FoodStreakTutorial:
                    OpenFoodStreak();
                    return;
            }
        }
        Image climbTitle;
        FlowSpinMesh climbIdle;
        bool climbFlying;
        IEnumerator FlyClimbPoint(long end,int score)
        {
            var parent=climbHomeBtn.transform;
            var flag=EventArt(parent,"ClimbFlag",.18f,.21f,.82f,1.07f);
            var count=ProfileText(flag.transform,"Climb points","+1",.55f,.02f,1.55f,.76f,28);
            count.color=Color.white;
            var outline=count.gameObject.AddComponent<Outline>();
            outline.effectColor=FromHex("693D15");
            var start=new Vector2(-210,-180);
            var rect=flag.rectTransform;
            Vector2 destination=rect.anchoredPosition;
            climbFlying=true;
            try
            {
                float begin=Time.unscaledTime;
                while(true)
                {
                    if(!flag || !flag.gameObject.activeInHierarchy || !game.CanClimb || progress.treeEnd!=end)yield break;
                    float elapsed=Time.unscaledTime-begin;
                    float t=Mathf.Clamp01((elapsed-.35f)/.35f);
                    rect.anchoredPosition=destination+Vector2.Lerp(start,Vector2.zero,t)+Vector2.up*(80*4*t*(1-t));
                    float size=Mathf.SmoothStep(.05f,1,Mathf.Clamp01(elapsed/.2f))*(1-.75f*t);
                    rect.localScale=Vector3.one*size;
                    count.color=new Color(1,1,1,1-t);
                    if(t>=1)break;
                    yield return null;
                }
                flag.gameObject.SetActive(false);
                climbIdle.Race("TreeIcon","Idle_2",200,false,"Idle");
                begin=Time.unscaledTime;
                while(true)
                {
                    if(!climbIdle || !climbIdle.gameObject.activeInHierarchy || !game.CanClimb || progress.treeEnd!=end)yield break;
                    float t=Time.unscaledTime-begin;
                    float scale=t<.12f?Mathf.SmoothStep(1,1.16f,t/.12f):Mathf.SmoothStep(1.16f,1,(t-.12f)/.18f);
                    climbIdle.transform.localScale=Vector3.one*scale;
                    if(t>=100f/60)break;
                    yield return null;
                }
                game.ClimbArrived(end,score);
            }
            finally
            {
                climbFlying=false;
                if(climbIdle)climbIdle.transform.localScale=Vector3.one;
                if(flag)UnityEngine.Object.Destroy(flag.gameObject);
            }
        }
        IEnumerator FlyPassKeys()
        {
            var rect = NewRect("PassKeyFly", passButton.transform);
            Place(rect, .25f, .25f, .75f, .75f);
            var img = AddImage(rect, "Key", Color.white, false);
            img.sprite = LoadFlowSprite("SlimeDrop");
            img.preserveAspect = true;
            Stretch(img.rectTransform);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .85f)
            {
                if (!rect) yield break;
                rect.anchoredPosition = Vector2.Lerp(new Vector2(220, -180), Vector2.zero, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            if (rect) UnityEngine.Object.Destroy(rect.gameObject);
        }
        void UpdateEventBadge()
        {
            if (eventBadge==null) return;
            game.RefreshEvents();
            eventBadge.gameObject.SetActive(game.HomeUnlocked);
            if(rankButton && !rankNotice)
            {
                rankNotice=AddImageBox(rankButton.transform,"Reward ready",.63f,.64f,1.04f,1.05f,FromHex("EA342F"));
                rankNotice.GetComponent<Image>().sprite=FlowSlimeView.CircleSprite;
                ProfileText(rankNotice,"Alert","!",0,0,1,1,24).color=Color.white;
            }
            if(rankNotice)RefreshRankNotice();
            if (cardsHomeBtn != null)
            {
                cardsHomeBtn.gameObject.SetActive(game.CanCollect);
                if (game.CanCollect) cardsHomeTag.text = progress.Count() + "/54";
            }
            if (spinHomeBtn != null)
            {
                spinHomeBtn.gameObject.SetActive(game.CanCollect);
                if (game.CanCollect)
                {
                    spinHomeTag.text = progress.tokens + " tkt";
                    spinHomeWheel?.Play(progress.tokens >= game.SpinPrice ? "IdleActive" : "Idle");
                }
            }
            if (climbHomeBtn != null)
            {
                climbHomeBtn.gameObject.SetActive(game.CanClimb);
                if (game.CanClimb)
                {
                    var left=TimeSpan.FromSeconds(Math.Max(0,progress.treeEnd-FlowGame.EventNow));
                    climbHomeTag.text=left.Days>0?left.Days+"d "+left.Hours+"h":left.ToString(@"hh\:mm\:ss");
                    climbHomeTag.color=Color.white;
                }
            }
            if (rushHomeBtn != null)
            {
                rushHomeBtn.gameObject.SetActive(game.CanRace);
                if(game.CanRace)
                {
                    bool failed=progress.retryAt>FlowGame.EventNow;
                    rushHomeTag.text=progress.raceExpired?"Ended":progress.racePaid?"Won":failed?Remaining(progress.retryAt):
                        progress.joined?progress.rush+"/"+game.Rules.rushWins:"Join!";
                    rushHomeIcon.color=failed || progress.raceExpired?new Color(.58f,.58f,.58f):Color.white;
                    rushHomeNotice.gameObject.SetActive(game.PendingRaceResult || progress.rushPrize ||
                        progress.rushState==FoodRushState.ReadyToJoin);
                    rushHomeTag.color=failed?FromHex("FFE4C5"):Color.white;
                }
            }
            if (offersHomeBtn != null)
            {
                long now = FlowGame.EventNow;
                bool hasActiveHomeOffer = game.IsHomeStarterButtonVisible(now) || game.IsHomeNoAdsButtonVisible(now) ||
                    game.IsHomeSpeedUpButtonVisible(now) || game.IsHomeThanksGivingButtonVisible(now);
                offersHomeBtn.gameObject.SetActive(game.HomeUnlocked && (game.TestMode || hasActiveHomeOffer));
                if (offersHomeTag != null)
                {
                    if (game.IsHomeStarterButtonVisible(now)) offersHomeTag.text = Remaining(progress.starterCdEnd);
                    else if (game.IsHomeNoAdsButtonVisible(now)) offersHomeTag.text = Remaining(progress.noAdsCdEnd);
                    else if (game.IsHomeSpeedUpButtonVisible(now)) offersHomeTag.text = Remaining(game.OfferDeadline(2));
                    else if (game.IsHomeThanksGivingButtonVisible(now)) offersHomeTag.text = Remaining(game.OfferDeadline(3));
                    else offersHomeTag.text = "Offers";
                }
            }
        }
        static string Remaining(long end)
        {
            var d=TimeSpan.FromSeconds(Math.Max(0,end-FlowGame.EventNow));
            return (d.Days>0 ? d.Days+"d " : "")+d.ToString(@"hh\:mm\:ss");
        }
        Action<float> sampleSeasonReceipt;
        float receiptStart;
        const float RankOpenSeconds=134f/60f;
        // 0.68 RID 13826, keyframes from the ARM64 static constructor.
        static AnimationCurve RankCurve(params float[] xy)
        {
            var curve=new AnimationCurve();
            for(int i=0;i<xy.Length;i+=2)curve.AddKey(new Keyframe(xy[i],xy[i+1]));
            for(int i=0;i<curve.length;i++)curve.SmoothTangents(i,0);
            return curve;
        }
        static float RankPop(float t,float delay,float duration)
        {
            float u=Mathf.Clamp01((t-delay)/duration)-1;
            return Mathf.Max(0,1+u*u*(2.70158f*u+1.70158f));
        }
        // Dedicated full-screen LeaderboardRewardPopup (RID 13858-13891), independent of EventPage.History.
        RectTransform rankRewardOverlay;
        Action<float> sampleStandaloneRankReward;
        float standaloneRankRewardStart;
        string standaloneRankRequestId;

        void CloseStandaloneRankRewardPopup()
        {
            if (rankRewardOverlay != null)
            {
                rankRewardOverlay.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(rankRewardOverlay.gameObject);
                rankRewardOverlay = null;
            }
            sampleStandaloneRankReward = null;
            standaloneRankRequestId = null;
        }

        internal void ShowStandaloneRankRewardPopup(LiveProgress.Season row)
        {
            if (row == null || row.place < 1 || row.place > 10) return;
            CloseStandaloneRankRewardPopup();
            rankRewardOverlay = NewRect("LeaderboardRewardPopup", contentArea);
            Stretch(rankRewardOverlay);
            var dim = AddImage(rankRewardOverlay, "Backdrop", new Color(.06f, .10f, .22f, .86f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = NewRect("RewardCard", rankRewardOverlay);
            Place(card, .06f, .10f, .94f, .90f);
            var bg = AddImageBox(card, "CardBg", 0, 0, 1, 1, FromHex("214685")).GetComponent<Image>();
            var origBg = EventSprite("RankBg");
            if (origBg != null) { bg.sprite = origBg; bg.color = Color.white; }

            if (Resources.Load<TextAsset>("Flow/Events/RankMasterfx_top") != null)
            {
                var fxTop = NewRect("RewardFxTop", card);
                Place(fxTop, .05f, .52f, .95f, .96f);
                fxTop.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankMaster", "fx_top", 800f);
            }
            if (Resources.Load<TextAsset>("Flow/Events/RankMasterfx_flash") != null)
            {
                var fxFlash = NewRect("RewardFxFlash", card);
                Place(fxFlash, .08f, .54f, .92f, .92f);
                fxFlash.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankMaster", "fx_flash", 800f);
            }

            var titleTxt = ProfileText(card, "Title", "Season Rewards", .06f, .86f, .94f, .96f, 34);
            titleTxt.color = FromHex("FFDE39");
            var heading = ProfileText(card, "SeasonRank", $"{row.month}    •    World #{row.place}", .06f, .79f, .94f, .86f, 24);
            heading.color = Color.white;
            var nameTxt = ProfileText(card, "Player", ProfileName, .06f, .72f, .54f, .79f, 21);
            var pointsTxt = ProfileText(card, "Score", row.score.ToString("N0") + " pts", .54f, .72f, .94f, .79f, 21);
            nameTxt.color = pointsTxt.color = FromHex("FFF4CC");

            var badge = NewRect("RewardBadge", card);
            Place(badge, .22f, .44f, .78f, .73f);
            string skin = row.place <= 3 ? "top" + row.place : "top10";
            float width = row.place <= 3 ? 640f : 260f;
            var mesh = badge.gameObject.AddComponent<FlowSpinMesh>();
            mesh.ManualClock = true;
            mesh.Clip("Flow/Events/RankReward", skin + "_appear", width, false);

            var board = AddImageBox(card, "PrizeBoard", .05f, .21f, .95f, .43f, new Color(1, .96f, .82f, .92f));
            var boardGroup = board.gameObject.AddComponent<CanvasGroup>();
            var prizes = FlowGame.LeaderboardPrizesForPlace(row.place);
            var icons = new Transform[prizes.Length];
            var values = new Transform[prizes.Length];
            float step = .19f;
            for (int i = 0; i < prizes.Length; i++)
            {
                var item = NewRect("SeasonPrize", board);
                float x = .5f + (i - (prizes.Length - 1) * .5f) * step;
                Place(item, x - step * .48f, .08f, x + step * .48f, .94f);
                icons[i] = FoodPicture(item, "Icon", FoodPrizeIcon(prizes[i].Type), .05f, .32f, .95f, .98f).transform;
                values[i] = ProfileText(item, "Amount", prizes[i].Amount.ToString("N0"), 0, 0, 1, .34f, 22).transform;
            }

            var btn = AddHomeControl(card, "Continue", null, "Continue", .20f, .04f, .80f, .165f, HomeTone.Lime, () =>
            {
                CloseStandaloneRankRewardPopup();
                RefreshGold();
                AdvanceHomeFlowAfterDismiss();
            });
            var alpha = btn.gameObject.AddComponent<CanvasGroup>();
            var titleScale = RankCurve(.35f, 0, .4f, .176f, .433f, .349f, .467f, .55f, .5f, .749f, .567f, 1.048f, .633f, 1.099f, .75f, 1.065f, .9f, 1);
            var boardOpacity = RankCurve(11f / 30, 0, .4f, .0085f, 13f / 30, .0523f, 14f / 30, .1382f, .5f, .2591f, 16f / 30, .4156f, 17f / 30, .6138f, .6f, .8001f, 19f / 30, .931f, 20f / 30, 1);
            var nameScale = RankCurve(.6f, 0, .667f, .33f, .833f, .77f, 1, 1.07f, 1.2f, 1);
            bool idle = false;
            standaloneRankRewardStart = Time.unscaledTime;
            standaloneRankRequestId = row.rewardRequestId;
            sampleStandaloneRankReward = t =>
            {
                if (!mesh) return;
                if (!idle && t >= RankOpenSeconds)
                {
                    idle = true;
                    mesh.Clip("Flow/Events/RankReward", skin + "_idle", width);
                }
                mesh.Sample(Mathf.Max(0, t - (idle ? RankOpenSeconds : .3f)));
                titleTxt.transform.localScale = Vector3.one * Mathf.Max(0, titleScale.Evaluate(t));
                boardGroup.alpha = Mathf.Clamp01(boardOpacity.Evaluate(t));
                nameTxt.transform.localScale = Vector3.one * nameScale.Evaluate(t);
                pointsTxt.transform.localScale = Vector3.one * nameScale.Evaluate(t - .03f);
                heading.transform.localScale = Vector3.one * RankPop(t, .633f, .4f);
                float u = Mathf.Clamp01((t - .9f) / .32f) - 1;
                float iconScale = Mathf.Max(0, 1 + u * u * (1.8f * u + .8f));
                float valueScale = Mathf.SmoothStep(0, 1, (t - .98f) / .32f);
                for (int i = 0; i < icons.Length; i++)
                {
                    icons[i].localScale = Vector3.one * iconScale;
                    values[i].localScale = Vector3.one * valueScale;
                }
                alpha.alpha = Mathf.SmoothStep(0, 1, (t - 1.3f) / .3f);
                btn.transform.localScale = Vector3.one * (.85f + .15f * RankPop(t, 1.3f, .5f));
                btn.interactable = alpha.alpha > 0;
            };
            sampleStandaloneRankReward(0);
            rankRewardOverlay.SetAsLastSibling();
            if (!string.IsNullOrEmpty(standaloneRankRequestId) && game.MarkRankPresented(standaloneRankRequestId))
                shownRankRevision = game.RankRewardRevision;
        }

        void BuildSeasonReceipt(string month,int place,int score=0)
        {
            var title=eventsPanel.Find("Title");
            var heading=Caption(month+"    World #"+place,.865f,.985f,26);
            var name=ProfileText(eventSheet,"Player",ProfileName,.035f,.78f,.54f,.868f,20);
            var points=ProfileText(eventSheet,"Score",score.ToString("N0")+" pts",.54f,.78f,.965f,.868f,20);
            var board=AddImageBox(eventSheet,"Prize board",.01f,.224f,.99f,.467f,new Color(1,.96f,.82f,.6f));
            board.GetComponent<Image>().raycastTarget=false;
            var boardGroup=board.gameObject.AddComponent<CanvasGroup>();
            var badge=NewRect("Monthly reward",eventSheet);
            Place(badge,.24f,.458f,.76f,.76f);
            string skin=place<=3?"top"+place:"top10";
            float width=place<=3?640f:260f;
            var mesh=badge.gameObject.AddComponent<FlowSpinMesh>();
            mesh.ManualClock=true;
            mesh.Clip("Flow/Events/RankReward",skin+"_appear",width,false);
            var prizes=FlowGame.LeaderboardPrizesForPlace(place);
            var icons=new Transform[prizes.Length];
            var values=new Transform[prizes.Length];
            float step=.19f;
            for(int i=0;i<prizes.Length;i++)
            {
                var item=NewRect("Season prize",eventSheet);
                float x=.5f+(i-(prizes.Length-1)*.5f)*step;
                Place(item,x-step*.49f,.238f,x+step*.49f,.465f);
                icons[i]=FoodPicture(item,"Icon",FoodPrizeIcon(prizes[i].Type),.04f,.32f,.96f,.99f).transform;
                values[i]=ProfileText(item,"Amount",prizes[i].Amount.ToString("N0"),0,0,1,.34f,23).transform;
            }
            var label=AddButton(eventSheet,"Continue",.2f,.045f,.8f,.202f,()=>ShowEvents(EventPage.History),FromHex("A6EB77"));
            label.fontSize=label.resizeTextMaxSize=23;
            var button=label.transform.parent.GetComponent<Button>();
            var alpha=button.gameObject.AddComponent<CanvasGroup>();
            var titleScale=RankCurve(.35f,0,.4f,.176f,.433f,.349f,.467f,.55f,.5f,.749f,.567f,1.048f,.633f,1.099f,.75f,1.065f,.9f,1);
            var boardOpacity=RankCurve(11f/30,0,.4f,.0085f,13f/30,.0523f,14f/30,.1382f,.5f,.2591f,16f/30,.4156f,17f/30,.6138f,.6f,.8001f,19f/30,.931f,20f/30,1);
            var nameScale=RankCurve(.6f,0,.667f,.33f,.833f,.77f,1,1.07f,1.2f,1);
            bool idle=false;
            receiptStart=Time.unscaledTime;
            sampleSeasonReceipt=t=>{
                if(!mesh)return;
                if(!idle && t>=RankOpenSeconds)
                {
                    idle=true;
                    mesh.Clip("Flow/Events/RankReward",skin+"_idle",width);
                }
                mesh.Sample(Mathf.Max(0,t-(idle?RankOpenSeconds:.3f)));
                title.localScale=Vector3.one*Mathf.Max(0,titleScale.Evaluate(t));
                boardGroup.alpha=Mathf.Clamp01(boardOpacity.Evaluate(t));
                name.transform.localScale=Vector3.one*nameScale.Evaluate(t);
                points.transform.localScale=Vector3.one*nameScale.Evaluate(t-.03f);
                heading.transform.localScale=Vector3.one*RankPop(t,.633f,.4f);
                // RID 13816 scales the two lists independently, without per-item staggering.
                float u=Mathf.Clamp01((t-.9f)/.32f)-1;
                float iconScale=Mathf.Max(0,1+u*u*(1.8f*u+.8f));
                float valueScale=Mathf.SmoothStep(0,1,(t-.98f)/.32f);
                for(int i=0;i<icons.Length;i++)
                {
                    icons[i].localScale=Vector3.one*iconScale;
                    values[i].localScale=Vector3.one*valueScale;
                }
                alpha.alpha=Mathf.SmoothStep(0,1,(t-1.3f)/.3f);
                button.transform.localScale=Vector3.one*(.85f+.15f*RankPop(t,1.3f,.5f));
                button.interactable=alpha.alpha>0;
            };
            sampleSeasonReceipt(0);
        }
        int historyPage;
        int shownRankRevision;
        string visibleRankRequest;
        void ConfirmRankPopupVisible()
        {
            if(visibleRankRequest!=null && eventSheet.gameObject.activeInHierarchy &&
               game.MarkRankPresented(visibleRankRequest))
                shownRankRevision=game.RankRewardRevision;
        }
        long raceBoundary;
        int displayedAlbumSeason;
        long rushHomeTick;
        void TickLiveEvents()
        {
            if(rushHomeTag && rushHomeTag.gameObject.activeInHierarchy && rushHomeTick!=FlowGame.EventNow)
            {
                rushHomeTick=FlowGame.EventNow;
                if(progress.retryAt>0 || progress.rushEnd<=rushHomeTick)UpdateEventBadge();
            }
            TickAlbumTutorial();
            if (rankRewardOverlay != null && rankRewardOverlay.gameObject.activeInHierarchy)
            {
                sampleStandaloneRankReward?.Invoke(Time.unscaledTime - standaloneRankRewardStart);
                if (!string.IsNullOrEmpty(standaloneRankRequestId) && !game.IsRankReceiptOwner(standaloneRankRequestId))
                    CloseStandaloneRankRewardPopup();
            }
            if (foodArea != null && foodArea.parent.gameObject.activeInHierarchy && !game.FoodUnlocked)
                CloseFeatures();
            if (eventsArea==null || !eventsArea.parent.gameObject.activeInHierarchy) return;
            if(currentEvent==EventPage.History && visibleRankRequest!=null)
            {
                sampleSeasonReceipt?.Invoke(Time.unscaledTime-receiptStart);
                ConfirmRankPopupVisible();
                if(game.IsRankReceiptOwner(visibleRankRequest))return;
                ShowEvents(EventPage.History);
                return;
            }
            if(currentEvent==EventPage.History && shownRankRevision!=game.RankRewardRevision)
            {ShowEvents(EventPage.History);return;}
            if(currentEvent==EventPage.Spin)TickSpinBoard(Time.time);
            if(eventClock==null && currentEvent==EventPage.Cards &&
                (!game.CanCollect || displayedAlbumSeason!=progress.dropSeasonId))
            {ShowEvents(EventPage.Home);return;}
            if (eventTick==FlowGame.EventNow || eventClock==null) return;
            bool running=progress.joined;
            long tree=progress.treeEnd;
            game.RefreshEvents();
            if(currentEvent==EventPage.Climb && !game.CanClimb)
            { ShowEvents(EventPage.Home);return; }
            if((currentEvent==EventPage.Cards || currentEvent==EventPage.Spin) && (!game.CanCollect || displayedAlbumSeason!=progress.dropSeasonId))
            { ShowEvents(EventPage.Home);return; }
            if ((running!=progress.joined || tree!=progress.treeEnd || (progress.raceNotice && currentEvent==EventPage.Rush) || (currentEvent==EventPage.Rush && (eventTick<raceBoundary && FlowGame.EventNow>=raceBoundary))) && spinResult<0)
            { ShowEvents(currentEvent); return; }
            eventTick=FlowGame.EventNow;
            if (currentEvent == EventPage.Offers && activeOfferIndex >= 0 && activeOfferIndex != 4)
            {
                // Exact 0.68 StarterPackPopup/NoAdsPackPopup/ThanksGivingPopup.Update (RID 14184, 14222, 14279):
                // live countdown & auto-close immediately upon expiration.
                long deadline = game.OfferDeadline(activeOfferIndex);
                if (deadline > 0 && FlowGame.EventNow >= deadline)
                {
                    activeOfferIndex = -1;
                    activeOfferClock = null;
                    ShowEvents(EventPage.Offers);
                    return;
                }
                if (activeOfferClock != null && deadline > 0)
                    activeOfferClock.text = "Ends in " + Remaining(deadline);
            }
            if(currentEvent==EventPage.Rush && rushCooldown)rushCooldown.text=Remaining(progress.retryAt);
            if (currentEvent!=EventPage.Climb || eventClock.text.StartsWith("Tree Climb")) eventClock.text=ClockText();
        }
        string ClockText()
        {
            switch(currentEvent)
            {
                case EventPage.Climb:return "Tree Climb   •   "+Remaining(progress.treeEnd);
                case EventPage.Rush:return progress.raceExpired?"Food Rush ended":"Food Rush   •   "+(progress.joined ? Remaining(progress.rushEnd) :
                    progress.retryAt>FlowGame.EventNow ? "Retry in "+Remaining(progress.retryAt) : Remaining(progress.rushEnd));
                case EventPage.Cards:
                case EventPage.Spin:return "Collection   •   "+progress.Count()+"/54   •   "+Remaining(game.AlbumEnd);
                case EventPage.Offers:return "Test offers   •   "+Remaining(progress.offersEnd);
                case EventPage.History:
                    return "Monthly rank";
                default:return game.Rules.showPreviewEvents ? "Offline event preview" : "Events";
            }
        }
        Text Caption(string s,float bottom,float top,int size=24) =>
            ProfileText(eventSheet,"Details",s,.02f,bottom,.98f,top,size);
        void Nav(string title,float l,float b,float r,float t,Action action,bool enabled=true)
        {
            var text=AddButton(eventSheet,title,l,b,r,t,action,FromHex(enabled?"A6EB77":"C8C5B7"));
            text.resizeTextMaxSize=text.fontSize=23;
            text.transform.parent.GetComponent<Button>().interactable=enabled;
        }
        void ShowEvents(EventPage page)
        {
            game.RefreshEvents();
            if(page==EventPage.Cards && AlbumRewardVisible())return;
            if(rewardOverlay)
            {
                rewardOverlay.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(rewardOverlay.gameObject);
                rewardOverlay=null;
            }
            waitingAlbumShow=false;
            StopAlbumPage();
            albumRewardPanel=null;
            previewTreeChest=null;
            showTreeHelp=null;
            if ((page==EventPage.Rush && !game.CanRace) || (page==EventPage.Climb && !game.CanClimb) || ((page==EventPage.Cards || page==EventPage.Spin && !game.HasSpinPopup) && !game.CanCollect))
                page=EventPage.Home;
            if (!eventsArea.parent.gameObject.activeSelf) OpenFeature(eventsArea);
            visibleRankRequest=null;
            sampleSeasonReceipt=null;
            activeOfferIndex = -1;
            activeOfferClock = null;
            foreach (Transform item in eventSheet) { item.gameObject.SetActive(false); UnityEngine.Object.Destroy(item.gameObject); }
            var heading=eventsPanel.Find("Title");
            heading.localScale=Vector3.one;
            heading.gameObject.SetActive(page!=EventPage.Climb);
            heading.GetComponent<Text>().text=page==EventPage.Rush?"Food Rush":page==EventPage.Cards?"Card Collection":"Events";
            climbTitle.gameObject.SetActive(page==EventPage.Climb);
            bool animateRace=progress.raceNotice || progress.racePresenting || game.PendingRaceResult;
            if(page==EventPage.Rush)
            {
                game.MarkRaceShown();
                raceBoundary=progress.retryAt>FlowGame.EventNow?progress.retryAt:progress.rushEnd;
            }
            eventTick=FlowGame.EventNow;
            ResetSpinTransition();
            currentEvent=page;
            displayedAlbumSeason=progress.dropSeasonId;
            spinResult=-1;
            if (page == EventPage.Rush) game.Audio.PlayEventMusic("FoodRush_Background");
            else if (page == EventPage.Cards || page == EventPage.Spin) game.Audio.PlayEventMusic("CardCollection_Background");
            else game.Audio.PlayMusic(false);
            RefreshGold();
            if(spinSheet!=null)
            {
                spinSheet.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(spinSheet.gameObject);
            }
            if(page==EventPage.Spin && game.HasSpinPopup &&
                (!game.CanCollect || !game.LoadSpinBoard() || !game.ReadSpinPopup(out _,out _,true)))
            {
                currentEvent=EventPage.Home;
                eventsPanel.gameObject.SetActive(true);
                heading.GetComponent<Text>().text="Lucky Spin";
                eventClock=null;
                if(game.ReadSpinPopup(out var paid,out _))
                {
                    Caption("Lucky Spin reward",.68f,.82f);
                    Caption(paid.receipt,.42f,.65f);
                    Nav("Continue",.2f,.1f,.8f,.28f,()=>{
                        game.FinishSpinPopup(paid.requestId);
                        ShowEvents(EventPage.Home);
                    });
                }
                else
                {
                    Caption("Reward receipt unavailable. Progress preserved.",.4f,.6f,20);
                    Nav("Back",.2f,.1f,.8f,.28f,()=>ShowEvents(EventPage.Home));
                }
                return;
            }
            if(page==EventPage.Spin && !game.LoadSpinBoard())
            {
                eventsPanel.gameObject.SetActive(true);
                currentEvent=EventPage.Home;
                eventClock=null;
                Caption(game.SpinRecoveryIssue??"Lucky Spin data unavailable. Progress preserved.",.39f,.65f,20);
                Nav("Back",.25f,.08f,.75f,.22f,()=>ShowEvents(EventPage.Home));
                return;
            }
            eventsPanel.gameObject.SetActive(page!=EventPage.Spin);
            if(page==EventPage.Spin)
            {
                eventClock=null;
                SpinView();
                if(game.ReadSpinPopup(out var record,out var prize))
                {
                    spinReceiptRecord=record;
                    spinPrize=prize;
                    spinResult=record.slot;
                    spinBalance.text=Math.Max(0,progress.tokens-record.duplicateTickets).ToString();
                    ShowSpinReward(Time.time);
                }
                return;
            }
            eventClock=Caption(ClockText(),.91f,1,29);
            if (page!=EventPage.Home && !(page==EventPage.History && game.PendingRankPresentation!=null))
                Nav("Back",.01f,.005f,.25f,.105f,()=>ShowEvents(EventPage.Home));
            switch(page)
            {
                case EventPage.Home: EventMenu();break;
                case EventPage.Climb: ClimbView();break;
                case EventPage.Rush: RaceView(animateRace);break;
                case EventPage.Cards: AlbumView();break;
                case EventPage.History:
                    game.RefreshSeasonResults();
                    shownRankRevision=game.RankRewardRevision;
                    heading.GetComponent<Text>().text="Monthly Leaderboard";
                    var presented=game.PendingRankPresentation;
                    if(presented!=null)
                    {
                        var receiptId=presented.rewardRequestId;
                        eventClock.gameObject.SetActive(false);
                        heading.GetComponent<Text>().text="Season rewards";
                        BuildSeasonReceipt(presented.month,presented.place,presented.score);
                        // RID 14043 acknowledges successful display, independently of dismissal.
                        visibleRankRequest=receiptId;
                        ConfirmRankPopupVisible();
                        break;
                    }
                    if (Resources.Load<TextAsset>("Flow/Events/RankMasterfx_bot") != null)
                    {
                        var masterFx = NewRect("RankMaster FX", eventSheet);
                        Place(masterFx, .12f, .76f, .88f, .92f);
                        masterFx.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankMaster", "fx_bot", 800f);
                    }
                    var history=progress.seasons.FindAll(s=>game.VisibleRankSeason(s));
                    historyPage=Mathf.Clamp(historyPage,0,Math.Max(0,(history.Count-1)/3));
                    for(int i=0;i<3 && historyPage*3+i<history.Count;i++)
                    {
                        var row=history[historyPage*3+i];
                        string status=row.collected?"Collected":game.CanClaimSeason(row)?"Ready":
                            !row.finalized?"Pending":row.place<1 || row.place>10?"No reward":"Confirming";
                        var line=Caption(row.month+(row.place>0?"   #"+row.place:"")+"   "+row.score+" pts   "+status,.78f-i*.1f,.87f-i*.1f,17);
                        if(FlowGame.LeaderboardBackend is IMonthlyStandingsBackend && !row.preview)
                        {
                            Place(line.rectTransform,.01f,.78f-i*.1f,.77f,.87f-i*.1f);
                            Nav("View",.78f,.78f-i*.1f,.99f,.87f-i*.1f,()=>OpenPastRank(row.month));
                        }
                    }
                    if(history.Count==0)Caption("No previous season",.6f,.79f);
                    if(historyPage>0)Nav("Newer",.30f,.005f,.60f,.105f,()=>{historyPage--;ShowEvents(page);});
                    if(historyPage*3+3<history.Count)Nav("Older",.65f,.005f,.96f,.105f,()=>{historyPage++;ShowEvents(page);});
                    var claim=game.NextRankReward;
                    if(game.RankError!=null)
                    {
                        Caption(game.RankError.error,.47f,.56f,17);
                        Nav("Retry",.10f,.31f,.90f,.46f,()=>{game.RetryRankReward();ShowEvents(page);});
                    }
                    else if(claim!=null)
                    {
                        Nav("Collect "+claim.month+"  #"+claim.place,.10f,.36f,.90f,.51f,()=>{
                            if(game.ClaimSeason(claim))
                            {
                                game.Audio.EventSound("ui_ShowReward");
                                var presentedRow = game.PendingRankPresentation;
                                ShowEvents(page);
                                if (presentedRow != null) ShowStandaloneRankRewardPopup(presentedRow);
                            }
                            else ShowEvents(page);
                        });
                    }
                    Nav("Current standings",.14f,.20f,.86f,.34f,OpenRank,game.RankUnlocked);break;
                case EventPage.Offers: OfferView();break;
            }
        }
        void EventMenu()
        {
            void Entry(int n,string art,string title,string detail,EventPage page,bool active)
            {
                float y=.77f-.134f*n;
                var box=ProfileCard(eventSheet,"Entry "+title,y,y+.125f);
                if(page==EventPage.Spin)
                {
                    var icon=NewRect("Wheel",box);
                    Place(icon,0,.04f,.20f,.96f);
                    icon.gameObject.AddComponent<FlowWheelIcon>().Play(active ? "IdleActive" : "Idle");
                }
                else if(page==EventPage.Climb)RaceClip(box,"TreeIcon","Idle",.10f,.5f,.15f,200);
                else EventArt(box,art,0,.04f,.20f,.96f);
                if(page==EventPage.Cards)EventArt(box,"Pack",.015f,.12f,.185f,.9f);
                ProfileText(box,"Title",title,.21f,.48f,.73f,.98f,22,TextAnchor.MiddleLeft);
                ProfileText(box,"Status",detail,.21f,.03f,.73f,.48f,19,TextAnchor.MiddleLeft);
                Nav(active?"Go":"Locked",.69f,y+.012f,.92f,y+.112f,()=>ShowEvents(page),active);
            }
            Entry(0,"Climb","Tree Climb",game.CanClimb ? progress.altitude+" points" : "Level "+game.Schedule.treeTopClimbEvent.levelShow,EventPage.Climb,game.CanClimb);
            Entry(1,"Rush","Food Rush",game.CanRace ? progress.raceExpired?"Ended":progress.racePaid?"Won":progress.rushPrize?"View prize":progress.joined?"In progress":"Win in a row" : "Level "+game.Rules.rushLevel,EventPage.Rush,game.CanRace);
            Entry(2,"Album","Card Collection",game.CanCollect ? progress.Count()+"/54  •  "+progress.packs+" packs" : "Level "+game.Schedule.cardCollectionLiveOps.levelShow,EventPage.Cards,game.CanCollect);
            Entry(3,"Spin","Lucky Spin",progress.tokens+" tickets",EventPage.Spin,game.CanCollect);
            Entry(4,"Chest4Open","Monthly rank",game.HasPendingSeasonReward?"Claim prize":"History",EventPage.History,game.RankUnlocked);
            if(game.TestMode) Entry(5,"Starter","Test offers","No real payments",EventPage.Offers,true);
            Caption(progress.receipt??"Win levels to earn event rewards.",.002f,.092f,18);
        }
    }
}
