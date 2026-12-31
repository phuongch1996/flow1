using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        // level1 island.controller and FoodRushData.remainingPlayerGraphicQtys.
        static readonly int[] RacerCount=FlowGame.RushGraphicCounts;
        static string RushPortrait(int id)=> "Racebg_avatar_"+(id switch
        {
            23=>"38_home_collection",24=>"37",25=>"39_thanksgiving_feast",26=>"40_xmas",
            _=>(12+id).ToString()
        });
        static readonly Vector2[] RaceStops={
            new(.45f,.055f),new(.71f,.20f),new(.82f,.36f),new(.51f,.414f),
            new(.19f,.505f),new(.35f,.66f),new(.62f,.75f)};
        FlowSpinMesh RaceClip(Transform parent,string atlas,string clip,float x,float y,float width,float units,string after=null)
        {
            var rect=NewRect(atlas+" "+clip,parent);
            Place(rect,x-width/2,y-.1f,x+width/2,y+.1f);
            var view=rect.gameObject.AddComponent<FlowSpinMesh>();
            view.Race(atlas,clip,units,after==null,after);
            return view;
        }
        RectTransform rushExitPanel;
        System.Action rushGiveUp;
        void ResolveRushExit(bool giveUp)
        {
            if(!rushExitPanel || !rushExitPanel.gameObject.activeSelf)return;
            var callback=rushGiveUp;
            rushGiveUp=null;
            rushExitPanel.gameObject.SetActive(false);
            if(giveUp)callback?.Invoke();
        }
        void ConfirmRushExit(System.Action giveUp,System.Action otherwise)
        {
            if(!game.WarnRushExit){otherwise();return;}
            if(rushExitPanel && rushExitPanel.gameObject.activeSelf)return;
            leaveOverlay.gameObject.SetActive(false);
            if(!rushExitPanel)
            {
                rushExitPanel=NewRect("FoodRushFailedConfirm",contentArea);
                Stretch(rushExitPanel);
                var shade=AddImage(rushExitPanel,"Dim",new Color(.08f,.06f,.1f,.72f),false);
                Stretch(shade.rectTransform);
                shade.raycastTarget=true;
                var area=NewRect("Confirm area",rushExitPanel);
                Place(area,.075f,.17f,.925f,.83f);
                var panel=RewardFrame(area,"Race exit","Food Rush");
                AddIconButton(panel,"Cancel",closeIcon,.85f,.81f,.99f,.95f,()=>ResolveRushExit(false));
                RaceClip(panel,"mascot","idle",.5f,.65f,.42f,320);
                ProfileText(panel,"Penalty","Leaving now will eliminate you from Food Rush.",.08f,.35f,.92f,.53f,26);
                AddHomeControl(panel,"Keep racing",null,"Keep racing",.16f,.205f,.84f,.335f,HomeTone.Lime,()=>ResolveRushExit(false));
                AddHomeControl(panel,"Give up",null,"Give up",.16f,.055f,.84f,.185f,HomeTone.Orange,()=>ResolveRushExit(true));
                RegisterPopup(rushExitPanel,panel);
            }
            rushGiveUp=giveUp;
            rushExitPanel.SetAsLastSibling();
            rushExitPanel.gameObject.SetActive(true);
            PlayPopup(rushExitPanel);
        }

        RectTransform rushModal;
        Text rushCooldown;
        RectTransform RushPanel(string id,string title)
        {
            if(rushModal)
            {
                rushModal.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(rushModal.gameObject);
            }
            rushModal=NewRect(id,eventSheet);
            Place(rushModal,-.07f,-.065f,1.07f,1.265f);
            var dim=AddImage(rushModal,"Dim",new Color(.04f,.08f,.13f,.91f),false);
            Stretch(dim.rectTransform);
            dim.raycastTarget=true;
            var area=NewRect("Body",rushModal);
            Place(area,.025f,.025f,.975f,.975f);
            return RewardFrame(area,id+" frame",title);
        }
        void RushButton(RectTransform panel,string title,System.Action action)
        {
            AddHomeControl(panel,title,null,title,.13f,.065f,.87f,.215f,HomeTone.Lime,action);
        }
        void OpenTutorial(bool first)
        {
            var panel=RushPanel("FoodRushTutorial","How to play");
            RaceClip(panel,"mascot","tuttorial",.47f,.655f,.35f,320);
            ProfileText(panel,"Rules","Win "+game.Rules.rushWins+" levels in a row. Lose once and you fall off the island!\n\nSurvivors share "+game.Rules.rushFund.ToString("N0")+" gold.",.07f,.23f,.93f,.52f,23);
            RushButton(panel,"Got it",()=>{
                if(first){game.FinishRaceTutorial();ShowEvents(EventPage.Rush);}
                else rushModal.gameObject.SetActive(false);
            });
        }
        void FoodRushJoinPopup()
        {
            var panel=RushPanel("FoodRushJoinPopup","Food Rush");
            EventArt(panel,"icon_coin_pack_02_big",.26f,.52f,.74f,.82f);
            ProfileText(panel,"Pool","Share "+game.Rules.rushFund.ToString("N0")+" gold",.05f,.415f,.95f,.54f,31);
            ProfileText(panel,"Players","Race with "+game.RaceRemaining+" players. Win "+game.Rules.rushWins+" levels in a row!",.09f,.235f,.91f,.425f,24);
            AddIconButton(panel,"Close",closeIcon,.84f,.80f,.99f,.95f,()=>CloseFeatures());
            AddHomeControl(panel,"Help",null,"?",.015f,.805f,.155f,.945f,HomeTone.Orange,()=>OpenTutorial(true));
            RushButton(panel,"Join race",()=>{
                game.RaceAction();
                if(!progress.joined){ShowEvents(EventPage.Rush);return;}
                game.Audio.EventSound("FoodRush_Move");
                game.StartCoroutine(FindingPlayerSequence());
            });
        }
        IEnumerator FindingPlayerSequence()
        {
            var panel=RushPanel("FindingPlayerSequence","Finding players");
            var qty=ProfileText(panel,"Players","0 / "+game.RaceRemaining,.29f,.226f,.71f,.317f,27);
            var nodes=new RectTransform[13];
            for(int i=0;i<nodes.Length;i++)
            {
                float angle=i*Mathf.PI/6;
                var p=new Vector2(.5f,.579f)+(i==0?Vector2.zero:new Vector2(.347f*Mathf.Sin(angle),.196f*Mathf.Cos(angle)));
                float size=i==0?.123f:.064f;
                nodes[i]=EventArt(panel,RushPortrait(i==0?ProfileAvatar:progress.playerGraphicDatas[i].avatarId),
                    p.x-size,p.y-size*.76f,p.x+size,p.y+size*.76f).rectTransform;
                nodes[i].localScale=Vector3.zero;
            }
            yield return new WaitForSecondsRealtime(.9f);
            for(float t=0;t<3;t+=Time.unscaledDeltaTime)
            {
                if(!panel || !panel.gameObject.activeInHierarchy)yield break;
                qty.text=Mathf.RoundToInt(game.RaceRemaining*Mathf.Clamp01(t/2.2f))+" / "+game.RaceRemaining;
                for(int i=0;i<nodes.Length;i++)
                    nodes[i].localScale=Vector3.one*Mathf.SmoothStep(0,1,(t-.2f*i)/.25f);
                yield return null;
            }
            if(!panel || !panel.gameObject.activeInHierarchy)yield break;
            qty.text=game.RaceRemaining+" / "+game.RaceRemaining;
            foreach(var node in nodes)node.localScale=Vector3.one;
            RushButton(panel,"Continue",()=>ShowEvents(EventPage.Rush));
        }

        // level1, PathFollower references in the order serialized by IslandMoveOnFailed.
        static readonly float[] LeafDelays={0,.05f,.3f,.1f,.3f};
        static readonly Vector2[,] LeafPaths={
            {new(199,101),new(384,146),new(554,26),new(945,-348)},
            {new(348,101),new(516,662),new(731,763),new(1182,1068)},
            {new(7.3f,92.3f),new(281,535),new(601,592),new(1078,870)},
            {new(-332,98),new(-534,670),new(-737,744),new(-1212,1062)},
            {new(-113,80),new(-338,-258),new(-606,-294),new(-1200,-7)}
        };
        IEnumerator DriftLeaf(RectTransform tile,int index)
        {
            yield return new WaitForSecondsRealtime(1+LeafDelays[index]);
            if(!tile || !tile.gameObject.activeInHierarchy)yield break;
            var parent=(RectTransform)tile.parent;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/3f)
            {
                if(!tile || !tile.gameObject.activeInHierarchy)yield break;
                float u=1-t;
                var point=u*u*u*LeafPaths[index,0]+3*t*u*u*LeafPaths[index,1]+3*t*t*u*LeafPaths[index,2]+t*t*t*LeafPaths[index,3];
                tile.anchoredPosition=(point-LeafPaths[index,0])*(parent.rect.width/1080f);
                yield return null;
            }
            if(tile)tile.gameObject.SetActive(false);
        }
        IEnumerator IslandFailure(FlowSpinMesh island)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!island || !island.gameObject.activeInHierarchy)yield break;
            game.Audio.EventSound("FoodRush_Lose");
            island.Race("island","lose",1278,false,"lose_idle");
        }
        void FoodRushFailedPopup()
        {
            var panel=RushPanel("FoodRushFailedPopup","Race lost");
            RaceClip(panel,"island","lose_idle",.5f,.675f,.54f,1278);
            ProfileText(panel,"Lost","You fell off the island!\nTry again in",.05f,.37f,.95f,.52f,25);
            rushCooldown=ProfileText(panel,"FoodRushTimeFailedCooldown",Remaining(progress.retryAt),.05f,.225f,.95f,.37f,36);
            RushButton(panel,"Back home",()=>CloseFeatures());
        }
        void RewardPopup(bool celebrate)
        {
            var panel=RushPanel("RewardPopup","You won!");
            var prize=EventArt(panel,"icon_coin_pack_02_big",.28f,.54f,.72f,.83f);
            for(int i=-1;i<=1;i++)
                EventArt(panel,RushPortrait(i==0?ProfileAvatar:UnityEngine.Random.Range(0,27)),.42f+i*.195f,.41f,.58f+i*.195f,.55f);
            ProfileText(panel,"Share",game.RaceRemaining+" winners share "+game.Rules.rushFund.ToString("N0")+" gold",.055f,.325f,.945f,.415f,22);
            ProfileText(panel,"Amount","+"+game.RaceGold+" gold",.05f,.213f,.95f,.335f,35);
            if(celebrate)game.Audio.EventSound("ui_ShowReward");
            RushButton(panel,"Done",()=>{
                if(celebrate)FlyGold(prize.rectTransform,game.RaceGold,true);
                CloseFeatures();
            });
        }
        void ShowPlayerQtyDescription()=>RushInfo("Players left",game.RaceRemaining+" players are still in the race. Each win takes you one island closer to the prize.");
        void ShowPrizeDescription()=>RushInfo("Prize pool","The "+game.Rules.rushFund.ToString("N0")+" gold prize is divided equally among everyone who wins "+game.Rules.rushWins+" levels in a row.");
        void RushInfo(string title,string body)
        {
            var panel=RushPanel("ElementDescription",title);
            EventArt(panel,title=="Prize pool"?"icon_coin_pack_03":"Rush",.31f,.55f,.69f,.81f);
            ProfileText(panel,"Description",body,.085f,.245f,.915f,.55f,26);
            var info=rushModal;
            RushButton(panel,"Got it",()=>info.gameObject.SetActive(false));
            game.StartCoroutine(FadeRushInfo(info));
        }
        IEnumerator FadeRushInfo(RectTransform info)
        {
            var group=info.gameObject.AddComponent<CanvasGroup>();
            for(float t=0;t<2.75f;t+=Time.unscaledDeltaTime)
            {
                if(!info || !info.gameObject.activeInHierarchy)yield break;
                group.alpha=Mathf.Clamp01(Mathf.Min(t,2.75f-t)/.25f);
                yield return null;
            }
            if(info)info.gameObject.SetActive(false);
        }
        IEnumerator RushResultDelay(RectTransform board,bool lost,System.Action finish)
        {
            yield return new WaitForSecondsRealtime(lost?4.5f:.5f);
            if(!board || !board.gameObject.activeInHierarchy)yield break;
            finish();
            if(lost)FoodRushFailedPopup();
            else RewardPopup(true);
        }
        void RaceView(bool animate)
        {
            bool lost=progress.retryAt>FlowGame.EventNow;
            bool tutorial=!progress.raceTutorial && !lost && !progress.joined && !progress.racePaid && !progress.raceExpired;
            int step=progress.rush;
            int from=animate?Mathf.Clamp(progress.raceFrom,0,5):step;
            var board=AddImageBox(eventSheet,"Race lagoon",.01f,tutorial?.28f:.225f,.99f,.91f,FromHex("4BCBDC"));
            board.gameObject.AddComponent<RectMask2D>();
            RaceClip(board,"decor","decor1",.92f,.58f,.23f,250);
            RaceClip(board,"decor","decor2",.06f,.28f,.32f,430);
            EventArt(board,"Raceisland_level_00",.10f,-.105f,.80f,.135f);
            FlowSpinMesh leaf=null;
            for(int i=1;i<6;i++)
            {
                var point=RaceStops[i];
                string skin="0"+i;
                bool jump=animate && !lost && step==i;
                var tile=RaceClip(board,"leaf",skin+"idle",point.x,point.y,.26f,335);
                if(jump)leaf=tile;
                if(lost && animate)game.StartCoroutine(DriftLeaf(tile.rectTransform,i-1));
                else if(!lost && i<from)tile.gameObject.SetActive(false);
            }
            var island=RaceClip(board,"island",lost && !animate?"lose_idle":"idle",.625f,.737f,.415f,1278);
            if(lost && animate)game.StartCoroutine(IslandFailure(island));
            if(progress.racePaid && !animate)RaceClip(board,"chest","idle_open",.51f,.36f,.36f,400);
            if((progress.joined || progress.racePaid || (lost && animate)) && !progress.raceExpired)
            {
                var owner=progress;
                int mask=animate && owner.raceBeforeMask!=0?owner.raceBeforeMask:game.RushAliveMask;
                long deadline=owner.rushEnd;
                var visible=new System.Collections.Generic.List<int>();
                for(int j=0;j<16;j++)if((mask&(1<<j))!=0)visible.Add(j);
                int count=visible.Count,remaining=count;
                void Finish()=>game.FinishRacePresentation(owner,deadline,from,mask);
                if(lost && animate)game.StartCoroutine(RushResultDelay(board,true,Finish));
                void Landed()
                {
                    if(--remaining!=0 || lost || !board || !board.gameObject.activeInHierarchy)return;
                    if(owner.racePaid)
                    {
                        RaceClip(board,"chest","change",.51f,.36f,.36f,400,"idle_open");
                        game.StartCoroutine(RushResultDelay(board,false,Finish));
                    }
                    else
                    {
                        Finish();
                        foreach(var button in eventSheet.GetComponentsInChildren<Button>())button.interactable=true;
                    }
                }
                int survivor=RacerCount[step];
                for(int i=count-1;i>=0;i--)
                {
                    var player=owner.playerGraphicDatas[visible[i]];
                    var avatar=EventArt(board,RushPortrait(player.isMainPlayer?ProfileAvatar:player.avatarId),0,0,1,1).rectTransform;
                    float size=player.isMainPlayer?.092f:.059f;
                    var start=RacerPoint(from,i,count);
                    PositionRacer(avatar,start,size);
                    if(animate)
                    {
                        bool fall=lost || player.isFailed;
                        var target=fall?new Vector2(start.x+(i%2==0?-.22f:.22f),-.18f):RacerPoint(step,--survivor,RacerCount[step]);
                        int rank=fall?-1:survivor;
                        game.StartCoroutine(RaceJump(avatar,start,target,size,rank,fall,()=>{
                            if(rank==0 && leaf)leaf.Race("leaf","0"+step+"jump",335,false,"0"+step+"idle");
                            Landed();
                        }));
                    }
                }

            }
            if(progress.raceExpired)
            {
                Caption("Race over",.14f,.215f);
                Nav("Done",.28f,.004f,.95f,.12f,CloseFeatures);
                return;
            }
            if(!progress.joined && !lost && !progress.racePaid)
            {
                if(tutorial)OpenTutorial(true);
                else FoodRushJoinPopup();
                return;
            }
            if(!animate && lost){FoodRushFailedPopup();return;}
            if(!animate && progress.racePaid){RewardPopup(false);return;}
            if(!lost && !progress.racePaid)
            {
                Nav(game.RaceRemaining+" left",.02f,.134f,.44f,.218f,ShowPlayerQtyDescription,!animate);
                Nav(game.Rules.rushFund.ToString("N0")+" gold",.46f,.134f,.98f,.218f,ShowPrizeDescription,!animate);
                Nav("?",.27f,.005f,.43f,.105f,()=>OpenTutorial(false),!animate);
                Nav("Play  "+step+"/"+game.Rules.rushWins,.45f,.005f,.98f,.105f,()=>{
                    game.FinishRacePresentation(progress,progress.rushEnd,from,progress.raceBeforeMask);
                    CloseFeatures();game.Open(game.LevelNumber);
                });
            }
        }
        // PlayerPositionGroup offsets shared by all seven groups.
        static readonly Vector2[] RushSlots={
            new(0,0),new(45,11),new(-45,11),new(71.8f,19.3f),new(-71.8f,19.3f),
            new(-94,34),new(94,34),new(0,35.1f),new(-60.2f,50.9f),new(0,50.9f),
            new(60.2f,50.9f),new(83.8f,65.5f),new(0,65.5f),new(-83.8f,65.5f),
            new(32,82.9f),new(-32,82.9f)
        };
        static Vector2 RacerPoint(int step,int i,int count)=>
            RaceStops[step]+Vector2.up*.049f+RushSlots[i]/700f;
        static void PositionRacer(RectTransform avatar,Vector2 point,float size)
        {
            var half=new Vector2(size*.5f,size*.65f);
            avatar.anchorMin=point-half;
            avatar.anchorMax=point+half;
        }
        // RID 3768 and sharedassets1 OnStartJump. Both scenes serialize power 18, ease 1, duration 0.5.
        const float RushFlight=.5f;
        static float RushDelay(int rank)=>.6f+.1f*rank;
        static void SampleJump(RectTransform avatar,Vector2 start,Vector2 end,float size,bool fall,float t)
        {
            var p=Vector2.Lerp(start,end,fall?t*t:t);
            if(!fall)
            {
                const float height=18f/700f;
                p.y+=4*height*t*(1-t);
            }
            PositionRacer(avatar,p,size);
            avatar.localRotation=Quaternion.Euler(0,0,fall?105*t:Mathf.Lerp(0,-6,t*3)+Mathf.Lerp(0,12,t*3-1)-Mathf.Lerp(0,6,t*3-2));
        }
        IEnumerator RaceJump(RectTransform avatar,Vector2 start,Vector2 end,float size,int rank,bool fall,System.Action landed)
        {
            if(!fall)
            {
                yield return new WaitForSecondsRealtime(RushDelay(rank));
                for(float t=0;t<1;t+=Time.unscaledDeltaTime*3)
                {
                    if(!avatar || !avatar.gameObject.activeInHierarchy)yield break;
                    float squash=.13f*Mathf.Sin(t*Mathf.PI);
                    avatar.localScale=new Vector3(1+squash,1-squash,1);
                    yield return null;
                }
                if(!avatar || !avatar.gameObject.activeInHierarchy)yield break;
                avatar.localScale=Vector3.one;
                game.Audio.EventSound(rank%2==0?"FoodRush_Jump_1":"FoodRush_Jump_2");
            }
            else yield return new WaitForSecondsRealtime(.35f);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/RushFlight)
            {
                if(!avatar || !avatar.gameObject.activeInHierarchy)yield break;
                SampleJump(avatar,start,end,size,fall,t);
                yield return null;
            }
            if(!avatar || !avatar.gameObject.activeInHierarchy)yield break;
            if(fall)avatar.gameObject.SetActive(false);
            else
            {
                PositionRacer(avatar,end,size);
                avatar.localRotation=Quaternion.identity;
            }
            landed();
        }
    }
}
