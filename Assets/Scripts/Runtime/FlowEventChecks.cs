#if UNITY_EDITOR && FLOW_EVENT_CHECKS
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FLow
{
    // The batch check never writes the developer's real Unity preferences.
    internal static class PlayerPrefs
    {
        static readonly Dictionary<string,object> data=new Dictionary<string,object>();
        public static void SetInt(string k,int value)=>data[k]=value;
        public static int GetInt(string k,int d=0)=>data.TryGetValue(k,out var v)?(int)v:d;
        public static string GetString(string k,string d="")=>data.TryGetValue(k,out var v)?(string)v:d;
        public static void SetString(string k,string s)=>data[k]=s;
        public static bool HasKey(string k)=>data.ContainsKey(k);
        public static void DeleteKey(string k)=>data.Remove(k);
        public static void DeleteAll()=>data.Clear();
        public static void Save(){}
    }
    public sealed partial class FlowUI
    {
        void CaptureEvents(string label)
        {
            if (SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var camera=Camera.main;
            var rt=RenderTexture.GetTemporary(540,960,24);
            var old=RenderTexture.active;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=camera;
            camera.targetTexture=rt;
            Place(contentArea,0,.055f,1,1);
            TickPopupMotion(1);
            if(label=="MonthlyReward" || label=="MonthlyOpening")
            {
                var chest=Array.Find(eventSheet.GetComponentsInChildren<FlowSpinMesh>(),m=>m.name=="Monthly reward");
                if(!chest || !chest.mainTexture)throw new Exception("Missing monthly reward animation");
                sampleSeasonReceipt(label=="MonthlyReward"?RankOpenSeconds+.5f:1.2f);
                if(!chest.ManualClock || Mathf.Abs(RankPop(1,0,1)-1)>.001f)throw new Exception("Monthly animation");
            }
            Canvas.ForceUpdateCanvases();
            if(label=="MonthlyScroll")
            {
                // Resolve the camera target and the fitted canvas before measuring the list.
                camera.Render();
                Canvas.ForceUpdateCanvases();
                if(MaxRankOffset<=0 || playerIndex<0)throw new Exception("No QA scroll range");
                AnimateToOffset(MaxRankOffset);
                SampleQuickScroll(.225f);
                if(Mathf.Abs(rankList.anchoredPosition.y-MaxRankOffset*.875f)>.1f)throw new Exception("Expected OutCubic");
                CancelQuickScroll();
                float stopped=rankList.anchoredPosition.y;
                SampleQuickScroll(1);
                if(stopped!=rankList.anchoredPosition.y)throw new Exception("Scroll interrupted");
                ScrollToCurrentPlayer();
                SampleQuickScroll(.45f);
                if(quickScrolling || pinnedRank.gameObject.activeSelf)throw new Exception("Scroll to player");
                Canvas.ForceUpdateCanvases();
                var player=(RectTransform)rankList.GetChild(playerIndex-firstBound);
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(rankScroll.viewport,player);
                Debug.Log($"MONTHLY_SCROLL_GEOMETRY {rankScroll.viewport.rect} {bounds} {rankList.anchoredPosition}");
                var center=rankScroll.viewport.InverseTransformPoint(player.TransformPoint(player.rect.center));
                if(!rankScroll.viewport.rect.Contains((Vector2)center))throw new Exception("Player outside viewport");
            }
            camera.Render();
            if(label=="MonthlyScroll")
            {
                var row=(RectTransform)rankList.GetChild(playerIndex-firstBound);
                var vp=rankScroll.viewport;
                Debug.Log($"RANK_POST_RENDER index={playerIndex} viewport={vp.rect} scroll={rankList.anchoredPosition} center={vp.InverseTransformPoint(row.position)} name={row.Find("Name")?.GetComponent<UnityEngine.UI.Text>()?.text}");
            }
            RenderTexture.active=rt;
            var shot=new Texture2D(540,960,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,540,960),0,0);
            shot.Apply();
            var rgb=shot.GetRawTextureData();
            for(int i=0;i<rgb.Length;i+=3) (rgb[i],rgb[i+2])=(rgb[i+2],rgb[i]);
            using(var bmp=new System.IO.BinaryWriter(System.IO.File.Create("Library/Event-"+label+".bmp")))
            {
                bmp.Write((ushort)0x4D42);
                foreach(var v in new[]{54+rgb.Length,0,54,40,540,960,1572865,0,rgb.Length,0,0,0,0}) bmp.Write(v);
                bmp.Write(rgb);
            }
            UnityEngine.Object.Destroy(shot);
            camera.targetTexture=null;
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
        }
        internal void CaptureGun()=>CaptureEvents("Cannon");
        sealed class TestSnapshots : IMonthlyStandingsBackend, IMonthlySnapshotCloud
        {
            public bool MasterEnabled=>true;
            public bool IsOnline {get;set;}=true;
            public string OwnerUid {get;}="test-"+Guid.NewGuid().ToString("N");
            public string Country=>" vn ";
            public string GetCountryBucket(string code)=>code=="VN"?code:"Other";
            public bool TryGetWorldResult(string month,out MonthlyWorldResult result){result=null;return false;}
            public void RequestStandings(string s,bool w,int score,Action<List<(string,int,bool)>> done)=>throw new Exception("legacy");
            public Action<List<(string,int,bool)>> reply;
            public string key,json,month,bucket;
            public bool top;
            public void RequestSnapshot(string uid,string season,MonthlyLeaderboardScope scope,string b,bool previous,Action<List<(string,int,bool)>> done)
            {reply=done;month=season;bucket=b;top=previous;}
            public void ReadSnapshot(string uid,string k,Action<string> done)=>done(k==key?json:null);
            public void SaveSnapshot(string uid,string k,string data){key=k;json=data;}
        }
        internal void CheckMonthlyRows()
        {
            BindRankRoster(new List<(string,int,bool)>{("Other",100,false),("Self",100,true)},false);
            if(playerIndex!=1)throw new Exception("Server tie order changed");
            BindRankRoster(new List<(string,int,bool)>{("Other",80,false)},false);
            if(playerIndex!=-1 || pinnedRank.gameObject.activeSelf || rankList.GetChild(1).gameObject.activeSelf)
                throw new Exception("Stale standings");
            BindRankRoster(null,false);
            if(rankList.GetChild(0).gameObject.activeSelf)throw new Exception("Empty standings");
            var uid=Guid.NewGuid().ToString("N");
            var notice=new RankNoticeState();
            notice.Refresh(uid,true,true,true,true,"2027-01");
            if(!notice.Visible)throw new Exception("First opening during break");
            notice.MarkOpened();
            notice.Refresh(uid,true,true,true,false,"2027-01");
            if(!notice.Visible)throw new Exception("New active season");
            notice.MarkOpened();
            notice=new RankNoticeState();
            notice.Refresh(uid,true,true,true,false,"2027-01");
            if(notice.Visible)throw new Exception("Seen notice restored");
            notice.Refresh(uid,true,true,true,false,"2027-02");
            if(!notice.Visible)throw new Exception("New month");
            notice.Refresh(uid+"B",true,true,true,false,"2027-01");
            if(!notice.Visible)throw new Exception("New account");
            notice.Refresh(uid,false,true,true,false,"2027-02");
            if(notice.Visible)throw new Exception("Disabled");
            notice.Refresh(uid,true,false,true,false,"2027-02");
            if(notice.Visible)throw new Exception("Signed out");
            notice.Refresh(uid,true,true,false,false,"2027-02");
            if(notice.Visible)throw new Exception("Locked");
            PlayerPrefs.DeleteKey(RankNoticeState.Key(uid)+"season");
            PlayerPrefs.DeleteKey(RankNoticeState.Key(uid)+"opened");
            Debug.Log("MONTHLY_NOTICE_OK");
            var many=new List<(string,int,bool)>();
            for(int i=0;i<1000;i++)many.Add(("P"+i,1000-i,i==999));
            BindRankRoster(many,false);
            if(rankCells.Count>VisibleRows+2 || playerIndex!=999)throw new Exception("Rank virtualization");
            var old=FlowGame.LeaderboardBackend;
            var service=new TestSnapshots();
            void Drain(){while(standingsReplies.TryDequeue(out var action))action();}
            try
            {
                FlowGame.LeaderboardBackend=service;
                historicalMonth="2025-04";
                rankWorldTab=true;
                RefreshRankRows();
                var late=service.reply;
                rankWorldTab=false;
                RefreshRankRows();
                if(service.bucket!="VN" || service.month!=historicalMonth)throw new Exception("Country history");
                service.reply(new List<(string,int,bool)>{("VN",40,false)});
                late(many);
                Drain();
                if(ranks.Count!=1 || ranks[0].name!="VN" || service.key==null)throw new Exception("Stale world");
                service.IsOnline=false;
                RefreshRankRows();
                if(ranks.Count!=1 || !rankSummary.text.Contains("Cached"))throw new Exception("Offline cache");
                PlayerPrefs.DeleteKey(service.key);
                service.IsOnline=true;
                RefreshRankRows();
                Drain();
                if(ranks.Count!=1)throw new Exception("Cloud snapshot");
                rankTab=LeaderboardTab.Master;
                historicalMonth=null;
                RefreshRankRows();
                if(!rankWorldTab || !service.top || service.month!=game.PreviousMonthlySeason)throw new Exception("Master season");
                service.reply(many);
                Drain();
                if(ranks.Count!=10)throw new Exception("Master size");
                rankTab=LeaderboardTab.Monthly;
                if(rankWorldTab)throw new Exception("Monthly scope lost");
                // Verify LeaderboardListLimit (1000), 900s/5s snapshot throttle (RID 13998), and per-scope scroll offsets (RID 14058).
                var overLimit = new List<(string, int, bool)>(1200);
                for (int i = 0; i < 1200; i++) overLimit.Add(("U" + i, 2000 - i, i == 500));
                BindRankRoster(overLimit, false);
                if (ranks.Count != FlowGame.LeaderboardListLimit) throw new Exception("listLimit 1000 cap");
                long tBase = 1_800_000_000_000L;
                ResetRankSnapshotClock();
                if (!ShouldFetchRankSnapshot("k1", 0, tBase, out _)) throw new Exception("Fresh fetch allowed");
                if (ShouldFetchRankSnapshot("k1", tBase - 899_000L, tBase, out _)) throw new Exception("900s cache TTL skip");
                if (!ShouldFetchRankSnapshot("k1", tBase - 901_000L, tBase, out _)) throw new Exception("900s cache expired fetch");
                rankLastFetchMs["k1"] = tBase;
                if (ShouldFetchRankSnapshot("k1", 0, tBase + 4_999L, out bool th) || !th) throw new Exception("5s min throttle");
                if (!ShouldFetchRankSnapshot("k1", 0, tBase + 5_000L, out _)) throw new Exception("5s throttle cleared");
                rankScrollOffsets.Clear();
                rankTab = LeaderboardTab.Monthly; rankWorldTab = true; historicalMonth = null;
                BindRankRoster(overLimit, false);
                rankList.anchoredPosition = new Vector2(0, 120f);
                SaveCurrentRankScrollOffset();
                rankWorldTab = false;
                BindRankRoster(overLimit, false);
                if (Mathf.Abs(rankList.anchoredPosition.y) > .5f) throw new Exception("Country default offset 0");
                rankWorldTab = true;
                BindRankRoster(overLimit, false);
                if (Mathf.Abs(rankList.anchoredPosition.y - 120f) > .5f && MaxRankOffset >= 120f) throw new Exception("Per-scope scroll restore");
                Debug.Log("LEADERBOARD_LIST_AND_THROTTLE_OK");
                Debug.Log("MONTHLY_SNAPSHOTS_OK");
            }
            finally
            {
                if(service.key!=null)PlayerPrefs.DeleteKey(service.key);
                FlowGame.LeaderboardBackend=old;
                rankTab=LeaderboardTab.Monthly;rankWorldTab=true;historicalMonth=null;
                RefreshRankRows();
            }
            Debug.Log("LEADERBOARD_ROWS_OK");
        }
        internal void CheckGunTutorialPopup()
        {
            if(!TutorialOpen || !tutorialPanel.gameObject.activeSelf || tutorialFocus.gameObject.activeSelf)
                throw new Exception("Gun tutorial popup missing");
            if(tutorialName.text!="Gun Blaster" || tutorialBody.text!="Blast a portion of the pixels")
                throw new Exception("Gun tutorial copy: "+tutorialName.text+" / "+tutorialBody.text);
            ClickBoosterForCheck(FlowGame.BoosterKind.Blaster);
            if(game.CannonBusy || !TutorialOpen)throw new Exception("Gun fired before closing unlock popup");
            ContinueLesson();
            if(!TutorialOpen || tutorialPanel.gameObject.activeSelf || !tutorialFocus.gameObject.activeSelf)
                throw new Exception("Gun tutorial focus missing");
            if(!tutorialPrompt.text.Contains("Gun Blaster"))throw new Exception("Gun tutorial prompt: "+tutorialPrompt.text);
            ClickBoosterForCheck(FlowGame.BoosterKind.Slot);
            if(!TutorialOpen || game.SlimeSlotUsed)throw new Exception("Wrong booster accepted during Gun tutorial");
            CaptureEvents("CannonTutFocus");
        }
        internal void ClickBoosterForCheck(FlowGame.BoosterKind kind)=>
            boosterStates.Find(b=>b.Kind==kind).Tile.GetComponent<FlowPressButton>().onClick.Invoke();
        internal void CheckGunTutorialReward()
        {
            if(TutorialOpen)throw new Exception("Gun tutorial remained open");
            if(!tutorialToast.gameObject.activeSelf || tutorialReward.text!="Gun Blaster  +2")
                throw new Exception("Gun tutorial toast: "+tutorialReward.text);
        }
        internal bool IsTutorialOpenForCheck=>TutorialOpen;
        float ConfirmSpinReward(float now)
        {
            if(rewardOverlay==null || rewardTap.interactable)throw new Exception("Reveal gate");
            long revision=progress.spinRevision;
            int tokens=progress.tokens;
            rewardTap.onClick.Invoke();
            if(!float.IsPositiveInfinity(resolveStart))throw new Exception("Early continue");
            if(spinPrize.type==52)
            {
                TickSpinBoard(rewardStart+.35f);
                if(Mathf.Abs(cardFace.localScale.x)>.15f)throw new Exception("Flip midpoint");
                TickSpinBoard(rewardStart+.6f);
                if(cardFace.localScale.x<1)throw new Exception("Reveal follower");
                if(!duplicateCard)CaptureEvents("CardFX");
            }
            TickSpinBoard(now+2);
            if(!rewardTap.interactable)throw new Exception("Continue unavailable");
            CaptureEvents(spinPrize.type==52 ? (duplicateCard?"Duplicate":"SpinCard") : "SpinPrize");
            rewardTap.onClick.Invoke();
            rewardTap.onClick.Invoke();
            if(spinPrize.type==52)
            {
                TickSpinBoard(resolveStart+.37f);
                if(cardFace.localScale.x>=.9f || duplicateCard && !flyingToken.gameObject.activeSelf)
                    throw new Exception("Resolve animation");
                if(spinBurst.gameObject.activeSelf)throw new Exception("Premature Spine disappearance");
                if(duplicateCard)CaptureEvents("CardResolve");
                else
                {
                    TickSpinBoard(resolveStart+.74f);
                    if(!spinBurst.gameObject.activeSelf)throw new Exception("Missing card particles");
                    if(cardsHomeBtn.gameObject.activeInHierarchy && (!spinFlyCard || !spinFlyCard.gameObject.activeSelf))
                        throw new Exception("Missing card flight");
                    CaptureEvents("SpinFly");
                    TickSpinBoard(resolveStart+1.15f);
                    if(spinFlyCard && Vector2.Distance((Vector2)spinFlyCard.localPosition,flyFrom)<1)
                        throw new Exception("Card not moving");
                    CaptureEvents("SpinFlyHome");
                    TickSpinBoard(resolveStart+1.23f);
                    if(spinFlyCard && (!spinArrived || spinFlyCard.gameObject.activeSelf))
                        throw new Exception("Card did not reach Home");
                }
            }
            if(duplicateCard)
            {
                TickSpinBoard(resolveStart+.8f+flightDuration*.5f);
                if(!flyingToken.gameObject.activeSelf || Vector2.Distance(flightStart,flyingToken.anchoredPosition)<1)
                    throw new Exception("Ticket flight");
                if(rewardTap.transform.GetChild(0).gameObject.activeSelf || spinLabel.transform.parent.gameObject.activeSelf)
                    throw new Exception("Stale receipt or prompt during ticket flight");
                if(spinBalance.text!=(tokens-spinReceiptRecord.duplicateTickets).ToString())
                    throw new Exception("Premature ticket credit");
                CaptureEvents("TicketFlight");
                TickSpinBoard(resolveStart+.8f+flightDuration+.0875f);
                if(spinBalance.text!=tokens.ToString() || flyingToken.gameObject.activeSelf || tokenTarget.localScale.x<1.24f)
                    throw new Exception("Ticket collection");
            }
            TickSpinBoard(resolveStart+2);
            if(rewardOverlay!=null || progress.spinRevision!=revision || progress.tokens!=tokens)
                throw new Exception("Reward delivery repeated");
            return resolveStart+2;
        }
        internal void CheckLowTickets()
        {
            ShowEvents(EventPage.Spin);
            int balance=progress.tokens;
            long revision=progress.spinRevision;
            var button=spinSheet.Find("Spin").GetComponentInChildren<UnityEngine.UI.Button>();
            button.onClick.Invoke();
            if(!button.interactable || !spinNotice || spinNotice.GetComponentInChildren<UnityEngine.UI.Text>().text!="Not enough tickets to spin" ||
                balance!=progress.tokens || revision!=progress.spinRevision)throw new Exception("Insufficient tickets UI");
            CaptureEvents("LowTickets");
            CloseFeatures();
        }

        internal int ClickSpinForCheck(out string request)
        {
            ShowEvents(EventPage.Spin);
            var spin=spinSheet.Find("Spin").GetComponentInChildren<UnityEngine.UI.Button>();
            if(!spin.interactable || eventsPanel.gameObject.activeSelf)throw new Exception("Popup state");
            long before=progress.spinRevision;
            spin.onClick.Invoke();
            spin.onClick.Invoke();
            if(progress.spinRevision!=before+1 || spinResult<0)throw new Exception("Duplicate button debit");
            request=progress.spinHistory[progress.spinHistory.Count-1].requestId;
            int slot=spinResult;
            while(float.IsPositiveInfinity(landAt))TickSpinBoard(nextStep);
            TickSpinBoard(landAt+1);
            ConfirmSpinReward(landAt+1);
            spinSheet.Find("Close").GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
            if(currentEvent!=EventPage.Home || !eventsPanel.gameObject.activeSelf)
                throw new Exception("Return from spin popup");
            CloseFeatures();
            return slot;
        }
        internal void ResumeSpinForCheck()
        {
            ShowEvents(EventPage.Spin);
            if(!rewardOverlay || !duplicateCard)throw new Exception("Missing recovered popup");
            TickSpinBoard(rewardStart+2);
            CaptureEvents("SpinRecovery");
            CloseFeatures();
            ShowEvents(EventPage.Spin);
            ConfirmSpinReward(rewardStart);
            if(game.HasSpinPopup)throw new Exception("Popup not acknowledged");
        }
        internal void ShowSpinForCheck()=>ShowEvents(EventPage.Spin);
        internal void CheckSpinPath(LiveSchedule.Pool pool,SpinRecord record)
        {
            float now=0;
            BeginSpinPath(pool.entries,record,now);
            if(spinBalance.text!=(progress.tokens-record.duplicateTickets).ToString())throw new Exception("Tickets after debit");
            int count=record.orderedRemainingEntryIdsBeforeSpin.Length;
            if(count==1)
            {
                if(spinTotal!=0 || landAt!=0)throw new Exception("Final slot must land immediately");
            }
            else
            {
                if(spinTotal!=4*count+Array.IndexOf(spinPath,record.slot)+1)
                    throw new Exception("Wrong traversal length");
                while(float.IsPositiveInfinity(landAt))
                {
                    now=nextStep;
                    TickSpinBoard(now);
                }
                if(spinPath[(spinTotal-1)%count]!=record.slot)throw new Exception("Wrong landing");
                selection.Sample(.2f);
                CaptureEvents("Land");
                if(selection.canvasRenderer.GetMesh().vertexCount!=64)throw new Exception("Selection FX");
            }
            if(spinLabel.text!=record.receipt)throw new Exception("Reward label");
            TickSpinBoard(now+.81f);
            now=ConfirmSpinReward(now+.81f)-.81f;
            if(spinResult!=-1)throw new Exception("Selection hold");
            if(count==1)
            {
                float start=refreshAt;
                int ticketsBefore=progress.tokens;
                long revisionBefore=progress.spinRevision;
                spinSheet.Find("Spin").GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                if(progress.tokens!=ticketsBefore || progress.spinRevision!=revisionBefore)
                    throw new Exception("Spin accepted during transition");
                if(queuedRefresh!=record.requestId)throw new Exception("Missing refresh");
                if(record.rewardPoolChanged)
                {
                    TickSpinBoard(start+.26f);
                    if(!spinCheck || spinCheck.localScale.x<1.17f || !topicPop || displayedPool==progress.spinPool)
                        throw new Exception("Topic completion");
                    CaptureEvents("SpinTopic"+displayedPool);
                    TickSpinBoard(start+1.12f);
                    if(spinDescription.localScale.x>.01f || spinTopic.localScale.x<.9f)
                        throw new Exception("Outgoing header");
                }
                else if(spinCheck || transitionOut!=0)throw new Exception("Repeated topic");
                float enter=start+transitionOut;
                TickSpinBoard(enter+.21f);
                if(spinFrames[0].transform.parent.localScale.x<=spinFrames[1].transform.parent.localScale.x ||
                    displayedPool!=progress.spinPool)throw new Exception("Corners should refresh first");
                CaptureEvents("SpinEnter"+pool.id);
                TickSpinBoard(enter+.28f);
                if(Mathf.Abs(themeFlash.color.a-(record.rewardPoolChanged && spinLoop!=null ? .55f : 0))>.001f)
                    throw new Exception("Bonus flash");
                TickSpinBoard(enter+1.1f);
                if(queuedRefresh!=null || !float.IsNegativeInfinity(refreshAt) || spinFrames[1].transform.parent.localScale.x!=1)
                    throw new Exception("Refresh not settled");
                Debug.Log("SPIN_TRANSITION_OK "+pool.id+" -> "+record.activeRewardPoolIdAfter);
            }
            CloseFeatures();
        }
        internal void CheckAlbumPopup(int key,bool claim)
        {
            ShowEvents(EventPage.Cards);
            var panel=albumRewardPanel;
            ShowEvents(EventPage.Cards);
            if(!panel || panel!=albumRewardPanel || !AlbumRewardVisible() || albumRewardKey!=key)
                throw new Exception("Album popup ordering or duplicate "+key);
            if(panel.GetComponentInChildren<UnityEngine.UI.Button>().interactable)throw new Exception("Early button");
            sampleEntrance(2);
            CaptureEvents(key==FlowGame.FinalAlbumReward?"AlbumFinal":"AlbumTopic");
            var button=panel.GetComponentInChildren<UnityEngine.UI.Button>();
            button.onClick.Invoke();
            button.onClick.Invoke();
            if(key==FlowGame.FinalAlbumReward)
            {
                if(sampleClaim==null || progress.albumPrize)throw new Exception("Early claim");
                sampleClaim(.43f);
                CaptureEvents("ClaimItems");
                if(progress.albumPrize)throw new Exception("Early grant");
                if(claim)sampleClaim(2);
            }
            CloseFeatures();
        }
        internal void CheckAlbumGuideFlow()
        {
            CloseFeatures();
            UpdateEventBadge();
            FocusAlbumButton();
            if(!albumFocus || !albumFocus.gameObject.activeInHierarchy)throw new Exception("Album focus missing");
            CaptureEvents("AlbumFocus");
            cardsHomeBtn.onClick.Invoke();
            CloseFeatures();
            TickAlbumTutorial();
            if(progress.albumTutorial)throw new Exception("Premature album acknowledgement");
            cardsHomeBtn.onClick.Invoke();
            TickPopupMotion(.4f);
            TickAlbumTutorial();
            if(!progress.albumTutorial || !eventSheet.Find("CardCollectionTutorialPopup"))
                throw new Exception("Missing album tutorial");
            CaptureEvents("AlbumGuide");
            ShowEvents(EventPage.Cards);
            if(waitingAlbumShow)throw new Exception("Repeated tutorial");
            ShowAlbumIntroduction();
            CaptureEvents("AlbumIntroduction");
            ShowAlbumGuide();
            CloseFeatures();
            Debug.Log("ALBUM_TUTORIAL_FLOW_OK");
        }
        internal System.Collections.IEnumerator CheckCardFx()
        {
            ShowEvents(EventPage.Cards);PreviewCardShop(true);CaptureEvents("CardShop");ShowEvents(EventPage.Cards);
            var draw=new PendingAlbumPack{cards=new[]{0,1,2,3,4},bonuses=new[]{0,2,0,0,3}};
            var fx=PackReveal(0,5,draw);
            if(!fx.MoveNext())throw new Exception("Pack closed early");
            CaptureEvents("MixedCards");
            var button=eventSheet.Find("CardCollectionRewardPackPopup/Collect cards").GetComponent<UnityEngine.UI.Button>();
            button.onClick.Invoke();button.onClick.Invoke();
            if(!fx.MoveNext())throw new Exception("Missing card resolve");
            float until=Time.realtimeSinceStartup+1.2f;
            while(Time.realtimeSinceStartup<until)
            {
                yield return null;
                if(!fx.MoveNext())throw new Exception("Early resolve");
            }
            CaptureEvents("TokenFlight");
            foreach(string asset in new[]{"AlbumComplete_GrandCollection","AlbumComplete_SetCollection","Albumitem_Collect"})
                if(!Resources.Load<AudioClip>("Flow/Events/"+asset))throw new Exception("Missing "+asset);
            if(!EventSprite("Albumsparkle2") || !EventSprite("Albumsparkle_round"))throw new Exception("Missing sparkle");
            if(!EventSprite("AlbumFly4") || !EventSprite("AlbumFly5") ||
                Mathf.Abs(AlbumTravelX.Evaluate(1)-1)>.0001f || AlbumTravelY.Evaluate(.5f)>=0)
                throw new Exception("CardFlyItem path");
            Debug.Log("ALBUM_FX_ASSETS_OK");
            ShowEvents(EventPage.Cards);
            if(fx.MoveNext())throw new Exception("Interrupted resolve");
            fx=PackReveal(0,2,new PendingAlbumPack{cards=new[]{0},bonuses=new[]{0}},true);
            if(!fx.MoveNext())throw new Exception("Missing single");
            CaptureEvents("NewCard");
            ShowEvents(EventPage.Cards);
            ClearAlbumSurface();ShowAlbumReward(FlowGame.FinalAlbumReward);
            yield return new WaitForSecondsRealtime(.75f);
            CaptureEvents("AlbumFinish");
            Debug.Log("ALBUM_CARD_FX_OK");
            CloseFeatures();
        }

        internal void AlbumTurnTest(int stage)
        {
            if(stage==0)
            {
                ShowEvents(EventPage.Cards);
                CaptureEvents("AlbumOverview");
                OpenAlbumTopic(5);
                ChangeSet(1);ChangeSet(1);ChangeSet(-1);
            }
            if(stage==1)
            {
                if(turningAlbum || albumPage!=0 || albumTiles[8].name!="Card 9")throw new Exception("Album page queue");
                CaptureEvents("TopicGrid");
                ReviewAlbumCard(0,albumTiles[0]);
            }
            if(stage==2)
            {
                if(albumTiles[0].gameObject.activeSelf || !albumOverlay.GetComponentInChildren<UnityEngine.UI.Button>().interactable)
                    throw new Exception("Review transition not complete");
                CaptureEvents("CardDetail");
                CloseAlbumOverlay(albumOverlay);
                if(!albumTiles[0].gameObject.activeSelf)throw new Exception("Card not restored");
                ReviewAlbumCard(1,albumTiles[1]);
            }
            if(stage==3)
            {
                CaptureEvents("CardMissing");
                CloseAlbumOverlay(albumOverlay);
                ChangeSet(-1);
                ShowEvents(EventPage.Cards);
                if(turningAlbum || pageTurns.Count!=0 || albumTopic || albumOverlay)throw new Exception("Album interruption");
                CloseFeatures();
                Debug.Log("ALBUM_TURN_QUEUE_OK");
            }
        }
        internal void CheckAlbumSprites()
        {
            if(!HolidayAvatar || !HolidayFrame(11) || !HolidayFrame(12))throw new Exception("Album sprites");
        }

        internal void CheckVictoryCard()
        {
            RefreshVictory();
            if(!wonCard.gameObject.activeInHierarchy || !wonCard.sprite || game.VictoryCard<0)
                throw new Exception("Missing level card");
            CaptureEvents("VictoryCard");
        }
        internal void CheckReveal()
        {
            ShowEvents(EventPage.Cards);
            var fx=PackReveal(0);
            if (!fx.MoveNext()) throw new Exception("No pack frames");
            TickPopupMotion(1);
            CaptureEvents("Reveal");
            ShowEvents(EventPage.Cards);
            fx=PackReveal(0,4f);
            if(!fx.MoveNext())throw new Exception("Missing revealed cards");
            CaptureEvents("PackResults");
            CloseFeatures();
        }
        internal void TestRushJoin()
        {
            foreach(var button in rushModal.GetComponentsInChildren<UnityEngine.UI.Button>())
                if(button.name=="Join race"){button.onClick.Invoke();return;}
            throw new Exception("Join race not found");
        }
        internal void CaptureFinding()=>CaptureEvents("RushFindingReady");
        internal bool RushPanelVisible(string id)=>rushModal && rushModal.gameObject.activeInHierarchy && rushModal.name==id;
        internal void CloseRushTest()=>CloseFeatures();
        internal void ClimbTestFrame(string label)
        {
            if(label=="Start"){ShowEvents(EventPage.Climb);return;}
            if(label=="Preview"){previewTreeChest(9);return;}
            if(label=="Guide"){showTreeHelp();return;}
            CaptureEvents("Climb"+label);
            if(label=="Reward")CloseFeatures();
        }
        internal void CheckCardExit()
        {
            int decisions=0;
            void Exit()=>decisions++;
            ConfirmEventExit(Exit,Exit);
            if(!CardExitOpen || !IsPaused)throw new Exception("Missing first card guard");
            CaptureEvents("CardExit");
            ConfirmEventExit(()=>decisions+=100,Exit);
            ResolveCardExit(false);
            ResolveCardExit(true);
            if(decisions!=0 || !game.WarnCardExit)throw new Exception("Cancelled card exit");
            ConfirmEventExit(Exit,Exit);
            ResolveCardExit(true);
            if(!rushExitPanel || !rushExitPanel.gameObject.activeSelf || decisions!=0)
                throw new Exception("Expected Rush after card");
            ResolveRushExit(false);
            if(!game.WarnCardExit || decisions!=0)throw new Exception("Lost card after cancelling Rush");
            ConfirmEventExit(Exit,Exit);
            ResolveCardExit(true);
            ResolveRushExit(true);
            ResolveRushExit(true);
            if(decisions!=1)throw new Exception("Duplicate exit");
        }
        internal void CheckRushExit()
        {
            int decisions=0;
            ConfirmRushExit(()=>decisions++,()=>throw new Exception("Rush guard bypass"));
            if(!rushExitPanel.gameObject.activeSelf)throw new Exception("Rush warning hidden");
            CaptureEvents("RushExit");
            ResolveRushExit(false);
            if(decisions!=0 || !game.WarnRushExit)throw new Exception("Cancel changed race");
            ConfirmRushExit(()=>decisions++,()=>throw new Exception("Rush guard bypass"));
            ResolveRushExit(true);
            ResolveRushExit(true);
            if(decisions!=1)throw new Exception("Double rush decision");
            for(int i=0;i<27;i++)
                if(!EventSprite(RushPortrait(i)))throw new Exception("Avatar "+i);
        }
        internal void CheckScreens()
        {
            CaptureEvents("HomeScreen");
            foreach(EventPage page in Enum.GetValues(typeof(EventPage)))
            {
                ShowEvents(page);
                CaptureEvents(page.ToString());
                if(page==EventPage.Climb)
                {
                    var old=JsonUtility.ToJson(progress);
                    progress.treeTutorial=true;
                    foreach(int points in new[]{0,43,75})
                    {
                        progress.treeSeen=progress.altitude=points;
                        progress.treePending=0;
                        progress.claimed=points==0?0:points==43?255:1023;
                        ShowEvents(page);
                        CaptureEvents("Climb"+points);
                    }
                    JsonUtility.FromJsonOverwrite(old,progress);
                }
                if(page==EventPage.Rush)
                {
                    var saved=JsonUtility.ToJson(progress);
                    if(Mathf.Abs(RushDelay(12)-1.8f)>.0001f || RushFlight!=.5f)throw new Exception("Rush timing");
                    OpenTutorial(true);CaptureEvents("RushHelp");
                    FoodRushJoinPopup();CaptureEvents("RushJoin");
                    game.StartCoroutine(FindingPlayerSequence());CaptureEvents("RushFinding");
                    ShowPlayerQtyDescription();rushModal.GetComponent<CanvasGroup>().alpha=1;CaptureEvents("RushPlayers");
                    ShowPrizeDescription();rushModal.GetComponent<CanvasGroup>().alpha=1;CaptureEvents("RushPrize");
                    game.FinishRaceTutorial();
                    for(int i=0;i<=6;i++)
                    {
                        progress.rush=i;progress.raceFrom=Math.Max(0,i-1);
                        progress.raceBeforeMask=(1<<RacerCount[progress.raceFrom])-1;
                        for(int j=0;j<16;j++)progress.playerGraphicDatas[j].isFailed=j>=RacerCount[i];
                        progress.racePaid=i==6;progress.rushState=i<6?FoodRushState.Joined:FoodRushState.Win;
                        progress.raceNotice=i>0;
                        ShowEvents(page);
                        foreach(var clip in eventSheet.GetComponentsInChildren<FlowSpinMesh>())
                        {
                            if(!clip.mainTexture)throw new Exception("Missing race atlas");
                            clip.Sample(.4f);
                        }
                        var board=eventSheet.GetComponentInChildren<FlowSpinMesh>().transform.parent;
                        int count=0;
                        foreach(Transform child in board)
                            if(child.name.StartsWith("Racebg_avatar"))count++;
                        if(count!=new[]{16,13,11,9,7,5,3}[progress.raceFrom])throw new Exception("Race portraits "+i);
                        if(i==0)CaptureEvents("Race0");
                        if(i==2)
                        {
                            int k=count;
                            foreach(RectTransform child in board)
                            {
                                if(!child.name.StartsWith("Racebg_avatar"))continue;
                                int j=--k;
                                var point=(child.anchorMin+child.anchorMax)*.5f;
                                bool fall=j>=11;
                                SampleJump(child,point,fall?new Vector2(point.x-.22f,-.18f):RacerPoint(i,j,11),child.anchorMax.x-child.anchorMin.x,fall,.55f);
                            }
                            CaptureEvents("RaceJump");
                        }
                        if(i==6){ShowEvents(page);CaptureEvents("Race6");}
                    }
                    progress.rushState=FoodRushState.Failed;progress.racePaid=false;progress.rush=0;
                    progress.raceNotice=true;progress.retryAt=FlowGame.EventNow+900;
                    ShowEvents(page);
                    foreach(var clip in eventSheet.GetComponentsInChildren<FlowSpinMesh>())clip.Sample(1.5f);
                    foreach(RectTransform child in eventSheet.GetComponentInChildren<FlowSpinMesh>().transform.parent)
                    {
                        if(!child.name.StartsWith("Racebg_avatar"))continue;
                        var point=(child.anchorMin+child.anchorMax)*.5f;
                        SampleJump(child,point,new Vector2(point.x+.22f,-.18f),child.anchorMax.x-child.anchorMin.x,true,.7f);
                    }
                    CaptureEvents("RaceLost");
                    var timerBefore=Remaining(progress.retryAt);
                    FoodRushFailedPopup();
                    if(!rushCooldown || (rushCooldown.text!=timerBefore && rushCooldown.text!=Remaining(progress.retryAt)))
                        throw new Exception("Rush retry timer");
                    CaptureEvents("RushRetry");
                    Debug.Log("RUSH_POPUPS_OK");
                    JsonUtility.FromJsonOverwrite(saved,progress);
                    game.MarkRaceShown();
                    Debug.Log("RACE_UI_OK");
                }
                if(page==EventPage.Spin)
                {
                    var hub=spinRotor.GetComponentInChildren<FlowSpinMesh>();
                    for(int i=0;i<spinFrames.Length;i++)
                    {
                        var slot=(RectTransform)spinFrames[i].transform.parent;
                        Vector2 center=(slot.anchorMin+slot.anchorMax)*.5f;
                        if(Mathf.Abs(center.x*915-SpinCenters[i].x)>.01f ||
                           Mathf.Abs((1-center.y)*921-SpinCenters[i].y)>.01f ||
                           spinFrames[i].sprite==null || spinFlashes[i].sprite==null)
                            throw new Exception("Slot layout or sprite "+i);
                    }
                    if(hub==null || hub.mainTexture==null || hub.canvasRenderer.GetMesh().vertexCount<100)
                        throw new Exception("Wheel mesh missing");
                }
            }
            ShowEvents(EventPage.Cards);
            if(!game.HasCardPresentation && game.NextAlbumReward()<0 && game.CanCollect)
            {
                CaptureEvents("AlbumOverview");
                int balance=game.Gold,claimed=progress.sets;
                PreviewAlbumReward(6);
                albumOverlay.GetComponent<CanvasGroup>().alpha=1;
                CaptureEvents("AlbumPreview");
                CloseAlbumOverlay(albumOverlay);
                for(int i=0;i<6;i++)
                {
                    OpenAlbumTopic(i);
                    if(albumTiles.Length!=9 || albumTiles[8].name!="Card "+(9*i+9))throw new Exception("Topic grid");
                    PreviewAlbumReward(i);
                    if(i==0)CaptureEvents("TopicPreview");
                    CloseAlbumOverlay(albumOverlay);
                    if(i==0)CaptureEvents("TopicGrid");
                    for(int j=0;j<9;j++)
                    {
                        ReviewAlbumCard(9*i+j,albumTiles[j]);
                        if(!albumOverlay || !albumOverlay.Find("Card face"))throw new Exception("Missing detail");
                        CloseAlbumOverlay(albumOverlay);
                    }
                }
                if(game.Gold!=balance || progress.sets!=claimed)throw new Exception("Preview granted prizes");
                Debug.Log("ALBUM_GRID_PREVIEW_OK");
            }
            // Capture Home with all 0.68 Event buttons unlocked (Lv 80), QA panel, Daily, Leaderboard, Food Streak.
            // Uses the real non-destructive QA Sandbox and verifies full restoration afterward!
            game.PersistQaFixture();
            int realGoldBeforeQa = game.Gold;
            int realLvBeforeQa = game.HighestLevelForHomeFlow;
            game.QaUnlockAllEvents();
            ShowHome();
            CloseFeatures();
            TickScreenTransition(1f);
            RefreshHomeRewards();
            CloseFeatures();
            TickScreenTransition(1f);
            CaptureEvents("HomeAllButtons");
            OpenEventQaPanel();
            CaptureEvents("QaPanel");
            openDaily?.Invoke();
            CaptureEvents("DailyBaskets");
            OpenRank();
            CaptureEvents("Leaderboard");
            CaptureEvents("MonthlyScroll");
            AnimateToOffset(0);
            SampleQuickScroll(.45f);
            if(rankList.anchoredPosition.y!=0)throw new Exception("Scroll to top");
            Debug.Log("MONTHLY_QUICK_SCROLL_OK");
            var previousGold=game.Gold;
            PreviewPodium(1);
            CaptureEvents("MonthlyPodium");
            rankProfile.gameObject.SetActive(false);
            if(game.Gold!=previousGold)throw new Exception("Preview granted gold");
            OpenFoodStreak();
            CaptureEvents("FoodStreak");
            CloseFeatures();
            game.QaTriggerLeaderboardReward();
            if(!game.ClaimSeason() || game.PendingRankPresentation==null)throw new Exception("QA rank grant");
            var shownReceipt=game.PendingRankPresentation.rewardRequestId;
            var grantedGold=game.Gold;
            ShowEvents(EventPage.History);
            TickScreenTransition(1f);
            TickLiveEvents();
            if(game.PendingRankPresentation!=null || game.MarkRankPresented(shownReceipt) ||
               game.Gold!=grantedGold || !game.IsRankReceiptOwner(shownReceipt))
                throw new Exception("Monthly popup acknowledgement");
            Debug.Log("MONTHLY_MARK_ON_SHOW_OK");
            sampleSeasonReceipt(.94f);
            int seen=0;
            foreach(Transform item in eventSheet)
                if(item.gameObject.activeSelf && item.name=="Season prize")
                {
                    if(item.GetChild(0).localScale.x<=0 || item.GetChild(1).localScale.x!=0)
                        throw new Exception("Icon/value separation");
                    seen++;
                }
            if(seen!=5)throw new Exception("Expected five simultaneous icons");
            Debug.Log("MONTHLY_PRIZE_TIMING_OK");
            CaptureEvents("MonthlyOpening");
            CaptureEvents("MonthlyReward");
            for(int place=2;place<=4;place++)
            {
                foreach(Transform child in eventSheet)child.gameObject.SetActive(false);
                BuildSeasonReceipt("QA-Top10",place);
                sampleSeasonReceipt(1.2f);
                sampleSeasonReceipt(RankOpenSeconds+.25f);
                CaptureEvents("MonthlyPlace"+place);
            }
            if(game.Gold!=grantedGold)throw new Exception("Presentation granted gold");
            Debug.Log("MONTHLY_REWARD_TIMELINE_OK");
            CloseFeatures();
            game.EndQaSandbox();
            if (game.QaSandboxActive || game.Gold != realGoldBeforeQa || game.HighestLevelForHomeFlow != realLvBeforeQa)
                throw new Exception($"QA restore gold {game.Gold}/{realGoldBeforeQa} level {game.HighestLevelForHomeFlow}/{realLvBeforeQa}");
            Debug.Log("QA_SANDBOX_ISOLATION_OK");
        }

        internal void VerifyHomeEntryFollowUp(Action afterFirstRun)
        {
            ShowHome();
            CloseFeatures();
            TickScreenTransition(1f);
            ResetHomeFlowEntry();
            RefreshHomeRewards();
            afterFirstRun?.Invoke();
            CloseFeatures();
            AdvanceHomeFlowAfterDismiss();
            CloseFeatures();
        }
    }
    public sealed partial class FlowGame
    {
        internal void RestoreLevelForCheck(int high, int current)
        {
            highestLevel = high;
            levelNumber = current;
            PlayerPrefs.SetInt(ProgressKey, high);
            PlayerPrefs.SetInt("FLow.Level", current);
        }

        public static void CheckEvents()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException();
            EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
            SessionState.SetBool("Flow.Checks",true);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PrepareEventChecks()
        {
            if (!SessionState.GetBool("Flow.Checks",false))return;
            PlayerPrefs.SetInt("FLow.Level",51);
            PlayerPrefs.SetInt(DailyClaimDateKey,LocalCalendarDate);
            EditorApplication.update+=RunChecks;
        }
        static void RunChecks()
        {
            if (!Application.isPlaying || Time.frameCount<5)return;
            EditorApplication.update-=RunChecks;
            try
            {
                var game=UnityEngine.Object.FindFirstObjectByType<FlowGame>();
                game.VerifyProgress();
                game.StartCoroutine(game.PlayEventCheck());
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);}
        }
        System.Collections.IEnumerator PlayEventCheck()
        {
            float deadline=Time.realtimeSinceStartup+45;
            // Do not include the synchronous screen captures in the first playback frame.
            yield return null;
            yield return null;
            string previous=JsonUtility.ToJson(Live);
            Live.treeSeen=4;Live.altitude=5;Live.treePending=2;Live.claimed=3;
            ui.ClimbTestFrame("Start");
            yield return new WaitForSecondsRealtime(.45f);
            if(Live.treePending!=2 || Live.treeSeen!=4)
            {
                Debug.LogError("Tree chest opened before arrival");
                EditorApplication.Exit(2);yield break;
            }
            ui.ClimbTestFrame("Active");
            yield return new WaitForSecondsRealtime(2);
            ui.ClimbTestFrame("Reward");
            if(Live.treePending!=0 || Live.treeSeen!=5)
            {
                Debug.LogError("Tree presentation not settled");
                EditorApplication.Exit(2);yield break;
            }
            Debug.Log("TREE_ANIMATION_OK");
            Live.treeTutorial=true;
            ui.ClimbTestFrame("Start");
            yield return new WaitForSecondsRealtime(2.2f);
            ui.ClimbTestFrame("Preview");
            yield return new WaitForSecondsRealtime(.35f);
            ui.ClimbTestFrame("ChestPreview");
            ui.ClimbTestFrame("Guide");
            yield return new WaitForSecondsRealtime(.4f);
            ui.ClimbTestFrame("GuideReady");
            ui.ClimbTestFrame("Reward");
            Live.treePending=3;Live.treeSeen=0;SaveEvents();
            ui.ClimbTestFrame("Start");
            float limit=Time.realtimeSinceStartup+6;
            while(Live.treePending==3 && Time.realtimeSinceStartup<limit)yield return null;
            if(Live.treePending!=2 || ReadProgress().treePending!=2)
            {
                Debug.LogError("Tree queue did not persist first arrival");
                EditorApplication.Exit(2);yield break;
            }
            ui.ClimbTestFrame("Reward");
            yield return null;
            Live=ReadProgress();
            ui.ClimbTestFrame("Start");
            limit=Time.realtimeSinceStartup+6;
            while(Live.treePending!=0 && Time.realtimeSinceStartup<limit)yield return null;
            ui.ClimbTestFrame("Reward");
            if(ReadProgress().treePending!=0)
            {
                Debug.LogError("Tree queue did not resume second chest");
                EditorApplication.Exit(2);yield break;
            }
            Debug.Log("TREE_MULTI_CHEST_RESUME_OK");
            JsonUtility.FromJsonOverwrite(previous,Live);SaveEvents();
            int oldHigh=highestLevel,oldGold=gold;
            highestLevel=Rules.rushLevel;
            var beforeBook=Live;
            Live=new LiveProgress{albumTutorial=true,dropSeasonId=Schedule.cardCollectionLiveOps.season,owned=0x1100080120055L,unseenCards=1};
            ui.AlbumTurnTest(0);
            yield return new WaitForSecondsRealtime(1.6f);
            ui.AlbumTurnTest(1);
            yield return new WaitForSecondsRealtime(.4f);
            ui.AlbumTurnTest(2);
            yield return new WaitForSecondsRealtime(.4f);
            ui.AlbumTurnTest(3);
            yield return ui.CheckCardFx();
            Live=beforeBook;SaveEvents();
            PrepareRace(EventNow+86400);Live.raceTutorial=true;
            ui.OpenRushResult();
            ui.TestRushJoin();
            yield return new WaitForSecondsRealtime(4.4f);
            if(!Live.joined || !ui.RushPanelVisible("FindingPlayerSequence"))
            {Debug.LogError("Rush finding players");EditorApplication.Exit(2);yield break;}
            ui.CaptureFinding();
            Live.hasLevelPassed=true;
            ui.OpenRushResult();
            int survivorMask=RushAliveMask;
            yield return new WaitForSecondsRealtime(.3f);
            ui.CloseRushTest();
            Live=ReadProgress();
            if(!Live.racePresenting){Debug.LogError("Missing jump resume");EditorApplication.Exit(2);yield break;}
            ui.OpenRushResult();
            yield return new WaitForSecondsRealtime(3.5f);
            if(Live.racePresenting || Live.rush!=1 || survivorMask!=RushAliveMask)
            {Debug.LogError("Rush jump resume");EditorApplication.Exit(2);yield break;}
            for(int n=2;n<=5;n++)
            {
                Live.hasLevelPassed=true;ProcessRaceResult(EventNow);
                FinishRacePresentation(Live,Live.rushEnd,Live.raceFrom,Live.raceBeforeMask);
            }
            Live.hasLevelPassed=true;ui.OpenRushResult();
            yield return new WaitForSecondsRealtime(3f);
            if(!ui.RushPanelVisible("RewardPopup") || Live.racePresenting || gold!=oldGold+RaceGold)
            {Debug.LogError("Rush win popup");EditorApplication.Exit(2);yield break;}
            ui.OpenRushResult();
            if(gold!=oldGold+RaceGold){Debug.LogError("Rush repeated prize");EditorApplication.Exit(2);yield break;}
            PrepareRace(EventNow+86400);RaceAction();Live.hasLevelFailed=true;ui.OpenRushResult();
            yield return new WaitForSecondsRealtime(5f);
            if(!ui.RushPanelVisible("FoodRushFailedPopup") || Live.racePresenting)
            {Debug.LogError("Rush loss popup");EditorApplication.Exit(2);yield break;}
            ui.CloseRushTest();highestLevel=oldHigh;gold=oldGold;
            JsonUtility.FromJsonOverwrite(previous,Live);SaveEvents();
            Debug.Log("RUSH_ANIMATION_RESUME_REWARD_OK");
            deadline=Time.realtimeSinceStartup+45;
            // Verify full Level 7 Gun Blaster tutorial flow (UnlockPopup -> Focus -> Free Fire +2 reward -> No repeat).
            int savedBlaster=BoosterUses(BoosterKind.Blaster);
            PlayerPrefs.DeleteKey("FLow.Tutorial.Booster.Blaster");
            PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster),0);
            Open(7);
            while((loading || ui.IsScreenTransitioning) && Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;
            try
            {
                ui.CheckGunTutorialPopup();
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);yield break;}
            int tutBefore=board.Remaining;
            var tutExpected=SelectCannonTargets(board,pickupClaims,Schedule.cannon.factorPixelBreak,n=>0);
            try
            {
                ui.ClickBoosterForCheck(BoosterKind.Blaster);
                ui.CheckGunTutorialReward();
                if(!CannonBusy)throw new Exception("Gun tutorial did not activate cannon");
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);yield break;}
            float tutLimit=Time.realtimeSinceStartup+20;
            while(CannonBusy && Time.realtimeSinceStartup<tutLimit)yield return null;
            try
            {
                if(CannonBusy || BoosterUses(BoosterKind.Blaster)!=2 || tutBefore-board.Remaining!=tutExpected.Count || tutExpected.Count<1)
                    throw new Exception("Gun tutorial results uses="+BoosterUses(BoosterKind.Blaster)+" delta="+(tutBefore-board.Remaining)+" expected="+tutExpected.Count);
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);yield break;}
            Open(7);
            while((loading || ui.IsScreenTransitioning) && Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;
            try
            {
                if(ui.IsTutorialOpenForCheck || BoosterUses(BoosterKind.Blaster)!=2)
                    throw new Exception("Gun tutorial repeated on replay");
                Debug.Log("CANNON_TUTORIAL_OK");
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);yield break;}
            PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster),savedBlaster);
            Live.streak=30;
            Live.dropLevel=0;
            Open(51);
            while(loading && Time.realtimeSinceStartup<deadline)yield return null;
            yield return new WaitForSecondsRealtime(3);
            if(!Live.dropAwaitingStart || CannonBusy || board.Remaining!=board.InitialColoredCount)
                throw new Exception("Unexpected automatic cannon");
            int beforeGun=board.Remaining,ammo=BoosterUses(BoosterKind.Blaster);
            var expectedGun=SelectCannonTargets(board,pickupClaims,Schedule.cannon.factorPixelBreak,n=>n-1);
            if(CannonCount(10,.05f)!=1 || CannonCount(50,.05f)!=2 || CannonCount(70,.05f)!=4 ||
                CannonCount(200,.05f)!=10 || CannonCount(0,.05f)!=0)throw new Exception("Cannon rounding");
            {
                string cannonArmPath = RequireAuditVector("CannonArm.txt");
                int n=0;
                foreach(string line in System.IO.File.ReadLines(cannonArmPath))
                    if(CannonCount(++n,Schedule.cannon.factorPixelBreak)!=int.Parse(line))
                        throw new Exception("ARM count "+n);
                if(n!=10000)throw new Exception("Truncated ARM cannon fixture");
                Debug.Log("ARM_CANNON_COUNT_OK "+n);
            }
            var blocks=new TopRecord[6];
            for(int i=0;i<6;i++)blocks[i]=new TopRecord{@class=i==4?"WallTopBlockDef":i==5?"KeyTopBlockDef":"NormalTopBlockDef",
                data=new TopBlockData{position=new Position3{x=i}}};
            var sample=new FlowBoard(new TopGridDefinition{width=6,height=1,blocks=blocks});
            var claims=new HashSet<PixelCell>{sample.CellAt(1,0)};
            var chosen=SelectCannonTargets(sample,claims,1f,n=>0);
            if(chosen.Count!=3 || chosen[0].X!=0 || chosen[1].X!=3 || chosen[2].X!=2)
                throw new Exception("Cannon eligibility or swap");
            QueueRecord Box(int x,int y,int units)=>new QueueRecord{@class="NormalQueueBlockDef",
                data=new QueueBlockData{colorID=2,unitCount=units,gridPosition=new Position2{x=x,y=y}}};
            var boxes=new FlowQueue(new QueueGridDefinition{columns=2,initialBlocks=new[]{Box(0,0,5),Box(1,0,3),Box(1,1,2)}});
            int calls=0;
            if(!boxes.SpendCannonUnit(2,n=>{calls++;return n-1;}) || calls!=2 || boxes.Peek(1,1).UnitsLeft!=1 ||
                boxes.SpendCannonUnit(3,n=>0))throw new Exception("Cannon extraction");
            blocks[0].@class="BigTopBlockDef";
            blocks[0].data.cells=new[]{new Position2{x=1,y=0}};
            var grouped=new FlowBoard(new TopGridDefinition{width=6,height=1,blocks=blocks});
            var repeated=SelectCannonTargets(grouped,new HashSet<PixelCell>(),1f,n=>n-1);
            if(repeated.Count!=3 || repeated[0]==repeated[1] || repeated[0].Group==null ||
                repeated[0].Group!=repeated[1].Group || repeated[2].Group!=null)
                throw new Exception("Cannon repeated target capacity");
            {
                string dispatchPath = RequireAuditVector("CannonDispatch.txt");
                int rows=0;
                foreach(var line in System.IO.File.ReadLines(dispatchPath))
                {
                    var flags=line.Split(' ');
                    var normal=Box(0,0,1);
                    var fire=Box(1,0,1);
                    fire.@class="IceMelterQueueBlockDef";
                    fire.data.colorID=99;
                    var records=new List<QueueRecord>();
                    if(flags[2]=="0")records.Add(normal);
                    if(flags[4]=="0")records.Add(fire);
                    var testQueue=new FlowQueue(new QueueGridDefinition{columns=2,initialBlocks=records.ToArray()});
                    var slots=new List<QueuePiece>();
                    if(flags[3]=="0")slots.Add(QueuePiece.FromRaw(normal));
                    if(flags[5]=="0")slots.Add(QueuePiece.FromRaw(fire));
                    var dispatchBoard=new FlowBoard(new TopGridDefinition{boxCellInfos=new[]{
                        new BoardBoxCellInfo{boxInfo=new BoardBoxInfo{color=2,ballContain=2}},
                        new BoardBoxCellInfo{boxInfo=new BoardBoxInfo{boxType=2,ballContain=2}}
                    }});
                    SpendCannonHit(testQueue,slots,2,flags[0]=="1",flags[1]=="1",n=>0,dispatchBoard);
                    bool normalCell=line.Contains("normal tray cell");
                    bool fireCell=line.Contains("fire fireTray cell");
                    if(dispatchBoard.ActiveBoxes[0].ballContain!=(normalCell?1:2) ||
                       dispatchBoard.ActiveBoxes[1].ballContain!=(fireCell?1:2))
                        throw new Exception("Cannon native cell dispatch "+line);
                    if(testQueue.Peek(0)!=null || (testQueue.Peek(1)!=null)!=(flags[4]=="0" && !line.Contains(" fire")))
                        throw new Exception("Cannon queue "+line);
                    foreach(var piece in slots)
                        if((piece.UnitsLeft==0)!=line.Contains(piece.ColorId==2?" tray":" fireTray"))
                            throw new Exception("Cannon tray "+line);
                    rows++;
                }
                if(rows!=64)throw new Exception("Incomplete native cases");
                Debug.Log("CANNON_DISPATCH_OK "+rows);
            }
            var pipeRec=new QueueRecord{@class="PipeQueueBlockDef",data=new QueueBlockData{
                gridPosition=new Position2{x=0,y=0},
                pipeBlocks=new[]{new PipeBlockData{type=0,colorID=2,unitCount=1},new PipeBlockData{type=2,colorID=99,unitCount=1}}
            }};
            var pipeQueue=new FlowQueue(new QueueGridDefinition{columns=1,initialBlocks=new[]{pipeRec}});
            SpendCannonHit(pipeQueue,new List<QueuePiece>(),2,true,true,n=>0,sample);
            if(pipeQueue.Peek(0)!=null)throw new Exception("Cannon pipe fire/normal removal");
            var linkA=Box(0,0,1);linkA.data.linkGroupId=7;
            var linkB=Box(1,0,3);linkB.data.linkGroupId=7;
            var linkQueue=new FlowQueue(new QueueGridDefinition{columns=2,initialBlocks=new[]{linkA,linkB}});
            if(!linkQueue.SpendCannonUnit(2,n=>0) || linkQueue.Peek(0)!=null || linkQueue.Peek(1).LinkGroupId!=0)
                throw new Exception("Cannon link group release");
            var leftTray=new List<QueuePiece>{QueuePiece.FromRaw(Box(0,0,2)),QueuePiece.FromRaw(Box(1,0,2))};
            SpendCannonHit(new FlowQueue(new QueueGridDefinition{columns=1,initialBlocks=Array.Empty<QueueRecord>()}),leftTray,2,false,true,n=>0,sample);
            if(leftTray[0].UnitsLeft!=1 || leftTray[1].UnitsLeft!=2)throw new Exception("Cannon tray left-to-right order");
            Debug.Log("CANNON_SPECIAL_OK");
            int levels=0,hits=0,missing=0;
            foreach(var path in System.IO.Directory.GetFiles(Application.streamingAssetsPath+"/Levels","A_level_*.json"))
            {
                var level=JsonUtility.FromJson<LevelDefinition>(System.IO.File.ReadAllText(path));
                var random=new System.Random(68);
                var testQueue=new FlowQueue(level.queueGrid);
                var targets=SelectCannonTargets(new FlowBoard(level.topGrid),new HashSet<PixelCell>(),.05f,random.Next);
                if(new HashSet<PixelCell>(targets).Count!=targets.Count)throw new Exception("Duplicate "+path);
                foreach(var target in targets)
                {
                    hits++;
                    if(!testQueue.SpendCannonUnit(target.ColorId,random.Next))missing++;
                }
                levels++;
            }
            Debug.Log($"CANNON_LEVELS {levels} hits={hits} unmatched={missing}");
            Debug.Log("CANNON_TARGETS_OK");
            var statsBefore=ReadGunStats();
            int confirmBefore=PlayerPrefs.GetInt("FLow.BoosterConfirm",0);
            PlayerPrefs.SetInt("FLow.BoosterConfirm",1);
            StarBlaster();
            if(!ui.IsPaused || BoosterUses(BoosterKind.Blaster)!=ammo)throw new Exception("Gun confirm");
            ui.CloseGunConfirm();
            PlayerPrefs.SetInt("FLow.BoosterConfirm",0);
            pendingCannonActions++;
            StarBlaster();
            pendingCannonActions--;
            if(BoosterUses(BoosterKind.Blaster)!=ammo || !Live.dropAwaitingStart)throw new Exception("Gun pending guard");
            StarBlaster();StarBlaster();
            PlayerPrefs.SetInt("FLow.BoosterConfirm",confirmBefore);
            var paidGun=ReadGunStats();
            if(!HasPendingProgressAction || paidGun.paidUses!=statsBefore.paidUses+1 ||
                paidGun.gunUses!=statsBefore.gunUses+1 || paidGun.delta!=-1 || paidGun.balance!=ammo-1 ||
                paidGun.boosterId!=4 || gunUsesThisTurn!=1)throw new Exception("Gun transaction");
            if(!Mathf.Approximately(FlowUI.GunView.FlightTime(Vector2.up*68,Vector2.up*368,1000,30),.1f))
                throw new Exception("Gun muzzle flight");
            Debug.Log("CANNON_ACTIVATION_OK");
            yield return new WaitForSeconds(.72f);
            ui.CaptureGun();
            float gunLimit=Time.realtimeSinceStartup+20;
            while(CannonBusy && Time.realtimeSinceStartup<gunLimit)yield return null;
            int afterShots=board.Remaining;
            if(CannonBusy || afterShots!=beforeGun-expectedGun.Count || BoosterUses(BoosterKind.Blaster)!=ammo-1)
                throw new Exception("First gun activation failed");
            var oldClaims=new HashSet<PixelCell>(pickupClaims);
            for(int x=0;x<board.Width;x++)
                for(int y=0;y<board.Height;y++)
                    if(board.CellAt(x,y)!=null)pickupClaims.Add(board.CellAt(x,y));
            PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster),1);
            PlayerPrefs.SetInt("FLow.BoosterConfirm",0);
            StarBlaster();
            if(!CannonBusy || BoosterUses(BoosterKind.Blaster)!=0)throw new Exception("Empty gun debit");
            gunLimit=Time.realtimeSinceStartup+10;
            while(CannonBusy && Time.realtimeSinceStartup<gunLimit)yield return null;
            pickupClaims.Clear();
            pickupClaims.UnionWith(oldClaims);
            PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster),ammo-1);
            PlayerPrefs.SetInt("FLow.BoosterConfirm",confirmBefore);
            if(HasPendingProgressAction || board.Remaining!=afterShots || ReadGunStats().paidUses!=paidGun.paidUses+1)
                throw new Exception("Empty gun completion");
            Debug.Log("CANNON_EMPTY_OK");
            try
            {
                if(CannonBusy || Live.dropAwaitingStart || BoosterUses(BoosterKind.Blaster)!=ammo-1 ||
                    beforeGun-board.Remaining!=expectedGun.Count || expectedGun.Count<=3)
                    throw new Exception("Cannon results "+beforeGun+" "+board.Remaining+" "+expectedGun.Count);
                Debug.Log("CANNON_OK "+expectedGun.Count);
                Live.dropAwaitingStart=true;
                if(!playing || board==null || !Live.inAttempt)throw new Exception("Gameplay start failed");
                if(!Live.dropAwaitingStart)throw new Exception("Attempt already started");
                foreach(var kind in new[]{BoosterKind.SweetPick,BoosterKind.Ufo})
                {
                    // Recreate the same unstarted board state for each input.
                    Live.dropAwaitingStart=true;
                    SaveEvents();
                    int uses=BoosterUses(kind),attempts=Live.dropAttempts;
                    ToggleTarget(kind);
                    if(Targeting!=kind || Live.dropAwaitingStart)
                        throw new Exception("Target start "+kind+" paused="+ui.IsPaused);
                    ToggleTarget(kind);
                    var saved=JsonUtility.FromJson<LiveProgress>(PlayerPrefs.GetString(LiveKey));
                    if(Targeting.HasValue || saved.dropAwaitingStart || saved.dropAttempts!=attempts ||
                        BoosterUses(kind)!=uses || !saved.dropReady)
                        throw new Exception("Target cancel "+kind);
                }
                Debug.Log("CARD_TARGET_START_OK 2");
                int before=Live.altitude;
                FinishWin();
                int tickets=Live.tokens;
                FinishWin();
                if(tickets!=Live.tokens || VictoryTickets!=Schedule.DuplicateTickets(VictoryCard))
                    throw new Exception("Duplicate victory receipt");
                ui.CheckVictoryCard();
                if(Live.inAttempt || Live.altitude!=before+1)throw new Exception("Gameplay settlement");
                var previousPackStream=packRandom;
                ReturnHome();
                if(playing || dropRandom!=null || ReferenceEquals(previousPackStream,packRandom))
                    throw new Exception("Home RNG lifecycle");
                previousPackStream=packRandom;
                ReturnHome();
                if(!ReferenceEquals(previousPackStream,packRandom))throw new Exception("Repeated home RNG");
                Debug.Log("HOME_RNG_OK");
                Debug.Log("FLOW_EVENT_CHECKS_OK");
                EditorApplication.Exit(0);
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);}
        }
        sealed class ReviewPasses : IMonthlySeasonBackend
        {
            public MonthlySeasonSample sample;
            public bool TryGetSeason(out MonthlySeasonSample result){result=sample;return true;}
            public string OwnerUid {get;set;}="Alice";
            public string Country=>"VN";
            public string CountryBucket=>"VN";
            public bool IsOnline=>true;
            public PendingLevelPass[] sent;
            public Action<MonthlyPassReply> callback;
            public int calls;
            public void SubmitPasses(PendingLevelPass[] records,Action<MonthlyPassReply> done)
            {sent=records;callback=done;calls++;}
            public bool TryGetWorldResult(string id,out MonthlyWorldResult result){result=null;return false;}
            public void RequestStandings(string season,bool world,int score,Action<List<(string name,int score,bool self)>> done)=>done(null);
        }

        void CheckMonthlyCalendar()
        {
            void Check(bool ok,string why){if(!ok)throw new Exception("Season clock "+why);}
            const long hour=3600000;
            long jan=new DateTimeOffset(2027,1,1,0,0,0,TimeSpan.Zero).ToUnixTimeMilliseconds();
            Check(MonthlySeasonTime.IdAt(jan-1)=="2026-12" && MonthlySeasonTime.IdAt(jan)=="2027-01" &&
                MonthlySeasonTime.PreviousIdAt(jan)=="2026-12" && MonthlySeasonTime.PreviousId("2027-01")=="2026-12","UTC rollover");
            Check(MonthlySeasonTime.TryGetCalendarBounds("2024-02",out long a,out long b) && b-a==29*24*hour,"leap");
            Check(!MonthlySeasonTime.TryGetCalendarBounds("2026-13",out _,out _) &&
                !MonthlySeasonTime.TryGetCalendarBounds("9999-12",out _,out _) &&
                MonthlySeasonTime.PreviousId("0001-01")=="","invalid dates");
            Check(MonthlySeasonTime.RepairBounds("2027-01",ref a,ref b,4) && a==jan+4*hour && b==jan+31*24*hour &&
                !MonthlySeasonTime.RepairBounds("2027-01",ref a,ref b,4),"repair");
            Check(MonthlySeasonTime.GetNextSeasonStartAt(jan,4)==a &&
                MonthlySeasonTime.ClampOpening("2027-01",jan+6*hour,4)==jan+6*hour,"late opening");
            var clock=new MonthlySeasonTime();
            clock.ObserveIdentity("A");
            var sample=new MonthlySeasonSample{ownerUid="A",seasonId="2027-01",startAt=jan,endAt=b,serverTime=jan+2*hour};
            Check(clock.TryApplyServerSeason(sample,10) && clock.Opening==a &&
                clock.CurrentTime(0,7209.999)<a && clock.CurrentTime(0,7210)==a,"02:00 through 04:00");
            sample.serverTime+=200;
            Check(clock.TryApplyServerSeason(sample,11) && clock.CurrentTime(0,11)==jan+2*hour+1000,"monotonic");
            sample.serverTime-=5000;
            Check(!clock.TryApplyServerSeason(sample,12),"stale server sample");
            sample.serverTime=b;
            Check(!clock.TryApplyServerSeason(sample,13),"exclusive end");
            clock.ObserveIdentity("B");
            Check(clock.CurrentTime(123,14)==123 && !clock.TryApplyServerSeason(sample,14),"reset owner");
            var savedBackend=LeaderboardBackend;
            var savedLive=Live;
            var api=new ReviewPasses{OwnerUid="QA-"+Guid.NewGuid().ToString("N")};
            string key=PassKeyFor(api.OwnerUid);
            try
            {
                Live=new LiveProgress();
                LeaderboardBackend=api;
                api.sample=new MonthlySeasonSample{ownerUid=api.OwnerUid,seasonId="2027-01",
                    startAt=jan,endAt=b,serverTime=jan+2*hour};
                RefreshMonthlyLeaderboard();
                Check(MonthlyBreak && MonthlyOpening==a && MonthlySeason=="2027-01","server break");
                var win=new PendingLevelPass{ownerUid=api.OwnerUid,seasonId=MonthlySeason,completedLevel=31,
                    difficulty="hard",playCount=1,runId="break-win",completedAtUnixMilliseconds=MonthlyNowMs};
                Check(monthlyPasses.Enqueue(win,true),"provisional pass during break");
                api.sample.serverTime=a;
                RefreshMonthlyLeaderboard();
                Check(!MonthlyBreak && MonthlyScore==4 && MonthlyWins==1 && Live.seasons.Count==0,"no reset at 04:00");
                api.sample.startAt=jan+6*hour;
                api.sample.serverTime=a+60000;
                RefreshMonthlyLeaderboard();
                var restored=new MonthlyPassQueue(api.OwnerUid,key);
                Check(MonthlyBreak && restored.Opening==jan+6*hour && restored.Score==4,"late opening persisted");
                api.sample.serverTime=jan+hour;
                RefreshMonthlyLeaderboard();
                Check(MonthlyNowMs>=a && MonthlyScore==4,"old sample ignored");
                api.sample=new MonthlySeasonSample{ownerUid=api.OwnerUid,seasonId="2027-02",serverTime=b,
                    startAt=b,endAt=b+28*24*hour};
                RefreshMonthlyLeaderboard();
                RefreshMonthlyLeaderboard();
                Check(MonthlySeason=="2027-02" && MonthlyScore==0 && MonthlyWins==0 &&
                    monthlyPasses.Count==1 && Live.seasons.Count==1 && Live.seasons[0].score==4,"one archive with pending win");
                Debug.Log("MONTHLY_SEASON_INTEGRATION_OK");
            }
            finally
            {
                LeaderboardBackend=savedBackend;
                Live=savedLive;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.DeleteKey(key+".mirror");
                RefreshMonthlyLeaderboard();
                SaveEvents();
            }
            Debug.Log("MONTHLY_CALENDAR_OK");
        }

        static void CheckMonthlyPassQueue()
        {
            string key="QA.Monthly."+Guid.NewGuid().ToString("N");
            void Require(bool ok,string name){if(!ok)throw new Exception("Monthly passes "+name);}
            try
            {
                var api=new ReviewPasses();
                var q=new MonthlyPassQueue("Alice",key);
                q.OpenSeason("2026-11");
                PendingLevelPass Pass(int n)=>new PendingLevelPass{runId="id"+n,ownerUid="Alice",seasonId=q.Season,
                    completedLevel=30+n,playCount=1,difficulty=PendingLevelPass.WireDifficulty(2)};
                Require(!q.Enqueue(Pass(1),false) && q.Count==0,"fully offline");
                for(int n=0;n<21;n++)Require(q.Enqueue(Pass(n),true),"enqueue");
                Require(!q.Enqueue(Pass(0),true) && q.Score==126,"duplicate");
                q.Flush(api,1000,true);q.Flush(api,1100,true);
                Require(api.calls==1 && api.sent.Length==20,"single flight");
                var late=api.callback;
                q=new MonthlyPassQueue("Alice",key);
                api.OwnerUid="Bob";
                q.Flush(api,1200,true);
                Require(api.calls==1 && q.Count==21,"account switch");
                api.OwnerUid="Alice";
                q.Flush(api,1300,true);
                Require(api.sent[0].runId=="id0","restart");
                late(new MonthlyPassReply{ownerUid="Alice",seasonId=q.Season,accepted=new[]{"id0"}});
                api.callback(null);
                q.Flush(api,1400,true);
                q=new MonthlyPassQueue("Alice",key);
                q.Flush(api,5300,true);
                Require(api.calls==2,"backoff");
                q.Flush(api,8000,true);
                Require(api.sent[0].attemptCount==1 && api.sent[0].runId=="id0","retry");
                api.callback(new MonthlyPassReply{ownerUid="Alice",seasonId=q.Season,accepted=Array.ConvertAll(api.sent,p=>p.runId),
                    score=100,wins=20});
                q.Flush(api,8100,true);
                Require(q.Count==1 && q.Score==126 && api.sent[0].runId=="id20","partial snapshot");
                api.callback(new MonthlyPassReply{ownerUid="Alice",seasonId=q.Season,accepted=new[]{"id20"},score=101,wins=21});
                q.Flush(api,8200,true);
                Require(q.Count==0 && q.Score==101 && !q.Enqueue(Pass(0),true),"authoritative reconciliation");
                q.Enqueue(Pass(22),true);
                q.Flush(api,8300,true);
                q.OpenSeason("2026-12");
                q.OpenSeason("2026-11");
                Require(q.Season=="2026-12","clock rollback");
                api.callback(new MonthlyPassReply{ownerUid="Alice",seasonId="2026-11",accepted=new[]{"id22"},score=999,wins=22});
                q.Flush(api,8400,true);
                Require(q.Count==0 && q.Score==0,"stale season");
                q.Enqueue(Pass(23),true);
                PlayerPrefs.SetString(key,"{");
                q=new MonthlyPassQueue("Alice",key);
                Require(q.Count==1 && q.Score==6,"mirror recovery");
                q.Flush(api,8500,true);
                api.callback(new MonthlyPassReply{ownerUid="Alice",seasonId=q.Season,rejected=new[]{"id23"}});
                q.Flush(api,8600,true);
                Require(q.Count==0 && q.Score==0 && q.Wins==0,"permanent rejection");
                q.Enqueue(Pass(24),true);
                q.Flush(api,9000,true);
                var expired=api.callback;
                q.Flush(api,39001,true);
                q.Flush(api,46000,true);
                Require(api.sent[0].attemptCount==1 && api.sent[0].difficulty=="extreme","timeout retry");
                expired(new MonthlyPassReply{ownerUid="Alice",seasonId=q.Season,accepted=new[]{"id24"},score=999,wins=999});
                q.Flush(api,46100,true);
                Require(q.Score==6 && q.Count==1,"late callback");
                api.callback(new MonthlyPassReply{ownerUid="Bob",seasonId=q.Season,accepted=new[]{"id24"},score=999,wins=999});
                q.Flush(api,46200,true);
                Require(q.Score==6 && q.Count==1,"foreign response");
                Debug.Log("MONTHLY_PASS_TIMEOUT_OK");
                Debug.Log("MONTHLY_PASS_QUEUE_OK");
            }
            finally {PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+".mirror");PlayerPrefs.Save();}
        }

        void CheckRankCoordinator(ReviewMonthly api)
        {
            void Require(bool value,string label){if(!value)throw new Exception("Rank reward "+label);}
            var saved=Live;
            var old=api.current;
            var wallet=RankWallet();
            try
            {
                Live=new LiveProgress();
                ArchiveRank("2025-06",60);
                ArchiveRank("2025-07",80);
                api.Set("2025-07",1,80);
                api.current.canRequestReward=true;
                api.current.rewardRequestId=null;
                api.current.rewardRequested=api.current.grantAuthorized=false;
                RefreshSeasonResults();
                var row=Live.seasons[0];
                Require(row.rewardState==LeaderboardRewardStatus.Ready,"ready");
                SendRankRequest(api,row,Time.realtimeSinceStartupAsDouble);
                string token=row.requestToken;
                var late=api.finish;
                Live=ReadProgress();
                row=Live.seasons[0];
                Require(row.requestToken==token && !string.IsNullOrEmpty(token) &&
                    row.rewardState==LeaderboardRewardStatus.Requesting,"reload in-flight request");
                late(api.current);
                TickMonthlyRewards();
                RefreshSeasonResults();
                Require(row.rewardState==LeaderboardRewardStatus.Ready && !row.collected,"resume request");
                SendRankRequest(api,row,Time.realtimeSinceStartupAsDouble);
                late=api.finish;
                api.OwnerUid="switched";
                late(api.current);
                TickMonthlyRewards();
                Require(!row.collected && gold==wallet[0],"account switch");
                api.OwnerUid="test-owner";
                RefreshSeasonResults();
                SendRankRequest(api,row,Time.realtimeSinceStartupAsDouble);
                late=api.finish;
                late(null);
                TickMonthlyRewards();
                Require(row.rewardState==LeaderboardRewardStatus.Error && !row.collected,"failed request");
                RetryRankReward();
                SendRankRequest(api,row,Time.realtimeSinceStartupAsDouble);
                Require(row.requestToken==token,"retry token");
                api.Set(row.month,1,80);
                late(api.current);
                api.finish(api.current);
                api.finish(api.current);
                TickMonthlyRewards();
                Require(gold==wallet[0]+5000 && row.collected && !Live.seasons[1].collected,"once, one season");
                Live=ReadProgress();
                Require(PendingRankPresentation!=null && !ClaimSeason() && gold==wallet[0]+5000,"reload presentation");
                Require(MarkRankPresented(api.current.rewardRequestId) && !MarkRankPresented(api.current.rewardRequestId),"dismiss once");
                api.Set("2025-06",4,60);
                api.current.alreadyRequested=true;
                Require(!ClaimSeason(),"already requested");
                api.current.alreadyRequested=false;
                RefreshSeasonResults();
                row=Live.seasons[1];
                row.walletBefore=RankWallet();
                row.walletAfter=RankTarget(row.walletBefore,4);
                SaveEvents();
                PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster),row.walletAfter[4]);
                PlayerPrefs.Save();
                Live=ReadProgress();
                row=Live.seasons[1];
                PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Ufo),row.walletBefore[3]+9);
                Require(!GrantRank(row) && row.rewardState==LeaderboardRewardStatus.Error &&
                    BoosterUses(BoosterKind.Ufo)==row.walletBefore[3]+9 && !row.collected,"wallet conflict");
                PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Ufo),row.walletBefore[3]);
                Require(GrantRank(row) && !GrantRank(row) && BoosterUses(BoosterKind.Blaster)==wallet[4]+5 &&
                    BoosterUses(BoosterKind.Ufo)==wallet[3]+4,"partial inventory restart");
                Debug.Log("MONTHLY_REWARD_RECOVERY_OK");
            }
            finally
            {
                requestingRank=null;
                rankGeneration++;
                api.current=old;
                Live=saved;
                SetGold(wallet[0]);
                for(int i=1;i<5;i++)PlayerPrefs.SetInt(BoosterUsesKey((BoosterKind)(i-1)),wallet[i]);
                SaveEvents();
            }
        }

        sealed class ReviewMonthly : IMonthlyRewardBackend
        {
            public string OwnerUid { get; set; }="test-owner";
            public bool IsOnline { get; set; }=true;
            public MonthlyWorldResult current;
            public Action<MonthlyWorldResult> finish;
            public void RequestWorldReward(string seasonId,string uid,int rank,string token,Action<MonthlyWorldResult> done)
                =>finish=done;
            public void RequestStandings(string season,bool world,int score,Action<List<(string name,int score,bool self)>> done)
                => done(new List<(string,int,bool)>{("Player",score,true)});
            public bool TryGetWorldResult(string month,out MonthlyWorldResult result)
            {
                result=current;
                return current!=null;
            }
            public void Set(string month,int rank,int score)
            {
                current=new MonthlyWorldResult{ownerUid=OwnerUid,seasonId=month,rank=rank,score=score,
                    finalized=true,processed=true,isTop10=rank>=1 && rank<=10,
                    rewardRequested=true,grantAuthorized=true,rewardRequestId="receipt-"+month};
            }
        }

        sealed class ReviewSettings : IFlowRemoteConfigService,IFlowEventClockStatus
        {
            public bool IsTimeReady {get;set;}=true;
            public string json;
            public long ServerTimeOffsetSeconds { get; set; }
            public bool TryGetString(string key,out string value)
            {
                value=json;
                return key=="flow_events_v1";
            }
        }
        void VerifySettingsAndRecovery()
        {
            var prior=RemoteConfig;
            var window=Schedule.treeTopClimbEvent;
            var profile=CaptureRealSaveSnapshot();
            try
            {
                var tree=new LiveSchedule.Window{levelShow=48,durationHours=72,startTime="2026-11-25T00:00:00Z",liveOpsEnable=false};
                var mock=new ReviewSettings{json=JsonUtility.ToJson(new EventSettings{revision=2,treeTopClimbEvent=tree}),ServerTimeOffsetSeconds=120};
                RemoteConfig=mock;
                LoadEventSettings();
                if(CanClimb || Math.Abs(EventNow-UtcSeconds-120)>1)throw new Exception("Tree gate or offset");
                tree.liveOpsEnable=true;
                mock.json=JsonUtility.ToJson(new EventSettings{revision=1,treeTopClimbEvent=tree});
                LoadEventSettings();
                if(CanClimb)throw new Exception("Settings rollback");
                mock.json="{";
                mock.ServerTimeOffsetSeconds=long.MaxValue;
                LoadEventSettings();
                if(CanClimb || Math.Abs(EventNow-UtcSeconds)>1)throw new Exception("Invalid settings or offset");
                RemoteConfig=null;
                Schedule.treeTopClimbEvent=window;
                LoadEventSettings();
                if(CanClimb)throw new Exception("Offline settings");
                var active=Live;
                Live=new LiveProgress{treeEnd=EventNow+7200,altitude=21,claimed=31,treePending=16};
                RemoteConfig=mock;
                mock.ServerTimeOffsetSeconds=0;
                mock.IsTimeReady=false;
                mock.json=JsonUtility.ToJson(new EventSettings{revision=3,treeTopClimbEvent=tree});
                LoadEventSettings();
                if(CanClimb)throw new Exception("Tree must wait for the server clock");
                mock.IsTimeReady=true;
                if(!CanClimb)throw new Exception("Tree enable");
                tree.liveOpsEnable=false;
                mock.json=JsonUtility.ToJson(new EventSettings{revision=4,treeTopClimbEvent=tree});
                LoadEventSettings();
                RefreshEvents();
                if(CanClimb || Live.altitude!=21 || Live.claimed!=31 || Live.treePending!=16)
                    throw new Exception("Disable erased progress");
                tree.liveOpsEnable=true;
                mock.json=JsonUtility.ToJson(new EventSettings{revision=5,treeTopClimbEvent=tree});
                LoadEventSettings();
                RefreshEvents();
                if(!CanClimb || Live.altitude!=21 || Live.treePending!=16)throw new Exception("Tree resume");
                Live=active;
                Debug.Log("TREE_DISABLE_RESUME_OK");
                SaveEvents();
                string saved=PlayerPrefs.GetString(LiveKey);
                PlayerPrefs.SetString(LiveKey,"{");
                if(JsonUtility.ToJson(ReadProgress())!=saved || PlayerPrefs.GetString(LiveKey)!=saved)
                    throw new Exception("Event mirror restore");
                var snap=CaptureRealSaveSnapshot();
                PlayerPrefs.SetString(QaBackupKey,JsonUtility.ToJson(snap));
                PlayerPrefs.SetString(LiveKey,"changed");
                PlayerPrefs.DeleteKey(LiveMirror);
                RestoreQaSandboxIfLeftover();
                if(PlayerPrefs.HasKey(QaBackupKey) || JsonUtility.ToJson(CaptureRealSaveSnapshot())!=JsonUtility.ToJson(snap))
                    throw new Exception("Interrupted QA");
                Debug.Log("EVENT_SETTINGS_RECOVERY_OK");
            }
            finally
            {
                ApplySaveSnapshot(profile);
                RemoteConfig=prior;
                Schedule.treeTopClimbEvent=window;
                LoadEventSettings();
            }
        }
        void VerifyClimb()
        {
            void Require(bool ok,string label){if(!ok)throw new Exception("Climb "+label);}
            int[] scores={2,5,10,15,21,28,35,43,55,75};
            string[] rewards={"3/15","1/100","17/10","1/200","8/1,3/30","1/300","9/1,3/45","1/500","11/1,3/60","11/1,10/1,1/1000,17/20"};
            for(int i=0;i<scores.Length;i++)
            {
                var step=Schedule.steps[i];
                Require(step.score==scores[i] && string.Join(",",Array.ConvertAll(step.prizes,x=>x.type+"/"+x.amount))==rewards[i],"config "+i);
                Require(ClimbHeight(scores[i])==512+472*i,"marker "+i);
            }
            Require(ClimbEnd(23,0,72,true)==72 && ClimbEnd(24,0,72,true)==144 && ClimbEnd(24,0,72,false)==72,"first window");
            var original=Live;
            Live=new LiveProgress{treeEnd=EventNow+9000};
            int safe=0;
            for(int score=0;score<=75;score++)
            {
                if(Array.IndexOf(scores,score)>=0)safe=score;
                Live.altitude=score;Live.inAttempt=Live.climbAttempt=true;
                Require(ClimbLoss==score-safe,"warning "+score);
                EndAttempt(false);
                Require(Live.altitude==safe && Live.claimed==0,"checkpoint "+score);
            }
            Live.altitude=70;Live.inAttempt=Live.climbAttempt=true;SaveEvents();InitEvents();
            Require(Live.altitude==55 && !Live.inAttempt,"abandoned");
            Live.altitude=4;Live.claimed=1;
            int before=gold;
            BeginAttempt();EndAttempt(true);EndAttempt(true);InitEvents();
            Require(gold==before+100 && Live.treePending==2 && Live.claimed==3,"grant once");
            ClimbPresented(2,5,Live.treeEnd-1);
            Require(Live.treePending==2,"stale presentation");
            ClimbPresented(2,5,Live.treeEnd);
            Require(Live.treePending==0 && Live.treeSeen==5,"presentation");
            Live.altitude=75;Live.claimed=1023;
            BeginAttempt();EndAttempt(true);
            Require(Live.altitude==75 && Live.treePending==0 && gold==before+100,"cap");
            var profile=CaptureRealSaveSnapshot();
            int oldGold=gold;
            long life=infiniteUntil,speed=doubleSpeedExpiryTicks;
            try
            {
                long start=Schedule.treeTopClimbEvent.Start;
                long period=Schedule.treeTopClimbEvent.durationHours*3600L;
                Live=new LiveProgress{treeEnd=start+period,altitude=7};
                Require(RefreshClimbWindow(start+1) && Live.altitude==7,"legacy fingerprint migration");
                Require(!RefreshClimbWindow(start+period-1),"one second before rollover");
                Live.climbAttempt=true;
                Require(RefreshClimbWindow(start+period) && Live.altitude==0 && !Live.climbAttempt,"rollover");
                Live.treeScheduleHours++;
                Live.treeEnd++;
                Live.altitude=15;
                Require(RefreshClimbWindow(start+period+1) && Live.altitude==0 && Live.treeEnd==start+period*2,"schedule change");
                var beforeItems=AlbumBalances();
                Live.treeEnd=EventNow+9000;
                for(int i=1;i<=75;i++)
                {
                    SettleClimb(true);
                    SaveEvents();
                    Live=ReadProgress();
                    Require(Live.altitude==i,"resume "+i);
                }
                var afterItems=AlbumBalances();
                Require(Live.claimed==1023 && Live.treePending==1023,"all chests");
                Require(afterItems[0]-beforeItems[0]==2100 && afterItems[1]-beforeItems[1]==1 &&
                    afterItems[2]-beforeItems[2]==1 && afterItems[3]-beforeItems[3]==1 &&
                    afterItems[4]-beforeItems[4]==2,"full payout");
                Require(infiniteUntil>=Math.Max(life,UtcSeconds-2)+150*60 &&
                    doubleSpeedExpiryTicks>=Math.Max(speed,DateTime.UtcNow.AddSeconds(-2).Ticks)+TimeSpan.FromMinutes(30).Ticks,"durations");
                Require(DisplayGold==beforeItems[0] && DisplayInfiniteSeconds<=Math.Max(0,life-UtcSeconds)+1,"held rewards");
                ClimbPresented(2,75,Live.treeEnd);
                Require(Live.treePending==1023,"reject out of order");
                ClimbPresented(1,75,Live.treeEnd);
                Live=ReadProgress();
                Require(Live.treePending==1022 && DisplayGold==beforeItems[0] &&
                    DisplayInfiniteSeconds>=899,"first chest releases life only");
                ClimbPresented(2,75,Live.treeEnd);
                Live=ReadProgress();
                Require(DisplayGold==beforeItems[0]+100 && Live.treePending==1020,"second chest releases coin only");
                for(int j=2;j<10;j++)ClimbPresented(1<<j,75,Live.treeEnd);
                Require(DisplayGold==gold && DisplayInfiniteSeconds==InfiniteSeconds,"all holds released");
                SettleClimb(false);
                SettleClimb(true);
                Require(ReadProgress().treePending==0 && gold==afterItems[0],"no repeat after presentation");
                Debug.Log("TREE_SEASON_PAYOUT_OK");
                Live=new LiveProgress{treeEnd=EventNow+9000,altitude=75,claimed=511,treeOwed=512,treeFly=true};
                Require(PrepareClimbGrant(9),"prepare last milestone");
                var tx=Live.treeGrant;
                var target=tx.target;
                SetGold((int)target[0]);
                PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster),(int)target[4]);
                PlayerPrefs.Save();
                Live=ReadProgress();
                Require(ResumeClimbGrants() && Live.treePending==512 && Live.treeOwed==0,"resume partial payout");
                Live=ReadProgress();
                Require(ResumeClimbGrants() && gold==target[0] && doubleSpeedExpiryTicks==target[6] &&
                    BoosterUses(BoosterKind.Ufo)==target[3] && BoosterUses(BoosterKind.Blaster)==target[4],"no double credit");
                ClimbArrived(Live.treeEnd-1,75);
                Require(ReadProgress().treeFly,"stale flight");
                ClimbArrived(Live.treeEnd,75);
                Require(!ReadProgress().treeFly && Live.treePending==512,"flight independent of chest");
                Live=new LiveProgress{treeEnd=EventNow+9000,altitude=5,claimed=1,treeOwed=2};
                Require(PrepareClimbGrant(1),"prepare conflict");
                int balance=gold;
                SetGold(balance+3);
                Require(!ResumeClimbGrants() && gold==balance+3 && Live.treePending==0 && Live.treeOwed==2,"balance conflict");
                SetGold(balance);
                Require(ResumeClimbGrants() && gold==balance+100 && Live.treePending==2,"retry grant");
                Debug.Log("TREE_TRANSACTION_HOLDS_FLY_OK");
            }
            finally
            {
                ApplySaveSnapshot(profile);
                gold=oldGold;infiniteUntil=life;doubleSpeedExpiryTicks=speed;
                Live=original;SaveEvents();
            }
            Debug.Log("TREE_CHECKS_OK 76 scores 10 rewards");
        }
        sealed class AlbumProbe : System.Random
        {
            public double sample;
            public int calls;
            public override double NextDouble()=>calls++==0?sample:0;
        }

        sealed class ReplayAlbumRandom : System.Random
        {
            readonly int[] points;
            int cursor;
            internal ReplayAlbumRandom(string trace)=>points=Array.ConvertAll(trace.Split(','),int.Parse);
            public override double NextDouble()=>points[cursor++]/2147483647d;
            public bool Complete=>cursor==points.Length;
        }

        static string RequireAuditVector(string fileName)
        {
            string p1 = "Library/" + fileName;
            if (System.IO.File.Exists(p1)) return p1;
            string p2 = "../Audit068/" + fileName;
            if (System.IO.File.Exists(p2)) return p2;
            throw new Exception("Missing required 0.68 ARM64/binary vector file: " + fileName);
        }

        sealed class Native068RemoteStub : IFlowRemoteConfigService, IFlowEventClockStatus
        {
            public long ServerTimeOffsetSeconds { get; set; }
            public bool IsTimeReady { get; set; } = true;
            public readonly Dictionary<string, string> Keys = new Dictionary<string, string>(StringComparer.Ordinal);
            public bool TryGetString(string key, out string value) => Keys.TryGetValue(key, out value);
        }

        void VerifyArmRandom()
        {
            string path = RequireAuditVector("RandomArm.tsv");
            int count=0;
            System.Random random=null;
            foreach(var line in System.IO.File.ReadLines(path))
            {
                var f=line.Split((char)9);
                if(int.Parse(f[1])==0)random=new System.Random(int.Parse(f[0]));
                if(BitConverter.DoubleToInt64Bits(random.NextDouble())!=long.Parse(f[2]))
                    throw new Exception("ARM seeded stream "+line);
                count++;
            }
            if(count!=3584)throw new Exception("Incomplete RandomArm.tsv");
            Debug.Log("ARM_RANDOM_OK "+count);
        }

        void VerifyArmSelection()
        {
            string comparePath = RequireAuditVector("GuaranteeArm.tsv");
            string selectorPath = RequireAuditVector("SelectorArm.tsv");
            int comparisons=0,boundaries=0;
            var old=Live;
            try
            {
                foreach(var line in System.IO.File.ReadLines(comparePath))
                {
                    var values=Array.ConvertAll(line.Split((char)9),int.Parse);
                    Live=new LiveProgress{cardMisses=new int[6]};
                    Live.cardMisses[values[0]]=values[1];
                    Live.cardMisses[values[2]]=values[3];
                    if(DueSet()!=values[4])throw new Exception("ARM guarantee "+line);
                    comparisons++;
                }
            }
            finally{Live=old;}
            foreach(var line in System.IO.File.ReadLines(selectorPath))
            {
                var fields=line.Split((char)9);
                var weights=Array.ConvertAll(fields[0].Split(','),x=>double.Parse(x,System.Globalization.CultureInfo.InvariantCulture));
                var rng=new AlbumProbe{sample=BitConverter.Int64BitsToDouble(long.Parse(fields[1]))};
                if(PickAlbumWeight(weights,rng)!=int.Parse(fields[2]) || rng.calls!=1)
                    throw new Exception("ARM selector "+line);
                boundaries++;
            }
            if(comparisons!=1684 || boundaries!=359)throw new Exception("Incomplete ARM selection tables");
            Debug.Log("ARM_SELECTION_OK "+comparisons+" comparisons "+boundaries+" selector cases");
        }

        void VerifyArmDrop()
        {
            string path = RequireAuditVector("DropArm.tsv");
            var old=Live;
            var previous=UnityEngine.Random.state;
            int count=0;
            try
            {
                foreach(var line in System.IO.File.ReadLines(path))
                {
                    int[] f=Array.ConvertAll(line.Split((char)9),int.Parse);
                    LiveProgress Start()=>new LiveProgress{dropSeasonId=Schedule.cardCollectionLiveOps.season,
                        dropLevel=51,dropAttempts=f[0],dropTimes=f[1],dropBanned=f[2]!=0};
                    Live=Start();
                    PrepareCardDrop(51,f[3]);
                    if(Live.dropReady!=(f[4]!=0) || Live.dropTimes!=f[5] || Live.dropBanned!=(f[6]!=0))
                        throw new Exception("ARM drop mismatch "+line);
                    Live=Start();
                    var before=UnityEngine.Random.state;
                    if(f[7]==1)UnityEngine.Random.Range(0,100);
                    var expected=UnityEngine.Random.state;
                    UnityEngine.Random.state=before;
                    PrepareCardDrop(51);
                    if(!UnityEngine.Random.state.Equals(expected))throw new Exception("ARM roll count "+line);
                    count++;
                }
                if(count!=4000)throw new Exception("Incomplete DropArm.tsv");
                Debug.Log("ARM_DROP_OK "+count);
            }
            finally{Live=old;UnityEngine.Random.state=previous;}
        }

        void VerifyArmWeights()
        {
            string path = RequireAuditVector("GachaArm.tsv");
            int count=0;
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            foreach(var line in System.IO.File.ReadLines(path))
            {
                var f=line.Split((char)9);
                int id=int.Parse(f[0]);
                var slot=id==1?cardDrop.normal:Array.Find(packCatalog.rules,s=>s.rule==id);
                var rule=slot.sets[int.Parse(f[1])];
                double weight=rule.CalculateSetWeight(double.Parse(f[2],culture)/int.Parse(f[3]),int.Parse(f[4]));
                double expected=double.Parse(f[5],culture);
                if(Math.Abs(weight-expected)>1e-13*expected ||
                    rule.CardWeight(false)!=double.Parse(f[6],culture) || rule.CardWeight(true)!=double.Parse(f[7],culture))
                    throw new Exception("ARM weight "+line+" actual "+weight.ToString("R",culture));
                count++;
            }
            if(count!=13572)throw new Exception("Incomplete ARM weights");
            Debug.Log("ARM_WEIGHTS_OK "+count);
            string progressPath = RequireAuditVector("ProgressArm.tsv");
            int samples=0;
            foreach(var line in System.IO.File.ReadLines(progressPath))
            {
                var f=line.Split((char)9);
                int id=int.Parse(f[0]),group=int.Parse(f[1]),extra=int.Parse(f[3]);
                long mask=long.Parse(f[2]);
                if(extra>=0)mask|=1L<<extra;
                var slot=id==1?cardDrop.normal:Array.Find(packCatalog.rules,s=>s.rule==id);
                double fraction=RuleProgress(slot,new LiveProgress{owned=mask<<(9*group)},group);
                if(BitConverter.DoubleToInt64Bits(fraction)!=long.Parse(f[5]) ||
                    NextCardMisses(int.Parse(f[4]),extra>=0,fraction)!=int.Parse(f[6]))
                    throw new Exception("ARM progress "+line);
                samples++;
            }
            if(samples!=3588)throw new Exception("Incomplete ProgressArm.tsv");
            Debug.Log("ARM_PROGRESS_OK "+samples);
        }

        void VerifyGachaReplays(bool seeded=false)
        {
            string path = RequireAuditVector(seeded ? "SeededArm.tsv" : "Gacha068.tsv");
            var old=Live;
            int oldTickets=VictoryTickets;
            int cases=0,draws=0;
            try
            {
                foreach(string line in System.IO.File.ReadLines(path))
                {
                    var fields=line.Split((char)9);
                    cases++;
                    Live=new LiveProgress{owned=long.Parse(fields[1]),cardMisses=new int[6]};
                    for(int i=0;i<6;i++)Live.cardMisses[i]=int.Parse(fields[2+i]);
                    System.Random rng=seeded ? new System.Random(int.Parse(fields[8])) : new ReplayAlbumRandom(fields[8]);
                    int[] cards,bonuses;
                    if(fields[0]=="Normal")
                    {
                        cards=new[]{DrawLevelCard(rng)};
                        bonuses=new[]{VictoryTickets};
                    }
                    else
                    {
                        var pack=ResolveAlbumPack(fields[0],Live,rng);
                        cards=pack.cards;
                        bonuses=pack.bonuses;
                    }
                    draws+=cards.Length;
                    int tickets=0;
                    foreach(int value in bonuses)tickets+=value;
                    if((rng is ReplayAlbumRandom trace && !trace.Complete) || string.Join(",",cards)!=fields[9] || string.Join(",",bonuses)!=fields[10] ||
                        Live.owned!=long.Parse(fields[11]) || Live.tokens!=tickets)
                        throw new Exception("Gacha replay "+cases+" got "+string.Join(",",cards)+" expected "+fields[9]);
                    for(int i=0;i<6;i++)
                        if(Live.cardMisses[i]!=int.Parse(fields[12+i]))throw new Exception("Gacha misses "+cases+" set "+i);
                }
                if(cases!=(seeded?640:10240) || draws!=cases*3)throw new Exception("Incomplete "+path);
                Debug.Log((seeded?"ARM_SEEDED_OK ":"GACHA_REPLAY_OK ")+cases+" cases "+draws+" draws");
            }
            finally{Live=old;VictoryTickets=oldTickets;}
        }

        void VerifyGacha()
        {
            void Require(bool ok,string label){if(!ok)throw new Exception("Gacha "+label);}
            int[][] expected={
                new[]{1000,0,0,0},new[]{5700,2900,1400,0},
                new[]{0,1000,0,0},new[]{4505,2903,2091,501},new[]{4505,2903,2091,501},
                new[]{0,0,1000,0},new[]{4205,3003,2191,601},new[]{0,2000,6944,1056},new[]{0,5814,3130,1056},
                new[]{0,0,0,1000},new[]{4205,3003,2191,601},new[]{0,0,8824,1176},
                new[]{0,5882,2941,1176},new[]{0,5882,2941,1176}};
            int slotIndex=0,probes=0;
            var probe=new AlbumProbe();
            var state=new LiveProgress();
            foreach(var pack in packCatalog.packs)
            foreach(var slot in pack.slots)
            {
                var row=expected[slotIndex++];
                int sum=0;
                for(int j=0;j<4;j++)
                {
                    Require(slot.rarities[j]==row[j],"raw rarity "+slotIndex);
                    sum+=row[j];
                }
                int unit=0;
                for(int j=0;j<4;j++)
                for(int k=0;k<row[j];k++)
                {
                    probe.calls=0;
                    probe.sample=(unit++ + .5)/sum;
                    int result=DrawAlbumSlot(slot,state,probe);
                    Require(Schedule.cards[result].stars==j+1 && probe.calls==3,"slot "+slotIndex+" bucket "+unit);
                    probes++;
                }
            }
            Require(slotIndex==14 && packCatalog.rules.Length==12,"rule count");
            var normal=cardDrop.normal;
            Require(normal.sets[0].CalculateSetWeight(1,45)==40,"completed normal set");
            Require(packCatalog.packs[2].slots[2].sets[0].CalculateSetWeight(1,0)==80,"completed pack set");
            var partial=new LiveProgress{owned=63};
            Require(RuleProgress(packCatalog.packs[0].slots[0],partial,0)==1 &&
                    RuleProgress(normal,partial,0)<1,"completion is relative to rule");
            Require(normal.rule==1 && normal.sets.Length==6,"normal");
            Require(Math.Abs(normal.sets[0].CalculateSetWeight(.5,5)-150)<1e-8,"three boosts "+normal.sets[0].CalculateSetWeight(.5,5).ToString("R")+" miss "+normal.sets[0].miss.ToString("R"));
            Require(packCatalog.packs[0].slots[0].sets[0].CalculateSetWeight(.5,99)==250,"disabled flags");
            Require(packCatalog.packs[2].slots[2].sets[0].CalculateSetWeight(.5,99)==110,"finish");
            var original=Live;
            Live=new LiveProgress{cardMisses=new[]{1,2,35,40,30,45}};
            Require(DueSet()==5,"six guarantees");
            Live.cardMisses[0]=2;
            Require(DueSet()==0,"relative priority");
            Live.owned=255;
            probe.calls=0;probe.sample=.25;
            Require(DrawAlbumSlot(normal,Live,probe,0)==8 && probe.calls==2,"forced card");
            Live.owned=511;
            Require(DueSet()==5,"completed set");
            var randomBefore=UnityEngine.Random.state;
            int expectedNext=UnityEngine.Random.Range(0,1000000);
            UnityEngine.Random.state=randomBefore;
            PrepareCardDrop(51);
            ResolveAlbumPack("SpecialPack",Live);
            DrawLevelCard();
            Require(UnityEngine.Random.Range(0,1000000)==expectedNext,"isolated random sources");
            UnityEngine.Random.state=randomBefore;
            Live=new LiveProgress();
            var packStream=packRandom;
            BeginAttempt();
            var firstStream=dropRandom;
            BeginAttempt();
            Require(firstStream!=null && ReferenceEquals(firstStream,dropRandom),"same board RNG");
            EndAttempt(false);BeginAttempt();
            Require(dropRandom!=null && !ReferenceEquals(firstStream,dropRandom) &&
                ReferenceEquals(packStream,packRandom),"replay RNG");
            var replayStream=dropRandom;
            Require(Live.dropReady && Live.dropAttempts==1 && Live.dropTimes==1,"unstarted retry");
            StartCardAttempt();StartCardAttempt();InitEvents();BeginAttempt();
            Require(Live.dropAttempts==2 && Live.dropAwaitingStart,"started retry");
            Require(!ReferenceEquals(replayStream,dropRandom),"started retry RNG");
            Debug.Log("ARM_SCENE_RNG_LIFECYCLE_OK");
            int drops=Live.dropTimes;
            bool ready=Live.dropReady;
            InitEvents();BeginAttempt();
            Require(Live.dropAttempts==2 && Live.dropTimes==drops && Live.dropReady==ready,"prepared reload");
            int season=Schedule.cardCollectionLiveOps.season;
            Live.owned=511;Live.tokens=90;Live.sets=1;Live.spins=2;
            Live.spinStock=new[]{1};Live.packs=1;Live.albumPrize=true;
            long revision=Live.spinRevision;
            Schedule.cardCollectionLiveOps.season++;
            Live.cardMisses=new[]{3,5,10,10,10,10};
            EndAttempt(true);
            Require(VictoryCard==-1,"season changed mid-attempt");
            BeginAttempt();
            Require(Live.dropReady && Live.dropTimes==1 && Live.dropAttempts==1 && Live.cardMisses==null,"season key");
            Require(Live.owned==0 && Live.tokens==0 && Live.sets==0 && Live.packs==0 && !Live.albumPrize &&
                Live.spins==0 && Live.spinStock==null && Live.spinRevision==revision,"season reset");
            var backup=JsonUtility.FromJson<LiveProgress>(PlayerPrefs.GetString(LiveKey+".previousAlbum"));
            Require(backup.owned==511 && backup.tokens==90 && backup.dropSeasonId==season,"season backup");
            Live.owned=3;Live.tokens=10;RefreshEvents();
            Require(Live.owned==3 && Live.tokens==10,"same season");
            Schedule.cardCollectionLiveOps.season=season;
            int[] expectedRates={100,60,25,10,10};
            for(int attempt=0;attempt<expectedRates.Length;attempt++)
            {
                int pass=0;
                for(int roll=0;roll<100;roll++)
                {
                    Live=new LiveProgress{dropLevel=51,dropSeasonId=season,dropAttempts=attempt};
                    PrepareCardDrop(51,roll);
                    if(Live.dropReady)pass++;
                    Require(Live.dropBanned==(attempt==1 && roll>=60),"ban boundary");
                }
                Require(pass==expectedRates[attempt],"drop rate "+attempt);
            }
            Live=original;
            SaveEvents();
            Debug.Log("GACHA_CHECKS_OK 14 slots "+probes+" buckets");
        }
        void VerifyAlbumLifecycle()
        {
            void Require(bool value,string why){if(!value)throw new Exception("Season lifecycle "+why);}
            var prior=Live;
            var oldClock=RemoteConfig;
            var oldWindow=Schedule.cardCollectionLiveOps;
            bool oldConfigured=configuredAlbum;
            string savedAlbum=PlayerPrefs.GetString(PreviousAlbumKey),savedConfig=PlayerPrefs.GetString(AlbumSettingsKey);
            void Restore(string key,string value)
            {
                if(string.IsNullOrEmpty(value))PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key,value);
            }
            try
            {
                PlayerPrefs.DeleteKey(AlbumSettingsKey);
                int id=oldWindow.season;
                var now=DateTime.UtcNow;
                var w=new LiveSchedule.Window{season=id,levelShow=41,startTime=now.AddDays(-2).ToString("o"),
                    endTime=now.AddDays(1).ToString("o")};
                var mock=new ReviewSettings();
                RemoteConfig=mock;
                void Fetch(int rev)
                {
                    mock.json=JsonUtility.ToJson(new EventSettings{revision=rev,cardCollectionLiveOps=w});
                    LoadEventSettings();RefreshEvents();
                }
                Live=new LiveProgress{dropSeasonId=id,offers=511,shownOfferSteps=511,albumTutorial=true};
                Fetch(1);
                Require(configuredAlbum && CanCollect && Live.albumEnabled,"remote activation");
                GrantAlbumPack("RarePack");
                GrantAlbumPack("RarePack");
                Require(OpenEventPack()>=0 && Live.packs==1,"open");
                var receipt=Live.activePack;
                string savedPack=JsonUtility.ToJson(receipt);
                int tokenCount=Live.tokens;
                long owned=Live.owned;
                Require(Live.ownedAlbumCardIds.Count==Live.Count(),"pack trophies");
                mock.IsTimeReady=false;
                w.endTime=now.AddDays(-1).ToString("o");Fetch(2);
                Require(!CanCollect && !Live.hasExpiredAlbum && Live.revealingPack,"offline does not expire");
                mock.IsTimeReady=true;RefreshEvents();
                Require(Live.hasExpiredAlbum && !CompleteReveal(receipt) && Live.activePack==receipt,"expired retain");
                w.endTime=now.AddDays(2).ToString("o");Fetch(3);
                Require(CanCollect && !Live.hasExpiredAlbum && Live.albumTutorial && Live.shownOfferSteps==511,"extend");
                Live=ReadProgress();
                Require(OpenEventPack()>=0 && JsonUtility.ToJson(OpenedPack)==savedPack &&
                    Live.owned==owned && Live.tokens==tokenCount && Live.packs==1,"no reroll");
                Live.owned=(1L<<54)-1;Live.sets=63;Live.albumPrize=false;
                Live.kitEnd=Live.pickEnd=EventNow+600;
                w.season++;mock.IsTimeReady=false;Fetch(4);
                Require(!CanCollect && Live.dropSeasonId==id,"deferred rollover");
                RemoteConfig=null;LoadEventSettings();RefreshEvents();
                Require(configuredAlbum && !CanCollect && Live.dropSeasonId==id,"cached config waits for server clock");
                RemoteConfig=mock;mock.IsTimeReady=true;RefreshEvents();
                var archived=JsonUtility.FromJson<LiveProgress>(PlayerPrefs.GetString(PreviousAlbumKey));
                Require(archived.revealingPack && archived.packs==1 && !archived.albumPrize && archived.sets==63,"archive");
                Require(CanCollect && Live.dropSeasonId==id+1 && Live.owned==0 && Live.sets==0 && Live.tokens==0 &&
                    !HasCardPresentation && !CompleteReveal(receipt) && !ClaimFinalAlbum(),"fresh season");
                Require(Live.offers==31 && Live.shownOfferSteps==31 && Live.kitEnd==0 && Live.pickEnd==0,"offers");
                Live.ownedAlbumCardIds.Clear();
                Require(RestoreArchivedTrophies() && Live.ownedAlbumCardIds.Count==54 && !RestoreArchivedTrophies(),"trophies only");
                var baseline=CreateAlbumSnapshot();
                var other=JsonUtility.FromJson<AlbumSnapshot>(baseline);
                other.state.ownedAlbumCardIds.Clear();
                Require(TryApplyAlbumSnapshot(JsonUtility.ToJson(other),baseline) && Live.ownedAlbumCardIds.Count==54,"archive sync");
                w.season=id;Fetch(5);
                Require(Schedule.cardCollectionLiveOps.season==id+1,"rollback");
                w.season=id+2;w.endTime=w.startTime;Fetch(6);
                Require(Schedule.cardCollectionLiveOps.season==id+1 && Live.dropSeasonId==id+1,"invalid window");
                Debug.Log("ALBUM_SEASON_LIFECYCLE_OK");
            }
            finally
            {
                Restore(PreviousAlbumKey,savedAlbum);Restore(AlbumSettingsKey,savedConfig);
                Live=prior;Schedule.cardCollectionLiveOps=oldWindow;configuredAlbum=oldConfigured;
                RemoteConfig=oldClock;clockSource=null;OpenedPack=null;SaveEvents();
            }
        }
        void VerifyAlbumRecovery()
        {
            void Assert(bool result,string message){if(!result)throw new Exception("Album recovery "+message);}
            var prior=Live;
            var w=Schedule.cardCollectionLiveOps;
            var preview=Rules.showPreviewEvents;
            Live=new LiveProgress{dropSeasonId=w.season,altitude=7,owned=1};
            Rules.showPreviewEvents=false;
            Assert(!AlbumWindow(w.Start-1) && AlbumWindow(w.Start) && AlbumWindow(w.End-1) && !AlbumWindow(w.End),"boundaries");
            Live.hasExpiredAlbum=true;Live.expiredAlbumSeason=w.season;
            Assert(!AlbumWindow(w.Start),"expired");
            var oldStart=w.startTime;var oldEnd=w.endTime;
            w.startTime=DateTime.UtcNow.AddDays(-2).ToString("o");
            w.endTime=DateTime.UtcNow.AddDays(-1).ToString("o");
            Live.hasExpiredAlbum=false;
            RefreshEvents();
            Assert(Live.hasExpiredAlbum && !CanCollect && Live.owned==1,"retain expired album");
            w.endTime=DateTime.UtcNow.AddDays(1).ToString("o");
            RefreshEvents();
            Assert(!Live.hasExpiredAlbum && CanCollect && Live.owned==1,"same season extended");
            w.startTime=oldStart;w.endTime=oldEnd;
            Live.dropSeasonId++;
            Assert(!AlbumWindow(w.Start),"older config");
            Live.dropSeasonId--;
            Rules.showPreviewEvents=preview;
            Live.pendingDraws=new List<PendingAlbumPack>{
                new PendingAlbumPack{id="Normal",cards=new[]{0},bonuses=new[]{0}},
                new PendingAlbumPack{id="Normal",cards=new[]{100},bonuses=new[]{0}}};
            SaveEvents();InitEvents();
            Assert(Live.pendingDraws.Count==1 && Live.owned==1,"discard malformed");
            var draw=Live.pendingDraws[0];
            string pendingSnapshot=CreateAlbumSnapshot();
            Assert(!TryApplyAlbumSnapshot(pendingSnapshot,pendingSnapshot) && Live.pendingDraws[0]==draw,"sync during reveal");
            InitEvents();
            Assert(!CompleteReveal(draw) && CompleteReveal(Live.pendingDraws[0]) && !HasCardPresentation,"single replay");
            AcknowledgeAlbumTutorial();InitEvents();
            Assert(Live.albumTutorial,"tutorial restore");
            Live.altitude=7;
            string local=CreateAlbumSnapshot();
            var remote=JsonUtility.FromJson<AlbumSnapshot>(local);
            remote.schemaVersion=5;
            Assert(!TryApplyAlbumSnapshot(JsonUtility.ToJson(remote),local),"schema");
            remote.schemaVersion=4;remote.state.owned=3;remote.state.tokens=14;
            remote.state.serverRevision=-1;
            Assert(!TryApplyAlbumSnapshot(JsonUtility.ToJson(remote),local),"server rollback");
            remote.state.serverRevision=1;
            string payload=JsonUtility.ToJson(remote);
            Assert(!ApplyAlbumDelivery(payload,local,24),"paid pack absent");
            Assert(ApplyAlbumDelivery(payload,local,0),"snapshot import");
            Assert(!ApplyAlbumDelivery(payload,CreateAlbumSnapshot(),0),"duplicate revision");
            Debug.Log("ALBUM_DELIVERY_GUARDS_OK");
            Assert(Live.owned==3 && Live.tokens==14 && Live.altitude==7,"values "+Live.owned+" "+Live.tokens+" "+Live.altitude);
            Assert(!TryApplyAlbumSnapshot(payload,local),"snapshot conflict");
            var balances=AlbumBalances();
            var target=(int[])balances.Clone();target[0]+=10;target[1]++;
            Live.owned=511;
            var tx=new AlbumClaim{season=w.season,oldSets=0,sets=1,before=balances,target=target,
                oldExpiry=doubleSpeedExpiryTicks,expiry=doubleSpeedExpiryTicks};
            string pending=JsonUtility.ToJson(tx);
            PlayerPrefs.SetString(AlbumJournalKey,pending);
            SetGold(target[0]);SaveEvents();InitEvents();
            Assert(gold==target[0] && BoosterUses(BoosterKind.Slot)==target[1] && Live.sets==1,"partial payout");
            PlayerPrefs.SetString(AlbumJournalKey,pending);InitEvents();
            Assert(gold==target[0] && BoosterUses(BoosterKind.Slot)==target[1] && !PlayerPrefs.HasKey(AlbumJournalKey),"idempotent payout");
            // Simulate termination after the wallet write but before the Ufo and frame writes.
            Live.owned=(1L<<54)-1;Live.sets=63;Live.albumPrize=false;
            var preFinal=AlbumBalances();
            var finalTarget=(int[])preFinal.Clone();
            finalTarget[0]+=6000;finalTarget[3]+=6;
            var interrupted=new AlbumClaim{season=w.season,oldSets=63,sets=63,final=true,cosmetics=1<<12,
                before=preFinal,target=finalTarget,oldExpiry=doubleSpeedExpiryTicks,expiry=doubleSpeedExpiryTicks};
            string finalJournal=JsonUtility.ToJson(interrupted);
            SaveEvents();
            PlayerPrefs.SetString(AlbumJournalKey,finalJournal);
            SetGold(finalTarget[0]);
            InitEvents();
            Assert(Live.albumPrize && Live.HasCosmetic(12) && Live.sets==63 && gold==finalTarget[0] &&
                AlbumBalances()[3]==finalTarget[3] && !PlayerPrefs.HasKey(AlbumJournalKey),"final recovery");
            PlayerPrefs.SetString(AlbumJournalKey,finalJournal);
            InitEvents();
            Assert(!ClaimFinalAlbum() && gold==finalTarget[0] && AlbumBalances()[3]==finalTarget[3] &&
                !PlayerPrefs.HasKey(AlbumJournalKey),"final journal replay");
            Debug.Log("ALBUM_FINAL_PARTIAL_RECOVERY_OK");
            PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Ufo),preFinal[3]);
            SetGold(balances[0]);PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Slot),balances[1]);
            Live=prior;SaveEvents();
            Debug.Log("ALBUM_RECOVERY_OK");
        }
        // Tests set fields directly; a restart must see the same profile as the UI.
        internal void PersistQaFixture()
        {
            PlayerPrefs.SetInt("FLow.Level",levelNumber);
            PlayerPrefs.SetInt(ProgressKey,highestLevel);
            PlayerPrefs.SetInt(GoldKey,gold);
            SaveEvents();
        }
        void CheckSpinMigration()
        {
            void Require(bool ok,string label)
            {
                if(!ok)throw new Exception("Spin migration "+label);
            }
            var wheel=Schedule.spin;
            var entries=wheel.pools[0].entries;
            var original=JsonUtility.ToJson(Live);
            var saved=Live;
            int oldRevision=Schedule.spinContentRevision;
            string oldId=entries[0].id;
            int oldAmount=entries[0].amount;
            int oldPrice=wheel.prices[0];
            var originalEntries=(LiveSchedule.SpinEntry[])entries.Clone();
            try
            {
                int states=0;
                for(int p=0;p<4;p++)
                {
                    int reachable=0;
                    for(int mask=0;mask<4096;mask++)
                        if(ReachableSpinMask(wheel.pools[p],mask))reachable++;
                    Require(reachable==(p==3?270:43),"reachable masks");
                    states+=reachable;
                }
                Debug.Log("LUCKY_SPIN_MASKS_OK "+states+" / 16384");
                var legacy=new LiveProgress{spinMask=2,spins=1,spinRevision=1};
                Require(TryPrepareLuckySpin(legacy) && legacy.spinStock[1]==0,"legacy mask");
                for(int i=0;i<4;i++)
                    Require(legacy.spinLayouts[i].configHash==OriginalSpinHashes[i],"native fields "+i);
                var malformed=new LiveProgress{spinMask=1,spins=1};
                Require(!TryPrepareLuckySpin(malformed),"unreachable mask");
                legacy.spinStock[1]=1;
                Require(!TryPrepareLuckySpin(legacy),"stock mismatch");
                legacy.spinStock[1]=0;
                legacy.spinHistory=new List<SpinRecord>{new SpinRecord{
                    requestId="saved",rewardPoolId="1",selectedEntryId="2",slot=1,cost=50,
                    activeRewardPoolIdAfter="1",sourceSubPoolId=1,
                    orderedRemainingEntryIdsBeforeSpin=Array.ConvertAll(entries,e=>e.id)}};
                Live=legacy;
                (entries[0],entries[1])=(entries[1],entries[0]);
                Require(TryPrepareLuckySpin(Live) && Live.spinMask==1 && Live.spinStock[0]==0 &&
                    Live.spinStock[1]==1 && Live.spinHistory[0].slot==0,"reorder");
                Require(TryGetSpinResult("saved",out var copy) && copy.slot==0 && copy.selectedEntryId=="2","replay by ID");
                Require(TryPrepareLuckySpin(Live) && Live.spinMask==1,"stable reload");
                Array.Copy(originalEntries,entries,12);
                Require(TryPrepareLuckySpin(Live) && Live.spinMask==2,"reverse reorder");
                string unchanged=JsonUtility.ToJson(Live);
                entries[0].amount++;
                Require(!TryPrepareLuckySpin(Live) && !TryGetSpinResult("saved",out _),"reward changed");
                entries[0].amount=oldAmount;
                entries[0].id=entries[1].id;
                Require(!TryPrepareLuckySpin(Live),"duplicate entry");
                entries[0].id=oldId;
                wheel.prices[0]++;
                Require(!TryPrepareLuckySpin(Live),"price changed");
                wheel.prices[0]=oldPrice;
                Schedule.spinContentRevision++;
                Require(!TryPrepareLuckySpin(Live),"revision changed");
                Require(unchanged==JsonUtility.ToJson(Live),"failed migration changed data");
                Schedule.spinContentRevision=oldRevision;
                Live.spinHistory[0].selectedEntryId="4";
                Require(!TryPrepareLuckySpin(Live),"history contradicts stock");
                Live.spinHistory[0].selectedEntryId="2";
                Live.spinRevision=2;
                Live.spinHistory.Add(null);
                Require(!TryPrepareLuckySpin(Live),"null history");
                Debug.Log("LUCKY_SPIN_SCHEMA_OK");
            }
            finally
            {
                Array.Copy(originalEntries,entries,12);
                entries[0].amount=oldAmount;
                entries[0].id=oldId;
                wheel.prices[0]=oldPrice;
                Schedule.spinContentRevision=oldRevision;
                Live=saved;
                Require(original==JsonUtility.ToJson(Live),"fixture leaked");
            }
        }

        bool failSpinGrant,interruptSpinAfterDebit;
        void VerifyProgress()
        {
            void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
            highestLevel=19;
            Check(!CanClimb && !CanCollect && !CanRace,"Before unlock");
            highestLevel=41;
            Check(!CanClimb && CanCollect && !CanRace,"Album threshold");
            highestLevel=47;
            Check(!CanClimb,"Climb locked");
            highestLevel=48;
            Check(CanClimb && CanCollect && !CanRace,"Unlock");
            highestLevel=60;
            Check(!CanRace,"Rush locked at 60");
            highestLevel=61;
            Check(CanRace,"Rush unlocked at 61");
            RefreshEvents();
            Check(Schedule.steps.Length==10 && Schedule.cards.Length==54,"Data");
            VerifyAlbumRecovery();
            VerifyAlbumLifecycle();
            ui.CheckScreens();
            VerifySettingsAndRecovery();
            Check(FlowUI.TreeContactTime(1,1,1)==0 && FlowUI.TreeContactTime(0,100,100)==.4f &&
                Mathf.Abs(FlowUI.TreeContactTime(0,100,25)-.2f)<.00003f,"Tree contact curve");
            {
                string treeContactsPath = RequireAuditVector("TreeContacts.tsv");
                int cases=0;
                float largest=0;
                foreach(var row in System.IO.File.ReadLines(treeContactsPath))
                {
                    var values=Array.ConvertAll(row.Split('\t'),s=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture));
                    float actual=FlowUI.TreeContactTime(values[0],values[1],values[2]);
                    largest=Mathf.Max(largest,Mathf.Abs(values[3]-actual));
                    cases++;
                }
                Check(cases==1006 && largest<=.4f/16384+.000001f,"ARM tree contact "+largest);
                Debug.Log($"TREE_CONTACT_ARM_OK {cases} maxError={largest}");
            }
            VerifyClimb();
            VerifyGacha();
            VerifyArmWeights();
            VerifyArmDrop();
            VerifyArmSelection();
            VerifyArmRandom();
            VerifyGachaReplays();
            VerifyGachaReplays(true);
            int savedLevel=levelNumber;
            var savedProgress=Live;
            Live=new LiveProgress();
            PrepareCardDrop(51,99);
            Check(Live.dropReady,"First try 100%");
            PrepareCardDrop(51,60);
            Check(!Live.dropReady && Live.dropBanned,"Second attempt ban");
            PrepareCardDrop(51,0);
            Check(!Live.dropReady,"Ban persists");
            PrepareCardDrop(52,99);
            PrepareCardDrop(52,59);
            Check(Live.dropReady && Live.dropTimes==2,"Second attempt 60%");
            PrepareCardDrop(52,25);
            Check(!Live.dropReady && !Live.dropBanned,"Third attempt threshold");
            PrepareCardDrop(52,10);
            Check(!Live.dropReady,"Fallback threshold");
            PrepareCardDrop(52,9);
            Check(Live.dropReady && Live.dropTimes==3,"Fallback 10%");
            PrepareCardDrop(52,0);
            Check(!Live.dropReady,"Maximum three");
            Live.cardMisses=new[]{1,2,0,0,0,0};
            Check(DueSet()==1,"Guarantee tie by miss count");
            int forced=DrawLevelCard();
            Check(forced/9==1 && Live.Has(forced) && Live.cardMisses[1]==0 && Live.cardMisses[0]==2,"Forced new card");
            for(int j=0;j<500;j++)
            {
                int card=DrawLevelCard();
                Check(card>=0 && Schedule.cards[card].stars<=3,"Level rarity");
            }
            Check(Live.Count()==51 && DueSet()==-1,"Eligible collection complete");
            Live=savedProgress;
            Check(Schedule.cannon.speed==30 && Rules.rushSeconds==86400 && Rules.retrySeconds==900 && Rules.rushTables.Length==3 && Rules.rushWins==6 && Rules.rushFund==10000,"Original settings");
            RaceAction();
            for(int i=0;i<Rules.rushWins;i++)
            {
                levelNumber=savedLevel+i;
                BeginAttempt();
                BeginAttempt();
                Check(Live.dropAttempts==1 && Live.dropReady,"Prepare only once");
                EndAttempt(true);
                int balance=Live.tokens;
                long owned=Live.owned;
                EndAttempt(true);
                Check(VictoryCard>=0 && Live.tokens==balance && Live.owned==owned,"Claim only once");
                Check(Live.hasLevelPassed && Live.rush==i,"Wait for jump");
                ProcessRaceResult(EventNow);
                FinishRacePresentation(Live,Live.rushEnd,Live.raceFrom,Live.raceBeforeMask);
            }
            levelNumber=savedLevel;
            Check(Live.rushPrize && Live.altitude==6 && Live.packs==0,"Win sequence");
            int start=gold;
            int[] prizes={833,769,714};
            int expectedRush=prizes[Live.raceTableId-1];
            int passCount=FoodRushPassCount;
            Check(passCount>=1 && Live.rushState==FoodRushState.Win,"Rush win counter");
            MarkRaceShown(); MarkRaceShown(); RaceAction();
            Check(gold==start+expectedRush && !Live.joined && Live.racePaid,"Race grant");
            Check(FoodRushPassCount==passCount,"Rush no extra count for claiming");
            Live.rushEnd=EventNow-1;
            RaceAction();
            Check(Live.raceExpired && !Live.joined,"Wait for reinitialization");
            InitEvents();RaceAction();
            BeginAttempt(); EndAttempt(true); MarkRaceShown();
            FinishRacePresentation(Live,Live.rushEnd,Live.raceFrom,Live.raceBeforeMask);
            BeginAttempt(); EndAttempt(false);
            Check(Live.joined && Live.hasLevelFailed && Live.retryAt==0 && Live.rush==1,"Wait for fail popup");
            InitEvents();
            Check(Live.hasLevelFailed && Live.retryAt==0,"Resume pending loss");
            MarkRaceShown();
            Check(!Live.joined && Live.retryAt>EventNow && Live.altitude==5,"Loss");
            Check(VictoryCard<0,"No drop on loss");
            Check(Live.rush==0 && Math.Abs(Live.retryAt-EventNow-900)<=1,"Race cooldown");
            long end=Live.rushEnd;
            RaceAction();
            Check(!Live.joined,"Retry blocked");
            RefreshRace(Live.retryAt);
            Check(Live.rushEnd==end && Live.retryAt==0,"Retry preserves deadline");
            var raceSave=Live;
            int[][] rows={new[]{100,80,68,54,41,27,12},new[]{100,87,74,59,44,29,13},new[]{100,94,80,64,48,31,14}};
            for(int index=0;index<3;index++)
            {
                Live=new LiveProgress();
                RefreshEvents();
                Check(Math.Abs(Live.rushEnd-EventNow-86400)<=1,"Ready time");
                MarkRaceShown();
                Check(Math.Abs(Live.remindAt-EventNow-28800)<=1 && !RaceReminderDue(Live.remindAt-1) &&
                    RaceReminderDue(Live.remindAt)==(RaceDifficulty==0),"Reminder");
                Live.rushEnd-=300;
                end=Live.rushEnd;
                Live.raceTableId=index+1;
                RaceAction();
                Check(Live.rushEnd==end && Live.joined && RaceRemaining==100,"Join deadline");
                for(int win=1;win<=6;win++)
                {
                    BeginAttempt();EndAttempt(true);
                    if(win==3)InitEvents();
                    Check(Live.rush==win-1 && Live.hasLevelPassed,"Deferred win");
                    int priorMask=RushAliveMask;
                    ProcessRaceResult(EventNow);
                    Check((RushAliveMask&priorMask)==RushAliveMask && Live.raceBeforeMask==priorMask &&
                        Array.FindAll(Live.playerGraphicDatas,x=>!x.isFailed).Length==RushGraphicCounts[win],"Roster survivors");
                    int selected=RushAliveMask;
                    if(win==3)InitEvents();
                    ProcessRaceResult(EventNow);
                    Check(selected==RushAliveMask && Live.rush==win,"No second draw");
                    FinishRacePresentation(Live,Live.rushEnd,Live.raceFrom,Live.raceBeforeMask);
                    Check(Live.raceTableId==index+1 && RaceRemaining==rows[index][win],"Remaining "+index+"/"+win);
                }
                int balance=gold;
                InitEvents();MarkRaceShown();InitEvents();MarkRaceShown();
                Check(gold==balance+prizes[index] && Live.racePaid,"Split reward "+index);
            }
            Live=raceSave;
            RaceAction();BeginAttempt();Live.rushEnd=EventNow-1;EndAttempt(true);
            Check(Live.raceExpired && !Live.joined && Live.rush==0 && Live.retryAt==0,"Expiry during play");
            InitEvents();Check(!Live.raceExpired && Live.rushEnd>EventNow,"New window");
            Debug.Log("RUSH_CHECKS_OK 833 769 714");
            var rushProfile=Live;
            int originalNumber=levelNumber;
            try
            {
                const long stamp=1900000000;
                Live=LiveProgress.Decode("{\"joined\":true,\"rushEnd\":1900000100,\"rush\":3,\"raceTableId\":2}");
                LoadOrInitRace(stamp);
                Check(Live.joined && Live.rush==3 && Live.raceTableId==2,"Legacy Rush joined");
                Live=LiveProgress.Decode("{\"raceExpired\":true,\"rushEnd\":1899999999}");
                LoadOrInitRace(stamp);
                Check(Live.rushState==FoodRushState.ReadyToJoin && Live.rushEnd==stamp+86400,"Legacy Rush expired");
                Live=new LiveProgress();
                Check(Live.rushState==FoodRushState.Deactive && RefreshRace(stamp),"Deactive unlock");
                levelNumber=63;
                Check(RaceDifficulty==1 && !RaceReminderDue(stamp),"No tutorial on hard");
                levelNumber=72;
                Check(RaceDifficulty==2 && !RaceReminderDue(stamp),"No invitation on extreme");
                levelNumber=61;
                Check(RaceReminderDue(stamp),"Normal invitation");
                Live.remindAt=stamp+28800;
                Check(!RaceReminderDue(stamp+28799) && RaceReminderDue(stamp+28800),"Reminder boundary");
                foreach(var state in new[]{FoodRushState.ReadyToJoin,FoodRushState.Joined,FoodRushState.Win})
                {
                    PrepareRace(stamp);
                    Live.rushState=state;
                    Check(!RefreshRace(stamp-1) && Live.rushState==state,"Before expiry "+state);
                    Check(RefreshRace(stamp) && Live.raceExpired && !RefreshRace(stamp+1),"At expiry "+state);
                    LoadOrInitRace(stamp+2);
                    Check(Live.rushState==FoodRushState.ReadyToJoin && Live.rushEnd==stamp+86402,"Restart "+state);
                }
                PrepareRace(stamp);
                Live.rushState=FoodRushState.Failed;
                Live.retryAt=stamp+50;
                Check(!RefreshRace(stamp) && Live.rushState==FoodRushState.Failed,"Cooldown wins over expiry");
                Check(RefreshRace(stamp+50) && Live.rushEnd==stamp && Live.rushState==FoodRushState.ReadyToJoin,"Retry old anchor");
                Check(RefreshRace(stamp+51) && Live.raceExpired,"Retry expiry next tick");
                var date=new DateTime(2026,12,30);
                Check(RushAlertTime(date.AddHours(21),DateTime.MinValue)==date.AddDays(1).AddHours(7),"Quiet start");
                Check(RushAlertTime(date.AddHours(6),DateTime.MinValue)==date.AddHours(7),"Quiet end");
                Check(RushAlertTime(date.AddHours(9),date.AddHours(8))==date.AddHours(16),"Notification spacing");
                foreach(FoodRushState st in Enum.GetValues(typeof(FoodRushState)))
                {
                    string key=RushAlertKey(st,61,61,3601,3600);
                    Check(key==(st==FoodRushState.ReadyToJoin?"food_rush_ready_to_join":st==FoodRushState.Joined?"food_rush_ending_soon":null),"Alert "+st);
                    Check(RushAlertKey(st,60,61,3601,3600)==null && RushAlertKey(st,61,61,3600,3600)==null,"Alert boundary");
                }
                Debug.Log("RUSH_LIFECYCLE_ALERTS_OK");
                PrepareRace(EventNow+86400);
                RaceAction();
                ui.CheckRushExit();
                var beforeGuard=JsonUtility.ToJson(Live);
                Live.inAttempt=Live.raceAttempt=Live.cardAttempt=Live.dropReady=Live.dropAwaitingStart=true;
                Check(!WarnCardExit,"No guard before GameStart");
                StartCardAttempt();
                Live.dropReady=false;
                Check(!WarnCardExit,"No guard on missed roll");
                Live.dropReady=true;
                Check(WarnCardExit,"Card ready after GameStart");
                int attemptsBeforeExit=Live.dropAttempts,dropsBeforeExit=Live.dropTimes;
                ui.CheckCardExit();
                Check(ReadProgress().dropReady,"Preserve drop until settlement");
                EndAttempt(false);
                var afterGuard=ReadProgress();
                Check(!WarnCardExit && !afterGuard.dropReady && afterGuard.dropTimes==dropsBeforeExit &&
                    afterGuard.dropAttempts==attemptsBeforeExit && afterGuard.hasLevelFailed,"Exit commits once");
                Live=JsonUtility.FromJson<LiveProgress>(beforeGuard);
                SaveEvents();
                Debug.Log("CARD_EXIT_GUARD_OK");
                Live.rush=2;
                SelectRushSurvivors(Live.playerGraphicDatas,11,n=>n-1);
                var roster=JsonUtility.ToJson(Live);
                SaveEvents();
                Live=ReadProgress();
                Check(JsonUtility.ToJson(Live)==roster,"Saved rush profile");
                Live.inAttempt=Live.raceAttempt=true;
                EndAttempt(false);
                long lostAt=EventNow;
                Live=ReadProgress();
                Check(Live.hasLevelFailed && Live.retryAt==0 && Live.rush==2,"Preserve failed step");
                ProcessRaceResult(lostAt+120);
                Check(Live.retryAt==lostAt+1020 && Live.rush==0 && Live.raceFrom==2 && Live.racePresenting,"10:02 popup -> 10:17 retry");
                Live=ReadProgress();
                ProcessRaceResult(lostAt+200);
                Check(Live.retryAt==lostAt+1020 && Live.raceBeforeMask==RushAliveMask,"Do not restart cooldown");
                FinishRacePresentation(Live,Live.rushEnd-1,2,Live.raceBeforeMask);
                Check(Live.racePresenting,"Reject stale completion");
                FinishRacePresentation(Live,Live.rushEnd,2,Live.raceBeforeMask);
                Check(!ReadProgress().racePresenting,"Persist presentation");
                Debug.Log("RUSH_EXIT_COOLDOWN_RECOVERY_OK");
                {
                    string rushArmPath = RequireAuditVector("RushArm.tsv");
                    int cases=0;
                    foreach(var row in System.IO.File.ReadLines(rushArmPath))
                    {
                        int[] values=Array.ConvertAll(row.Split(' '),int.Parse);
                        if(values[0]==13)CreateRushRoster();
                        int cursor=2,previousMask=RushAliveMask;
                        SelectRushSurvivors(Live.playerGraphicDatas,values[0],limit=>{
                            int slot=values[cursor++];
                            Check(slot>=0 && slot<limit,"Random.Range bound");
                            return slot;
                        });
                        Check(RushAliveMask==values[1] && (RushAliveMask&previousMask)==RushAliveMask &&
                            cursor==values.Length && (RushAliveMask&1)==1,"Native survivor list "+cases);
                        cases++;
                    }
                    Check(cases==384,"Missing Rush vectors");
                    Debug.Log("RUSH_ARM_ROSTER_OK "+cases);
                }
            }
            finally{Live=rushProfile;levelNumber=originalNumber;SaveEvents();}
            var beforeCatalog=Live;
            Live=new LiveProgress{dropSeasonId=Schedule.cardCollectionLiveOps.season};
            string[] expectedPacks={"BasicPack","RarePack","EpicPack","SpecialPack"};
            for(int type=53;type<=56;type++)
                for(int index=1;index<=4;index++)
                    GrantPrizes(new[]{new Prize(type,index)});
            InitEvents();
            Check(Live.packs==16 && Live.pendingPacks.Count==16,"Reward count");
            for(int j=0;j<16;j++){
                var catalogEntry=Live.pendingPacks[j];
                Check(catalogEntry.id==expectedPacks[j%4] && catalogEntry.cards.Length==2+j%4 &&
                    Schedule.cards[catalogEntry.cards[0]].stars==1+j%4,"Catalog index "+j);
            }
            Check(!PreviewCardProduct(23) && !PreviewCardProduct(28),"Reject unknown products");
            for(int key=24;key<=27;key++)
                Check(PreviewCardProduct(key) && PreviewCardProduct(key),"Repeatable product "+key);
            InitEvents();
            Check(Live.packs==24 && Live.pendingPacks.Count==24,"Product count");
            for(int j=16;j<24;j++)
                Check(Live.pendingPacks[j].id==expectedPacks[(j-16)/2],"Product pack "+j);
            Debug.Log("CARD_PRODUCTS_OK 8");
            Live=beforeCatalog;
            SaveEvents();
            Debug.Log("CARD_REWARD_CATALOG_OK 16");
            GrantAlbumPack("RarePack");
            GrantAlbumPack("RarePack");
            SaveEvents();
            Debug.Log("CARD_DROP_CHECKS_OK");
            Check(Live.pendingPacks.Count==2 && Live.packs==2 && Live.Count()>0,"Grant before reveal");
            int grantedTokens=Live.tokens;
            long grantedOwned=Live.owned;
            string committed=JsonUtility.ToJson(Live.pendingPacks[0]);
            string second=JsonUtility.ToJson(Live.pendingPacks[1]);
            InitEvents();
            Check(OpenEventPack()>=0 && JsonUtility.ToJson(OpenedPack)==committed &&
                Live.owned==grantedOwned && Live.tokens==grantedTokens && Live.packs==1,"First pending receipt");
            InitEvents();
            Check(OpenEventPack()>=0 && JsonUtility.ToJson(OpenedPack)==committed && Live.packs==1 &&
                CompleteReveal(OpenedPack) && !CompleteReveal(OpenedPack),"Resume interrupted pack once");
            InitEvents();
            Check(OpenEventPack()>=0 && JsonUtility.ToJson(OpenedPack)==second && CompleteReveal(OpenedPack) &&
                Live.owned==grantedOwned && Live.tokens==grantedTokens && Live.packs==0 && OpenEventPack()<0,
                "Pending receipt recovery");
            var originalRandom=UnityEngine.Random.state;
            UnityEngine.Random.InitState(6804);
            for(int tier=0;tier<4;tier++)
            {
                var def=packCatalog.packs[tier];
                for(int n=0;n<512;n++)
                {
                    var test=new LiveProgress {owned=n%2==1?(1L<<54)-1:0};
                    var sample=ResolveAlbumPack(def.id,test);
                    Check(sample.cards.Length==tier+2 && Schedule.cards[sample.cards[0]].stars==tier+1,"Guaranteed first slot");
                    int sum=0;
                    for(int j=0;j<sample.cards.Length;j++)
                    {
                        int c=sample.cards[j];
                        Check(def.slots[j].rarities[Schedule.cards[c].stars-1]>0 && def.slots[j].sets[c/9].weight>0,"Eligible card");
                        if(n%2==1)Check(sample.bonuses[j]==Schedule.DuplicateTickets(c),"Full album conversion");
                        sum+=sample.bonuses[j];
                    }
                    Check(test.tokens==sum,"Pack total");
                }
            }
            UnityEngine.Random.state=originalRandom;
            Debug.Log("PACK_CHECKS_OK 2048");
            ui.CheckReveal();
            CheckSpinMigration();
            Live.tokens=SpinPrice-1;
            Check(SpinEvent()==-1,"Insufficient tickets");
            ui.CheckLowTickets();
            Check(SpinSeed("0123456789abcdef0123456789abcdef")==8821948889125342940UL,"Stream seed");
            Check(SpinSample(0,ulong.MaxValue)==0xe220a8397b1dcdafUL,"SplitMix64 vector");
            var custom=new LiveSchedule.Pool {order=new[]{1,2}, entries=new[] {
                new LiveSchedule.SpinEntry{group=1,enabled=0,weight=200},
                new LiveSchedule.SpinEntry{group=1,enabled=1,weight=1},
                new LiveSchedule.SpinEntry{group=1,enabled=1,weight=3},
                new LiveSchedule.SpinEntry{group=2,enabled=1,weight=100} } };
            int hits=0;
            for(int n=0;n<4096;n++)
            {
                int picked=PickSpin(custom,new[]{1,2,1,1},n.ToString());
                Check(picked==1 || picked==2,"Active group filtering");
                if(picked==2)hits++;
            }
            Check(hits>2900 && hits<3250,"Weighted sampling");
            var expected=new[]{10,30,80,200};
            var scratch=new LiveProgress();
            for(int c=0;c<54;c++)
            {
                int amount=Schedule.DuplicateTickets(c);
                Check(amount==expected[Schedule.cards[c].stars-1] && scratch.Collect(c,amount)==0,"New card");
                int before=scratch.tokens;
                Check(scratch.Collect(c,amount)==amount && scratch.tokens==before+amount,"Tier payout");
            }
            Live.tokens=20000;
            for(int pool=0;pool<4;pool++)
            {
                var used=new HashSet<int>();
                for(int i=0;i<12;i++)
                {
                    Check(SpinPrice==50*(i+1) && Live.spinPool==pool,"Price and pool");
                    string id=pool+"-"+i;
                    if(pool==0 && (i==8 || i==11))
                    {
                        var expectedState=JsonUtility.FromJson<LiveProgress>(JsonUtility.ToJson(Live));
                        expectedState.tokens-=SpinPrice;
                        int cash=gold,debit=-1;
                        failSpinGrant=true;
                        int failed;
                        try {failed=SpinEvent("fail-"+id,amount=>debit=amount);}
                        finally {failSpinGrant=false;}
                        Check(failed<0 && debit==expectedState.tokens && gold==cash &&
                              JsonUtility.ToJson(Live)==JsonUtility.ToJson(expectedState) &&
                              !PlayerPrefs.HasKey(SpinKey),"Grant rollback "+id);
                        InitEvents();
                        Check(Live.tokens==debit && Live.spins==i && Live.spinPool==pool,"Debit survives rollback");
                        Debug.Log("LUCKY_DEBIT_ROLLBACK_OK "+id);
                        if(i==8)
                        {
                            interruptSpinAfterDebit=true;
                            try {Check(SpinEvent(id)==-1 && HasSpinJournal,"Interrupt coin payout");}
                            finally {interruptSpinAfterDebit=false;}
                            SetGold(cash+7);
                            Check(!RecoverSpin() && HasSpinJournal && gold==cash+7,"Coin wallet conflict");
                            SetGold(cash);
                            Check(RecoverSpin() && gold==cash+1000 && !HasSpinJournal && HasSpinPopup,"Resume coin payout");
                            Check(FinishSpinPopup(id),"Confirm simulated coin receipt");
                        }
                    }
                    if(pool==1 && i==5)
                        for(int card=36;card<45;card++)Live.owned|=1L<<card;
                    if(pool==1 && i==5)
                    {
                        int beforeDebit=Live.tokens;
                        long beforeRevision=Live.spinRevision;
                        int price=SpinPrice;
                        interruptSpinAfterDebit=true;
                        try {Check(SpinEvent(id)==-1 && Live.tokens==beforeDebit-price &&
                            Live.spinRevision==beforeRevision && PlayerPrefs.HasKey(SpinKey),"Interrupted after debit");}
                        finally {interruptSpinAfterDebit=false;}
                        string raw=PlayerPrefs.GetString(SpinKey);
                        Check(raw==PlayerPrefs.GetString(SpinMirror),"Journal mirror");
                        PlayerPrefs.SetString(SpinKey,"{");
                        PlayerPrefs.SetString(SpinMirror,"{}");
                        InitEvents();
                        Check(HasSpinJournal && SpinRecoveryIssue!=null && Live.spinRevision==beforeRevision &&
                            Live.tokens==beforeDebit-price,"Malformed journal blocks");
                        PlayerPrefs.SetString(SpinMirror,raw);
                        var damaged=JsonUtility.FromJson<SpinEnvelope>(raw);
                        damaged.checksum="invalid";
                        PlayerPrefs.SetString(SpinKey,JsonUtility.ToJson(damaged));
                        Live.tokens++;
                        Check(!RecoverSpin() && HasSpinJournal && Live.tokens==beforeDebit-price+1,"Balance preserved");
                        Live.tokens--;
                        Live.spinRevision+=2;
                        Check(!RecoverSpin() && HasSpinJournal && Live.spinRevision==beforeRevision+2,"Revision preserved");
                        Live.spinRevision-=2;
                        Live.dropSeasonId++;
                        Check(!RecoverSpin() && HasSpinJournal,"Season mismatch");
                        Live.dropSeasonId--;
                        Schedule.spinContentRevision++;
                        Check(!RecoverSpin() && HasSpinJournal,"Config mismatch");
                        Schedule.spinContentRevision--;
                        int oldSeason=Schedule.cardCollectionLiveOps.season;
                        Schedule.cardCollectionLiveOps.season++;
                        Live.tokens++;
                        RefreshAlbumSeason(EventNow);
                        Check(HasSpinJournal && Live.dropSeasonId==oldSeason,"Block new season during conflict");
                        Live.tokens--;
                        Schedule.cardCollectionLiveOps.season=oldSeason;
                        Live.altitude=17;
                        SaveEvents();
                        InitEvents();
                        Check(Live.altitude==17 && !HasSpinJournal && HasSpinPopup,"Mirror restored safely");
                        InitEvents();
                        var recovered=Live.spinHistory[Live.spinHistory.Count-1];
                        Check(recovered.requestId==id && Live.spinRevision==beforeRevision+1 &&
                            recovered.duplicateTickets>0 && Live.tokens==beforeDebit-price+recovered.duplicateTickets &&
                            !PlayerPrefs.HasKey(SpinKey),"Recover debit exactly once");
                        Check(!FinishSpinPopup("stale") && HasSpinPopup,"Stale popup callback");
                        Schedule.spinContentRevision++;
                        Check(ReadSpinPopup(out var oldReceipt,out _) && oldReceipt.requestId==id &&
                            !TryPrepareLuckySpin(Live),"Historical receipt");
                        Schedule.spinContentRevision--;
                        ui.ResumeSpinForCheck();
                        InitEvents();
                        Check(!HasSpinPopup && Live.spinRevision==beforeRevision+1,"Recovered popup exactly once");
                        int balanceAfter=Live.tokens;
                        PlayerPrefs.SetString(SpinMirror,raw);
                        Schedule.spinContentRevision++;
                        Check(RecoverSpin() && !HasSpinJournal && TryGetSpinResult(id,out var archived) &&
                            archived.slot==-1 && archived.receipt==recovered.receipt && SpinEvent(id)<0 &&
                            Live.tokens==balanceAfter && !HasSpinPopup,"Archived result cannot grant twice");
                        Schedule.spinContentRevision--;
                        Debug.Log("LUCKY_SPIN_ARCHIVE_OK");
                        Debug.Log("LUCKY_SPIN_RECOVERY_OK");
                        Debug.Log("LUCKY_DEBIT_RECOVERED_OK");
                    }
                    if(i==11 || pool==0 && (i==5 || i==8) || pool==1 && i==5)ui.ShowSpinForCheck();
                    int slot=pool==0 && i==0 ? ui.ClickSpinForCheck(out id) : SpinEvent(id);
                    if(i==11 || pool==0 && (i==5 || i==8) || pool==1 && i==5)
                        ui.CheckSpinPath(Schedule.spin.pools[pool],Live.spinHistory[Live.spinHistory.Count-1]);
                    if(pool==1 && i==5 && Live.spinHistory[Live.spinHistory.Count-1].duplicateTickets!=Schedule.DuplicateTickets(Schedule.spin.pools[pool].entries[slot].card-1))
                        throw new Exception("Duplicate ticket conversion");
                    Check(TryGetSpinResult(id,out var copy) && copy.slot==slot &&
                        copy.rewardPoolId==Schedule.spin.pools[pool].id &&
                        copy.presentationMode==(i==11 ? SpinPresentation.ImmediateReceive : SpinPresentation.TraverseAndLand),
                        "Replay presentation");
                    copy.orderedRemainingEntryIdsBeforeSpin[0]=null;
                    Check(Live.spinHistory[Live.spinHistory.Count-1].orderedRemainingEntryIdsBeforeSpin[0]!=null,"Independent replay");
                    int tickets=Live.tokens, balance=gold;
                    long revision=Live.spinRevision;
                    Check(SpinEvent(id)==slot && Live.tokens==tickets && gold==balance &&
                        Live.spinRevision==revision,"Replay must not debit or pay twice");
                    if(i==8 && pool<3)Check(Schedule.spin.pools[pool].entries[slot].amount==1000+500*pool,"Fixed gold");
                    if(HasSpinPopup)Check(FinishSpinPopup(id),"Acknowledge simulated spin");
                    Check(slot>=0 && used.Add(slot),"Spin stock");
                }
                Check(Live.spinMask==0 && Live.spins==0,"Stock reset");
            }
            Check(Live.spinCycle==1 && Live.spinHistory.Count==20 && Live.spinHistory[0].requestId=="2-4","History trim");
            var pending=new SpinJournal{type=1,beforeBalance=gold,targetBalance=gold+100,
                expectedRevision=Live.spinRevision,after=JsonUtility.FromJson<LiveProgress>(JsonUtility.ToJson(Live))};
            pending.after.spinRevision++;
            pending.after.tokens-=50;
            int target=pending.targetBalance;
            PlayerPrefs.SetString(SpinKey,JsonUtility.ToJson(pending));
            SetGold(target);
            InitEvents();
            Check(gold==target && Live.spinRevision==49 && !PlayerPrefs.HasKey(SpinKey),"Interrupted payout");
            Check(!ApplySpin(pending) && gold==target,"Revision guard");
            Check(Live.Count()>=27,"Wheel card mapping");
            Live.tokens=120;
            for(int i=0;i<54;i++) Live.Collect(i,1);
            while(Live.pendingDraws?.Count>0)Check(CompleteReveal(Live.pendingDraws[0]),"Draw queue");
            while(OpenEventPack()>=0)Check(CompleteReveal(OpenedPack),"Pack queue");
            int albumGoldBefore=gold;
            var oldUses=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            var oldExpiry=Math.Max(DateTime.UtcNow.Ticks,doubleSpeedExpiryTicks);
            Check(!ClaimFinalAlbum() && !ClaimAlbum(5),"Reject out-of-order rewards");
            for(int i=0;i<6;i++){
                Check(NextAlbumReward()==i,"Set order "+i);
                if(i==5)ui.CheckAlbumPopup(i,true);
                else Check(ClaimAlbum(i),"Set grant");
                Check(!ClaimAlbum(i) && !Live.albumPrize && Live.HasCosmetic(11)==(i>=3) &&
                    !Live.HasCosmetic(12) && Live.HasCosmetic(26)==(i==5),"Cosmetic gate "+i);
            }
            Check(gold==albumGoldBefore+7000 && Live.sets==63 && !ReadProgress().albumPrize,"Independent set reward");
            InitEvents();
            Check(NextAlbumReward()==FinalAlbumReward,"Recover final after all sets");
            Live.pendingDraws=new List<PendingAlbumPack>{new PendingAlbumPack{id="Normal",cards=new[]{1},bonuses=new[]{0}}};
            Check(NextAlbumReward()<0 && !ClaimFinalAlbum(),"Draw blocks final");
            Live.pendingDraws.Clear();
            Live.revealingPack=true;
            Check(NextAlbumReward()<0 && !ClaimFinalAlbum(),"Pack blocks final");
            Live.revealingPack=false;
            ui.CheckAlbumPopup(FinalAlbumReward,false);
            InitEvents();
            Check(gold==albumGoldBefore+7000 && !Live.albumPrize,"Close without claim");
            ui.CheckAlbumPopup(FinalAlbumReward,true);
            InitEvents();
            Check(!ClaimFinalAlbum() && NextAlbumReward()==-1 && Live.HasCosmetic(12),"Final once");
            Debug.Log("ALBUM_SEPARATE_REWARDS_OK");
            Check(Live.albumPrize && Live.HasCosmetic(26) && gold==albumGoldBefore+13000,"Album");
            int[] gains={13,15,13,8};
            for(int i=0;i<4;i++)Check(BoosterUses((BoosterKind)i)==oldUses[i]+gains[i],"Album booster "+i);
            Check(doubleSpeedExpiryTicks>=oldExpiry+TimeSpan.FromMinutes(35).Ticks,"Album speed");
            Live.unseenCards=513;MarkSetViewed(0);
            Check(Live.unseenCards==512,"Viewed one topic");
            ui.CheckAlbumSprites();
            Debug.Log("ALBUM_REWARDS_OK 13000");
            // Phase 9: Verify exact 0.68 offer rewards, unlock levels, variants, and Spine assets.
            Check(OfferUnlockLevel(0)==11 && OfferUnlockLevel(1)==11 && OfferUnlockLevel(2)==80 &&
                OfferUnlockLevel(3)==26 && OfferUnlockLevel(4)==50,"Offer unlock levels");
            int offerGold=gold;
            Check(PreviewOffer(0) && !PreviewOffer(0) && gold==offerGold+2000,"StarterPack 0.68");
            int noAdsGold=gold;
            var noAdsBoosters=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            Check(!IsRemoveAds && PreviewOffer(1,0) && !PreviewOffer(1,0) && IsRemoveAds &&
                gold==noAdsGold+2000,"NoAdsPack 0.68");
            for(int i=0;i<4;i++) Check(BoosterUses((BoosterKind)i)==noAdsBoosters[i]+2,"NoAdsPack booster "+i);
            Check(PreviewOffer(2,0) && !PreviewOffer(2,0) &&
                HasUnlimitedSpeedUp && UnlimitedSpeedUpRemaining>=TimeSpan.FromDays(6.9) &&
                EffectiveDoubleSpeedRemaining>=TimeSpan.FromDays(6.9),"SpeedUpPack1 7d");
            int tgGold=gold;
            var tgBoosters=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            Check(PreviewOffer(3,1) && !PreviewOffer(3,1) && Live.HasCosmetic(25) &&
                !ThanksGivingAllAvailable && !PreviewOffer(3,3) &&
                gold==tgGold+2000,"ThanksGiving1 0.68 + All lock");
            Check(PreviewOffer(3,2) && !PreviewOffer(3,2) && !PreviewOffer(3,3) && Live.HasCosmetic(10) &&
                Live.thanksgivingMask==7,"ThanksGiving2 + All lock");
            for(int i=0;i<4;i++) Check(BoosterUses((BoosterKind)i)==tgBoosters[i]+5,"ThanksGiving2 booster "+i);
            int surveyGold=gold;
            Check(!PreviewOffer(4) && PreviewOffer(4,3) && Live.surveyAnswer==3 &&
                gold==surveyGold+1000,"Survey 0.68 (+1000 gold)");
            foreach(var clip in new[]{"OfferStarterIdle","OfferNoAdsIdle","OfferSpeedUpidle","OfferThanksgivingIdle","Frame10Anim"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"Offer spine "+clip);
            Check(Resources.Load<Texture2D>("Flow/Events/bg_avatar_39_thanksgiving_feast")!=null &&
                Resources.Load<Texture2D>("Flow/Events/frame_avatar_13_thanksgiving_feast")!=null,"Thanksgiving cosmetics");
            Debug.Log("OFFERS_068_OK");

            // Commercial Packs & Survey P2 100% Parity Checks (all 39 SKUs, Fake Prices, Coin/Bundles, Fail Offers, 6h Timers, UnlimitedSpeedUp, Survey 0.68).
            Check(CoinPacks068.Length==6 && ShopBundles068.Length==3 && FailOffers068.Length==5,"Catalog sizes");
            Check(OfferFakePriceLabel(0)=="$9.4" && OfferFakePriceLabel(1,0)=="$22" &&
                ShopBundles068[0].FakePrice=="$18" && ShopBundles068[1].FakePrice=="$45" && ShopBundles068[2].FakePrice=="$127","Fake prices 0.68");
            Check(StoreProductId(2,0)=="foodhunt.vgf.speed_up_1" && StoreProductId(2,1)=="foodhunt.vgf.speed_up_2" &&
                StoreProductId(5)=="foodhunt_kitpack_halloween" &&
                StoreProductId(6,1)=="foodhunt_pickone_halloween_1" && StoreProductId(6,2)=="foodhunt_pickone_halloween_2" &&
                StoreProductId(6,3)=="foodhunt_pickone_halloween_3" &&
                StoreProductId(28)=="foodhunt_reward_frame_avatar" && StoreProductId(29)=="foodhunt_reward_avatar","Exact 0.68 SKUs");
            int[] coinGolds={1000,5000,10000,15000,50000,100000};
            for(int i=0;i<6;i++)
            {
                int cg=gold;
                Check(PreviewCoinPack(i) && gold==cg+coinGolds[i],"CoinPack "+(i+1));
            }
            int[] bundleGolds={4000,20000,40000}, bundleBoost={2,6,16};
            for(int i=0;i<3;i++)
            {
                int bg=gold, bb=BoosterUses(BoosterKind.Slot);
                Check(PreviewShopBundle(i) && gold==bg+bundleGolds[i] && BoosterUses(BoosterKind.Slot)==bb+bundleBoost[i],"ShopBundle "+i);
            }
            foreach(var tex in new[]{"ShopMiniBundle","ShopValueBundle","ShopMegaBundle","ShopFailOffer","SpeedUpUnlimited","SpeedUp7d","SpeedUp30d"})
                Check(Resources.Load<Texture2D>("Flow/Events/"+tex)!=null,"Shop tex "+tex);
            Debug.Log("COMMERCIAL_SHOP_OK");

            Live.currFailOffer=0;
            int[] failGolds={2000,4000,15000,35000,90000}, failBoost={1,4,7,12,20};
            for(int i=0;i<5;i++)
            {
                Check(HasActiveFailOffer && CurrentFailOffer==FailOffers068[i],"FailOffer active "+i);
                int fg=gold, fb=BoosterUses(BoosterKind.Blaster);
                Check(PreviewFailOffer() && gold==fg+failGolds[i] && BoosterUses(BoosterKind.Blaster)==fb+failBoost[i] &&
                    Live.currFailOffer==i+1,"FailOffer grant "+i);
            }
            Check(!HasActiveFailOffer && !PreviewFailOffer(),"FailOffer cap at 5");
            Live.currFailOffer=0;
            Debug.Log("FAIL_OFFERS_OK");

            // Exact 6h timers + 21,600s clock-tamper clamp + HomeStartManager.CheckResetNewDay + SpeedUpPackActivation version bump.
            long tNow=EventNow;
            Live.offers&=~3; Live.isStarterClaimed=false; Live.isStarterPackShown=false; Live.openHomeCount=1;
            PrepareStarterOfferForEntry();
            Check(Live.isStarterPackShown && Live.openHomeCount==2 && CanShowStarterOfferStep,"Starter PrepareForEntry & ShouldRun");
            ActivateStarterOffer(tNow);
            Check(Live.starterCdEnd==tNow+21600 && !IsStarterExpired(tNow+21599) && IsStarterExpired(tNow+21601),"Starter 6h timer");
            Live.starterCdEnd=tNow+30000;
            Check(IsStarterExpired(tNow+1) && Live.starterCdEnd<=tNow+1,"Starter 21600s tamper clamp");
            Live.isInterShown=false; Live.isNoAdsCoinShown=false;
            Check(!CanShowNoAdsOfferStep,"NoAds requires interstitial");
            MarkInterstitialShown();
            Check(CanShowNoAdsOfferStep,"NoAds ready after interstitial");
            ActivateNoAdsOffer(tNow);
            Check(Live.noAdsCdEnd==tNow+21600 && !IsNoAdsExpired(tNow+21599) && IsNoAdsExpired(tNow+21601),"NoAds 6h timer");
            Live.lastOfferDay=20250101;
            Check(CheckOfferResetNewDay(tNow) && !Live.isInterShown && !Live.isNoAdsCoinShown && Live.openHomeCount==1,"CheckResetNewDay RID 13579");
            Check(TryParseSpeedUpConfig(DefaultSpeedUpPackJson,out var spCfg,out var spS,out var spE) &&
                spCfg.versionPack==1 && spCfg.levelShow==80 && spE>spS,"SpeedUpPack JSON parse");
            Debug.Log("OFFER_TIMERS_068_OK");

            // UnlimitedSpeedUp cumulative AddDays (RID 6537-6538) independent of timed minutes.
            TimeSpan timedBefore=DoubleSpeedRemaining;
            AddUnlimitedSpeedUp(30);
            Check(HasUnlimitedSpeedUp && UnlimitedSpeedUpRemaining>=TimeSpan.FromDays(36.9) &&
                IsSpeedUnlocked(3) && Math.Abs((DoubleSpeedRemaining-timedBefore).TotalSeconds)<2.0,"UnlimitedSpeedUp 7+30d cumulative");
            Debug.Log("UNLIMITED_SPEEDUP_OK");

            // Survey 0.68: all 16 Tally URLs (Android/iOS), EnableSurvey/US/Lv50 gate, and crash-recovery reward (RID 14262).
            Check(SurveyAndroidLinks.Count==8 && SurveyIosLinks.Count==8,"16 Tally links");
            Check(GetSurveyLinkByCountry("KR",false)=="https://tally.so/r/Npx1VG" &&
                GetSurveyLinkByCountry("US",false)=="https://tally.so/r/zxA8Ea" &&
                GetSurveyLinkByCountry("JP",true)=="https://tally.so/r/QKq6yp" &&
                GetSurveyLinkByCountry("US",true)=="https://tally.so/r/xX7eBo","Survey country fallback");
            PlayerPrefs.DeleteKey(IsOpenSurveyKey);
            PlayerPrefs.DeleteKey(SurveyRewardClaimedKey);
            PlayerPrefs.SetInt(SurveyEnableOverrideKey,0);
            Check(!CanRunSurveyStep,"Survey off when EnableSurvey=false");
            PlayerPrefs.SetInt(SurveyEnableOverrideKey,1);
            PlayerPrefs.SetString(SurveyCountryOverrideKey,"VN");
            Check(!CanRunSurveyStep,"Survey blocked for non-US");
            PlayerPrefs.SetString(SurveyCountryOverrideKey,"US");
            Check(CanRunSurveyStep,"Survey active for US Lv50+");
            IsOpenSurvey=true;
            Check(!CanRunSurveyStep && HasUnclaimedSurveyReward,"Survey pending recovery");
            int svRecGold=gold;
            Check(TryRecoverPendingSurveyReward() && !TryRecoverPendingSurveyReward() &&
                SurveyRewardClaimed && gold==svRecGold+1000,"Survey crash recovery +1000 gold once");
            Debug.Log("SURVEY_068_OK");

            // Step 1: PendingIAPHandler (RID 7196-7225): multi-item queue, transactionId dedup, defer/resume, Play Games cosmetics, Payer profile.
            PlayerPrefs.DeleteKey(PendingIapKey);
            PlayerPrefs.DeleteKey(PendingIapKey + ".mirror");
            PlayerPrefs.DeleteKey(GrantedTransactionsKey);
            PlayerPrefs.DeleteKey(GrantedTransactionsKey + ".mirror");
            PlayerPrefs.DeleteKey(IapProfileKey);
            PlayerPrefs.DeleteKey(IapProfileKey + ".mirror");
            Check(IsPlayGamesRewardProduct(PlayGamesAvatarProductId) && IsPlayGamesRewardProduct(PlayGamesFrameAvatarProductId),"PlayGames SKU match");
            Check(QueuePendingIapReward(StoreProductId(10), "CoinPack1 restored", CoinPacks068[0].Items, transactionId: "tx-001"),"Queue tx-001");
            Check(!QueuePendingIapReward(StoreProductId(10), "Dup in queue", CoinPacks068[0].Items, transactionId: "tx-001"),"Reject duplicate pending tx");
            Check(QueuePendingIapReward(PlayGamesAvatarProductId, "PlayGames Avatar", null, transactionId: "tx-pg-av"),"Queue PlayGames Avatar");
            Check(QueuePendingIapReward(PlayGamesFrameAvatarProductId, "PlayGames Frame", null, transactionId: "tx-pg-fr"),"Queue PlayGames Frame");
            Check(PendingIapCount == 3 && HasPendingIapReward,"Multi-item pending count");
            Check(DeferPendingIapReward(StoreProductId(10)),"Defer CoinPack1");
            Check(ClaimPendingIapReward(out _) && Live.HasCosmetic(PlayGamesAvatarRewardId),"Claim PlayGames Avatar 24");
            Check(ClaimPendingIapReward(out _) && Live.HasCosmetic(PlayGamesFrameRewardId),"Claim PlayGames Frame 9");
            Check(!HasPendingIapReward && PendingIapCount == 1,"Deferred item skipped");
            ResumeDeferredPendingIapRewards();
            int txGoldBefore = gold;
            Check(HasPendingIapReward && ClaimPendingIapReward(out _) && gold == txGoldBefore + 1000,"Resume and claim CoinPack1");
            Check(IsTransactionGranted("tx-001") && !QueuePendingIapReward(StoreProductId(10), "Replay", CoinPacks068[0].Items, transactionId: "tx-001"),"Reject already-granted tx-001");
            Check(IsIapPayer && IapPurchaseCount >= 1,"UserProfile.AddIapProfile payer recorded");
            Debug.Log("PENDING_IAP_HANDLER_OK");

            // Step 2: Strict ARM64 HomeFlow offer gates & HomeMainPopup.CheckShowButton (RID 13441, 13461, 13473, 14142).
            long gateNow = EventNow;
            int savedOffersMask = Live.offers;
            long savedKit = Live.kitEnd, savedPick = Live.pickEnd;
            Live.offers = 0; Live.isInterShown = false; Live.isNoAdsCoinShown = false;
            Live.isStarterClaimed = false; Live.isStarterPackShown = false; Live.openHomeCount = 1;
            Live.isThanksGivingShown = true; Live.isSpeedUpPackShown = true; Live.kitEnd = Live.pickEnd = 0;
            PlayerPrefs.SetInt(SurveyEnableOverrideKey, 0);
            Check(ui.ResolveStrictHomeOfferStep(gateNow) == FlowUI.HomeFlowStepKind.None,"Strict gates idle");
            MarkInterstitialShown();
            Check(ui.ResolveStrictHomeOfferStep(gateNow) == FlowUI.HomeFlowStepKind.NoAdsOffer,"Strict NoAds after inter");
            ActivateNoAdsOffer(gateNow);
            Check(IsHomeNoAdsButtonVisible(gateNow + 60) && !IsHomeNoAdsButtonVisible(gateNow + 21601),"Home NoAds 6h visibility");
            PrepareStarterOfferForEntry();
            Check(ui.ResolveStrictHomeOfferStep(gateNow) == FlowUI.HomeFlowStepKind.StarterOffer,"Strict Starter at OpenHomeCount==2");
            ActivateStarterOffer(gateNow);
            Check(IsHomeStarterButtonVisible(gateNow + 60) && ShouldShowShopStarterOffer(gateNow + 60),"Shop Starter priority over FailOffer");
            Live.offers = savedOffersMask; Live.kitEnd = savedKit; Live.pickEnd = savedPick;
            SaveEvents();
            Debug.Log("HOME_OFFER_GATES_OK");

            // Step 4 & 5: ShopHomePopup / ShopGameplay open & close + Revive fallback priority.
            ui.OpenShopPopup(inGameplay: true, scrollTarget: "coins");
            ui.CloseShopPopup();
            Debug.Log("SHOP_FLOW_068_OK");

            // Step 3: Verify all 17 new commercial sprites + 4 Spine FX clips (fx_icon_SpeedUp, fx_minishop).
            foreach(var sp in new[]{"ShopFailOffer1","ShopFailOffer2","ShopFailOffer3","ShopFailOffer4",
                "CoinPack1","CoinPack2","CoinPack3","CoinPack4","CoinPack5","CoinPack6",
                "OfferNoAdsBanner","OfferStarterBanner","SpeedUpBtnOff","SpeedUpBtnOn",
                "HomeSpeedUpSlot","HomeThanksgivingSlot","HomeSpeedUpTag"})
                Check(Resources.Load<Texture2D>("Flow/Events/"+sp)!=null,"Commercial sprite "+sp);
            foreach(var clip in new[]{"FxSpeedUpidle_bot","FxSpeedUpidle_top","FxMiniShopidle_1","FxMiniShopidle_2"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"Commercial FX spine "+clip);
            Debug.Log("COMMERCIAL_ASSETS_OK");
            var timeline=new LiveProgress();
            for(int i=18;i<23;i++)timeline.Collect(i,1);
            Check(timeline.kitEnd==0 && timeline.pickEnd==0,"Five cards");
            timeline.Collect(23,1);
            long firstEnd=timeline.kitEnd;
            Check(firstEnd>=EventNow+86398 && timeline.pickEnd==0,"Kit threshold");
            timeline.OpenAlbumOffers(firstEnd+1);
            Check(timeline.kitEnd==firstEnd,"No renewal");
            for(int i=0;i<27;i++)timeline.Collect(i,1);
            Check(timeline.pickEnd>=EventNow+86398,"Three sets");
            long realKit=Live.kitEnd,realPick=Live.pickEnd;
            Live.kitEnd=Live.pickEnd=EventNow;
            Check(!PreviewOffer(5) && !PreviewOffer(6,1),"Expired offers");
            Live.kitEnd=realKit;Live.pickEnd=realPick;
            Debug.Log("ALBUM_OFFER_WINDOWS_OK");
            int kitGold=gold,kitPacks=Live.packs;
            Check(!PreviewOffer(5,1) && !PreviewOffer(5,2) && PreviewOffer(5) &&
                !PreviewOffer(5) && gold==kitGold+2000 && Live.packs==kitPacks,"Kit gate");
            Check(PreviewOffer(5,2) && !PreviewOffer(5,2),"Kit second");
            InitEvents();
            Check(!PreviewOffer(5,2) && PreviewOffer(5,1) && !PreviewOffer(5,1) &&
                Live.packs==kitPacks+1 && Live.pendingPacks[Live.pendingPacks.Count-1].id=="RarePack","Kit first");
            Check(!PreviewOffer(6,0) && !PreviewOffer(6,4),"Pick bounds");
            for(int pick=3;pick>=1;pick--)
            {
                Live.offers&=~64;
                int balanceBefore=gold;
                Check(PreviewOffer(6,pick) && !PreviewOffer(6,2),"Pick one");
                InitEvents();
                Check(!PreviewOffer(6,1) && gold==balanceBefore+1000*pick &&
                    Live.pendingPacks[Live.pendingPacks.Count-1].id==expectedPacks[pick-1],"Pick rewards");
            }
            Debug.Log("CARD_BUNDLES_OK");
            // Phase 8: Monthly Leaderboard ARM64 scoring (RID 2157) + exact 10-rank worldRewards.
            Check(FirstMonthlyScoredLevel==30,"Leaderboard first scored level");
            int[,] expectedScores = {
                {0,2,1,1,1,1}, // Normal (0)
                {0,4,3,2,2,2}, // Hard (1)
                {0,6,5,4,3,3}, // Extreme (2)
            };
            for(int diff=0;diff<3;diff++)
                for(int att=0;att<=5;att++)
                    Check(MonthlyLeaderboardScore(diff,att)==expectedScores[diff,att],$"LB score d={diff} a={att}");
            Check(LeaderboardWorldRewards.Length==10 && LeaderboardGoldForPlace(1)==5000 &&
                LeaderboardGoldForPlace(2)==3000 && LeaderboardGoldForPlace(3)==2000 &&
                LeaderboardGoldForPlace(4)==0 && LeaderboardPrizesForPlace(4).Length==2 &&
                LeaderboardPrizesForPlace(10).Length==1,"LB 10-rank table");
            var oldBackend=LeaderboardBackend;
            LeaderboardBackend=null;
            int beforeRankGold=gold;
            var beforeRankItems=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            ArchiveRank("2025-10",100);
            var oldRank=Live.seasons[0];
            oldRank.place=1; oldRank.prize=5000; Live.monthlyPrize=5000;
            Check(!ClaimSeason() && oldRank.place==0 && Live.monthlyPrize==0,"No offline prize from legacy rank");
            var worldService=new ReviewMonthly();
            LeaderboardBackend=worldService;
            worldService.Set("2025-10",42,100);
            Check(!ClaimSeason() && oldRank.place==42 && oldRank.finalized && gold==beforeRankGold,"100 pts official #42");
            for(int i=0;i<4;i++)Check(beforeRankItems[i]==BoosterUses((BoosterKind)i),"No simulated rank payout");
            ArchiveRank("2026-01",9999);
            ArchiveRank("2026-01",9999);
            Check(!ClaimSeason() && Live.seasons[0].place==0,"Wrong season ignored");
            worldService.Set("2026-01",1,9999);
            worldService.current.finalized=false;
            Check(!ClaimSeason(),"Not finalized");
            worldService.current.finalized=true;
            worldService.current.grantAuthorized=false;
            Check(!ClaimSeason() && Live.seasons[0].place==1,"Rank alone cannot grant rewards");
            worldService.current.grantAuthorized=true;
            worldService.OwnerUid="other";
            Check(!ClaimSeason(),"Owner mismatch");
            worldService.OwnerUid="test-owner";
            RefreshSeasonResults();
            Debug.Log("LEADERBOARD_SETTLEMENT_OK");
            Check(Live.seasons[0].prize==5000 && Live.seasons[0].place==1 && Live.offerChoice==1,"Season and offer records");
            start=gold;
            var lbBoosters=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            ClaimSeason();ClaimSeason();
            Check(PendingRankPresentation!=null && !MarkRankPresented("wrong") &&
                MarkRankPresented(worldService.current.rewardRequestId),"Rank #1 presentation");
            Check(gold==start+5000 && Live.seasons[0].collected && !HasPendingSeasonReward,"Rank #1 gold");
            for(int i=0;i<4;i++) Check(BoosterUses((BoosterKind)i)==lbBoosters[i]+3,"Rank #1 booster "+i);
            // Verify booster-only rank (#4: 2x Blaster + 1x UFO) is claimable even with 0 gold.
            int rank4Score = OfflineRivalScore("2025-12", 2) - 1;
            ArchiveRank("2025-12", rank4Score);
            worldService.Set("2025-12",4,rank4Score);
            worldService.current.rewardRequestId="receipt-2026-01";
            Check(!ClaimSeason(),"Duplicate receipt");
            worldService.Set("2025-12",4,rank4Score);
            RefreshSeasonResults();
            Check(Live.seasons[0].place==4 && Live.seasons[0].prize==0 && HasPendingSeasonReward,"Rank #4 booster-only pending");
            int b4Blaster=BoosterUses(BoosterKind.Blaster), b4Ufo=BoosterUses(BoosterKind.Ufo);
            ClaimSeason();
            Check(MarkRankPresented(worldService.current.rewardRequestId),"Rank #4 presentation");
            Check(BoosterUses(BoosterKind.Blaster)==b4Blaster+2 && BoosterUses(BoosterKind.Ufo)==b4Ufo+1 && !HasPendingSeasonReward,"Rank #4 claimed");
            ArchiveRank("2025-09",67);
            worldService.Set("2025-09",11,67);
            Check(!ClaimSeason() && Live.seasons[0].place==11,"Rank 11 excluded");
            ArchiveRank("2025-08",67);
            worldService.Set("2025-08",10,67);
            RefreshSeasonResults();
            int slotsBefore=BoosterUses(BoosterKind.Slot);
            worldService.IsOnline=false;
            Check(!ClaimSeason(),"Disconnected before grant");
            worldService.IsOnline=true;
            Check(ClaimSeason() && !ClaimSeason() && BoosterUses(BoosterKind.Slot)==slotsBefore+1,"Rank 10 exactly once");
            Check(MarkRankPresented(worldService.current.rewardRequestId),"Rank #10 presentation");
            CheckRankCoordinator(worldService);
            ui.CheckMonthlyRows();
            Debug.Log("LEADERBOARD_BOUNDARY_OK");
            PlayerPrefs.DeleteKey("FLow.Tutorial.Leaderboard");
            Check(!LeaderboardTutorialSeen,"LB tutorial initial");
            // Verify LeaderboardIntroductionStep (RID 14019) in HomeFlowOrder when tutorial unseen.
            int prevDaily = PlayerPrefs.GetInt(DailyClaimDateKey, 0);
            PlayerPrefs.SetInt(DailyClaimDateKey, LocalCalendarDate);
            var prevLb = Live;
            Live = new LiveProgress{dropSeasonId=Schedule.cardCollectionLiveOps.season,treeTutorial=true,raceTutorial=true,albumTutorial=true,offersEnd=EventNow-1};
            int oldP = PlayerPrefs.GetInt(PassTutorialKey, 0), oldF = PlayerPrefs.GetInt(FoodStreakTutorialKey, 0);
            PlayerPrefs.SetInt(PassTutorialKey, 1); PlayerPrefs.SetInt(FoodStreakTutorialKey, 1);
            Check(ui.ResolveHomeFlowStep(null, false) == FlowUI.HomeFlowStepKind.LeaderboardTutorial, "HomeQueue LeaderboardTutorial");
            PlayerPrefs.SetInt(PassTutorialKey, oldP); PlayerPrefs.SetInt(FoodStreakTutorialKey, oldF);
            PlayerPrefs.SetInt(DailyClaimDateKey, prevDaily);
            Live = prevLb;
            MarkLeaderboardTutorialSeen();
            Check(LeaderboardTutorialSeen,"LB tutorial marked");

            // CountryConfig 0.68 (RID 2135-2139): 23 supported countries, 24 aliases, fallback "OTHER".
            Check(MonthlyLeaderboardCountryConfig.SupportedCountryCodes.Length == 23, "23 supported countries");
            Check(MonthlyLeaderboardCountryConfig.NormalizeCountryCode("  vnm ") == "VN" &&
                MonthlyLeaderboardCountryConfig.NormalizeCountryCode("UK") == "GB" &&
                MonthlyLeaderboardCountryConfig.NormalizeCountryCode("USA") == "US" &&
                MonthlyLeaderboardCountryConfig.NormalizeCountryCode("JPN") == "JP" &&
                MonthlyLeaderboardCountryConfig.NormalizeCountryCode("123") == "", "Country aliases");
            Check(MonthlyLeaderboardCountryConfig.GetCountryBucket("VNM") == "VN" &&
                MonthlyLeaderboardCountryConfig.GetCountryBucket("UK") == "GB" &&
                MonthlyLeaderboardCountryConfig.GetCountryBucket("SG") == "OTHER" &&
                MonthlyLeaderboardCountryConfig.GetCountryBucket("") == "OTHER", "Country bucket fallback OTHER");
            Debug.Log("LEADERBOARD_COUNTRY_OK");

            // Strict ARM64 RID 2157 invalid difficulty & attempt validation.
            bool threwDiff = false, threwAtt = false;
            try { MonthlyLeaderboardScore(3, 1); } catch (ArgumentOutOfRangeException) { threwDiff = true; }
            try { MonthlyLeaderboardScoringStrict(0, 0); } catch (ArgumentOutOfRangeException) { threwAtt = true; }
            Check(threwDiff && threwAtt, "Scoring RID 2157 strict throws");
            Debug.Log("LEADERBOARD_SCORING_STRICT_OK");

            // MonthlyLeaderboardCloudSave (RID 2129-2134) merge, PreferCloud, closedCups & cup stats.
            var locState = new MonthlyLeaderboardCloudState{
                ownerUid="u1", seasonId="2026-05", score=40, wins=12, country="VNM",
                closedCupsVersion=2, closedCupsSeasonId="2026-04", totalCup=120, highestCup=55, updatedAtMs=1000
            };
            var cldState = new MonthlyLeaderboardCloudState{
                ownerUid="u1", seasonId="2026-05", score=65, wins=18, country="USA",
                closedCupsVersion=2, closedCupsSeasonId="2026-04", totalCup=145, highestCup=60, updatedAtMs=2000
            };
            Check(MonthlyLeaderboardCloudSave.IsUsable(locState, "u1") && !MonthlyLeaderboardCloudSave.IsUsable(locState, "u2"), "CloudSave owner check");
            Check(MonthlyLeaderboardCloudSave.PreferCloud(locState, cldState), "CloudSave PreferCloud");
            var merged = MonthlyLeaderboardCloudSave.Merge(locState, cldState, "u1");
            Check(merged != null && merged.score == 65 && merged.country == "US" && merged.countryBucket == "US" &&
                merged.totalCup == 145 && merged.highestCup == 65 &&
                MonthlySeasonTime.HasValidBounds(merged.seasonId, merged.opening, merged.end), "CloudSave Merge RID 2129");
            Check(MonthlyHighestCups >= MonthlyScore && MonthlyTotalCups >= MonthlyScore, "Cup stats consistent");
            Debug.Log("LEADERBOARD_CLOUDSAVE_OK");

            foreach(var clip in new[]{"RankRewardtop1_appear","RankRewardtop1_idle","RankRewardtop2_appear","RankRewardtop2_idle",
                "RankRewardtop3_appear","RankRewardtop3_idle","RankRewardtop10_appear","RankRewardtop10_idle",
                "RankMasterfx_bot","RankMasterfx_flash","RankMasterfx_top","RankMasterleaves_L","RankMasterleaves_R"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"LB spine "+clip);
            foreach(var sp in new[]{"RankBg","RankTitle","RankMedal1","RankMedal2","RankMedal3","RankHighestCups","RankTotalCups",
                "RankMiniCup","RankWorldIcon","RankTabLeftOn","RankTabLeftOff","RankTabRightOn","RankTabRightOff",
                "RankScore1st","RankScoreMain","RankScoreOther"})
                Check(Resources.Load<Texture2D>("Flow/Events/"+sp)!=null,"LB sprite "+sp);
            Debug.Log("LEADERBOARD_ASSETS_AND_POPUP_OK");
            CheckMonthlyCalendar();
            CheckMonthlyPassQueue();
            Debug.Log("LEADERBOARD_OK");

            // Phase 10c: Daily Login 0.68 parity (Lv 20, 9 exact rewards, persistent shuffle, single claim, Spine).
            Check(DailyUnlockLevel==20 && DailyLoginRewards.Length==9,"Daily config 0.68");
            int savedHighest=highestLevel;
            highestLevel=19; Check(!DailyUnlocked,"Daily locked at Lv 19");
            highestLevel=20; Check(DailyUnlocked,"Daily unlocked at Lv 20");
            highestLevel=savedHighest;
            PlayerPrefs.DeleteKey(DailyClaimDateKey);
            PlayerPrefs.DeleteKey(DailyBasketOrderKey);
            var orderA=GetDailyBasketOrder();
            var orderB=GetDailyBasketOrder();
            Check(orderA.Length==9,"Daily order len");
            int permMask=0;
            for(int i=0;i<9;i++){ Check(orderA[i]==orderB[i],"Daily order persisted"); permMask|=1<<orderA[i]; }
            Check(permMask==511,"Daily order permutation");
            Check(TryClaimDailyBasket(3,out var dailyPrize,out var claimedOrder),"Daily basket claim");
            Check(dailyPrize.Type==DailyLoginRewards[claimedOrder[3]].Type &&
                dailyPrize.Amount==DailyLoginRewards[claimedOrder[3]].Amount,"Daily basket reward match");
            Check(!TryClaimDailyBasket(4,out _,out _),"Daily no double claim");
            foreach(var clip in new[]{"DailyBasketidle_close","DailyBasketidle_open","DailyBasketopen_choosen","DailyBasketopen_other"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"Daily spine "+clip);
            Check(Resources.Load<Texture2D>("Flow/Events/DailyBasket")!=null,"Daily atlas");
            Debug.Log("DAILY_LOGIN_OK");

            // Phase 10a: Food Streak 0.68 parity (25 milestones, warning clips, tutorial, 3 Spine skeletons).
            Check(FoodMilestones.Length==25 && FoodFactors.Length==5 && FoodFactors[4]==100,"FoodStreak table");
            foreach(var clip in new[]{"StreakWarnx5","StreakWarnx10","StreakWarnx25","StreakWarnx100",
                "StreakFlag1change_full","StreakFlagactive","StreakFxfx_appear","StreakFxfx_interact"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"FoodStreak spine "+clip);
            PlayerPrefs.DeleteKey("FLow.Tutorial.FoodStreak");
            Check(!FoodStreakTutorialSeen,"FoodStreak tut initial");
            MarkFoodStreakTutorialSeen();
            Check(FoodStreakTutorialSeen,"FoodStreak tut marked");
            // Verify P0 Difficulty fallback to 0.68 RushDifficulty.bytes (Lv 63 Hard=1, Lv 72 Extreme=2).
            int savedLvDiff = levelNumber;
            var savedLevelObj = level;
            level = new LevelDefinition { difficulty = 0 };
            levelNumber = 61; Check(Difficulty == 0, "Lv61 Normal=0");
            levelNumber = 63; Check(Difficulty == 1 && PassKeysForDifficulty(Difficulty) == 3, "Lv63 Hard=1 -> 3 Pass keys");
            levelNumber = 72; Check(Difficulty == 2 && PassKeysForDifficulty(Difficulty) == 5, "Lv72 Extreme=2 -> 5 Pass keys");
            levelNumber = savedLvDiff; level = savedLevelObj;
            Debug.Log("P3_DIFFICULTY_068_OK");
            // Verify FoodStreakExecution.OnLevelStarted (RID 12886) force-quit mid-level streak reset.
            RefreshFoodStreak();
            food.wins = 3; food.attemptActive = false; SaveFoodStreak();
            BeginFoodStreakAttempt();
            Check(FoodAttemptActive && FoodWins == 3, "FoodStreak attempt armed");
            LoadFoodStreak(); // Simulate app restart after force-quit mid-level
            Check(!FoodAttemptActive && FoodWins == 0, "FoodStreak force-quit resets streak RID 12886");
            Debug.Log("FOOD_STREAK_FORCE_QUIT_OK");
            foreach(var sp in new[]{"PassActivateBanner","PassBonusBankSlot","StreakBg","StreakCookie","StreakCookieBig",
                "StreakTitle","StreakRewardsTitle","StreakPanelBar","StreakTimeSlot","StreakProgBg","StreakProgFill"})
                Check(Resources.Load<Texture2D>("Flow/Events/"+sp)!=null,"P3 sprite "+sp);
            Debug.Log("P3_ASSETS_OK");
            Debug.Log("FOOD_STREAK_OK");

            // Phase 10b: Battle Pass 0.68 parity (Lv 35, 30 days, 1/3/5 keys by difficulty, 10->125 cap 5000, 31 stages, Bonus Bank claim).
            Check(PassLevel==35 && SeasonDays==30 && BankStep==10 && BankCoins==125 && BankCap==5000 &&
                Tiers.Length==31 && PassKeysForDifficulty(0)==1 && PassKeysForDifficulty(1)==3 && PassKeysForDifficulty(2)==5,"BattlePass 0.68 constants");
            var savedPassJson = PlayerPrefs.GetString(PassKey, "");
            season = new Season { end = UtcSeconds + 86400, stage = Tiers.Length - 1, apples = BankCap / BankCoins * BankStep, freeMask = int.MaxValue, premiumMask = int.MaxValue, premium = true };
            Check(Bank == 5000 && CanClaimBonusBank && !BonusBankClaimed, "BonusBank ready");
            int bankBefore = gold;
            Check(TryClaimBonusBank() && !TryClaimBonusBank() && gold == bankBefore + 5000 && BonusBankClaimed && !CanClaimBonusBank, "BonusBank mid-season claim");
            season.end = UtcSeconds - 1;
            int bankBeforeExpiry = gold;
            RefreshSeason();
            int summaryPayout = TakeSeasonSummary(out _);
            Check(summaryPayout == 0 && gold == bankBeforeExpiry, "BonusBank no double pay at season end");
            if (!string.IsNullOrEmpty(savedPassJson)) { PlayerPrefs.SetString(PassKey, savedPassJson); PlayerPrefs.SetString(PassKey + ".mirror", savedPassJson); LoadPass(); }
            PlayerPrefs.DeleteKey("FLow.Tutorial.BattlePass");
            Check(!PassTutorialSeen,"Pass tut initial");
            MarkPassTutorialSeen();
            Check(PassTutorialSeen,"Pass tut marked");
            Check(Resources.Load<TextAsset>("Flow/Events/PassIconidle")!=null &&
                Resources.Load<TextAsset>("Flow/Events/PassBonusIdle")!=null &&
                Resources.Load<TextAsset>("Flow/Events/PassBonusEnd")!=null,"Pass spine");
            // Verify TestPremium immediately unlocks Stage 0 Max Hearts +3 (HeartLimit == 8).
            season = new Season { end = UtcSeconds + 86400 };
            TestPremium();
            Check(Premium && Taken(0, true) && HeartLimit == MaxHearts + 3, "Pass Premium Stage 0 +3 Max Hearts");
            if (!string.IsNullOrEmpty(savedPassJson)) { PlayerPrefs.SetString(PassKey, savedPassJson); PlayerPrefs.SetString(PassKey + ".mirror", savedPassJson); LoadPass(); }
            Debug.Log("BATTLE_PASS_OK");

            // Phase 5 & 6: Lucky Spin ARM64 SplitMix64 bit-exact vectors + Album Spine & cross-season trophies.
            {
                string spinVecPath = RequireAuditVector("SpinRngVectors.txt");
                int vecs=0;
                foreach(var line in System.IO.File.ReadLines(spinVecPath))
                {
                    if(string.IsNullOrWhiteSpace(line))continue;
                    var p=line.Split(' ');
                    ulong got=SpinSample(SpinSeed(p[0]),ulong.Parse(p[1]));
                    Check(got==ulong.Parse(p[2]),"Spin ARM64 RNG "+line+" got="+got);
                    vecs++;
                }
                Check(vecs==30,"Spin ARM64 vector count");
                Debug.Log("ARM_SPIN_RNG_OK "+vecs);
            }
            foreach(var clip in new[]{"Frame11Anim","Frame12Anim","PackOpen1_appear_top","PackOpen2_active_top","PackOpenFx2_active_top"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"Album spine "+clip);
            Check(Resources.Load<AudioClip>("Flow/Events/Open_Your_Pack")!=null &&
                Resources.Load<AudioClip>("Flow/Events/Open_Your_Pack_CardGlide")!=null,"Pack open SFX");
            Check(Live.ownedAlbumCardIds!=null && Live.ownedAlbumCardIds.Count>=54,"Cross-season ownedAlbumCardIds");
            Debug.Log("ALBUM_SPINE_OK");

            // Phase 2: Full 22-step Home Popup Queue Priority (HomeFlowOrder.Create RID 13196).
            var savedLiveQueue = JsonUtility.ToJson(Live);
            int savedDailyDate = PlayerPrefs.GetInt(DailyClaimDateKey, 0);
            PlayerPrefs.DeleteKey(DailyClaimDateKey);
            ReceiveEventLink("foodhunt://event/foodrush");
            Check(ui.NextHomeStep()==FlowUI.HomeFlowStepKind.DailyLogin && PendingLink=="foodhunt://event/foodrush",
                "Daily login must not discard deep link");
            ConsumeLink();
            PlayerPrefs.SetInt(DailyClaimDateKey, LocalCalendarDate);
            var guidePrior=Live;
            Live=new LiveProgress{dropSeasonId=Schedule.cardCollectionLiveOps.season,treeTutorial=true,raceTutorial=true};
            RefreshEvents();
            var route=Schedule.cardCollectionLiveOps;
            bool enabledBefore=route.useDeepLink;
            string urlBefore=route.deepLinkURL;
            route.useDeepLink=true;route.deepLinkURL="foodhunt://event/album-test";
            ReceiveEventLink(route.deepLinkURL);
            Check(MatchesAlbumLink(PendingLink),"Remote album route");
            Live.pendingDraws=new List<PendingAlbumPack>{new PendingAlbumPack{id="Normal",cards=new[]{0},bonuses=new[]{0}}};
            Check(ui.NextHomeStep()==FlowUI.HomeFlowStepKind.CardCollectionReward && PendingLink!=null,"Draw before tutorial");
            Live.pendingDraws.Clear();
            Live.offersEnd=EventNow-1;
            int oldPassSeen=PlayerPrefs.GetInt(PassTutorialKey,0);
            PlayerPrefs.SetInt(PassTutorialKey,1);
            Live.remindAt=EventNow+3600;
            Check(ui.ResolveHomeFlowStep(PendingLink)==FlowUI.HomeFlowStepKind.CardCollectionTutorial,"Tutorial before link");
            ui.CheckAlbumGuideFlow();
            Check(ReadProgress().albumTutorial && PendingLink!=null,"Stored tutorial and retained link");
            Check(ui.ResolveHomeFlowStep(PendingLink)==FlowUI.HomeFlowStepKind.CardCollectionDeepLink,"Album link after tutorial");
            Check(ui.NextHomeStep()==FlowUI.HomeFlowStepKind.CardCollectionDeepLink && PendingLink==null,"Album link consumed once");
            PlayerPrefs.SetInt(PassTutorialKey,oldPassSeen);
            route.useDeepLink=enabledBefore;route.deepLinkURL=urlBefore;
            Live=guidePrior;SaveEvents();
            worldService.Set("2025-11",1,50);
            ArchiveRank("2025-11",50);
            RefreshSeasonResults();
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.LeaderboardReward,"HomeQueue #2 LeaderboardReward");
            Live.seasons.RemoveAt(0);
            Live.pendingDraws = new List<PendingAlbumPack>{new PendingAlbumPack{id="Normal",cards=new[]{0},bonuses=new[]{0}}};
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.CardCollectionReward,"HomeQueue #3 CardCollectionReward");
            Live.pendingDraws = null;
            Live.packs = 0; Live.pendingPacks = null; Live.revealingPack = false; Live.activePack = null;
            Live.raceNotice = true;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.FoodRushResult,"HomeQueue #4 FoodRushResult");
            Live.raceNotice = false;
            Live.treePending = 1;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.TreeClimbReward,"HomeQueue #5 TreeClimbReward");
            Live.treePending = 0;
            Live.offers = 0; Live.thanksgivingMask = 0; Live.shownOfferSteps = 0; Live.offersEnd = EventNow + 3600;
            Check(ui.NextHomeStep()==FlowUI.HomeFlowStepKind.NoAdsOffer,"HomeQueue #6 NoAdsOffer");
            MarkHomeOfferShown(1);
            Check((ReadProgress().shownOfferSteps&2)!=0,"persist shown offer");
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.StarterOffer,"HomeQueue #7 StarterOffer");
            Live.shownOfferSteps |= 1;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.ThanksgivingOffer,"HomeQueue #8 ThanksgivingOffer");
            Live.shownOfferSteps |= 8;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.CardCollectionOffers,"HomeQueue #9 CardCollectionOffers (Lv51<80 skips SpeedUp)");
            Live.offersEnd=EventNow-1;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.CardCollectionOffers,"Independent offer clock");
            Live.offersEnd=EventNow+3600;
            Live.shownOfferSteps |= 32 | 64;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.Survey,"HomeQueue #10 Survey");
            // Verify PendingIapRewardStep (Step #2 right after DailyLoginStep, before LeaderboardRewardStep).
            worldService.Set("2025-11",1,50);
            ArchiveRank("2025-11",50);
            RefreshSeasonResults();
            QueuePendingIapReward(StoreProductId(0), "Starter Pack restored", OfferPackItems(0, 0), offerIndex: 0);
            Check(HasPendingIapReward && ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.PendingIapReward,"HomeQueue #2 PendingIapReward");
            int iapGoldBefore = gold;
            Check(ClaimPendingIapReward(out var iapSummary) && !HasPendingIapReward && gold == iapGoldBefore + 2000 && iapSummary == "Starter Pack restored","PendingIapReward claim");
            Check(StoreProductId(0)=="foodhunt.starterpack" && StoreProductId(1,0)=="foodhunt.vgf.noadspack" &&
                StoreProductId(1,1)=="foodhunt.noads" && StoreProductId(3,3)=="foodhunt.vgf.thanks_giving_day_3" &&
                StoreProductId(100)=="com.foodhunt.passpack","Store SKU catalog");
            Check(CanShowInterstitial == !IsRemoveAds,"NoAds interstitial gate");
            Live.seasons.RemoveAll(s=>s.month=="2025-11");
            LeaderboardBackend=oldBackend;
            RefreshSeasonResults();
            Debug.Log("PENDING_IAP_OK");

            // Verify Tier 3 BoxCell extraction (RID 9129 / 9262): Queue -> Tray -> BoxCell (normal + FireBox).
            var emptyQueue = new FlowQueue(new QueueGridDefinition{columns=1,initialBlocks=Array.Empty<QueueRecord>()});
            var rawBoxes = JsonUtility.FromJson<TopGridDefinition>(
                @"{""width"":1,""height"":1,""blocks"":[{""class"":""FrozenTopBlockDef"",""data"":{""colorId"":0}}],
                ""boxCellInfos"":[{""boxInfo"":{""ballContain"":3}},{""boxInfo"":{""ballContain"":2}},
                {""boxInfo"":{""color"":1,""ballContain"":1}},{""boxInfo"":{""boxType"":1,""ballContain"":1}},
                {""boxInfo"":{""color"":9,""boxType"":2,""ballContain"":1}}]}");
            var hitBoard = new FlowBoard(rawBoxes);
            var hitCell = hitBoard.CellAt(0,0);
            var hitClaims = new HashSet<PixelCell>{hitCell};
            var hitTray = new List<QueuePiece>();
            bool HitBox() => BreakCannonPixel(hitCell,hitBoard,emptyQueue,hitTray,hitClaims,n=>0);
            Check(!HitBox() && hitBoard.ActiveBoxes.Count==5,"Reserved cannon pixel");
            hitClaims.Clear();
            Check(HitBox() && !HitBox() && hitBoard.Remaining==0 && hitBoard.BoxesPickedByCannon==1 &&
                hitBoard.ActiveBoxes.Count==4 && hitBoard.ActiveBoxes[0].ballContain==3 &&
                hitBoard.ActiveBoxes[1].ballContain==1 && new FlowBoard(rawBoxes).ActiveBoxes[1].ballContain==2,
                "Cannon collision normal + fire, reverse order and restart");
            hitBoard = new FlowBoard(rawBoxes);
            hitCell = hitBoard.CellAt(0,0);
            hitTray.Add(new QueuePiece{Kind="NormalQueueBlockDef",ColorId=0,UnitsLeft=1});
            Check(HitBox() && hitTray[0].UnitsLeft==0 && hitBoard.ActiveBoxes[1].ballContain==2 &&
                hitBoard.ActiveBoxes.Count==4,"Tray priority with independent board fire fallback");
            Debug.Log("CANNON_COLLISION_BOXCELL_OK");
            var lockRaw=new TopGridDefinition{width=3,height=1,blocks=new[]{
                new TopRecord{@class="FrozenTopBlockDef",data=new TopBlockData()},
                new TopRecord{@class="KeyTopBlockDef",data=new TopBlockData{position=new Position3{x=1}}},
                new TopRecord{@class="KeyTopBlockDef",data=new TopBlockData{position=new Position3{x=2}}}
            },boxCellInfos=new[]{
                new BoardBoxCellInfo{boxInfo=new BoardBoxInfo{ballContain=1,specialStatus=512}},
                new BoardBoxCellInfo{boxInfo=new BoardBoxInfo{ballContain=1,boxType=2,specialStatus=512}}
            }};
            hitBoard=new FlowBoard(lockRaw);
            hitCell=hitBoard.CellAt(0,0);
            hitTray.Clear();
            Check(HitBox() && !HitBox() && hitBoard.TotalBoxPicked==2 && hitBoard.TotalToggleTimes==2 &&
                hitBoard.InitialKeys==0 && hitBoard.KeysObtained==0 && hitBoard.Remaining==2 &&
                hitBoard.CellAt(1,0).Kind=="NormalTopBlockDef","Frozen double lock, preserve pixel budget");
            hitCell=hitBoard.CellAt(1,0);
            Check(HitBox() && hitBoard.Remaining==1,"Penultimate cannon pixel");
            hitCell=hitBoard.CellAt(2,0);
            Check(HitBox() && !HitBox() && hitBoard.Remaining==0,"Last cannon pixel");
            lockRaw.boxCellInfos[1].boxInfo.hasKnifeOrder=true;
            hitBoard=new FlowBoard(lockRaw);
            hitBoard.CompletePickup(hitBoard.CellAt(1,0),false);
            hitBoard.CompletePickup(hitBoard.CellAt(2,0),false);
            hitCell=hitBoard.CellAt(0,0);
            Check(HitBox() && hitBoard.KeysObtained==1 && hitBoard.KnifeRevision==1 &&
                hitBoard.Remaining==0,"Collected knife fallback and outstanding order");
            hitBoard=new FlowBoard(lockRaw);
            hitTray.Add(new QueuePiece{Kind="LockQueueBlockDef",KeysRequired=1,LinkGroupId=9,UnitsLeft=1});
            hitTray.Add(new QueuePiece{Kind="NormalQueueBlockDef",LinkGroupId=9,UnitsLeft=3});
            hitTray.Add(new QueuePiece{Kind="IceMelterQueueBlockDef",UnitsLeft=1});
            SpendCannonHit(emptyQueue,hitTray,0,true,false,n=>0,hitBoard);
            Check(hitBoard.TotalBoxPicked==0 && hitTray[1].UnitsLeft==3 && hitTray[1].LinkGroupId==0 &&
                hitTray[2].UnitsLeft==1 && hitBoard.KnifeRevision==1,"Tray link and unbroken ice");
            var lockedQueue=new FlowQueue(new QueueGridDefinition{columns=1,initialBlocks=new[]{
                new QueueRecord{@class="LockQueueBlockDef",data=new QueueBlockData{unitCount=2,keysRequired=2}}
            }});
            hitTray.Clear();
            hitBoard=new FlowBoard(lockRaw);
            SpendCannonHit(lockedQueue,hitTray,0,false,true,n=>0,hitBoard);
            Check(hitBoard.TotalBoxPicked==0 && hitBoard.KnifeRevision==0,"Partial queue lock");
            SpendCannonHit(lockedQueue,hitTray,0,false,true,n=>0,hitBoard);
            Check(hitBoard.TotalBoxPicked==1 && hitBoard.TotalToggleTimes==1 && hitBoard.KnifeRevision==1 &&
                lockedQueue.Peek(0)==null,"Exhausted queue lock");
            Debug.Log("CANNON_FROZEN_LOCKS_OK");
            {
                string cannonCellsPath = RequireAuditVector("CannonCells.txt");
                int boxCount=0;
                foreach(var fixture in System.IO.File.ReadLines(cannonCellsPath))
                {
                    var raw=JsonUtility.FromJson<TopGridDefinition>(fixture);
                    foreach(var entry in raw.boxCellInfos)
                    {
                        int color=entry.boxInfo.color;
                        raw.palette=new PaletteColor[color+1];
                        for(int k=0;k<=color;k++)raw.palette[k]=new PaletteColor();
                        raw.blocks=new[]{new TopRecord{@class="NormalTopBlockDef",data=new TopBlockData{colorId=color}}};
                        hitBoard=new FlowBoard(raw);
                        hitCell=hitBoard.CellAt(0,0);
                        hitTray.Clear();
                        int idx=Array.FindLastIndex(raw.boxCellInfos,b=>b.boxInfo.color==color);
                        var selected=hitBoard.ActiveBoxes[idx];
                        Check(HitBox() && selected.ballContain==raw.boxCellInfos[idx].boxInfo.ballContain-1,
                            "Original BoxCell collision");
                        boxCount++;
                    }
                }
                Check(boxCount==66,"Original BoxCell coverage");
                Debug.Log("CANNON_ORIGINAL_BOXES_OK "+boxCount);
            }
            Debug.Log("CANNON_BOXCELL_OK");

            // Verify deep event assets (BGM/SFX, extra Spine skeletons, Leaderboard 4h break, PassFlyKeys).
            foreach(var wav in new[]{"FoodRush_Background","CardCollection_Background","ReviewCard","Card_Normal_Reward","ui_reward"})
                Check(Resources.Load<AudioClip>("Flow/Events/"+wav)!=null,"Deep event audio "+wav);
            foreach(var clip in new[]{"RankMasterfx_bot","PopupSpeedUpidle","PopupThanksgivingIdle","PopupKit2_idle","PopupPickOneIdle","GrandChestidle"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"Deep event spine "+clip);
            Check(IsLeaderboardSeasonBreak(new DateTime(2026,12,1,2,0,0,DateTimeKind.Utc)) &&
                !IsLeaderboardSeasonBreak(new DateTime(2026,12,1,4,0,0,DateTimeKind.Utc)) &&
                !IsLeaderboardSeasonBreak(new DateTime(2026,12,2,1,0,0,DateTimeKind.Utc)),"Leaderboard 4h break");
            Debug.Log("EVENT_DEEP_ASSETS_OK");

            // Verify every QA scenario sets up its exact isolated environment and EndQaSandbox restores real save bit-for-bit.
            PersistQaFixture();
            int realGold = gold, realHigh = highestLevel, realAlt = Live.altitude, realTokens = Live.tokens;
            QaOpenTreeClimb();
            Check(QaSandboxActive && highestLevel >= 48 && Live.treePending == 2 && Live.altitude == 5, "QA TreeClimb setup");
            QaOpenAllOffers();
            Check(highestLevel == 80 && Live.offers == 0 && Live.thanksgivingMask == 0 && Live.kitEnd > EventNow && Live.pickEnd > EventNow, "QA Offers setup");
            QaFillBattlePassBank();
            Check(Premium && Bank == 5000 && CanClaimBonusBank, "QA Pass Bank setup");
            QaBoostFoodStreak();
            Check(FoodFactor == 25 && !FoodStreakTutorialSeen, "QA FoodStreak setup");
            QaGrantAlbumResources();
            // Pack ownership and duplicate tickets are committed before the reveal.
            Check(Live.packs==2 && Live.pendingPacks.Count==2,"QA pending packs");
            long expectedCards=(1L<<18)-1;
            int expectedTickets=500;
            foreach(var pack in Live.pendingPacks)
                foreach(int card in pack.cards)
                {
                    long bit=1L<<card;
                    if((expectedCards&bit)!=0)expectedTickets+=Schedule.DuplicateTickets(card);
                    expectedCards|=bit;
                }
            Check(Live.owned==expectedCards && Live.tokens==expectedTickets,"QA Album setup");
            QaOpenLuckySpin();
            Check(Live.tokens == 1000 && Live.spinPool == 0, "QA Spin setup");
            QaOpenFoodRush();
            Check(highestLevel >= 61 && !Live.joined && !Live.raceExpired && !Live.raceTutorial, "QA Rush setup");
            QaOpenLeaderboard();
            Check(MonthlyScore == 42 && !LeaderboardTutorialSeen, "QA Leaderboard setup");
            QaTriggerLeaderboardReward();
            Check(HasPendingSeasonReward && Live.seasons[0].place == 1, "QA Leaderboard #1 setup");
            QaResetDailyLogin();
            Check(DailyUnlocked && DailyRewardAvailable, "QA Daily setup");
            QaQueuePendingIap();
            Check(HasPendingIapReward, "QA PendingIAP setup");
            Check(EndQaSandbox() && !QaSandboxActive && gold == realGold && highestLevel == realHigh &&
                Live.altitude == realAlt && Live.tokens == realTokens && !HasPendingIapReward, "QA Sandbox full restore");
            Debug.Log("QA_ALL_SCENARIOS_OK");

            JsonUtility.FromJsonOverwrite(savedLiveQueue, Live);
            PlayerPrefs.SetInt(DailyClaimDateKey, savedDailyDate);
            Debug.Log("HOME_QUEUE_OK");

            // P0.1 / P0.2 / P0.3 Full-Parity Verification:
            // 1) .mirror corrupt-JSON recovery for FoodStreak, BattlePass, and PendingIap.
            // 2) Direct 0.68 RemoteConfigKey JSON payloads ("treeTopClimbEvent", "foodStreakEvent", "cardCollectionLiveOps",
            //    "unlockBoosterReward", "monthlyLeaderboardEnabled") + IFlowEventClockStatus.IsTimeReady gate.
            // 3) Full 23-step HomeFlowOrder.Create (RID 13196) including FoodStreakProgress (#6) & once-per-entry OpenHomeCount++.
            {
                // 1) .mirror recovery
                var bakFood = PlayerPrefs.GetString(FoodKey, "");
                var bakPass = PlayerPrefs.GetString(PassKey, "");
                RefreshFoodStreak();
                food.wins = 3; food.score = 77; SaveFoodStreak();
                PlayerPrefs.SetString(FoodKey, "{corrupt-food");
                LoadFoodStreak();
                Check(FoodWins == 3 && FoodScore == 77 && !PlayerPrefs.GetString(FoodKey, "").Contains("corrupt"), "FoodStreak .mirror recovery");
                RefreshSeason();
                season.stage = 5; season.apples = 9; SavePass();
                PlayerPrefs.SetString(PassKey, "{corrupt-pass");
                LoadPass();
                Check(Stage == 5 && !PlayerPrefs.GetString(PassKey, "").Contains("corrupt"), "BattlePass .mirror recovery");
                QueuePendingIapReward(StoreProductId(10), "Mirror CoinPack1", CoinPacks068[0].Items, transactionId: "tx-mirror-1");
                PlayerPrefs.SetString(PendingIapKey, "{corrupt-iap");
                Check(HasPendingIapReward && ClaimPendingIapReward(out var mirMsg) && mirMsg == "Mirror CoinPack1", "PendingIap .mirror recovery");
                SetGold(Math.Max(0, gold - 1000));
                PlayerPrefs.DeleteKey(PendingIapKey); PlayerPrefs.DeleteKey(PendingIapKey + ".mirror");
                PlayerPrefs.DeleteKey(GrantedTransactionsKey); PlayerPrefs.DeleteKey(GrantedTransactionsKey + ".mirror");
                if (!string.IsNullOrEmpty(bakFood)) { PlayerPrefs.SetString(FoodKey, bakFood); PlayerPrefs.SetString(FoodKey + ".mirror", bakFood); } else { PlayerPrefs.DeleteKey(FoodKey); PlayerPrefs.DeleteKey(FoodKey + ".mirror"); }
                if (!string.IsNullOrEmpty(bakPass)) { PlayerPrefs.SetString(PassKey, bakPass); PlayerPrefs.SetString(PassKey + ".mirror", bakPass); } else { PlayerPrefs.DeleteKey(PassKey); PlayerPrefs.DeleteKey(PassKey + ".mirror"); }
                LoadFoodStreak(); LoadPass();
                Debug.Log("P0_VECTORS_AND_MIRROR_OK");

                // 2) Direct 0.68 RemoteConfigKey support + IsTimeReady gate
                var prevRc = RemoteConfig;
                var prevTreeCfg = Schedule.treeTopClimbEvent;
                var prevFoodCfg = Schedule.foodStreakEvent;
                var prevAlbumCfg = Schedule.cardCollectionLiveOps;
                try
                {
                    var rc = new Native068RemoteStub { IsTimeReady = false };
                    rc.Keys["unlockBoosterReward"] = "4";
                    rc.Keys["monthlyLeaderboardEnabled"] = "false";
                    rc.Keys["foodStreakEvent"] = "{\"liveOpsEnable\":true,\"levelShow\":30,\"startTime\":\"2026-11-25T00:00:00Z\",\"durationHours\":48,\"useDeepLink\":false,\"deepLinkURL\":\"\"}";
                    rc.Keys["treeTopClimbEvent"] = "{\"liveOpsEnable\":false,\"levelShow\":48,\"startTime\":\"2026-11-25T00:00:00Z\",\"durationHours\":72,\"useDeepLink\":false,\"deepLinkURL\":\"\"}";
                    RemoteConfig = rc;
                    RefreshEventConfiguration();
                    Check(GetUnlockBoosterReward() == 4 && !IsMonthlyLeaderboardRemoteEnabled, "Direct 0.68 RC scalar keys");
                    Check(!FoodUnlocked && !CanClimb, "IFlowEventClockStatus.IsTimeReady=false hides duration events");
                    rc.IsTimeReady = true;
                    RefreshEventConfiguration();
                    Check(FoodUnlocked && Schedule.foodStreakEvent.durationHours == 48 && !CanClimb, "Direct 0.68 foodStreakEvent enabled (48h) & treeTopClimbEvent disabled");
                }
                finally
                {
                    RemoteConfig = prevRc;
                    Schedule.treeTopClimbEvent = prevTreeCfg;
                    Schedule.foodStreakEvent = prevFoodCfg;
                    Schedule.cardCollectionLiveOps = prevAlbumCfg;
                    RefreshEventConfiguration();
                }
                Check(GetUnlockBoosterReward() == UnlockBoosterReward && IsMonthlyLeaderboardRemoteEnabled, "Default 0.68 RC fallback");
                Debug.Log("P0_REMOTE_CONFIG_068_OK");

                // 3) 23-step HomeFlowOrder.Create (RID 13196) FoodStreakProgress (#6) & once-per-entry OpenHomeCount++
                int savedDaily = PlayerPrefs.GetInt(DailyClaimDateKey, 0);
                int savedSummary = PlayerPrefs.GetInt(PassKey + ".Summary", 0);
                var savedLiveForRunner = Live;
                try
                {
                    PlayerPrefs.SetInt(DailyClaimDateKey, LocalCalendarDate);
                    PlayerPrefs.DeleteKey(PassKey + ".Summary");
                    Live = new LiveProgress
                    {
                        dropSeasonId = Schedule.cardCollectionLiveOps.season,
                        rushSaveVersion = 1,
                        rushState = FoodRushState.Joined,
                        rushEnd = EventNow + 3600,
                        raceNotice = true,
                        treeTutorial = true,
                        raceTutorial = true,
                        albumTutorial = true
                    };
                    RefreshFoodStreak();
                    food.pendingPresentation = true;
                    food.pendingEarned = 15;
                    food.pendingFactor = 5;
                    var actualStep = ui.ResolveHomeFlowStep(null, false);
                    Check(actualStep == FlowUI.HomeFlowStepKind.FoodStreakProgress,
                        "HomeQueue #6 FoodStreakProgress before FoodRushResult (got " + actualStep + ")");
                    CompleteFoodStreakPresentation();
                    var nextAfterStreak = ui.ResolveHomeFlowStep(null, false);
                    Check(!HasPendingFoodStreakPresentation && nextAfterStreak == FlowUI.HomeFlowStepKind.FoodRushResult,
                        "FoodStreakProgress cleared -> FoodRushResult next (got " + nextAfterStreak + ")");
                    Live.raceNotice = false;

                    // Verify once-per-entry OpenHomeCount++ & shownMask anti-loop across sequential HomeFlow advances
                    int savedHigh = highestLevel;
                    if (highestLevel < 20) highestLevel = 20;
                    Live.openHomeCount = 0;
                    Live.isStarterPackShown = false;
                    Live.isStarterClaimed = false;
                    int afterFirst = 0;
                    ui.VerifyHomeEntryFollowUp(() =>
                    {
                        afterFirst = Live.openHomeCount;
                        Live.isStarterPackShown = false; // Even if cleared, follow-up in same Home entry must NOT re-run PrepareForEntry!
                    });
                    highestLevel = savedHigh;
                    Check(afterFirst == 1 && Live.openHomeCount == 1,
                        "OpenHomeCount increments once per Home entry, never on popup follow-ups (got " + afterFirst + " / " + Live.openHomeCount + ")");
                    Check(ui.ResolveNextUnshownHomeStep(null, false, 1u << (int)FlowUI.HomeFlowStepKind.LeaderboardTutorial) != FlowUI.HomeFlowStepKind.LeaderboardTutorial,
                        "HomeFlowContext.shownMask prevents re-showing dismissed step");
                }
                finally
                {
                    CompleteFoodStreakPresentation();
                    Live = savedLiveForRunner;
                    if (savedSummary != 0) PlayerPrefs.SetInt(PassKey + ".Summary", savedSummary);
                    else PlayerPrefs.DeleteKey(PassKey + ".Summary");
                    PlayerPrefs.SetInt(DailyClaimDateKey, savedDaily);
                    SaveEvents();
                }
                Debug.Log("P0_HOME_FLOW_RUNNER_OK");
            }
            Live.altitude=3;BeginAttempt();EndAttempt(false);
            Check(Live.altitude==2,"First checkpoint");
            BeginAttempt();Live.treeEnd=EventNow-1;EndAttempt(true);
            Check(Live.altitude==0,"Expired climb attempt");
            BeginAttempt();InitEvents();
            Check(!Live.inAttempt && Live.albumPrize && Live.Count()==54,"Restore");
            Live.treeEnd=EventNow-1;RefreshEvents();
            Check(Live.altitude==0 && Live.claimed==0,"Rollover");
            ui.CheckScreens();
        }
    }
}
#endif
