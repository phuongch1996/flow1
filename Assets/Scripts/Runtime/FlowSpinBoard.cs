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
            spinBalance.text=progress.tokens.ToString();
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
            game.Audio.EventSound("SpinStart");
            TickSpinBoard(now);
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
                if(float.IsNegativeInfinity(refreshAt))return;
                for(int i=0;i<spinFrames.Length;i++)
                {
                    float t=now-refreshAt-.04f-(i%3==0 ? 0 : .28f);
                    float scale=t<.16f ? Mathf.SmoothStep(.88f,1,t/.16f) :
                        t<.4f ? Mathf.SmoothStep(1,1.12f,(t-.16f)/.24f) :
                        Mathf.SmoothStep(1.12f,1,(t-.4f)/.24f);
                    spinFrames[i].transform.parent.localScale=Vector3.one*scale;
                    float flash=t<.12f ? Mathf.SmoothStep(0,1,t/.12f) : Mathf.SmoothStep(1,0,(t-.18f)/.26f);
                    spinFlashes[i].color=new Color(1,1,1,flash);
                }
                if(now-refreshAt>=1)refreshAt=float.NegativeInfinity;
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
                    game.Audio.EventSound("SpinUpdate");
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
            bool refresh=progress.spins==0;
            ShowEvents(EventPage.Spin);
            if(refresh)refreshAt=now;
        }
    }
}
