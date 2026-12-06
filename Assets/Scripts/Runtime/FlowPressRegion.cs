using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    // Buttons painted into a single panel sprite need a local deformation of the artwork.
    public sealed class FlowPressRegion : BaseMeshEffect
    {
        private Rect area;
        private float amount;
        private FlowPressButton owner;

        public void SetPress(FlowPressButton source, Rect bounds, float strength)
        {
            if (strength == 0f && owner != source) return;
            owner = source;
            area = bounds;
            amount = strength;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || amount <= 0f || mesh.currentVertCount != 4) return;
            var lo = new UIVertex();
            var hi = new UIVertex();
            mesh.PopulateUIVertex(ref lo, 0);
            mesh.PopulateUIVertex(ref hi, 2);
            mesh.Clear();
            // Keep the panel edges fixed and compress only the selected control.
            float[] xs = { 0f, area.xMin, area.center.x, area.xMax, 1f };
            float[] ys = { 0f, area.yMin, area.center.y, area.yMax, 1f };
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 5; col++)
            {
                float x = xs[col], y = ys[row];
                float dy = col > 0 && col < 4 && row >= 2 && row <= 3 && y < 1f
                    ? -area.height * .105f * amount * (row == 2 ? .5f : 1f) : 0f;
                var v = lo;
                v.position = new Vector3(Mathf.Lerp(lo.position.x, hi.position.x, x),
                    Mathf.Lerp(lo.position.y, hi.position.y, y + dy), lo.position.z);
                v.uv0 = new Vector2(Mathf.Lerp(lo.uv0.x, hi.uv0.x, x), Mathf.Lerp(lo.uv0.y, hi.uv0.y, y));
                mesh.AddVert(v);
                if (row == 0 || col == 0) continue;
                int i = row * 5 + col;
                mesh.AddTriangle(i-6,i-1,i);
                mesh.AddTriangle(i,i-5,i-6);
            }
        }
    }
}
