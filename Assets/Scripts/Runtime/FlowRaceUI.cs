using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        // level1 island.controller and FoodRushData.remainingPlayerGraphicQtys.
        static readonly int[] RacerCount={16,13,11,9,7,5,3};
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
            for(int i=1;i<6;i++)
            {
                var point=RaceStops[i];
                string skin="0"+i;
                bool jump=animate && !lost && step==i;
                RaceClip(board,"leaf",skin+(jump?"jump":"idle"),point.x,point.y,.26f,335,jump?skin+"idle":null);
            }
            RaceClip(board,"island",lost?(animate?"lose":"lose_idle"):"idle",.625f,.737f,.415f,1278,lost && animate?"lose_idle":null);
            if(progress.racePaid)RaceClip(board,"chest",animate?"change":"idle_open",.51f,.36f,.36f,400,animate?"idle_open":null);
            if(!tutorial && !progress.raceExpired && (!lost || animate))
            {
                int count=RacerCount[from];
                for(int i=count-1;i>=0;i--)
                {
                    int id=1+(i*7+progress.raceTableId)%15;
                    var avatar=EventArt(board,"Racebg_avatar_"+(12+(i==0?0:id)),0,0,1,1).rectTransform;
                    float size=i==0?.092f:.059f;
                    var start=RacerPoint(from,i,count);
                    PositionRacer(avatar,start,size);
                    if(animate)
                    {
                        bool fall=lost || i>=RacerCount[step];
                        var target=fall?new Vector2(start.x+(i%2==0?-.22f:.22f),-.18f):RacerPoint(step,i,RacerCount[step]);
                        game.StartCoroutine(RaceJump(avatar,start,target,size,i,fall));
                    }
                }
                if(animate && !lost)game.Audio.EventSound(step%2==1?"FoodRush_Jump_1":"FoodRush_Jump_2");
            }
            if(tutorial || progress.raceExpired)
                RaceClip(board,"mascot",tutorial?"tuttorial":"idle",.43f,.35f,.45f,320);
            float line=tutorial?.197f:.137f;
            Caption(progress.raceExpired?"Race over":lost?"Eliminated":progress.racePaid?"You won "+game.RaceGold+" gold!":
                progress.joined?step+" / 6 wins     "+game.RaceRemaining+" remaining":"Win "+game.Rules.rushWins+" in a row to share "+game.Rules.rushFund.ToString("N0")+" gold.",line,line+.081f,21);
            if(tutorial)Caption("Lose once and you fall off the island.",.127f,.203f,18);
            Nav(progress.raceExpired || progress.racePaid?"Done":tutorial?"Got it":progress.joined?"Play":lost?"Try again later":"Join race",.28f,.004f,.95f,.12f,()=>{
                if(progress.raceExpired || progress.racePaid){CloseFeatures();return;}
                if(tutorial){game.FinishRaceTutorial();ShowEvents(EventPage.Rush);return;}
                if(progress.joined){CloseFeatures();game.Open(game.LevelNumber);return;}
                game.RaceAction();game.Audio.EventSound("FoodRush_Move");ShowEvents(EventPage.Rush);
            },!lost);
        }
        static Vector2 RacerPoint(int step,int i,int count)
        {
            var p=RaceStops[step];
            if(i==0)return p+Vector2.up*.049f;
            int columns=step==0?6:4;
            int row=(i-1)/columns;
            int n=Mathf.Min(columns,count-1-row*columns);
            return p+new Vector2(((i-1)%columns-(n-1)*.5f)*.061f,.103f+row*.057f);
        }
        static void PositionRacer(RectTransform avatar,Vector2 point,float size)
        {
            var half=new Vector2(size*.5f,size*.65f);
            avatar.anchorMin=point-half;
            avatar.anchorMax=point+half;
        }
        static void SampleJump(RectTransform avatar,Vector2 start,Vector2 end,float size,bool fall,float t)
        {
            var p=Vector2.Lerp(start,end,fall?t*t:t)+Vector2.up*(.46f*t*(1-t));
            PositionRacer(avatar,p,size);
            if(fall)avatar.localRotation=Quaternion.Euler(0,0,280*t);
        }
        IEnumerator RaceJump(RectTransform avatar,Vector2 start,Vector2 end,float size,int i,bool fall)
        {
            yield return new WaitForSecondsRealtime(.12f+i*.032f);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.68f)
            {
                if(!avatar || !avatar.gameObject.activeInHierarchy)yield break;
                SampleJump(avatar,start,end,size,fall,t);
                yield return null;
            }
            if(!avatar)yield break;
            if(fall)avatar.gameObject.SetActive(false);
            else PositionRacer(avatar,end,size);
        }
    }
}
