using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    // Five Spine region attachments, in draw order, sampled at 60 Hz.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FlowWheelIcon : MaskableGraphic
    {
        const int Stride=100;
        Texture2D atlas;
        float[] vertices;
        float start;
        int frame;
        public override Texture mainTexture=>atlas;
        internal void Play(string clip)
        {
            atlas=Resources.Load<Texture2D>("Flow/Events/WheelAtlas");
            byte[] bytes=Resources.Load<TextAsset>("Flow/Events/Wheel"+clip).bytes;
            vertices=new float[bytes.Length/4];
            Buffer.BlockCopy(bytes,0,vertices,0,bytes.Length);
            start=Time.unscaledTime;
            frame=0;
            raycastTarget=false;
            SetAllDirty();
        }
        void Update()
        {
            if(vertices==null)return;
            int next=(int)((Time.unscaledTime-start)*60)%(vertices.Length/Stride);
            if(next==frame)return;
            frame=next;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(vertices==null)return;
            var rect=rectTransform.rect;
            float scale=Mathf.Min(rect.width/142,rect.height/124);
            for(int i=0;i<20;i++)
            {
                int k=frame*Stride+i*5;
                var point=rect.center+scale*new Vector2(vertices[k]-5,vertices[k+1]-16);
                mesh.AddVert(point,new Color(1,1,1,vertices[k+4]),new Vector2(vertices[k+2],vertices[k+3]));
                if(i%4!=3)continue;
                mesh.AddTriangle(i-3,i-2,i-1);
                mesh.AddTriangle(i-3,i-1,i);
            }
        }
    }
}
