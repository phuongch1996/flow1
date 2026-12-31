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
        bool tokenLanded;
        // CardTokenConfig and CardToken.Setup, measured in the source 1064-unit layout.
        static readonly AnimationCurve TokenMove=new AnimationCurve(
            new Keyframe(0,0,0,0),new Keyframe(1,1,2.8294618f,2.8294618f));
        static readonly AnimationCurve TokenScale=new AnimationCurve(
            new Keyframe(.117925465f,.246521f,-1.180518f,-2.123422f),
            new Keyframe(1.00216675f,1,-1.91453f,-1.91453f));
        static readonly AnimationCurve TokenPunch=new AnimationCurve(
            new Keyframe(0,0,2,2),new Keyframe(1,1,0,0));

        RectTransform spinFlyCard,spinBurst;
        Vector2 flyFrom,flyTo;
        bool spinFlipPlayed,spinConverted,spinArrived;
        const float SpinDrop=28f/60,FlyAppear=.167f,FlyMove=.567f;

        void PrepareSpinFlight()
        {
            Canvas.ForceUpdateCanvases();
            spinFlyCard=null;
            spinBurst=NewRect("CardDisappear",rewardOverlay);
            Place(spinBurst,.42f,.455f,.58f,.545f);
            EventArt(spinBurst,"Albumsparkle_round",-.6f,-.6f,1.6f,1.6f);
            for(int i=0;i<12;i++)EventArt(spinBurst,"Albumsparkle2",.25f,.25f,.75f,.75f);
            spinBurst.gameObject.SetActive(false);
            flyFrom=rewardOverlay.InverseTransformPoint(rewardBody.position);
            if(duplicateCard)
            {
                StartTokenFlight();
                return;
            }
            // CardReward.SpawnCardFlyItem checks for an active destination before spawning.
            if(!cardsHomeBtn || !cardsHomeBtn.gameObject.activeInHierarchy)return;
            flyTo=rewardOverlay.InverseTransformPoint(cardsHomeBtn.transform.position);
            bool rare=game.Schedule.cards[spinPrize.card-1].stars==4;
            spinFlyCard=EventArt(rewardOverlay,rare?"AlbumFly4":"AlbumFly5",.44f,.46f,.56f,.54f).rectTransform;
            spinFlyCard.gameObject.SetActive(false);
        }

        void SampleSpinFlight(float t)
        {
            float age=t-(duplicateCard?.3f:SpinDrop);
            if(age<0)return;
            if(!spinConverted)
            {
                spinConverted=true;
                game.Audio.EventSound("Disappear");
            }
            // Conversion has its own delay. The Spine disappear event is frame 28 for both skins.
            float p=Mathf.Clamp01((t-SpinDrop)/.36f);
            spinBurst.localPosition=flyFrom;
            spinBurst.gameObject.SetActive(t>=SpinDrop && p<1);
            if(t>=SpinDrop && p<1)
            {
                spinBurst.GetChild(0).localScale=Vector3.one*Mathf.Sin(p*Mathf.PI);
                for(int i=1;i<spinBurst.childCount;i++)
                {
                    var ray=spinBurst.GetChild(i);
                    ray.localPosition=Quaternion.Euler(0,0,i*137.5f)*Vector3.up*
                        (spinSheet.rect.width*(.10f+.03f*(i%3))*SpinEaseOut(p));
                    ray.localScale=Vector3.one*Mathf.Sin(p*Mathf.PI);
                }
            }
            if(duplicateCard){TickTokenFlight(age);return;}
            if(!spinFlyCard)return;
            float phase=Mathf.Clamp01((age-FlyAppear)/FlyMove);
            spinFlyCard.gameObject.SetActive(phase<1);
            spinFlyCard.localScale=Vector3.one*(1.6f*(1-Mathf.Pow(1-Mathf.Clamp01(age/FlyAppear),3)));
            Vector2 start=flyFrom+Vector2.down*(44*spinSheet.rect.width/1064);
            spinFlyCard.localPosition=start+Vector2.Scale(flyTo-start,
                new Vector2(AlbumTravelX.Evaluate(phase),AlbumTravelY.Evaluate(phase)));
            if(phase>=1 && !spinArrived)
            {
                spinArrived=true;
                game.Audio.EventSound("Albumitem_Collect");
            }
        }

        void StartTokenFlight()
        {
            tokenLanded=false;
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
            if(!tokenLanded)
            {
                tokenLanded=true;
                spinBalance.text=progress.tokens.ToString();
                game.Audio.EventSound("Albumitem_Collect");
            }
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
            spinFlipPlayed=spinConverted=spinArrived=false;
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
            }
            else
            {
                EventArt(rewardBody,"effect_light_spin_01",0,.11f,1,.93f);
                if(spinPrize.type==1)
                    EventArt(rewardBody,spinPrize.key=="coin_pack_3"?"icon_coin_pack_03":"icon_coin_pack_02_big",.14f,.26f,.86f,.85f);
                else FoodPicture(rewardBody,"Reward",FoodPrizeIcon(spinPrize.type),.21f,.28f,.79f,.78f);
                ProfileText(rewardBody,"Amount",spinReceiptRecord.receipt,0,.09f,1,.27f,34).color=Color.white;
                game.Audio.EventSound("Card_Normal_Reward");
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
                    cardMotion.Play(false,"drop_in");
                    if(cardFx!=null)cardFx.gameObject.SetActive(false);
                    PrepareSpinFlight();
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
                SampleSpinFlight(t);
                float finish=SpinDrop+.1f;
                if(spinFlyCard)finish+=FlyAppear+FlyMove;
                if(duplicateCard)finish=.8f+flightDuration+.4f;
                if(t>=finish)CloseSpinReward(now);
                return;
            }
            rewardBody.localScale=Vector3.one*Mathf.SmoothStep(0,1,elapsed/.25f);
            if(spinPrize.type==52)
            {
                if(!spinFlipPlayed && elapsed>=.15f)
                {
                    spinFlipPlayed=true;
                    game.Audio.EventSound(duplicateCard?"Normal_Flip":"New_Flip");
                }
                cardMotion.Sample(Mathf.Max(0,elapsed-.15f));
                if(cardFx!=null)cardFx.Sample(Mathf.Max(0,elapsed-.15f));
                cardFace.localScale=elapsed<.35f ? Vector3.zero : cardMotion.CardScale;
            }
            rewardTap.interactable=elapsed>=revealDuration;
            rewardTap.transform.GetChild(0).gameObject.SetActive(rewardTap.interactable);
        }
    }
}
