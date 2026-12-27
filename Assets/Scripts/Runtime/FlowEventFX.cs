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

        IEnumerator PackReveal(int id,float startTime=0,PendingAlbumPack receipt=null)
        {
            const string pack="Collection_Christmas_OpenPackCard";
            const string fx="Collection_Christmas_OpenPackCard_fx";
            var dim=AddImageBox(eventSheet,"Unwrap",0,0,1,1,new Color(.10f,.045f,.20f,.92f));
            dim.GetComponent<Image>().raycastTarget=true;
            if (startTime <= .05f) game.Audio.EventSound("Open_Your_Pack");
            bool glidePlayed = startTime >= .44f;
            // Play original 60Hz Spine PackOpen (1_appear_top -> 2_active_top) + PackOpenFx when available.
            FlowSpinMesh packSpine = null, packFxSpine = null;
            if (Resources.Load<TextAsset>("Flow/Events/PackOpen1_appear_top") != null)
            {
                var spineRect = NewRect("PackSpine", dim);
                Place(spineRect, .08f, .14f, .92f, .94f);
                packSpine = spineRect.gameObject.AddComponent<FlowSpinMesh>();
                packSpine.Clip("Flow/Events/PackOpen", "1_appear_top", 1427f, repeat: false, after: "2_active_top");
            }
            if (Resources.Load<TextAsset>("Flow/Events/PackOpenFx2_active_top") != null)
            {
                var fxRect = NewRect("PackFxSpine", dim);
                Place(fxRect, .05f, .10f, .95f, .96f);
                packFxSpine = fxRect.gameObject.AddComponent<FlowSpinMesh>();
                packFxSpine.Clip("Flow/Events/PackOpenFx", "2_active_top", 480f, repeat: true);
                fxRect.gameObject.SetActive(false);
            }
            Sprite[] frames={
                AtlasRegion(pack,1328,2,680,477,644), AtlasRegion(pack,1328,481,680,476,644),
                AtlasRegion(pack,1328,2,34,477,644), AtlasRegion(pack,1328,481,34,476,644)
            };
            var face=FoodPicture(dim,"Pack",frames[0],.19f,.19f,.81f,.89f);
            if (packSpine != null) packSpine.gameObject.SetActive(false);
            var cards=receipt?.cards??game.OpenedPack?.cards??new[]{id};
            var revealed=new Image[cards.Length];
            for(int i=0;i<cards.Length;i++)
            {
                int row=i/3;
                int columns=Mathf.Min(3,cards.Length-row*3);
                float x=.5f+(i%3-(columns-1)*.5f)*.31f;
                float y=cards.Length<=3?.55f:.715f-.32f*row;
                revealed[i]=EventArt(dim,"Card"+(cards[i]+1),x-.147f,y-.152f,x+.147f,y+.152f);
                revealed[i].gameObject.SetActive(false);
            }
            var stars=new Image[14];
            for(int i=0;i<stars.Length;i++)
                stars[i]=FoodPicture(dim,"Spark",i%2==0?AtlasRegion(fx,300,2,36,94,93):AtlasRegion(fx,300,2,2,32,32),.46f,.49f,.54f,.56f);
            var summary=ProfileText(dim,"Draw",progress.cardReceipt,.04f,.03f,.96f,.19f,20);
            summary.color=Color.white;
            summary.gameObject.SetActive(false);
            for(float time=startTime;time<2.7f;time+=Time.unscaledDeltaTime)
            {
                if (!dim || !dim.gameObject.activeInHierarchy) yield break;
                float p=Mathf.Clamp01((time-.44f)/.78f);
                if (packSpine != null)
                {
                    packSpine.gameObject.SetActive(time < 1.2f);
                    // Offset by +0.45s so the pack starts visibly centered on frame 0 instead of below the viewport.
                    if (time < 1.2f) packSpine.Sample(time + .45f);
                }
                if (packFxSpine != null)
                {
                    bool fxOn = time >= .44f && time < 2.2f;
                    packFxSpine.gameObject.SetActive(fxOn);
                    if (fxOn) packFxSpine.Sample(time - .44f);
                }
                if (time<.44f)
                {
                    face.sprite=frames[Mathf.Min(3,(int)(time/.11f))];
                }
                else
                {
                    if (!glidePlayed) { glidePlayed = true; game.Audio.EventSound("Open_Your_Pack_CardGlide"); }
                    face.enabled=false;
                    summary.gameObject.SetActive(time>=.6f+.14f*cards.Length);
                    for(int i=0;i<revealed.Length;i++)
                    {
                        float scale=Mathf.SmoothStep(0,1,(time-.44f-i*.14f)/.24f);
                        revealed[i].gameObject.SetActive(scale>0);
                        revealed[i].rectTransform.localScale=Vector3.one*scale;
                    }
                }
                face.rectTransform.localScale=Vector3.one*(p==0?1:Mathf.Min(1,.24f+p*4));
                for(int i=0;i<stars.Length;i++)
                {
                    float angle=i*Mathf.PI*2/stars.Length;
                    var star=stars[i].rectTransform;
                    star.anchoredPosition=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*dim.rect.width*.5f*Mathf.Sqrt(p);
                    star.localScale=Vector3.one*(Mathf.Sin(p*Mathf.PI)*1.3f);
                    star.localRotation=Quaternion.Euler(0,0,p*210);
                }
                yield return null;
            }
            if(dim && dim.gameObject.activeInHierarchy && receipt!=null && game.CompleteReveal(receipt))
                ContinueAlbumQueue();
            if(dim) Object.Destroy(dim.gameObject);
        }
    }
}
