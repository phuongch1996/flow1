using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        // TreeClimbExecution.TryGetSeasonWindow -> FoodStreakExecution.ComputeSeasonWindow.
        internal static long ClimbEnd(long now,long start,long period,bool first)
        {
            if(period<=0)throw new ArgumentOutOfRangeException(nameof(period));
            long left=period-((now-start)%period+period)%period;
            return now+left+(first && left<=period*2/3 ? period:0);
        }
        // RID 14346: compare the stored schedule before reusing an active window.
        // Older saves have an end but no fingerprint. Keep their current season.
        bool RefreshClimbWindow(long now)
        {
            var tree=Schedule.treeTopClimbEvent;
            long start=tree.Start;
            bool known=Live.treeScheduleHours>0;
            bool changed=known && (Live.treeScheduleStart!=start || Live.treeScheduleHours!=tree.durationHours);
            Live.treeScheduleStart=start;
            Live.treeScheduleHours=tree.durationHours;
            if(!changed && now<Live.treeEnd)return !known;
            long next=ClimbEnd(now,start,3600L*tree.durationHours,!changed && Live.treeEnd==0);
            if(next!=Live.treeEnd)
            {
                Live.treeEnd=next;
                Live.climbAttempt=Live.treeFly=false;
                Live.altitude=Live.claimed=Live.treeSeen=Live.treePending=0;
                Live.treeHeldCoins=null;
                Live.treeHeldSeconds=null;
            }
            return true;
        }

        internal int ClimbCheckpoint(int score)
        {
            int safe=0;
            foreach(var step in Schedule.steps)
            {
                if(step.score>score)break;
                safe=step.score;
            }
            return safe;
        }
        internal int ClimbLoss => Live.inAttempt && Live.climbAttempt && CanClimb && EventNow<Live.treeEnd
            ? Live.altitude-ClimbCheckpoint(Live.altitude):0;
        void SettleClimb(bool won)
        {
            if(!won)
            {
                Live.altitude=ClimbCheckpoint(Live.altitude);
                // Keep the last presented position for the rollback animation.
                Live.treeFly=false;
                return;
            }
            var steps=Schedule.steps;
            if(Live.altitude>=steps[steps.Length-1].score)return;
            Live.altitude++;
            Live.treeFly=true;
            for(int i=0;i<steps.Length;i++)
            {
                int bit=1<<i;
                if(steps[i].score>Live.altitude)break;
                if((Live.claimed&bit)!=0)continue;
                Live.treeOwed|=bit;
            }
            ResumeClimbGrants();
        }

        // Local transaction identity is (season end, milestone). Persist targets before touching balances.
        [Serializable] internal sealed class ClimbGrant
        {
            public long season;
            public int bit;
            public long[] before,target;
        }

        long[] ClimbBalances() => new long[]{gold,BoosterUses(BoosterKind.Slot),
            BoosterUses(BoosterKind.SweetPick),BoosterUses(BoosterKind.Ufo),
            BoosterUses(BoosterKind.Blaster),infiniteUntil,doubleSpeedExpiryTicks};

        bool PrepareClimbGrant(int i)
        {
            var before=ClimbBalances();
            var target=(long[])before.Clone();
            var prizes=Schedule.steps[i].prizes;
            if(prizes==null || prizes.Length==0)return false;
            foreach(var p in prizes)
            {
                if(p==null || p.amount<=0)return false;
                switch(p.type)
                {
                    case 1:target[0]=Math.Min(int.MaxValue,target[0]+p.amount);break;
                    case 3:target[5]=Math.Max(UtcSeconds,target[5])+60L*p.amount;break;
                    case 17:
                        long start=Math.Max(DateTime.UtcNow.Ticks,target[6]);
                        target[6]=start+Math.Min(DateTime.MaxValue.Ticks-start,TimeSpan.TicksPerMinute*p.amount);
                        break;
                    case >=8 and <=11:
                        int k=p.type-7;
                        target[k]=Math.Min(int.MaxValue,target[k]+p.amount);
                        break;
                    default:return false;
                }
            }
            Live.treeGrant=new ClimbGrant{season=Live.treeEnd,bit=1<<i,before=before,target=target};
            SaveEvents();
            return true;
        }

        bool ResumeClimbGrants()
        {
            if(Live.treeOwed==0)return true;
            for(int i=0;i<Schedule.steps.Length;i++)
            {
                int bit=1<<i;
                if((Live.treeOwed&bit)==0)continue;
                if((Live.claimed&bit)!=0)return false;
                if((Live.treeGrant==null || Live.treeGrant.bit==0) && !PrepareClimbGrant(i))return false;
                var tx=Live.treeGrant;
                if(tx.bit!=bit || tx.season!=Live.treeEnd || tx.before?.Length!=7 || tx.target?.Length!=7)return false;
                var current=ClimbBalances();
                for(int j=0;j<7;j++)
                    if(tx.before[j]!=tx.target[j] && current[j]!=tx.before[j] && current[j]!=tx.target[j])
                        return false; // Do not overwrite another transaction.
                var t=tx.target;
                if(t[0]!=current[0] && t[0]!=tx.before[0])SetGold((int)t[0]);
                for(int j=1;j<=4;j++)
                    if(t[j]!=tx.before[j])PlayerPrefs.SetInt(BoosterUsesKey((BoosterKind)(j-1)),(int)t[j]);
                if(t[5]!=tx.before[5])
                {
                    infiniteUntil=t[5];
                    PlayerPrefs.SetString(PassKey+".Life",infiniteUntil.ToString());
                }
                if(t[6]!=tx.before[6])
                {
                    doubleSpeedExpiryTicks=t[6];
                    PlayerPrefs.SetString(DoubleSpeedExpiryKey,doubleSpeedExpiryTicks.ToString());
                }
                Array.Resize(ref Live.treeHeldCoins,Schedule.steps.Length);
                Array.Resize(ref Live.treeHeldSeconds,Schedule.steps.Length);
                Live.treeHeldCoins[i]=(int)(t[0]-tx.before[0]);
                Live.treeHeldSeconds[i]=Math.Max(0,t[5]-Math.Max(UtcSeconds,tx.before[5]));
                Live.claimed|=bit;
                Live.treePending|=bit;
                Live.treeOwed&=~bit;
                Live.treeGrant=null;
                Live.receipt="Tree Climb  "+Schedule.steps[i].score+"  "+ClimbReward(i);
                SaveEvents();
            }
            return Live.treeOwed==0;
        }

        internal int DisplayGold
        {
            get
            {
                int value=gold;
                if(Live?.treeHeldCoins!=null && CanClimb)
                    for(int i=0;i<Live.treeHeldCoins.Length;i++)
                        if((Live.treePending&(1<<i))!=0)value=Math.Max(0,value-Live.treeHeldCoins[i]);
                return value;
            }
        }
        internal long DisplayInfiniteSeconds
        {
            get
            {
                long value=InfiniteSeconds;
                if(Live?.treeHeldSeconds!=null && CanClimb)
                    for(int i=0;i<Live.treeHeldSeconds.Length;i++)
                        if((Live.treePending&(1<<i))!=0)value=Math.Max(0,value-Live.treeHeldSeconds[i]);
                return value;
            }
        }
        internal void ShowClimbTutorialOnce(){Live.treeTutorial=true;SaveEvents();}
        internal void ClimbPresented(int mask,int score,long end)
        {
            if(!CanClimb || end!=Live.treeEnd || EventNow>=end || score!=Live.altitude)return;
            if(mask!=(Live.treePending & -Live.treePending))return;
            Live.treeSeen=score;
            Live.treePending&=~mask;
            SaveEvents();
        }
        internal void ClimbArrived(long end,int score)
        {
            if(!CanClimb || Live.treeEnd!=end || Live.altitude!=score || EventNow>=end)return;
            Live.treeFly=false;
            SaveEvents();
        }
        internal float ClimbHeight(int score)
        {
            int previous=0;
            float bottom=0;
            for(int i=0;i<Schedule.steps.Length;i++)
            {
                int next=Schedule.steps[i].score;
                float top=512+472*i;
                if(score<=next)return Mathf.Lerp(bottom,top,(score-previous)/(float)(next-previous));
                bottom=top;
                previous=next;
            }
            return bottom;
        }
    }

    public sealed partial class FlowUI
    {
        static readonly int[] ChestTiers={1,1,1,1,2,2,2,3,3,4};
        const float TreeHeight=6175f;
        // TreeClimbAnimationConfig, sharedassets1.assets. Hermite keys (0,0,0) -> (1,1,2).
        const float TreeHold=.2f,TreeDuration=.4f,TreeRollback=.55f,ChestDuration=.5f;
        static readonly AnimationCurve TreeCurve=new AnimationCurve(new Keyframe(0,0,0,0),new Keyframe(1,1,2,2));
        static readonly AnimationCurve ChestCurve=new AnimationCurve(new Keyframe(0,1),new Keyframe(2f/30,1),
            new Keyframe(.2f,.9f),new Keyframe(14f/30,1.1f),new Keyframe(22f/30,.955f),new Keyframe(1,1));
        internal static float TreeContactTime(float from,float to,float marker)
        {
            if(to<=from || marker<=from)return 0;
            if(marker>=to)return TreeDuration;
            float low=0,high=1,fraction=(marker-from)/(to-from);
            for(int j=0;j<14;j++)
            {
                float mid=(low+high)*.5f;
                if(TreeCurve.Evaluate(mid)<fraction)low=mid;else high=mid;
            }
            return high*TreeDuration;
        }

        Action<int> previewTreeChest;
        Action showTreeHelp;
        void ClimbView()
        {
            var viewport=AddImageBox(eventSheet,"Tree viewport",.01f,.215f,.99f,.91f,FromHex("88DFFF"));
            viewport.GetComponent<Image>().raycastTarget=true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var sky=EventArt(viewport,"Climb_bg_sky",0,0,1,1);
            sky.preserveAspect=false;
            var content=NewRect("Tree 6175",viewport);
            // Scale with the viewport, including when switching to the portrait camera.
            Place(content,0,0,1,4.48f);
            content.pivot=new Vector2(.5f,0);
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;
            scroll.content=content;
            scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=80;
            Image Picture(string key,float x,float y,float w,float h)
            {
                var pic=EventArt(content,"Climb_"+key,(x-w/2)/1080,y/TreeHeight,(x+w/2)/1080,(y+h)/TreeHeight);
                pic.preserveAspect=false;
                return pic;
            }
            Picture("bg_sky_top_stars",540,4300,1080,1875);
            Picture("bg_sky_layer_05_cloud",540,350,1600,850);
            Picture("deco_cloud_02_big",960,1970,780,295);
            Picture("deco_cloud_01_small",670,3360,460,244);
            Picture("bg_ground_layer_04_trees",540,300,1700,810);
            Picture("bg_ground_layer_03_trees",540,200,1700,746);
            Picture("bg_ground_layer_02_house",900,165,1300,605);
            for(int j=0;j<9;j++)
                EventArt(content,"Tree",-.179f,(500+j*456)/TreeHeight,.258f,(958+j*456)/TreeHeight).preserveAspect=false;
            Picture("image_ground",540,0,2024,741);
            EventArt(content,"Canopy",-.46f,4467/TreeHeight,.67f,5695/TreeHeight).preserveAspect=false;
            Picture("progress_bar_Treetop_Climb_01",87,215,90,4760);
            var fill=Picture("progress_bar_Treetop_Climb_02",87,215,90,4760);
            fill.type=Image.Type.Filled;
            fill.fillMethod=Image.FillMethod.Vertical;
            fill.fillOrigin=0;
            int score=progress.altitude, pending=progress.treePending;
            int seen=Mathf.Clamp(progress.treeSeen,0,game.Schedule.steps[game.Schedule.steps.Length-1].score);
            long season=progress.treeEnd;
            var status=Caption(score+" / "+game.Schedule.steps[game.Schedule.steps.Length-1].score+"     Checkpoint "+game.ClimbCheckpoint(score),.121f,.212f,21);
            var chests=new Image[ChestTiers.Length];
            var checks=new Image[chests.Length];
            var markers=new Image[chests.Length];
            RectTransform preview=null,swing=null,guide=null;
            previewTreeChest=ShowChestRewards;
            for(int i=0;i<chests.Length;i++)
            {
                int index=i,bit=1<<i;
                float y=727+472*i;
                bool opened=(progress.claimed&bit)!=0 && (pending&bit)==0;
                Picture("shadow_on_tree",186,y-47,198,225);
                Picture("image_slot_chest_03_02",281,y-277,552,317);
                Picture("image_slot_chest_01",281,y-277,552,317);
                var chest=chests[i]=EventArt(content,"Chest"+ChestTiers[i]+(opened?"Open":"Close"),.207f,(y-35)/TreeHeight,.464f,(y+222)/TreeHeight);
                var button=AddPressButton(chest,()=>ShowChestRewards(index));
                button.targetGraphic.raycastTarget=true;
                checks[i]=Picture("icon_check",365,y-145,90,90);
                checks[i].enabled=opened;
                var marker=markers[i]=Picture(game.Schedule.steps[i].score<=seen && (pending&bit)==0?"Circle_Stage_ON":"Circle_Stage_OFF",87,y-69,134,138);
                var label=ProfileText(marker.transform,"Threshold",game.Schedule.steps[i].score.ToString(),0,0,1,1,25);
                marker.preserveAspect=true;
                checks[i].preserveAspect=true;
                label.color=Color.white;
                label.gameObject.AddComponent<Outline>().effectColor=FromHex("623411");
            }
            swing=NewRect("Swing",content);
            Place(swing,0,0,1,1);
            for(int i=0;i<2;i++)
                EventArt(swing,"Climb_image_rope_loop",.655f+i*.20f,1289/TreeHeight,.699f+i*.20f,1).preserveAspect=false;
            var ant=RaceClip(swing,"TreeAnt","Idle",.778f,240/TreeHeight,388/1080f,388);
            bool Active()=>swing && swing.gameObject.activeInHierarchy && game.CanClimb &&
                progress.treeEnd==season && progress.altitude==score;
            float Focus(float height)=>Mathf.Clamp01(((215+height)/TreeHeight*4.48f-.5f)/3.48f);
            void Scroll(float normalized)
            {
                float offset=normalized*3.48f;
                Place(content,0,-offset,1,4.48f-offset);
                content.pivot=new Vector2(.5f,0);
                content.anchoredPosition=Vector2.zero;
            }
            void Position(float height)
            {
                fill.fillAmount=height/4760f;
                float y=(215+height)/TreeHeight;
                Place(swing,0,y,1,1+y);
            }
            float from=game.ClimbHeight(seen),to=game.ClimbHeight(score);
            Position(from);
            Scroll(Focus(from));
            if(seen!=score || pending!=0)game.StartCoroutine(AnimateClimb());
            else if(progress.treeTutorial)game.StartCoroutine(PlayIntro());

            IEnumerator PlayIntro()
            {
                float target=Focus(to);
                if(target==0)yield break;
                scroll.enabled=false;
                bool skip=false;
                var cover=AddImageBox(viewport,"Skip intro",0,0,1,1,Color.clear);
                cover.GetComponent<Image>().raycastTarget=true;
                cover.gameObject.AddComponent<Button>().onClick.AddListener(()=>skip=true);
                float begin=Time.unscaledTime;
                while(Active())
                {
                    float t=skip?1:(Time.unscaledTime-begin-.4f)/1.6f;
                    Scroll(Mathf.SmoothStep(0,target,Mathf.Clamp01(t)));
                    if(t>=1)break;
                    yield return null;
                }
                if(cover)UnityEngine.Object.Destroy(cover.gameObject);
                if(scroll)scroll.enabled=true;
            }

            IEnumerator AnimateClimb()
            {
                scroll.enabled=false;
                float duration=score<seen?TreeRollback:TreeDuration;
                float markerHeight(int i)=>512+472*i;
                float start=Time.unscaledTime;
                if(score>seen)ant.Race("TreeAnt","Active",388,false,"Idle");
                int started=0;
                while(Active())
                {
                    float elapsed=Time.unscaledTime-start-TreeHold;
                    float t=Mathf.Clamp01(elapsed/duration);
                    float height=Mathf.Lerp(from,to,TreeCurve.Evaluate(t));
                    Position(height);
                    Scroll(Focus(height));
                    for(int i=0;i<markers.Length;i++)
                    {
                        int bit=1<<i;
                        if((pending&bit)==0 || (started&bit)!=0 || elapsed<TreeContactTime(from,to,markerHeight(i)))continue;
                        started|=bit;
                        game.StartCoroutine(PlayMarkerReached(i));
                    }
                    if(t>=1)break;
                    yield return null;
                }
                if(!Active())yield break;
                if(pending==0)game.ClimbPresented(0,score,season);
                for(int i=0;i<chests.Length;i++)
                {
                    int bit=1<<i;
                    if((pending&progress.treePending&bit)==0)continue;
                    if(!Active())yield break;
                    Scroll(Focus(markerHeight(i)));
                    var rect=chests[i].rectTransform;
                    var origin=rect.anchoredPosition;
                    bool opened=false;
                    float begin=Time.unscaledTime;
                    while(Active())
                    {
                        float t=Mathf.Clamp01((Time.unscaledTime-begin)/ChestDuration);
                        float scale=ChestCurve.Evaluate(t);
                        rect.localScale=new Vector3(2-scale,scale,1);
                        float jump=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.2f)/(16f/30)));
                        rect.anchoredPosition=origin+Vector2.up*(jump*jump*24*content.rect.height/TreeHeight+
                            (scale-1)*rect.rect.height*.5f);
                        if(!opened && t>=1f/3)
                        {
                            opened=true;
                            chests[i].sprite=EventSprite("Chest"+ChestTiers[i]+"Open");
                            checks[i].enabled=true;
                            game.Audio.EventSound("ui_ShowReward");
                            status.text="Received   "+game.ClimbReward(i);
                        }
                        if(t>=1)break;
                        yield return null;
                    }
                    if(!Active())yield break;
                    rect.anchoredPosition=origin;
                    rect.localScale=Vector3.one;
                    game.ClimbPresented(bit,score,season);
                    RefreshGold();
                    game.RefreshHeartDisplay(true);
                    float initial=Focus(markerHeight(i));
                    float next=Focus(i+1<chests.Length?markerHeight(i+1):to);
                    float after=Time.unscaledTime;
                    while(Active())
                    {
                        float t=(Time.unscaledTime-after-.24f)/.6f;
                        Scroll(Mathf.SmoothStep(initial,next,Mathf.Clamp01(t)));
                        if(t>=1)break;
                        yield return null;
                    }
                }
                if(scroll)scroll.enabled=true;
            }

            IEnumerator PlayMarkerReached(int i)
            {
                var marker=markers[i];
                marker.sprite=EventSprite("Climb_Circle_Stage_ON");
                var halo=EventArt(marker.transform,"ClimbGlow",-1,-1,2,2);
                halo.transform.SetAsFirstSibling();
                float begin=Time.unscaledTime;
                while(Active())
                {
                    float t=Mathf.Clamp01((Time.unscaledTime-begin)/.45f);
                    marker.transform.localScale=Vector3.one*(1+.28f*Mathf.Sin(t*Mathf.PI));
                    halo.color=new Color(1,.85f,.35f,1-t);
                    halo.transform.localScale=Vector3.one*(.6f+t);
                    if(t>=1)break;
                    yield return null;
                }
                if(marker)marker.transform.localScale=Vector3.one;
                if(halo)UnityEngine.Object.Destroy(halo.gameObject);
            }
            void ShowChestRewards(int i)
            {
                if(!Active() || !scroll.enabled || guide)return;
                if(preview)UnityEngine.Object.Destroy(preview.gameObject);
                var step=game.Schedule.steps[i];
                float y=viewport.InverseTransformPoint(chests[i].transform.position).y/viewport.rect.height+.5f;
                float b=y>.5f?.04f:.51f;
                var panel=preview=AddImageBox(viewport,"Chest rewards",.04f,b,.96f,b+.45f,FromHex("FFF2C9"));
                var group=panel.gameObject.AddComponent<CanvasGroup>();
                var dismiss=panel.gameObject.AddComponent<Button>();
                dismiss.onClick.AddListener(()=>UnityEngine.Object.Destroy(panel.gameObject));
                panel.GetComponent<Image>().raycastTarget=true;
                EventArt(panel,"ClimbRewardTitle",.02f,.65f,.72f,.98f);
                ProfileText(panel,"Points",step.score+" pts",.71f,.65f,.98f,.98f,21);
                for(int j=0;j<step.prizes.Length;j++)
                {
                    var item=step.prizes[j];
                    float center=.5f+(j-(step.prizes.Length-1)*.5f)*.23f;
                    FoodPicture(panel,"Prize",FoodPrizeIcon(item.type),center-.1f,.23f,center+.1f,.66f).raycastTarget=false;
                    ProfileText(panel,"Amount",item.amount+(item.type==3 || item.type==17?" min":""),center-.12f,0,center+.12f,.25f,18);
                }
                game.StartCoroutine(FadePreview());
                IEnumerator FadePreview()
                {
                    float start=Time.unscaledTime;
                    while(panel && panel.gameObject.activeInHierarchy)
                    {
                        float t=Time.unscaledTime-start;
                        group.alpha=Mathf.Clamp01(Mathf.Min(t/.2f,(1.5f-t)/.3f));
                        if(t>=1.5f)break;
                        yield return null;
                    }
                    if(panel)UnityEngine.Object.Destroy(panel.gameObject);
                }
            }

            void Help()
            {
                if(guide)return;
                if(preview)UnityEngine.Object.Destroy(preview.gameObject);
                var panel=guide=AddImageBox(eventSheet,"Climb guide",.01f,.13f,.99f,.91f,FromHex("FFF1D3"));
                panel.GetComponent<Image>().raycastTarget=true;
                panel.gameObject.AddComponent<RectMask2D>();
                ProfileText(panel,"Guide title","How to play",.07f,.785f,.93f,.975f,30);
                var labels=new[]{"Win a level to climb one point.","Reach a chest to collect rewards and save your progress.","Lose or quit a level to return to the last checkpoint."};
                for(int i=0;i<3;i++)
                {
                    float y=.665f-.18f*i;
                    if(i==0)
                    {
                        var frame=NewRect("Guide ant",panel);
                        Place(frame,.03f,y-.09f,.255f,y+.09f);
                        frame.gameObject.AddComponent<RectMask2D>();
                        RaceClip(frame,"TreeAnt","Active",.5f,.44f,.53f,388,"Idle");
                    }
                    else EventArt(panel,i==1?"Chest3Open":"Climb_Circle_Stage_ON",.045f,y-.075f,.24f,y+.075f);
                    ProfileText(panel,"Rule",labels[i],.265f,y-.09f,.955f,y+.09f,19,TextAnchor.MiddleLeft);
                }
                var ok=AddButton(panel,"Got it",.24f,.035f,.76f,.185f,()=>{game.ShowClimbTutorialOnce();UnityEngine.Object.Destroy(panel.gameObject);},FromHex("A6EB77"));
                ok.resizeTextMaxSize=22;
                game.StartCoroutine(ShowGuide());
                IEnumerator ShowGuide()
                {
                    float start=Time.unscaledTime;
                    while(panel && panel.gameObject.activeInHierarchy)
                    {
                        float t=Mathf.Clamp01((Time.unscaledTime-start)/.35f);
                        panel.localScale=Vector3.one*(Mathf.SmoothStep(.8f,1,t)+.07f*Mathf.Sin(Mathf.PI*t));
                        if(t>=1)yield break;
                        yield return null;
                    }
                }
            }
            showTreeHelp=Help;
            Nav("How to play",.31f,.005f,.96f,.105f,Help);
            if(!progress.treeTutorial && pending==0)Help();
        }
    }
}
