using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        // Bounds in the supplied .atlas files use a top-left origin.
        Sprite AtlasRegion(string sheet,int side,int x,int y,int width,int height)
        {
            string id=sheet+"_"+x+"_"+y;
            if (liveSprites.TryGetValue(id,out var sprite)) return sprite;
            var tex=Resources.Load<Texture2D>("Flow/Events/"+sheet);
            float scale=tex.width/(float)side;
            var rect=new Rect(x*scale,(side-y-height)*scale,width*scale,height*scale);
            return liveSprites[id]=Sprite.Create(tex,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        // CardFlyItem (sharedassets1, GameObject 1776), unweighted Hermite keys.
        static readonly AnimationCurve AlbumTravelX=new AnimationCurve(
            new Keyframe(0f,0f,-0.226044193f,-0.226044193f),
            new Keyframe(0.176366806f,-0.0398667008f,-0.0725058019f,-0.0725058019f),
            new Keyframe(0.352733701f,-0.0474818014f,0f,0f),
            new Keyframe(0.440917104f,-0.0375761986f,0.164122f,0.164122f),
            new Keyframe(0.529100478f,-0.0107212001f,0.405358702f,0.405358702f),
            new Keyframe(0.705467403f,0.111244299f,0.930036306f,0.930036306f),
            new Keyframe(0.793650806f,0.224506602f,1.58729506f,1.58729506f),
            new Keyframe(0.881834209f,0.407677114f,2.31990719f,2.31990719f),
            new Keyframe(0.911816597f,0.483604103f,3.21595454f,3.21595454f),
            new Keyframe(0.940035284f,0.606994808f,4.57087183f,4.57087183f),
            new Keyframe(0.970017612f,0.750686884f,6.08056355f,6.08056355f),
            new Keyframe(1f,1f,8.31532574f,8.31532574f));
        static readonly AnimationCurve AlbumTravelY=new AnimationCurve(
            new Keyframe(0f,0f,-0.462024003f,-0.462024003f),
            new Keyframe(0.176366806f,-0.0814857036f,-0.427721113f,-0.427721113f),
            new Keyframe(0.352733701f,-0.151707903f,-0.274764508f,-0.274764508f),
            new Keyframe(0.440917104f,-0.171123803f,-0.0252094008f,-0.0252094008f),
            new Keyframe(0.529100478f,-0.172302797f,0f,0f),
            new Keyframe(0.705467403f,-0.0606600009f,0.992575288f,0.992575288f),
            new Keyframe(0.793650806f,0.0997695029f,2.32149959f,2.32149959f),
            new Keyframe(0.881834209f,0.382552713f,3.76642179f,3.76642179f),
            new Keyframe(0.911816597f,0.511655509f,4.60937309f,4.60937309f),
            new Keyframe(0.940035284f,0.65137428f,5.49059057f,5.49059057f),
            new Keyframe(0.970017612f,0.836579978f,5.79114342f,5.79114342f),
            new Keyframe(1f,1f,5.45053816f,5.45053816f));

        Sprite AlbumPackSkin(string id)
        {
            const string sheet="Collection_Christmas_OpenPackCard";
            switch(id)
            {
                case "RarePack":return AtlasRegion(sheet,1328,481,680,476,644);
                case "EpicPack":return AtlasRegion(sheet,1328,2,34,477,644);
                case "SpecialPack":return AtlasRegion(sheet,1328,481,34,476,644);
                default:return AtlasRegion(sheet,1328,2,680,477,644);
            }
        }

        // RewardCardPopupConfig, sharedassets1. Timeline uses unscaled seconds.
        IEnumerator PackReveal(int id,float startTime=0,PendingAlbumPack receipt=null,bool single=false)
        {
            var cards=receipt?.cards??game.OpenedPack?.cards??new[]{id};
            int count=cards.Length,total=0;
            var dim=AddImageBox(eventSheet,single?"CardCollectionRewardCardPopup":"CardCollectionRewardPackPopup",
                0,0,1,1,new Color(.10f,.045f,.20f,1));
            dim.GetComponent<Image>().raycastTarget=true;
            FlowSpinMesh Mesh(RectTransform root,string name)
            {
                var node=NewRect(name,root);
                Stretch(node);
                var mesh=node.gameObject.AddComponent<FlowSpinMesh>();
                mesh.raycastTarget=false;
                return mesh;
            }
            var title=ProfileText(dim,"Title",single?"Your card":"Your cards",.04f,.865f,.96f,.99f,32);
            title.color=Color.white;
            var pack=NewRect("Pack",dim);
            Stretch(pack);
            FlowSpinMesh spine=null,glow=null;
            if(!single)
            {
                FoodPicture(pack,"PackSkin",AlbumPackSkin(receipt?.id??game.OpenedPack?.id),.29f,.22f,.71f,.78f);
                spine=Mesh(pack,"PackSpine");
                Place(spine.rectTransform,.08f,.14f,.92f,.94f);
                spine.Clip("Flow/Events/PackOpen","1_appear_top",1427,false);
                glow=Mesh(pack,"PackFx");
                glow.Clip("Flow/Events/PackOpenFx","2_active_top",480);
                spine.ManualClock=glow.ManualClock=true;
                glow.gameObject.SetActive(false);
            }
            if(startTime==0)game.Audio.EventSound(single?"Card_Normal_Reward":"Open_Your_Pack");
            var contents=new RectTransform[count];
            var motion=new FlowSpinMesh[count];
            var effects=new FlowSpinMesh[count];
            var tickets=new Image[count];
            var starts=new float[count];
            var roots=new RectTransform[count];
            // RID 12065: TransformPoint(packCardSpawnOffset), then normalize by the longest path.
            Canvas.ForceUpdateCanvases();
            var offsets=new Vector2[count];
            float unit=Mathf.Max(.001f,dim.rect.width/1064f);
            var spawn=new Vector2(0,320*unit*.8f);
            float ready=0,longest=0;
            for(int i=0;i<count;i++)
            {
                int bonus=receipt?.bonuses[i]??0;
                total+=bonus;
                var data=game.Schedule.cards[cards[i]];
                int row=i/3,cols=Mathf.Min(3,count-row*3);
                float x=.5f+(i%3-(cols-1)*.5f)*.31f;
                float y=count<=3?.55f:.705f-.33f*row;
                float w=single?.26f:.139f,h=single?.19f:.102f;
                var root=roots[i]=NewRect("CardReward",dim);
                Place(root,x-w,y-h,x+w,y+h);
                if(bonus==0)
                {
                    effects[i]=Mesh(root,"NewFX");
                    effects[i].Play(false,"open_new_fx");
                }
                motion[i]=Mesh(root,"Flip");
                motion[i].Play(false,bonus>0?"open_duplicate":"open_new");
                var face=contents[i]=NewRect("Content",root);
                Stretch(face);
                EventArt(face,"Card"+(cards[i]+1),.04f,.04f,.96f,.96f);
                for(int j=0;j<data.stars;j++)
                {
                    float sx=.5f+(j-(data.stars-1)*.5f)*.18f;
                    EventArt(face,"icon_star_collection_ON",sx-.09f,.87f,sx+.09f,1.025f);
                }
                ProfileText(face,"Name",data.title,-.04f,-.105f,1.04f,.05f,single?26:17).color=Color.white;
                if(bonus==0)EventArt(face,"New_tag",.74f,.64f,1.04f,.91f);
                else
                {
                    EventArt(face,"currency_ticket_spin",.26f,-.34f,.46f,-.17f);
                    ProfileText(face,"Bonus","+"+bonus,.46f,-.34f,.76f,-.17f,20).color=Color.white;
                    tickets[i]=EventArt(dim,"currency_ticket_spin",x-.04f,y-.03f,x+.04f,y+.03f);
                    tickets[i].gameObject.SetActive(false);
                }
                offsets[i]=spawn-Vector2.Scale(dim.rect.size,new Vector2(x-.5f,y-.5f));
                longest=Mathf.Max(longest,offsets[i].magnitude);
                root.gameObject.SetActive(false);
            }
            // RID 12010: old duplicates, new cards, then duplicates of those new cards.
            var arrivals=new float[count];
            float cursor=0;
            for(int i=0;i<count;i++)
            {
                float ratio=longest>0?offsets[i].magnitude/longest:0;
                arrivals[i]=single?.25f:.68f+.19f*i+Mathf.Lerp(.2f,.38f,ratio);
                cursor=Mathf.Max(cursor,arrivals[i]);
            }
            for(int group=0;group<3;group++)
            {
                int index=0;
                for(int i=0;i<count;i++)
                {
                    int category=!tickets[i]?1:0;
                    if(category==0)
                        for(int j=0;j<count;j++)
                            if(cards[j]==cards[i] && !tickets[j]){category=2;break;}
                    if(category!=group)continue;
                    starts[i]=cursor+.14f*index++;
                    ready=Mathf.Max(ready,starts[i]+(tickets[i]?44:80)/60f);
                }
                if(index>0)cursor=ready+.15f;
            }
            bool tapped=false;
            var button=AddHomeControl(dim,"Collect cards",null,"Continue",.25f,.025f,.75f,.155f,HomeTone.Lime,()=>tapped=true).gameObject;
            button.SetActive(false);
            var played=new bool[count];
            var launched=new bool[count];
            bool glide=false,activeClip=false;
            for(float t=startTime;!tapped;t+=Time.unscaledDeltaTime)
            {
                if(!dim || !dim.gameObject.activeInHierarchy)yield break;
                title.rectTransform.localScale=Vector3.one*AlbumPop.Evaluate(Mathf.Clamp01(t/.2f));
                if(!single && pack.gameObject.activeSelf)
                {
                    if(!activeClip && t>=.82f)
                    {
                        activeClip=true;
                        spine.Clip("Flow/Events/PackOpen","2_active_top",1427);
                    }
                    spine.Sample(activeClip?t-.82f:t+.58f);
                    if(glide)glow.Sample(t-.68f);
                    if(!glide && t>=.68f)
                    {
                        glide=true;
                        glow.gameObject.SetActive(true);
                    }
                    float exit=Mathf.SmoothStep(0,1,(t-1.26f)/.4f);
                    float drop=Mathf.Sin(Mathf.Clamp01(t/.6f)*Mathf.PI*.5f);
                    pack.anchoredPosition=Vector2.up*(dim.rect.height*(.18f*(1-drop)-.35f*exit));
                    pack.localScale=Vector3.one*((.8f+.2f*drop)*(1-exit));
                    if(exit>=1)pack.gameObject.SetActive(false);
                }
                for(int i=0;i<count;i++)
                {
                    float dt=t-starts[i];
                    var root=roots[i];
                    float flight=single?0:arrivals[i]-(.68f+.19f*i);
                    if(t< arrivals[i]-flight)continue;
                    root.gameObject.SetActive(true);
                    if(!single && !launched[i])
                    {
                        launched[i]=true;
                        if(startTime==0)game.Audio.EventSound("Open_Your_Pack_CardGlide");
                    }
                    float p=flight==0?1:Mathf.Clamp01(1+(t-arrivals[i])/flight);
                    // DOTween Ease.OutSine (4) on X and Ease.InQuad (6) on Y.
                    root.anchoredPosition=Vector2.Scale(offsets[i],new Vector2(1-Mathf.Sin(p*Mathf.PI*.5f),1-p*p));
                    root.localScale=Vector3.one*Mathf.Lerp(.95f,1,p);
                    if(dt>=0 && !played[i])
                    {
                        played[i]=true;
                        game.Audio.EventSound(tickets[i]?"Normal_Flip":"New_Flip");
                    }
                    motion[i].Sample(dt);
                    if(effects[i])effects[i].Sample(dt);
                    contents[i].localScale=dt<.2f?Vector3.zero:motion[i].CardScale;
                }
                if(t>=ready)button.SetActive(true);
                yield return null;
            }
            if(!dim || !dim.gameObject.activeInHierarchy)yield break;
            button.SetActive(false);
            var storage=NewRect("TokenStorage",dim);
            Place(storage,.68f,.87f,.98f,.98f);
            EventArt(storage,"currency_ticket_spin",0,0,.4f,1);
            var balance=ProfileText(storage,"Tickets",Mathf.Max(0,progress.tokens-total).ToString(),.4f,0,1,1,22);
            balance.color=Color.white;
            storage.gameObject.SetActive(total>0);
            title.gameObject.SetActive(false);
            for(int i=0;i<count;i++)
            {
                if(effects[i])effects[i].gameObject.SetActive(false);
                motion[i].Play(false,"drop_in");
            }
            // CardTokenConfig, RIDs 12208-12211. Measure once before storage moves offscreen.
            var source=new Vector2[count];
            var control=new Vector2[count];
            var duration=new float[count];
            var landed=new bool[count];
            var converted=new bool[count];
            Vector2 target=dim.InverseTransformPoint(storage.position);
            var flyers=new RectTransform[count];
            bool flyHome=cardsHomeBtn && cardsHomeBtn.gameObject.activeInHierarchy;
            Vector2 destination=flyHome?(Vector2)dim.InverseTransformPoint(cardsHomeBtn.transform.position):Vector2.zero;
            float end=28f/60+(single?.03f:.5f);
            int received=0;
            for(int i=0;i<count;i++)
            {
                source[i]=dim.InverseTransformPoint(roots[i].position);
                if(!tickets[i])
                {
                    if(flyHome)
                    {
                        flyers[i]=EventArt(dim,game.Schedule.cards[cards[i]].stars==4?"AlbumFly4":"AlbumFly5",
                            .44f,.44f,.56f,.56f).rectTransform;
                        flyers[i].gameObject.SetActive(false);
                        source[i]+=Vector2.down*44*unit;
                        end=Mathf.Max(end,(single?0:.3f)+28f/60+.167f+.567f+(single?.03f:.2f));
                    }
                    continue;
                }
                var from=source[i];
                control[i]=new Vector2(target.x,Mathf.Clamp((target.y+from.y)*.5f-180*unit,
                    Mathf.Min(from.y,target.y),Mathf.Max(from.y,target.y)));
                duration[i]=.5f+Vector2.Distance(from,target)/(3800*unit);
                end=Mathf.Max(end,.8f+duration[i]+.4f+.25f);
                ProfileText(tickets[i].rectTransform,"Value","+"+receipt.bonuses[i],.5f,-.2f,1.7f,.5f,19).color=Color.white;
            }
            for(float t=0;t<end;t+=Time.unscaledDeltaTime)
            {
                if(!dim || !dim.gameObject.activeInHierarchy)yield break;
                float shown=AlbumPop.Evaluate(Mathf.Clamp01(t/.25f))*Mathf.Clamp01((end-t)/.25f);
                storage.anchoredPosition=Vector2.right*(dim.rect.width*.3f*(1-shown));
                float punch=0;
                for(int i=0;i<count;i++)
                {
                    float dt=t-(tickets[i]||single?0:.3f);
                    if(dt<0)continue;
                    motion[i].Sample(dt);
                    contents[i].localScale=motion[i].CardScale;
                    if(flyers[i] && dt>=28f/60)
                    {
                        float age=dt-28f/60;
                        var fly=flyers[i];
                        if(!converted[i])
                        {
                            converted[i]=true;
                            game.Audio.EventSound("Disappear");
                        }
                        float phase=Mathf.Clamp01((age-.167f)/.567f);
                        fly.gameObject.SetActive(phase<1);
                        float scale=Mathf.Clamp01(age/.167f);
                        fly.localScale=Vector3.one*(1.6f*(1-Mathf.Pow(1-scale,3)));
                        fly.localPosition=source[i]+Vector2.Scale(destination-source[i],
                            new Vector2(AlbumTravelX.Evaluate(phase),AlbumTravelY.Evaluate(phase)));
                        if(phase>=1 && !landed[i])
                        {
                            landed[i]=true;
                            game.Audio.EventSound("Albumitem_Collect");
                        }
                    }
                    if(tickets[i])
                    {
                        var token=tickets[i].rectTransform;
                        if(t<.3f)continue;
                        if(!converted[i])
                        {
                            converted[i]=true;
                            game.Audio.EventSound("Disappear");
                        }
                        float move=t-.8f;
                        float p=TokenMove.Evaluate(Mathf.Clamp01(move/duration[i])),u=1-p;
                        token.gameObject.SetActive(move<duration[i]);
                        token.localPosition=u*u*source[i]+2*u*p*control[i]+p*p*target;
                        token.localScale=Vector3.one*TokenScale.Evaluate(Mathf.Clamp01((t-.3f)/.3f));
                        if(move<duration[i])continue;
                        if(!landed[i])
                        {
                            landed[i]=true;
                            received+=receipt.bonuses[i];
                            balance.text=Mathf.Max(0,progress.tokens-total+received).ToString();
                            game.Audio.EventSound("Albumitem_Collect");
                        }
                        float phase=Mathf.Clamp01((move-duration[i])/.25f);
                        punch=Mathf.Max(punch,phase<.35f?TokenPunch.Evaluate(phase/.35f):
                            1-TokenPunch.Evaluate((phase-.35f)/.65f));
                    }
                }
                storage.localScale=Vector3.one*(1+.25f*punch);
                yield return null;
            }
            if(!dim || !dim.gameObject.activeInHierarchy)yield break;
            if(receipt!=null && game.CompleteReveal(receipt))ContinueAlbumQueue();
            if(dim)Object.Destroy(dim.gameObject);
        }
    }
}
