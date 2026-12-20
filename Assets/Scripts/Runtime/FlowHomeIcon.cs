using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    // Daily, Rank, Slimes and Pass each contain art, rim and caption on one sprite.
    // Pin the outer pixels and ease the motion to zero before it reaches the rim.
    internal sealed class FlowHomeIcon : BaseMeshEffect
    {
        private const int Grid = 24;
        private float phase, press;

        internal void Bind(FlowPressButton button, float offset)
        {
            phase = offset;
            button.transition = Selectable.Transition.None;
            button.PressEffect = amount => press = amount;
        }

        private void LateUpdate() => graphic.SetVerticesDirty();

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4) return;
            var min = UIVertex.simpleVert;
            var max = UIVertex.simpleVert;
            mesh.PopulateUIVertex(ref min,0);
            mesh.PopulateUIVertex(ref max,2);
            mesh.Clear();
            float pulse = .032f * Mathf.Sin(Time.unscaledTime * 2.2f + phase) - .045f * press;
            var center = new Vector2(.5f,125f/210f);
            for (int y=0; y<=Grid; y++)
            for (int x=0; x<=Grid; x++)
            {
                var uv = new Vector2(x,y) / Grid;
                var delta = uv - center;
                float weight = 1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.17f,.26f,delta.magnitude));
                var pos = uv + weight * (delta * pulse - Vector2.up * (.012f * press));
                var vertex = min;
                vertex.position = new Vector3(Mathf.Lerp(min.position.x,max.position.x,pos.x),
                    Mathf.Lerp(min.position.y,max.position.y,pos.y),0);
                vertex.uv0 = new Vector2(Mathf.Lerp(min.uv0.x,max.uv0.x,uv.x),Mathf.Lerp(min.uv0.y,max.uv0.y,uv.y));
                mesh.AddVert(vertex);
                if (x==0 || y==0) continue;
                int i = y*(Grid+1)+x;
                mesh.AddTriangle(i-Grid-2,i-1,i);
                mesh.AddTriangle(i-Grid-2,i,i-Grid-1);
            }
        }
    }
}
