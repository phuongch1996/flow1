using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FlowSpinMesh : MaskableGraphic
    {
        Texture2D atlas;
        short[] data;
        int[] offsets;
        int frame;
        bool loop,card;
        float raceWidth;
        string followUp,raceAtlas;
        bool rawPath;
        internal void Race(string sheet,string clip,float width,bool repeat=true,string after=null)
        {
            raceWidth=width;
            raceAtlas=sheet;
            rawPath=false;
            followUp=after;
            loop=repeat;
            LoadFrames("Flow/Events/Race"+sheet,clip);
        }
        internal void Clip(string basePath,string clip,float designWidth,bool repeat=true,string after=null)
        {
            raceWidth=designWidth;
            raceAtlas=basePath;
            rawPath=true;
            followUp=after;
            loop=repeat;
            card=false;
            LoadFrames(basePath,clip);
        }
        float start;
        public override Texture mainTexture=>atlas;

        internal void Play(bool mascot,string cardClip=null)
        {
            string path="Flow/Events/"+(mascot?"SpinMascot":"SpinPop");
            card=cardClip!=null;
            if(card)path="Flow/Events/SpinCard";
            loop=mascot;
            LoadFrames(path,cardClip);
        }
        void LoadFrames(string path,string cardClip)
        {
            atlas=Resources.Load<Texture2D>(cardClip=="open_new_fx" ? path+"Fx" : path);
            frame=0;
            var bytes=Resources.Load<TextAsset>(path+cardClip).bytes;
            data=new short[bytes.Length/2];
            Buffer.BlockCopy(bytes,0,data,0,bytes.Length);
            offsets=new int[data[0]];
            int pos=1;
            for(int i=0;i<offsets.Length;i++)
            {
                if(card)pos+=2;
                offsets[i]=pos;
                pos+=2+data[pos]*5+data[pos+1];
            }
            if(pos!=data.Length)throw new InvalidOperationException("Invalid frame table: "+path);
            start=Time.time;
            raycastTarget=false;
            SetAllDirty();
        }

        internal Vector3 CardScale => new Vector3(data[offsets[frame]-2]/10000f,data[offsets[frame]-1]/10000f,1);

        internal bool ManualClock;
        void Update(){if(!card && !ManualClock)Sample(Time.time-start);}
        internal void Sample(float seconds)
        {
            if(offsets==null)return;
            int next=Mathf.Max(0,(int)(seconds*60));
            if(followUp!=null && next>=offsets.Length)
            {
                if(rawPath)Clip(raceAtlas,followUp,raceWidth);
                else Race(raceAtlas,followUp,raceWidth);
                return;
            }
            if(loop)next%=offsets.Length;
            else next=Math.Min(next,offsets.Length-1);
            if(frame==next)return;
            frame=next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(data==null)return;
            int pos=offsets[frame],count=data[pos++],indices=data[pos++];
            var rect=rectTransform.rect;
            float scale=rect.width/(card ? 728f : loop ? 915f : 225f);
            Vector2 origin=rect.center;
            if(card)
            {
                // CardRewardConfig.cardScaleBase and the card bone setup pose.
                scale*=.92f;
                origin-=new Vector2(-2,72)*scale;
            }
            if(raceWidth>0)scale=rect.width/raceWidth;
            else if(loop)
            {
                origin.y-=189*scale;
                scale*=.9f;
            }
            Color32 tint=color;
            for(int i=0;i<count;i++,pos+=5)
            {
                var point=origin+new Vector2(data[pos],data[pos+1])*(scale/(card || raceWidth>0?8:32));
                byte a=(byte)(data[pos+4]*tint.a/255);
                mesh.AddVert(point,new Color32(tint.r,tint.g,tint.b,a),
                    new Vector2(data[pos+2],data[pos+3])/32767f);
            }
            for(int i=0;i<indices;i+=3)
                mesh.AddTriangle(data[pos+i],data[pos+i+1],data[pos+i+2]);
        }
    }
}
