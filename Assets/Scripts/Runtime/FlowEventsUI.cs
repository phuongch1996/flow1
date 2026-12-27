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
        Text cardsHomeTag,spinHomeTag,climbHomeTag,rushHomeTag,eventClock,qaStatusText;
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
            RaceClip(climbHomeBtn.transform, "TreeIcon", "Idle", .5f, .64f, .62f, 200);
            climbHomeTag = ProfileText(climbHomeBtn.transform, "Climb caption", "Climb", .03f, .04f, .97f, .38f, 20);

            rushHomeBtn = AddHomeControl(home, "Home Food Rush", null, "", .78f, .615f, .96f, .705f, HomeTone.Orange, () => ShowEvents(EventPage.Rush));
            EventArt(rushHomeBtn.transform, "Rush", .14f, .34f, .86f, .96f);
            rushHomeTag = ProfileText(rushHomeBtn.transform, "Rush caption", "Rush", .03f, .04f, .97f, .38f, 20);

            offersHomeBtn = AddHomeControl(home, "Home Offers", null, "", .78f, .510f, .96f, .600f, HomeTone.Blue, () => ShowEvents(EventPage.Offers));
            if (Resources.Load<TextAsset>("Flow/Events/OfferStarterIdle") != null)
            {
                var offerSpine = NewRect("Offer Home Spine", offersHomeBtn.transform);
                Place(offerSpine, .16f, .34f, .84f, .96f);
                offerSpine.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/OfferStarter", "Idle", 160f);
            }
            else EventArt(offersHomeBtn.transform, "Starter", .16f, .34f, .84f, .96f);
            ProfileText(offersHomeBtn.transform, "Offers caption", "Offers", .03f, .04f, .97f, .38f, 20);

            // Compact Events Hub pill on top-center bar (next to Rank, clear of Hearts/Gold).
            eventBadge = AddHomeControl(home, "Live Events", null, "Events", .31f, .936f, .48f, .992f, HomeTone.Orange, () => ShowEvents(EventPage.Home));

            eventsPanel = ProfilePanel("Events", CloseFeatures, out eventsArea);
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
            QaBtn(5, 0, "5 Offers & Card Packs", HomeTone.Blue, () =>
            {
                game.QaOpenAllOffers();
                ShowEvents(EventPage.Offers);
            });
            QaBtn(5, 1, "Test Pending IAP", HomeTone.Violet, () =>
            {
                game.QaQueuePendingIap();
                CloseFeatures();
                ShowPendingEvent();
            });
            QaBtn(6, 0, "Gun Blaster Tut (Lv 7)", HomeTone.Lime, () =>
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
        // Exact 0.68 HomeFlowOrder.Create (RID 13196) priority order (all 22 steps).
        internal enum HomeFlowStepKind
        {
            None,
            DailyLogin,
            PendingIapReward,
            LeaderboardReward,
            CardCollectionReward,
            FoodPassEnd,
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
            FoodRushReminder,
            CardCollectionDeepLink,
            FoodRushDeepLink
        }

        internal HomeFlowStepKind ResolveHomeFlowStep(string link, bool includeOffers = false)
        {
            if (!game.HomeUnlocked) return HomeFlowStepKind.None;
            if (game.DailyPopupDue) return HomeFlowStepKind.DailyLogin;
            if (game.HasPendingIapReward) return HomeFlowStepKind.PendingIapReward;
            if (game.RankUnlocked && game.HasPendingSeasonReward) return HomeFlowStepKind.LeaderboardReward;
            if (game.CanCollect && (game.HasCardPresentation || game.NextAlbumSet() >= 0)) return HomeFlowStepKind.CardCollectionReward;
            if (game.PassUnlocked && game.HasSeasonSummary) return HomeFlowStepKind.FoodPassEnd;
            if (game.CanRace && progress.raceNotice) return HomeFlowStepKind.FoodRushResult;
            if (game.CanClimb && progress.treePending != 0) return HomeFlowStepKind.TreeClimbReward;
            if (includeOffers && FlowGame.EventNow < progress.offersEnd)
            {
                if (!game.IsRemoveAds && (progress.shownOfferSteps & 2) == 0) return HomeFlowStepKind.NoAdsOffer;
                if (game.HighestLevelForHomeFlow >= 11 && (progress.offers & 1) == 0 && (progress.shownOfferSteps & 1) == 0)
                    return HomeFlowStepKind.StarterOffer;
                if (game.HighestLevelForHomeFlow >= 26 && (progress.thanksgivingMask & 4) == 0 && (progress.shownOfferSteps & 8) == 0)
                    return HomeFlowStepKind.ThanksgivingOffer;
                if (game.HighestLevelForHomeFlow >= 80 && (progress.offers & 4) == 0 && (progress.shownOfferSteps & 4) == 0)
                    return HomeFlowStepKind.SpeedUpOffer;
                if (game.CanCollect &&
                    ((progress.kitEnd > FlowGame.EventNow && (progress.offers & 32) == 0 && (progress.shownOfferSteps & 32) == 0) ||
                     (progress.pickEnd > FlowGame.EventNow && (progress.offers & 64) == 0 && (progress.shownOfferSteps & 64) == 0)))
                    return HomeFlowStepKind.CardCollectionOffers;
                if (game.HighestLevelForHomeFlow >= 50 && (progress.offers & 16) == 0 && (progress.shownOfferSteps & 16) == 0)
                    return HomeFlowStepKind.Survey;
            }
            if (game.CanRace && !progress.raceExpired && !progress.raceTutorial && !progress.joined && !progress.racePaid)
                return HomeFlowStepKind.FoodRushTutorial;
            if (game.PassUnlocked && !game.PassTutorialSeen) return HomeFlowStepKind.FoodPassTutorial;
            if (game.FoodUnlocked && !game.FoodStreakTutorialSeen) return HomeFlowStepKind.FoodStreakTutorial;
            if (game.CanClimb && link == null && !progress.treeTutorial) return HomeFlowStepKind.TreeClimbTutorial;
            if (game.CanCollect && !progress.albumTutorial) return HomeFlowStepKind.CardCollectionTutorial;
            if (game.CanRace && !progress.raceExpired && game.RaceReminderDue(FlowGame.EventNow))
                return HomeFlowStepKind.FoodRushReminder;
            if (link == "foodhunt://event/christmas" && game.Schedule.cardCollectionLiveOps.useDeepLink && game.CanCollect)
                return HomeFlowStepKind.CardCollectionDeepLink;
            if (link == "foodhunt://event/foodrush" && game.CanRace && !progress.raceExpired)
                return HomeFlowStepKind.FoodRushDeepLink;
            return HomeFlowStepKind.None;
        }

        void ShowPendingEvent()
        {
            if (!game.HomeUnlocked) return;
            game.RefreshEvents();
            // HomeFlowFlyStep (FoodPassFlyContributor + TreeClimbFlyContributor) runs alongside Home presentation.
            if (game.CanClimb && progress.treeFly && eventBadge != null)
            {
                game.ClimbArrived();
                game.StartCoroutine(FlyClimbPoint());
            }
            if (game.PassUnlocked && passButton != null && game.ConsumePassFlyKeys() > 0)
            {
                game.StartCoroutine(FlyPassKeys());
            }
            var link = game.ConsumeLink();
            switch (ResolveHomeFlowStep(link, includeOffers: false))
            {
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
                    ShowEvents(EventPage.History);
                    return;
                case HomeFlowStepKind.CardCollectionReward:
                case HomeFlowStepKind.CardCollectionTutorial:
                case HomeFlowStepKind.CardCollectionDeepLink:
                    albumPage = Math.Max(0, game.NextAlbumSet());
                    ShowEvents(EventPage.Cards);
                    return;
                case HomeFlowStepKind.FoodPassEnd:
                case HomeFlowStepKind.FoodPassTutorial:
                    openPass?.Invoke();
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
        IEnumerator FlyClimbPoint()
        {
            var icon=RaceClip(eventBadge.transform,"TreeIcon","Idle_2",.5f,.5f,1,200);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/1.66f)
            {
                if(!icon)yield break;
                icon.rectTransform.anchoredPosition=Vector2.Lerp(new Vector2(-210,-180),Vector2.zero,Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            if(icon)UnityEngine.Object.Destroy(icon.gameObject);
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
                if (game.CanClimb) climbHomeTag.text = progress.altitude + " pts";
            }
            if (rushHomeBtn != null)
            {
                rushHomeBtn.gameObject.SetActive(game.CanRace);
                if (game.CanRace) rushHomeTag.text = progress.joined ? progress.rush + "/" + game.Rules.rushWins : "Rush";
            }
            if (offersHomeBtn != null)
            {
                offersHomeBtn.gameObject.SetActive(game.HomeUnlocked && game.TestMode);
            }
        }
        static string Remaining(long end)
        {
            var d=TimeSpan.FromSeconds(Math.Max(0,end-FlowGame.EventNow));
            return (d.Days>0 ? d.Days+"d " : "")+d.ToString(@"hh\:mm\:ss");
        }
        long raceBoundary;
        void TickLiveEvents()
        {
            if (eventsArea==null || !eventsArea.parent.gameObject.activeInHierarchy) return;
            if(currentEvent==EventPage.Spin)TickSpinBoard(Time.time);
            if (eventTick==FlowGame.EventNow || eventClock==null) return;
            bool running=progress.joined;
            long tree=progress.treeEnd;
            game.RefreshEvents();
            if((currentEvent==EventPage.Cards || currentEvent==EventPage.Spin) && !game.CanCollect)
            { ShowEvents(EventPage.Home);return; }
            if ((running!=progress.joined || tree!=progress.treeEnd || (progress.raceNotice && currentEvent==EventPage.Rush) || (currentEvent==EventPage.Rush && (eventTick<raceBoundary && FlowGame.EventNow>=raceBoundary))) && spinResult<0)
            { ShowEvents(currentEvent); return; }
            eventTick=FlowGame.EventNow;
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
                case EventPage.History:return "Monthly rank   •   Offline";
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
            if ((page==EventPage.Rush && !game.CanRace) || (page==EventPage.Climb && !game.CanClimb) || ((page==EventPage.Cards || page==EventPage.Spin) && !game.CanCollect))
                page=EventPage.Home;
            if (!eventsArea.parent.gameObject.activeSelf) OpenFeature(eventsArea);
            foreach (Transform item in eventSheet) { item.gameObject.SetActive(false); UnityEngine.Object.Destroy(item.gameObject); }
            bool animateRace=progress.raceNotice;
            if(page==EventPage.Rush)
            {
                if(animateRace && !progress.joined)game.Audio.EventSound(progress.rushPrize?"ui_ShowReward":"FoodRush_Lose");
                game.MarkRaceShown();
                raceBoundary=progress.retryAt>FlowGame.EventNow?progress.retryAt:progress.rushEnd;
            }
            eventTick=FlowGame.EventNow;
            currentEvent=page;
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
            eventsPanel.gameObject.SetActive(page!=EventPage.Spin);
            if(page==EventPage.Spin)
            {
                eventClock=null;
                SpinView();
                return;
            }
            eventClock=Caption(ClockText(),.91f,1,29);
            if (page!=EventPage.Home) Nav("Back",.01f,.005f,.25f,.105f,()=>ShowEvents(EventPage.Home));
            switch(page)
            {
                case EventPage.Home: EventMenu();break;
                case EventPage.Climb: ClimbView();break;
                case EventPage.Rush: RaceView(animateRace);break;
                case EventPage.Cards: AlbumView();break;
                case EventPage.History:
                    if (Resources.Load<TextAsset>("Flow/Events/RankMasterfx_bot") != null)
                    {
                        var masterFx = NewRect("RankMaster FX", eventSheet);
                        Place(masterFx, .12f, .76f, .88f, .92f);
                        masterFx.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankMaster", "fx_bot", 800f);
                    }
                    for(int i=0;i<Math.Min(3,progress.seasons.Count);i++)
                    {
                        var row=progress.seasons[i];
                        string rewardText=row.collected?"Collected":(row.score>0 && row.place<=10 ? FlowGame.LeaderboardRewardSummary(row.place) : "No reward");
                        Caption(row.month+"   #"+row.place+"   "+row.score+" pts   •   "+rewardText,.78f-i*.1f,.87f-i*.1f,16);
                    }
                    if(progress.seasons.Count==0)Caption(string.IsNullOrEmpty(progress.previousMonth) ? "No previous season" :
                        progress.previousMonth+"   #"+progress.previousPlace+"   •   "+progress.previousScore+" points",.6f,.79f);
                    if(game.HasPendingSeasonReward && Resources.Load<TextAsset>("Flow/Events/RankRewardtop1_idle")!=null)
                    {
                        bool top1 = progress.seasons.Exists(s => !s.collected && s.place == 1);
                        var chest = NewRect("Leaderboard reward spine", eventSheet);
                        Place(chest, .34f, .54f, .66f, .76f);
                        chest.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankReward",
                            top1 ? "top1_appear" : "top10_appear", top1 ? 900f : 320f, repeat: false,
                            after: top1 ? "top1_idle" : "top10_idle");
                    }
                    string collectLabel=progress.monthlyPrize>0?"Collect "+progress.monthlyPrize.ToString("N0")+" gold & boosters":"Collect rank rewards";
                    Nav(collectLabel,.10f,.38f,.90f,.52f,()=>{game.ClaimSeason();game.Audio.EventSound("ui_ShowReward");ShowEvents(page);},game.HasPendingSeasonReward);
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
