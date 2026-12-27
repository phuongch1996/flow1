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
            Canvas.ForceUpdateCanvases();
            camera.Render();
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
                if(duplicateCard)CaptureEvents("CardResolve");
            }
            if(duplicateCard)
            {
                TickSpinBoard(resolveStart+.8f+flightDuration*.5f);
                if(!flyingToken.gameObject.activeSelf || Vector2.Distance(flightStart,flyingToken.anchoredPosition)<1)
                    throw new Exception("Ticket flight");
                if(rewardTap.transform.GetChild(0).gameObject.activeSelf || spinLabel.transform.parent.gameObject.activeSelf)
                    throw new Exception("Stale receipt or prompt during ticket flight");
                CaptureEvents("TicketFlight");
                TickSpinBoard(resolveStart+.8f+flightDuration+.0875f);
                if(flyingToken.gameObject.activeSelf || tokenTarget.localScale.x<1.24f)
                    throw new Exception("Ticket collection");
            }
            TickSpinBoard(resolveStart+2);
            if(rewardOverlay!=null || progress.spinRevision!=revision || progress.tokens!=tokens)
                throw new Exception("Reward delivery repeated");
            return resolveStart+2;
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
        internal void ShowSpinForCheck()=>ShowEvents(EventPage.Spin);
        internal void CheckSpinPath(LiveSchedule.Pool pool,SpinRecord record)
        {
            float now=0;
            BeginSpinPath(pool.entries,record,now);
            if(spinBalance.text!=progress.tokens.ToString())throw new Exception("Tickets after debit");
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
                TickSpinBoard(now+1.02f);
                if(spinFrames[0].transform.parent.localScale.x<=spinFrames[1].transform.parent.localScale.x)
                    throw new Exception("Corners should refresh first");
                TickSpinBoard(now+2);
            }
            CloseFeatures();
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
            fx=PackReveal(0,1.6f);
            if(!fx.MoveNext())throw new Exception("Missing revealed cards");
            CaptureEvents("PackResults");
            CloseFeatures();
        }
        internal void ClimbTestFrame(string label)
        {
            if(label=="Start"){ShowEvents(EventPage.Climb);return;}
            CaptureEvents("Climb"+label);
            if(label=="Reward")CloseFeatures();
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
                    game.FinishRaceTutorial();
                    for(int i=0;i<=6;i++)
                    {
                        progress.rush=i;progress.raceFrom=Math.Max(0,i-1);
                        progress.racePaid=i==6;progress.joined=i<6;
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
                    progress.joined=progress.racePaid=false;progress.rush=0;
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
            for(int i=0;i<6;i++) ChangeSet(1);
            // Capture Home with all 0.68 Event buttons unlocked (Lv 80), QA panel, Daily, Leaderboard, Food Streak.
            // Uses the real non-destructive QA Sandbox and verifies full restoration afterward!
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
            OpenFoodStreak();
            CaptureEvents("FoodStreak");
            CloseFeatures();
            game.EndQaSandbox();
            if (game.QaSandboxActive || game.Gold != realGoldBeforeQa || game.HighestLevelForHomeFlow != realLvBeforeQa)
                throw new Exception("QA sandbox did not restore real save cleanly");
            Debug.Log("QA_SANDBOX_ISOLATION_OK");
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
            yield return new WaitForSecondsRealtime(.85f);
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
            JsonUtility.FromJsonOverwrite(previous,Live);SaveEvents();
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
            if(System.IO.File.Exists("Library/CannonArm.txt"))
            {
                int n=0;
                foreach(string line in System.IO.File.ReadLines("Library/CannonArm.txt"))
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
            if(System.IO.File.Exists("Library/CannonDispatch.txt"))
            {
                int rows=0;
                foreach(var line in System.IO.File.ReadLines("Library/CannonDispatch.txt"))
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
                    SpendCannonHit(testQueue,slots,2,flags[0]=="1",flags[1]=="1",n=>0);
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
            SpendCannonHit(pipeQueue,new List<QueuePiece>(),2,true,true,n=>0);
            if(pipeQueue.Peek(0)!=null)throw new Exception("Cannon pipe fire/normal removal");
            var linkA=Box(0,0,1);linkA.data.linkGroupId=7;
            var linkB=Box(1,0,3);linkB.data.linkGroupId=7;
            var linkQueue=new FlowQueue(new QueueGridDefinition{columns=2,initialBlocks=new[]{linkA,linkB}});
            if(!linkQueue.SpendCannonUnit(2,n=>0) || linkQueue.Peek(0)!=null || linkQueue.Peek(1).LinkGroupId!=0)
                throw new Exception("Cannon link group release");
            var leftTray=new List<QueuePiece>{QueuePiece.FromRaw(Box(0,0,2)),QueuePiece.FromRaw(Box(1,0,2))};
            SpendCannonHit(new FlowQueue(new QueueGridDefinition{columns=1,initialBlocks=Array.Empty<QueueRecord>()}),leftTray,2,false,true,n=>0);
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
            StarBlaster();StarBlaster();
            yield return new WaitForSeconds(.72f);
            ui.CaptureGun();
            float gunLimit=Time.realtimeSinceStartup+20;
            while(CannonBusy && Time.realtimeSinceStartup<gunLimit)yield return null;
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
            Live=original;SaveEvents();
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

        void VerifyArmRandom()
        {
            const string path="Library/RandomArm.tsv";
            if(!System.IO.File.Exists(path))
            {
                Debug.Log("ARM_RANDOM_SKIPPED Run Audit068/gacha_arm.py first");
                return;
            }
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
            const string comparePath="Library/GuaranteeArm.tsv";
            const string selectorPath="Library/SelectorArm.tsv";
            if(!System.IO.File.Exists(comparePath) || !System.IO.File.Exists(selectorPath))
            {
                Debug.Log("ARM_SELECTION_SKIPPED Run Audit068/gacha_arm.py first");
                return;
            }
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
            const string path="Library/DropArm.tsv";
            if(!System.IO.File.Exists(path))
            {
                Debug.Log("ARM_DROP_SKIPPED Run Audit068/gacha_arm.py first");
                return;
            }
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
            const string path="Library/GachaArm.tsv";
            if(!System.IO.File.Exists(path))
            {
                Debug.Log("ARM_WEIGHTS_SKIPPED Run Audit068/gacha_arm.py first");
                return;
            }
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
            const string progressPath="Library/ProgressArm.tsv";
            if(!System.IO.File.Exists(progressPath)){
                Debug.Log("ARM_PROGRESS_SKIPPED Run Audit068/progress_arm.py first");
                return;
            }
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
            string path=seeded?"Library/SeededArm.tsv":"Library/Gacha068.tsv";
            if(!System.IO.File.Exists(path))
            {
                Debug.Log("GACHA_REPLAY_SKIPPED Missing "+path);
                return;
            }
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
            string payload=JsonUtility.ToJson(remote);
            Assert(TryApplyAlbumSnapshot(payload,local),"snapshot import");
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
            SetGold(balances[0]);PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Slot),balances[1]);
            Live=prior;SaveEvents();
            Debug.Log("ALBUM_RECOVERY_OK");
        }
        bool failSpinGrant;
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
            ui.CheckScreens();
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
            }
            levelNumber=savedLevel;
            Check(Live.rushPrize && Live.altitude==6 && Live.packs==0,"Win sequence");
            int start=gold;
            int[] prizes={833,769,714};
            int expectedRush=prizes[Live.raceTableId-1];
            MarkRaceShown(); MarkRaceShown(); RaceAction();
            Check(gold==start+expectedRush && !Live.joined && Live.racePaid,"Race grant");
            Live.rushEnd=EventNow-1;
            RaceAction();
            Check(Live.raceExpired && !Live.joined,"Wait for reinitialization");
            InitEvents();RaceAction();
            BeginAttempt(); EndAttempt(true); BeginAttempt(); EndAttempt(false);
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
                    RaceReminderDue(Live.remindAt)==(Difficulty==0),"Reminder");
                Live.rushEnd-=300;
                end=Live.rushEnd;
                Live.raceTableId=index+1;
                RaceAction();
                Check(Live.rushEnd==end && Live.joined && RaceRemaining==100,"Join deadline");
                for(int win=1;win<=6;win++)
                {
                    BeginAttempt();EndAttempt(true);
                    if(win==3)InitEvents();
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
            Live.tokens=SpinPrice-1;
            Check(SpinEvent()==-1,"Insufficient tickets");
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
                    if(i==8 && pool==0)
                    {
                        string snapshot=JsonUtility.ToJson(Live);
                        int cash=gold;
                        failSpinGrant=true;
                        Check(SpinEvent(id)<0 && gold==cash && JsonUtility.ToJson(Live)==snapshot &&
                              !PlayerPrefs.HasKey(SpinKey),"Grant rollback");
                        failSpinGrant=false;
                    }
                    if(pool==1 && i==5)
                        for(int card=36;card<45;card++)Live.owned|=1L<<card;
                    if(pool==0 && (i==5 || i==8 || i==11) || pool==1 && i==5)ui.ShowSpinForCheck();
                    int slot=pool==0 && i==0 ? ui.ClickSpinForCheck(out id) : SpinEvent(id);
                    if(pool==0 && (i==5 || i==8 || i==11) || pool==1 && i==5)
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
            for(int i=0;i<6;i++){
                Check(ClaimAlbum(i) && !ClaimAlbum(i),"Set grant");
                Check(Live.albumPrize==(i==5) && Live.HasCosmetic(11)==(i>=3) &&
                    Live.HasCosmetic(12)==(i==5) && Live.HasCosmetic(26)==(i==5),"Cosmetic gate "+i);
            }
            InitEvents();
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
                DoubleSpeedRemaining>=TimeSpan.FromDays(6.9),"SpeedUpPack1 7d");
            int tgGold=gold;
            var tgBoosters=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            Check(PreviewOffer(3,1) && !PreviewOffer(3,1) && Live.HasCosmetic(25) &&
                gold==tgGold+2000,"ThanksGiving1 0.68");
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
            ArchiveRank("2026-01",9999);
            ArchiveRank("2026-01",9999);
            Check(Live.seasons[0].prize==5000 && Live.seasons[0].place==1 && Live.offerChoice==1,"Season and offer records");
            start=gold;
            var lbBoosters=Array.ConvertAll(new[]{0,1,2,3},i=>BoosterUses((BoosterKind)i));
            ClaimSeason();ClaimSeason();
            Check(gold==start+5000 && Live.seasons[0].collected && !HasPendingSeasonReward,"Rank #1 gold");
            for(int i=0;i<4;i++) Check(BoosterUses((BoosterKind)i)==lbBoosters[i]+3,"Rank #1 booster "+i);
            // Verify booster-only rank (#4: 2x Blaster + 1x UFO) is claimable even with 0 gold.
            int rank4Score = OfflineRivalScore("2025-12", 2) - 1;
            ArchiveRank("2025-12", rank4Score);
            Check(Live.seasons[0].place==4 && Live.seasons[0].prize==0 && HasPendingSeasonReward,"Rank #4 booster-only pending");
            int b4Blaster=BoosterUses(BoosterKind.Blaster), b4Ufo=BoosterUses(BoosterKind.Ufo);
            ClaimSeason();
            Check(BoosterUses(BoosterKind.Blaster)==b4Blaster+2 && BoosterUses(BoosterKind.Ufo)==b4Ufo+1 && !HasPendingSeasonReward,"Rank #4 claimed");
            PlayerPrefs.DeleteKey("FLow.Tutorial.Leaderboard");
            Check(!LeaderboardTutorialSeen,"LB tutorial initial");
            MarkLeaderboardTutorialSeen();
            Check(LeaderboardTutorialSeen,"LB tutorial marked");
            foreach(var clip in new[]{"RankRewardtop1_appear","RankRewardtop1_idle","RankRewardtop10_appear","RankRewardtop10_idle"})
                Check(Resources.Load<TextAsset>("Flow/Events/"+clip)!=null,"LB reward spine "+clip);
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
            if (!string.IsNullOrEmpty(savedPassJson)) { PlayerPrefs.SetString(PassKey, savedPassJson); LoadPass(); }
            PlayerPrefs.DeleteKey("FLow.Tutorial.BattlePass");
            Check(!PassTutorialSeen,"Pass tut initial");
            MarkPassTutorialSeen();
            Check(PassTutorialSeen,"Pass tut marked");
            Check(Resources.Load<TextAsset>("Flow/Events/PassIconidle")!=null &&
                Resources.Load<TextAsset>("Flow/Events/PassBonusIdle")!=null,"Pass spine");
            Debug.Log("BATTLE_PASS_OK");

            // Phase 5 & 6: Lucky Spin ARM64 SplitMix64 bit-exact vectors + Album Spine & cross-season trophies.
            if(System.IO.File.Exists("Library/SpinRngVectors.txt"))
            {
                int vecs=0;
                foreach(var line in System.IO.File.ReadLines("Library/SpinRngVectors.txt"))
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
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.DailyLogin,"HomeQueue #1 DailyLogin");
            PlayerPrefs.SetInt(DailyClaimDateKey, LocalCalendarDate);
            Live.seasons.Insert(0, new LiveProgress.Season{month="2025-11",score=50,place=1,prize=5000,collected=false});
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
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.NoAdsOffer,"HomeQueue #6 NoAdsOffer");
            Live.shownOfferSteps |= 2;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.StarterOffer,"HomeQueue #7 StarterOffer");
            Live.shownOfferSteps |= 1;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.ThanksgivingOffer,"HomeQueue #8 ThanksgivingOffer");
            Live.shownOfferSteps |= 8;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.CardCollectionOffers,"HomeQueue #9 CardCollectionOffers (Lv51<80 skips SpeedUp)");
            Live.shownOfferSteps |= 32 | 64;
            Check(ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.Survey,"HomeQueue #10 Survey");
            // Verify PendingIapRewardStep (Step #2 right after DailyLoginStep, before LeaderboardRewardStep).
            Live.seasons.Insert(0, new LiveProgress.Season{month="2025-11",score=50,place=1,prize=5000,collected=false});
            QueuePendingIapReward(StoreProductId(0), "Starter Pack restored", OfferPackItems(0, 0), offerIndex: 0);
            Check(HasPendingIapReward && ui.ResolveHomeFlowStep(null,true)==FlowUI.HomeFlowStepKind.PendingIapReward,"HomeQueue #2 PendingIapReward");
            int iapGoldBefore = gold;
            Check(ClaimPendingIapReward(out var iapSummary) && !HasPendingIapReward && gold == iapGoldBefore + 2000 && iapSummary == "Starter Pack restored","PendingIapReward claim");
            Check(StoreProductId(0)=="foodhunt.starterpack" && StoreProductId(1,0)=="foodhunt.vgf.noadspack" &&
                StoreProductId(1,1)=="foodhunt.noads" && StoreProductId(3,3)=="foodhunt.vgf.thanks_giving_day_3" &&
                StoreProductId(100)=="com.foodhunt.passpack","Store SKU catalog");
            Check(CanShowInterstitial == !IsRemoveAds,"NoAds interstitial gate");
            Debug.Log("PENDING_IAP_OK");

            // Verify Tier 3 BoxCell extraction (RID 9129 / 9262): Queue -> Tray -> BoxCell (normal + FireBox).
            var emptyQueue = new FlowQueue(new QueueGridDefinition{columns=1,initialBlocks=Array.Empty<QueueRecord>()});
            var emptyTray = new List<QueuePiece>();
            var boardBoxes = new List<QueuePiece>
            {
                new QueuePiece{Kind="NormalQueueBlockDef",ColorId=3,UnitsLeft=2},
                new QueuePiece{Kind="IceMelterQueueBlockDef",ColorId=0,UnitsLeft=1}
            };
            Check(SpendCannonHit(emptyQueue, emptyTray, 3, frozen: true, broken: true, _ => 0, boardBoxes) &&
                boardBoxes[0].UnitsLeft == 1 && boardBoxes[1].UnitsLeft == 0,"Tier 3 BoxCell normal + FireBox");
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
            Check(Live.Count() == 18 && Live.tokens == 500 && Live.packs == 2, "QA Album setup");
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
