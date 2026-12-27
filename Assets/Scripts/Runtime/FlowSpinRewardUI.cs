using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        LiveSchedule.SpinEntry spinPrize;
        SpinRecord spinReceiptRecord;
        RectTransform rewardOverlay,rewardBody,cardFace;
        FlowSpinMesh cardMotion,cardFx;
        RectTransform flyingToken,tokenTarget;
        Vector2 flightStart,flightEnd,flightControl;
        float flightDuration;
        // CardTokenConfig and CardToken.Setup, measured in the source 1064-unit layout.
        static readonly AnimationCurve TokenMove=new AnimationCurve(
            new Keyframe(0,0,0,0),new Keyframe(1,1,2.8294618f,2.8294618f));
        static readonly AnimationCurve TokenScale=new AnimationCurve(
            new Keyframe(.117925465f,.246521f,-1.180518f,-2.123422f),
            new Keyframe(1.00216675f,1,-1.91453f,-1.91453f));
        static readonly AnimationCurve TokenPunch=new AnimationCurve(
            new Keyframe(0,0,2,2),new Keyframe(1,1,0,0));

        void StartTokenFlight()
        {
            Canvas.ForceUpdateCanvases();
            flyingToken=EventArt(rewardOverlay,"currency_ticket_spin",.43f,.45f,.57f,.55f).rectTransform;
            ProfileText(flyingToken,"Value","+"+spinReceiptRecord.duplicateTickets,.5f,-.1f,1.7f,.5f,24).color=Color.white;
            flyingToken.gameObject.SetActive(false);
            float unit=spinSheet.rect.width/1064;
            flightStart=rewardOverlay.InverseTransformPoint(rewardBody.position);
            flightEnd=rewardOverlay.InverseTransformPoint(tokenTarget.position);
            flightControl=new Vector2(flightEnd.x,Mathf.Clamp((flightStart.y+flightEnd.y)*.5f-180*unit,
                Mathf.Min(flightStart.y,flightEnd.y),Mathf.Max(flightStart.y,flightEnd.y)));
            flightDuration=.5f+Vector2.Distance(flightStart,flightEnd)/(3800*Mathf.Max(.001f,unit));
        }

        void TickTokenFlight(float elapsed)
        {
            float move=elapsed-.5f;
            float t=TokenMove.Evaluate(Mathf.Clamp01(move/flightDuration));
            float u=1-t;
            flyingToken.anchoredPosition=u*u*flightStart+2*u*t*flightControl+t*t*flightEnd;
            flyingToken.localScale=Vector3.one*TokenScale.Evaluate(Mathf.Clamp01(elapsed/.3f));
            flyingToken.gameObject.SetActive(move<flightDuration);
            if(move<flightDuration)return;
            float p=Mathf.Clamp01((move-flightDuration)/.25f);
            float punch=p<.35f ? TokenPunch.Evaluate(p/.35f) : 1-TokenPunch.Evaluate((p-.35f)/.65f);
            tokenTarget.localScale=Vector3.one*(1+.25f*punch);
        }
        Button rewardTap;
        float rewardStart,revealDuration,resolveStart,rewardNow;
        bool duplicateCard;

        // Delivery is already committed. This view only presents that transaction.
        void ShowSpinReward(float now)
        {
            spinLabel.transform.parent.gameObject.SetActive(false);
            bool card=spinPrize.type==52;
            duplicateCard=card && spinReceiptRecord.duplicateTickets>0;
            rewardStart=now;
            resolveStart=float.PositiveInfinity;
            revealDuration=card ? .15f+(duplicateCard?44:80)/60f : .25f;
            rewardOverlay=NewRect("Spin reward",eventsArea.parent);
            Stretch(rewardOverlay);
            var dim=AddImage(rewardOverlay,"Backdrop",new Color(.03f,.015f,.09f,.84f),false);
            Stretch(dim.rectTransform);
            dim.raycastTarget=true;
            var safe=NewRect("Reward bounds",rewardOverlay);
            Place(safe,.15f,.25f,.85f,.78f);
            rewardBody=NewRect("Reward",safe);
            var fit=rewardBody.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=728f/892;
            if(card)
            {
                var data=game.Schedule.cards[spinPrize.card-1];
                cardFx=null;
                flyingToken=null;
                if(!duplicateCard)
                {
                    var particles=NewRect("CardFxSpine",rewardBody);
                    Stretch(particles);
                    cardFx=particles.gameObject.AddComponent<FlowSpinMesh>();
                    cardFx.Play(false,"open_new_fx");
                }
                var fx=NewRect("CardSpine",rewardBody);
                Stretch(fx);
                cardMotion=fx.gameObject.AddComponent<FlowSpinMesh>();
                cardMotion.Play(false,duplicateCard?"open_duplicate":"open_new");
                cardFace=NewRect("CardContent",rewardBody);
                Stretch(cardFace);
                EventArt(cardFace,"Card"+spinPrize.card,.04f,.04f,.96f,.96f);
                for(int i=0;i<data.stars;i++)
                {
                    float x=.5f+(i-(data.stars-1)*.5f)*.19f;
                    EventArt(cardFace,"icon_star_collection_ON",x-.095f,.87f,x+.095f,1.025f);
                }
                if(!duplicateCard)EventArt(cardFace,"New_tag",.79f,.68f,1.05f,.92f);
                var caption=ProfileText(cardFace,"Name",data.title,.02f,-.12f,.98f,.01f,32);
                caption.color=Color.white;
                ProfileShadow(caption,2);
                if(duplicateCard)
                {
                    EventArt(cardFace,"currency_ticket_spin",.3f,-.25f,.47f,-.105f);
                    ProfileText(cardFace,"Tickets","+"+spinReceiptRecord.duplicateTickets,.46f,-.25f,.7f,-.105f,30).color=Color.white;
                }
                game.Audio.EventSound(duplicateCard?"Normal_Flip":"New_Flip");
            }
            else
            {
                EventArt(rewardBody,"effect_light_spin_01",0,.11f,1,.93f);
                if(spinPrize.type==1)
                    EventArt(rewardBody,spinPrize.key=="coin_pack_3"?"icon_coin_pack_03":"icon_coin_pack_02_big",.14f,.26f,.86f,.85f);
                else FoodPicture(rewardBody,"Reward",FoodPrizeIcon(spinPrize.type),.21f,.28f,.79f,.78f);
                ProfileText(rewardBody,"Amount",spinReceiptRecord.receipt,0,.09f,1,.27f,34).color=Color.white;
                game.Audio.EventSound("ui_ShowReward");
            }
            var tap=AddImage(rewardOverlay,"Continue",Color.clear,false);
            Stretch(tap.rectTransform);
            rewardTap=AddPressButton(tap,()=>{
                if(rewardNow<rewardStart+revealDuration || !float.IsPositiveInfinity(resolveStart))return;
                resolveStart=Time.time;
                rewardTap.interactable=false;
                rewardTap.transform.GetChild(0).gameObject.SetActive(false);
                if(spinPrize.type==52)
                {
                    game.Audio.EventSound("Disappear");
                    cardMotion.Play(false,"drop_in");
                    if(cardFx!=null)cardFx.gameObject.SetActive(false);
                    if(duplicateCard)StartTokenFlight();
                }
            });
            ProfileText(tap.transform,"Hint","Tap to continue",0,.055f,1,.13f,25).color=Color.white;
            TickSpinReward(now);
        }

        void TickSpinReward(float now)
        {
            rewardNow=now;
            float elapsed=now-rewardStart;
            if(!float.IsPositiveInfinity(resolveStart))
            {
                float t=now-resolveStart;
                if(spinPrize.type!=52)
                {
                    rewardBody.localScale=Vector3.one*Mathf.SmoothStep(1,0,t/.1f);
                    if(t>=.1f)CloseSpinReward(now);
                    return;
                }
                cardMotion.Sample(t);
                cardFace.localScale=cardMotion.CardScale;
                if(duplicateCard && t>=.3f)TickTokenFlight(t-.3f);
                float finish=28f/60+.1f;
                if(duplicateCard)finish=Mathf.Max(finish+.4f,.3f+.5f+flightDuration+.25f);
                if(t>=finish)CloseSpinReward(now);
                return;
            }
            rewardBody.localScale=Vector3.one*Mathf.SmoothStep(0,1,elapsed/.25f);
            if(spinPrize.type==52)
            {
                cardMotion.Sample(Mathf.Max(0,elapsed-.15f));
                if(cardFx!=null)cardFx.Sample(Mathf.Max(0,elapsed-.15f));
                cardFace.localScale=elapsed<.35f ? Vector3.zero : cardMotion.CardScale;
            }
            rewardTap.interactable=elapsed>=revealDuration;
            rewardTap.transform.GetChild(0).gameObject.SetActive(rewardTap.interactable);
        }
    }
}
