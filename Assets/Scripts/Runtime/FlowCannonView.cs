using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace FLow
{
    public sealed partial class FlowUI
    {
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
            readonly Material material;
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
                var bar=ui.AddImageBox(gun,"Charge",.14f,.01f,.86f,.06f,FromHex("273956"));
                energy=ui.AddImageBox(bar,"Energy",0,0,1,1,FromHex("31F4BD"));
                muzzleImage=ui.EventArt(root,"Glow",.5f,.5f,.5f,.5f);
                muzzleImage.color=CyanGlow;
                muzzleFlash=muzzleImage.rectTransform;
                muzzleFlash.anchoredPosition=muzzle;
                muzzleFlash.sizeDelta=Vector2.one*64;
                muzzleFlash.gameObject.SetActive(false);
                // Appear effect (Box Slam / WinStreakNova) at gun base.
                SpawnFlipbook(origin,0,BurstDuration,170,new Color(.55f,.95f,1f,.85f));
            }

            void SpawnFlipbook(Vector2 pos,float now,float duration,float size,Color tint)
            {
                if(!explosionSheet)return;
                var rect=ui.NewRect("GunBurst",root);
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                rect.anchoredPosition=pos;
                rect.sizeDelta=Vector2.one*size;
                var img=rect.gameObject.AddComponent<RawImage>();
                img.raycastTarget=false;
                img.texture=explosionSheet;
                img.color=tint;
                img.uvRect=new Rect(0,2f/3f,1f/3f,1f/3f);
                bursts.Add((img,now,duration,size,tint));
            }

            public void Fire(PixelCell pixel,float now,float speed,float charge)
            {
                if(clip!=shoot){clip=shoot;phase=now;}
                shooting=true;
                muzzleFlash.gameObject.SetActive(true);
                energy.anchorMax=new Vector2(Mathf.Clamp01(charge),1);
                var dest=ui.CellOnCanvas(pixel.X,pixel.Y);
                var bolt=ui.NewRect("Bullet",root);
                bolt.anchorMin=bolt.anchorMax=new Vector2(.5f,.5f);
                bolt.sizeDelta=new Vector2(54,24);
                bolt.anchoredPosition=muzzle;
                var dir=dest-muzzle;
                bolt.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                var trail=ui.EventArt(bolt,"Glow",0,.18f,.85f,.82f);
                trail.color=CyanGlow;
                var core=ui.EventArt(bolt,"Glow",.48f,.08f,1f,.92f);
                core.color=Color.white;
                float duration=Vector2.Distance(origin,dest)*10f/Mathf.Max(1,root.rect.height)/speed;
                bullets.Add((bolt,pixel,dest,now,Mathf.Max(.001f,duration)));
            }

            public void Hide(float now)
            {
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
                    onHit(b.pixel);
                    // Impact explosion (PoolObject 0x2a = BulletFatExplosionBlue)
                    SpawnFlipbook(b.to,now,ImpactDuration,72,ImpactBlue);
                    Object.Destroy(b.art.gameObject);
                    bullets.RemoveAt(i);
                    hits++;
                }
                for(int i=0;i<bursts.Count;)
                {
                    var fx=bursts[i];
                    float t=(now-fx.start)/fx.duration;
                    if(t>=1)
                    {
                        Object.Destroy(fx.img.gameObject);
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
                if(hits>0)impactTime=now;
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
                if(root)Object.Destroy(root.gameObject);
                if(camera){camera.targetTexture=null;Object.Destroy(camera.gameObject);}
                if(output){output.Release();Object.Destroy(output);}
                if(stage)Object.Destroy(stage);
                if(material)Object.Destroy(material);
            }
        }
    }
}
