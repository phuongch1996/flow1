using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        // CCLuckySpinConfig and CCLuckySpinSlotConfig, sharedassets1.assets 0.68.
        const float LandHold=.8f, TrailHold=.16f, TrailFade=.4f;
        // level1, CCLuckySpin.luckySpinSlots in serialized order, origin top left.
        static readonly Vector2[] SpinCenters={
            new Vector2(112.5f,112.5f),
            new Vector2(345.0f,112.5f),
            new Vector2(570.0f,112.5f),
            new Vector2(802.5f,112.5f),
            new Vector2(802.5f,347.0f),
            new Vector2(802.5f,574.0f),
            new Vector2(802.5f,808.5f),
            new Vector2(570.0f,808.5f),
            new Vector2(345.0f,808.5f),
            new Vector2(112.5f,808.5f),
            new Vector2(112.5f,574.0f),
            new Vector2(112.5f,347.0f)
        };
        Text spinBalance,spinLabel;
        FlowSpinMesh selection;
        Image[] spinFrames,spinFlashes;
        float[] spinTimes;
        int[] spinPath;
        int spinFast,spinTotal,spinStep;
        float nextStep,landAt,refreshAt=float.NegativeInfinity;

        void BeginSpinPath(LiveSchedule.SpinEntry[] entries,SpinRecord record,float now)
        {
            spinPrize=entries[record.slot];
            spinReceiptRecord=record;
            spinResult=record.slot;
            spinBalance.text=(progress.tokens-record.duplicateTickets).ToString();
            spinLabel.text="";
            selection=null;
            var ids=record.orderedRemainingEntryIdsBeforeSpin;
            spinPath=Array.ConvertAll(ids,id=>Array.FindIndex(entries,e=>e.id==id));
            int landing=Array.IndexOf(spinPath,spinResult);
            spinFast=Math.Max(1,game.Schedule.spin.passes)*ids.Length;
            spinTotal=record.presentationMode==SpinPresentation.ImmediateReceive || ids.Length<=1
                ? 0 : spinFast+ids.Length+landing+1;
            spinStep=0;
            nextStep=now;
            landAt=float.PositiveInfinity;
            refreshAt=float.NegativeInfinity;
            game.Audio.StartSpinTravel();
            TickSpinBoard(now);
        }

        // CCLuckySpinConfig 0.68, serialized tail at sharedassets1.assets + 7577712.
        const float TopicExitDuration=1.10f+.14f;
        static readonly AnimationCurve SpinLoopIn=new AnimationCurve(
            new Keyframe(0,0,0,4.6f),new Keyframe(1,1,0,0));
        RectTransform spinTopic,spinCheck,spinDescription,spinLoop;
        CanvasGroup spinLoopAlpha;
        Image themeFlash;
        Text spinProgress;
        FlowSpinMesh topicPop;
        bool spinEntering;
        float transitionOut;
        int displayedPool;
        string queuedRefresh;
        static float SpinEaseOut(float t)=>1-Mathf.Pow(1-Mathf.Clamp01(t),2);

        void ResetSpinTransition()
        {
            game.Audio.StopSpinTravel();
            queuedRefresh=null;
            refreshAt=float.NegativeInfinity;
            spinEntering=false;
            topicPop=null;
        }

        void EnqueueRewardPoolRefreshAnimation(float now)
        {
            if(queuedRefresh!=null)return;
            queuedRefresh=spinReceiptRecord.requestId;
            spinResult=-1;
            refreshAt=now;
            transitionOut=spinTopic?TopicExitDuration:0;
            spinEntering=false;
            spinLabel.transform.parent.gameObject.SetActive(false);
            if(selection)selection.gameObject.SetActive(false);
            if(spinReceiptRecord.slot>=0 && spinReceiptRecord.slot<spinFrames.Length)
            {
                var last=spinFrames[spinReceiptRecord.slot];
                last.color=Color.clear;
                string suffix=spinReceiptRecord.slot%3==0?"02":"01";
                var mask=EventArt(last.transform.parent,"slot_spin_white_mask_"+suffix,-.1f,-.109f,1.1f,1.109f);
                mask.color=new Color(0,0,0,200f/255);
            }
            if(spinTopic)
            {
                spinProgress.text="12/12";
                spinCheck.gameObject.SetActive(true);
                var effect=NewRect("EffectCompleted",spinTopic);
                Place(effect,-.12f,-.05f,1.20f,1.27f);
                topicPop=effect.gameObject.AddComponent<FlowSpinMesh>();
                topicPop.ManualClock=true;
                topicPop.Play(false);
            }
            PlayQueuedRewardPoolRefreshAnimation(now);
        }

        void PlayQueuedRewardPoolRefreshAnimation(float now)
        {
            if(queuedRefresh==null)return;
            if(displayedAlbumSeason!=progress.dropSeasonId || !game.CanCollect)
            {
                ResetSpinTransition();
                ShowEvents(EventPage.Home);
                return;
            }
            float elapsed=now-refreshAt;
            if(elapsed<transitionOut)
            {
                PlayRewardPoolStateOutAnimation(elapsed);
                return;
            }
            if(!spinEntering)
            {
                spinEntering=true;
                topicPop=null;
                spinSheet.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(spinSheet.gameObject);
                SpinView();
                game.Audio.EventSound("SpinUpdate");
            }
            float t=elapsed-transitionOut;
            PlayRewardPoolStateInAnimation(t);
            for(int i=0;i<spinFrames.Length;i++)
                PlayRewardPoolSlotRefresh(i,t-.04f-(i%3==0?0:.28f));
            if(t>=.96f)ResetSpinTransition();
        }

        void PlayRewardPoolStateOutAnimation(float t)
        {
            float check=t<.26f ? 1.18f*SpinEaseOut(t/.26f) :
                Mathf.Lerp(1.18f,1,SpinEaseOut((t-.26f)/.14f));
            float icon=1-Mathf.Pow(Mathf.Clamp01((t-1.1f)/.14f),2);
            spinCheck.localScale=Vector3.one*(check*icon);
            spinTopic.localScale=Vector3.one*icon;
            float desc=Mathf.SmoothStep(1,0,(t-.92f)/.18f);
            spinDescription.localScale=spinProgress.transform.localScale=Vector3.one*desc;
            if(topicPop)
            {
                topicPop.gameObject.SetActive(t<68f/60);
                topicPop.Sample(t);
            }
        }

        void PlayRewardPoolStateInAnimation(float t)
        {
            if(spinTopic)
            {
                spinTopic.localScale=Vector3.one*SpinEaseOut((t-.08f)/.2f);
                spinDescription.localScale=spinProgress.transform.localScale=
                    Vector3.one*Mathf.SmoothStep(0,1,t/.2f);
            }
            if(spinLoop)
            {
                spinLoop.localScale=Vector3.one*SpinLoopIn.Evaluate(Mathf.Clamp01((t-.04f)/.62f));
                spinLoopAlpha.alpha=Mathf.Clamp01((t-.05f)/.06f);
            }
            if(spinReceiptRecord.rewardPoolChanged && spinLoop)
            {
                float flash=t<.28f?Mathf.SmoothStep(0,1,t/.28f):Mathf.SmoothStep(1,0,(t-.28f)/.65f);
                themeFlash.color=new Color(1,1,1,.55f*flash);
            }
        }

        void PlayRewardPoolSlotRefresh(int i,float t)
        {
            float scale=t<.16f ? Mathf.SmoothStep(.88f,1,t/.16f) :
                t<.4f ? Mathf.SmoothStep(1,1.12f,(t-.16f)/.24f) :
                Mathf.SmoothStep(1.12f,1,(t-.4f)/.24f);
            spinFrames[i].transform.parent.localScale=Vector3.one*scale;
            float flash=t<.12f ? Mathf.SmoothStep(0,1,t/.12f) : Mathf.SmoothStep(1,0,(t-.18f)/.26f);
            spinFlashes[i].color=new Color(1,1,1,flash);
        }

        void TickSpinBoard(float now)
        {
            if(spinFrames==null)return;
            if(rewardOverlay!=null)
            {
                TickSpinReward(now);
                return;
            }
            if(spinResult<0)
            {
                PlayQueuedRewardPoolRefreshAnimation(now);
                return;
            }
            if(now>=nextStep && float.IsPositiveInfinity(landAt))
            {
                if(spinStep<spinTotal)
                {
                    int slot=spinPath[spinStep%spinPath.Length];
                    spinTimes[slot]=now;
                    float t=(spinStep-spinFast)/(float)(spinTotal-spinFast-1);
                    var cfg=game.Schedule.spin;
                    nextStep=now+cfg.step*Mathf.SmoothStep(1,cfg.slowdown,t);
                    spinStep++;
                }
                else
                {
                    landAt=now;
                    spinLabel.text=progress.spinReceipt;
                    spinLabel.transform.parent.gameObject.SetActive(true);
                    var pop=NewRect("SellectEff",spinFrames[spinResult].transform.parent);
                    Place(pop,0,0,1,1);
                    selection=pop.gameObject.AddComponent<FlowSpinMesh>();
                    selection.Play(false);
                    game.Audio.StopSpinTravel();
                    game.Audio.EventSound("SpinEnd");
                }
            }
            for(int i=0;i<spinFrames.Length;i++)
            {
                float fade=Mathf.Clamp01((now-spinTimes[i]-TrailHold)/TrailFade);
                float alpha=(1-fade)*(1-fade);
                if(now>=landAt && i==spinResult)
                    alpha=Mathf.Lerp(1,.2f,Mathf.PingPong((now-landAt)/.2f,1));
                spinFrames[i].color=new Color(1,1,1,alpha);
            }
            if(now<landAt+LandHold)return;
            ShowSpinReward(now);
        }

        void CloseSpinReward(float now)
        {
            rewardOverlay.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(rewardOverlay.gameObject);
            rewardOverlay=null;
            game.FinishSpinPopup(spinReceiptRecord.requestId);
            if(progress.spins==0 && spinReceiptRecord.orderedRemainingEntryIdsBeforeSpin?.Length==1 &&
                displayedAlbumSeason==progress.dropSeasonId)
                EnqueueRewardPoolRefreshAnimation(now);
            else ShowEvents(EventPage.Spin);
        }
    }
}
