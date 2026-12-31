using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace FLow
{
    public sealed partial class FlowUI
    {
        RectTransform gunConfirm;
        internal int PendingGunBlockers
        {
            get
            {
                int count=breakingLocks.Count+(IsSlamming?1:0)+(IsUfoAnimating?1:0);
                foreach(var slime in slimes.Values)
                    if(slime.Arrival<FlowGame.SlimeArrivalDuration)count++;
                return count;
            }
        }

        internal void GunMessage(string text)
        {
            if(!tutorialToast || toastRemaining>0)return;
            tutorialReward.text=text;
            Place(tutorialToast,.1f,.22f,.9f,.29f);
            tutorialToast.gameObject.SetActive(true);
            toastRemaining=1.5f;
        }

        internal void CloseGunConfirm()
        {
            if(gunConfirm) { gunConfirm.gameObject.SetActive(false); Object.Destroy(gunConfirm.gameObject); }
            gunConfirm=null;
        }

        internal void ConfirmGun(Action accept)
        {
            if(gunConfirm)return;
            var shade=AddImageBox(gameScreen,"Confirm Gun Blaster",0,0,1,1,new Color(0,0,0,.62f));
            shade.GetComponent<Image>().raycastTarget=true;
            gunConfirm=shade;
            var panel=AddToyPanel(gunConfirm,"Gun Blaster",.09f,.36f,.91f,.64f,FromHex("FFF5DE"),FromHex("D58442"));
            SpeedCaption(panel,"Use Gun Blaster?",32,.05f,.5f,.95f,.94f).color=FromHex("532906");
            void Option(string label,float x,string color,bool use)
            {
                var btn=AddImageBox(panel,label,x,.12f,x+.38f,.43f,FromHex(color));
                btn.GetComponent<Image>().raycastTarget=true;
                SpeedCaption(btn.transform,label,27,0,0,1,1);
                btn.gameObject.AddComponent<Button>().onClick.AddListener(()=>
                {
                    if(!gunConfirm)return;
                    CloseGunConfirm();
                    if(use)accept();
                });
            }
            Option("Cancel",.08f,"AA6249",false);
            Option("Use",.54f,"299953",true);
        }

        internal GunView CreateGun()=>new GunView(this);
        internal sealed class GunView : IDisposable
        {
            const float ImpactDuration=.22f;
            const float BurstDuration=.34f;
            static readonly Color CyanGlow=new Color(.24f,.92f,1f,1f);
            static readonly Color ImpactBlue=new Color(.27f,.91f,1f,.95f);

            readonly FlowUI ui;
            readonly RectTransform root,gun,energy,muzzleFlash;
            readonly Image muzzleImage;
            readonly Vector2 origin,muzzle;
            float impactTime=-10;
            Vector2 appliedShake;
            readonly GameObject model,stage;
            readonly Camera camera;
            readonly RenderTexture output;
            readonly Material material,chargeMaterial;
            readonly MeshRenderer chargeRenderer;
            readonly MaterialPropertyBlock chargeBlock=new MaterialPropertyBlock();
            static readonly int FillAmount=Shader.PropertyToID("_FillAmount");
            readonly Stack<RectTransform> boltPool=new();
            readonly Stack<RawImage> burstPool=new();
            readonly Texture2D explosionSheet;
            readonly AnimationClip spawn,shoot,dis;
            readonly List<(RectTransform art,PixelCell pixel,Vector2 to,float start,float duration)> bullets=new();
            readonly List<(RawImage img,float start,float duration,float baseSize,Color tint)> bursts=new();
            AnimationClip clip;
            float phase;
            bool shooting,hidden;

            public GunView(FlowUI owner)
            {
                ui=owner;
                root=ui.NewRect("Minigun",ui.slimeLayer);
                Stretch(root);
                origin=new Vector2(0,-ui.slimeLayer.rect.height*.037f);
                muzzle=origin+Vector2.up*68;
                gun=ui.NewRect("Gun",root);
                gun.sizeDelta=new Vector2(190,190);
                gun.anchoredPosition=origin;
                const string path="Flow/Events/GunAni/";
                var prefab=Resources.Load<GameObject>(path+"GunAni");
                var clips=Resources.LoadAll<AnimationClip>(path+"GunAni");
                explosionSheet=Resources.Load<Texture2D>(path+"explosion_round_3x3");
                spawn=Array.Find(clips,c=>c.name.EndsWith("Spawn"));
                shoot=Array.Find(clips,c=>c.name.EndsWith("Shoot"));
                dis=Array.Find(clips,c=>c.name.EndsWith("Dis"));
                if(prefab && spawn && shoot && dis)
                {
                    stage=new GameObject("Gun stage");
                    stage.transform.position=new Vector3(1500,1500,0);
                    stage.transform.localScale=Vector3.one*100;
                    model=Object.Instantiate(prefab,stage.transform,false);
                    foreach(var animator in model.GetComponentsInChildren<Animator>())animator.enabled=false;
                    foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                    material=new Material(Shader.Find("Unlit/Texture")??Shader.Find("UI/Default"));
                    material.mainTexture=Resources.Load<Texture2D>(path+"Gun_Diffuse_Cyan");
                    foreach(var renderer in model.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=material;
                    shoot.SampleAnimation(model,shoot.length*.5f);
                    var renderers=model.GetComponentsInChildren<Renderer>();
                    foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        skin.updateWhenOffscreen=true;
                        var baked=new Mesh();
                        skin.BakeMesh(baked);
                        baked.RecalculateBounds();
                        skin.localBounds=baked.bounds;
                        Object.Destroy(baked);
                    }
                    var bounds=renderers[0].bounds;
                    foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    camera=new GameObject("Gun preview camera").AddComponent<Camera>();
                    camera.enabled=false;
                    camera.orthographic=true;
                    camera.nearClipPlane=.001f;
                    camera.useOcclusionCulling=false;
                    float size=Mathf.Max(.1f,bounds.extents.magnitude);
                    camera.orthographicSize=size*.94f;
                    camera.transform.position=bounds.center+new Vector3(.22f,2.1f,-1.05f)*size;
                    camera.transform.LookAt(bounds.center);
                    camera.farClipPlane=6*size;
                    camera.cullingMask=1<<30;
                    camera.clearFlags=CameraClearFlags.SolidColor;
                    camera.backgroundColor=Color.clear;
                    output=new RenderTexture(384,384,24);
                    camera.targetTexture=output;
                    var image=gun.gameObject.AddComponent<RawImage>();
                    image.raycastTarget=false;
                    image.texture=output;
                    clip=spawn;
#if UNITY_EDITOR && FLOW_EVENT_CHECKS
                    Debug.Log("CANNON_FBX "+spawn.name+" "+shoot.name+" "+dis.name);
                    if(explosionSheet)Debug.Log("CANNON_FX explosion_round_3x3");
#endif
                }
                else ui.EventArt(gun,"CannonGun",0,0,1,1);
                var shader=Resources.Load<Shader>("Flow/Events/GunAni/GunCharge");
                if(camera && shader && shader.isSupported)
                {
                    var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.layer=30;
                    Object.Destroy(quad.GetComponent<Collider>());
                    quad.transform.SetParent(camera.transform,false);
                    float h=camera.orthographicSize;
                    quad.transform.localPosition=new Vector3(0,-.93f*h,camera.nearClipPlane+.01f);
                    quad.transform.localScale=new Vector3(1.44f*h,.1f*h,1);
                    chargeRenderer=quad.GetComponent<MeshRenderer>();
                    chargeRenderer.sharedMaterial=chargeMaterial=new Material(shader);
                    SetEnergy(1);
#if UNITY_EDITOR && FLOW_EVENT_CHECKS
                    Debug.Log("CANNON_ENERGY_MPB_OK");
#endif
                }
                else
                {
                    var bar=ui.AddImageBox(gun,"Charge",.14f,.01f,.86f,.06f,FromHex("273956"));
                    energy=ui.AddImageBox(bar,"Energy",0,0,1,1,FromHex("31F4BD"));
                }
                muzzleImage=ui.EventArt(root,"Glow",.5f,.5f,.5f,.5f);
                muzzleImage.color=CyanGlow;
                muzzleFlash=muzzleImage.rectTransform;
                muzzleFlash.anchoredPosition=muzzle;
                muzzleFlash.sizeDelta=Vector2.one*64;
                muzzleFlash.gameObject.SetActive(false);
                // Appear effect (Box Slam / WinStreakNova) at gun base.
                SpawnFlipbook(origin,0,BurstDuration,170,new Color(.55f,.95f,1f,.85f));
            }

            void SetEnergy(float value)
            {
                if(chargeRenderer)
                {
                    chargeBlock.SetFloat(FillAmount,Mathf.Clamp01(value));
                    chargeRenderer.SetPropertyBlock(chargeBlock);
                }
                else if(energy)energy.anchorMax=new Vector2(Mathf.Clamp01(value),1);
            }

            void SpawnFlipbook(Vector2 pos,float now,float duration,float size,Color tint)
            {
                if(!explosionSheet)return;
                var img=burstPool.Count>0?burstPool.Pop():ui.NewRect("GunBurst",root).gameObject.AddComponent<RawImage>();
                var rect=img.rectTransform;
                rect.SetAsLastSibling();
                img.gameObject.SetActive(true);
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                rect.anchoredPosition=pos;
                rect.sizeDelta=Vector2.one*size;
                img.raycastTarget=false;
                img.texture=explosionSheet;
                img.color=tint;
                img.uvRect=new Rect(0,2f/3f,1f/3f,1f/3f);
                bursts.Add((img,now,duration,size,tint));
            }

            // WinStreakConfig contains two unit-slope keys. The motion is linear.
            internal static float FlightTime(Vector2 from,Vector2 to,float height,float speed) =>
                Vector2.Distance(from,to)*10f/Mathf.Max(1,height)/Mathf.Max(.001f,speed);

            public void Fire(PixelCell pixel,float now,float speed,float charge)
            {
                if(clip!=shoot){clip=shoot;phase=now;}
                shooting=true;
                muzzleFlash.gameObject.SetActive(true);
                SetEnergy(charge);
                var dest=ui.CellOnCanvas(pixel.X,pixel.Y);
                var bolt=boltPool.Count>0?boltPool.Pop():ui.NewRect("Bullet",root);
                bolt.SetAsLastSibling();
                bolt.gameObject.SetActive(true);
                bolt.anchorMin=bolt.anchorMax=new Vector2(.5f,.5f);
                bolt.sizeDelta=new Vector2(54,24);
                bolt.anchoredPosition=muzzle;
                var dir=dest-muzzle;
                bolt.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                if(bolt.childCount==0)
                {
                    var trail=ui.EventArt(bolt,"Glow",0,.18f,.85f,.82f);
                    trail.color=CyanGlow;
                    var core=ui.EventArt(bolt,"Glow",.48f,.08f,1f,.92f);
                    core.color=Color.white;
                }
                float duration=FlightTime(muzzle,dest,root.rect.height,speed);
                bullets.Add((bolt,pixel,dest,now,Mathf.Max(.001f,duration)));
            }

            public void Hide(float now)
            {
                SetEnergy(0);
                clip=dis;
                phase=now;
                shooting=false;
                muzzleFlash.gameObject.SetActive(false);
                // Disappear effect (GunDisappear)
                SpawnFlipbook(origin,now,BurstDuration,160,new Color(.75f,.97f,1f,.8f));
            }

            public int Tick(float now,Action<PixelCell> onHit)
            {
                if(model && clip)
                {
                    float t=now-phase;
                    if(clip==dis && dis.length>0 && t>=dis.length && !hidden)
                    {
                        hidden=true;
                        gun.gameObject.SetActive(false);
                    }
                    if(!hidden)
                    {
                        clip.SampleAnimation(model,clip==shoot && clip.length>0?t%clip.length:Mathf.Min(t,clip.length));
                        camera.Render();
                    }
                }
                if(shooting && muzzleFlash)
                {
                    float pulse=.78f+.35f*Mathf.Abs(Mathf.Sin(now*45f));
                    muzzleFlash.localScale=Vector3.one*pulse;
                    muzzleFlash.localRotation=Quaternion.Euler(0,0,(now*540f)%360f);
                }
                int hits=0;
                for(int i=0;i<bullets.Count;)
                {
                    var b=bullets[i];
                    float t=(now-b.start)/b.duration;
                    b.art.anchoredPosition=Vector2.Lerp(muzzle,b.to,Mathf.Clamp01(t));
                    if(t<1){i++;continue;}
                    impactTime=now;
                    // Impact explosion (PoolObject 0x2a = BulletFatExplosionBlue)
                    SpawnFlipbook(b.to,now,ImpactDuration,72,ImpactBlue);
                    onHit(b.pixel);
                    b.art.gameObject.SetActive(false);
                    boltPool.Push(b.art);
                    bullets.RemoveAt(i);
                    hits++;
                }
                for(int i=0;i<bursts.Count;)
                {
                    var fx=bursts[i];
                    float t=(now-fx.start)/fx.duration;
                    if(t>=1)
                    {
                        fx.img.gameObject.SetActive(false);
                        burstPool.Push(fx.img);
                        bursts.RemoveAt(i);
                        continue;
                    }
                    int frame=Mathf.Clamp(Mathf.FloorToInt(t*9f),0,8);
                    fx.img.uvRect=new Rect((frame%3)/3f,(2-frame/3)/3f,1f/3f,1f/3f);
                    float scale=Mathf.Lerp(.68f,1.28f,t);
                    fx.img.rectTransform.sizeDelta=Vector2.one*(fx.baseSize*scale);
                    var c=fx.tint;
                    c.a*=1f-t*.45f;
                    fx.img.color=c;
                    i++;
                }

                var cfg=ui.game.Schedule.cannon;
                float age=now-impactTime;
                float fade=Mathf.Clamp01(1-age/cfg.shakeDuration);
                float angle=age*cfg.vibrato*2*Mathf.PI;
                float amplitude=fade*cfg.positionStrength*root.rect.height/10f;
                var offset=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*amplitude;
                ui.boardSlot.anchoredPosition+=offset-appliedShake;
                appliedShake=offset;
                return hits;
            }

            public void Dispose()
            {
                if(ui.boardSlot)ui.boardSlot.anchoredPosition-=appliedShake;
                bullets.Clear();
                bursts.Clear();
                if(root){root.gameObject.SetActive(false);Object.Destroy(root.gameObject);}
                if(camera){camera.targetTexture=null;Object.Destroy(camera.gameObject);}
                if(output){output.Release();Object.Destroy(output);}
                if(stage)Object.Destroy(stage);
                if(material)Object.Destroy(material);
                if(chargeMaterial)Object.Destroy(chargeMaterial);
            }
        }
    }
}
