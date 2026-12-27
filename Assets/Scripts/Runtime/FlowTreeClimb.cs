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
            long left=period-((now-start)%period+period)%period;
            return now+left+(first && left<=period*2/3 ? period:0);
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
                Live.treeSeen=Math.Min(Live.treeSeen,Live.altitude);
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
                GrantPrizes(Array.ConvertAll(steps[i].prizes,p=>new Prize(p.type,p.amount)));
                Live.claimed|=bit;
                Live.treePending|=bit;
                Live.receipt="Tree Climb  "+steps[i].score+"  "+ClimbReward(i);
            }
        }
        internal void ShowClimbTutorialOnce(){Live.treeTutorial=true;SaveEvents();}
        internal void ClimbPresented(int mask,int score,long end)
        {
            if(end!=Live.treeEnd || score!=Live.altitude)return;
            Live.treeSeen=score;
            Live.treePending&=~mask;
            Live.treeFly=false;
            SaveEvents();
        }
        internal void ClimbArrived(){Live.treeFly=false;SaveEvents();}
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
            int seen=Math.Min(score,progress.treeSeen);
            long season=progress.treeEnd;
            var status=Caption(score+" / 75     Checkpoint "+game.ClimbCheckpoint(score),.121f,.212f,21);
            var chests=new Image[ChestTiers.Length];
            var checks=new Image[chests.Length];
            int focus=-1;
            for(int i=0;i<chests.Length;i++)
            {
                int index=i,bit=1<<i;
                float y=727+472*i;
                bool opened=(progress.claimed&bit)!=0 && (pending&bit)==0;
                if((pending&bit)!=0 && focus<0)focus=i;
                Picture("shadow_on_tree",186,y-47,198,225);
                Picture("image_slot_chest_03_02",281,y-277,552,317);
                Picture("image_slot_chest_01",281,y-277,552,317);
                var chest=chests[i]=EventArt(content,"Chest"+ChestTiers[i]+(opened?"Open":"Close"),.207f,(y-35)/TreeHeight,.464f,(y+222)/TreeHeight);
                var button=AddPressButton(chest,()=>status.text=game.Schedule.steps[index].score+" pts   "+game.ClimbReward(index));
                button.targetGraphic.raycastTarget=true;
                checks[i]=Picture("icon_check",365,y-145,90,90);
                checks[i].enabled=opened;
                var marker=Picture(game.Schedule.steps[i].score<=score?"Circle_Stage_ON":"Circle_Stage_OFF",87,y-69,134,138);
                var label=ProfileText(marker.transform,"Threshold",game.Schedule.steps[i].score.ToString(),0,0,1,1,25);
                marker.preserveAspect=true;
                checks[i].preserveAspect=true;
                label.color=Color.white;
                label.gameObject.AddComponent<Outline>().effectColor=FromHex("623411");
            }
            var swing=NewRect("Swing",content);
            Place(swing,0,0,1,1);
            for(int i=0;i<2;i++)
                EventArt(swing,"Climb_image_rope_loop",.655f+i*.20f,1289/TreeHeight,.699f+i*.20f,1).preserveAspect=false;
            RaceClip(swing,"TreeAnt",seen==score?"Idle":"Active",.778f,240/TreeHeight,388/1080f,388,seen==score?null:"Idle");
            void Position(float height)
            {
                fill.fillAmount=height/4760f;
                float y=(215+height)/TreeHeight;
                Place(swing,0,y,1,1+y);

                float offset=Mathf.Clamp(y*4.48f-.38f,0,3.48f);
                Place(content,0,-offset,1,4.48f-offset);
                content.pivot=new Vector2(.5f,0);
                content.anchoredPosition=Vector2.zero;
            }
            Position(game.ClimbHeight(seen));
            if(seen!=score || pending!=0)game.StartCoroutine(ClimbMotion());
            IEnumerator ClimbMotion()
            {
                scroll.enabled=false;
                float from=game.ClimbHeight(seen),to=game.ClimbHeight(score);
                float start=Time.unscaledTime;
                while(Time.unscaledTime-start<2f)
                {
                    if(!swing || !swing.gameObject.activeInHierarchy)yield break;
                    Position(Mathf.SmoothStep(from,to,(Time.unscaledTime-start)/2f));
                    yield return null;
                }
                if(!swing || !swing.gameObject.activeInHierarchy)yield break;
                Position(to);
                scroll.enabled=true;
                for(int i=0;i<chests.Length;i++)
                {
                    if((pending&(1<<i))==0)continue;
                    chests[i].sprite=EventSprite("Chest"+ChestTiers[i]+"Open");
                    checks[i].enabled=true;
                }
                if(focus>=0)
                {
                    game.Audio.EventSound("ui_ShowReward");
                    var received=new System.Collections.Generic.List<string>();
                    for(int i=0;i<chests.Length;i++)
                        if((pending&(1<<i))!=0)received.Add(game.ClimbReward(i));
                    status.text="Received   "+string.Join(" + ",received);
                }
                game.ClimbPresented(pending,score,season);
                if(focus<0)yield break;
                for(float t=0;t<1;t+=Time.unscaledDeltaTime*2)
                {
                    if(!swing || !swing.gameObject.activeInHierarchy)yield break;
                    chests[focus].transform.localScale=Vector3.one*(1+.23f*Mathf.Sin(Mathf.PI*t));
                    yield return null;
                }
                if(chests[focus])chests[focus].transform.localScale=Vector3.one;
            }
            RectTransform guide=null;
            void Help()
            {
                if(guide)return;
                var panel=AddImageBox(eventSheet,"Climb guide",.045f,.31f,.955f,.785f,FromHex("FFF1D3"));
                guide=panel;
                panel.GetComponent<Image>().raycastTarget=true;
                ProfileText(panel,"Rules","Win a level to climb 1 point.\nEach chest saves your progress.\nLose or quit and return to the last chest.",.04f,.29f,.96f,.98f,21);
                var ok=AddButton(panel,"Got it",.24f,.04f,.76f,.28f,()=>{game.ShowClimbTutorialOnce();UnityEngine.Object.Destroy(panel.gameObject);},FromHex("A6EB77"));
                ok.resizeTextMaxSize=22;
            }
            Nav("How to play",.31f,.005f,.96f,.105f,Help);
            if(!progress.treeTutorial && pending==0)Help();
        }
    }
}
