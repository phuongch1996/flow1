using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        private RectTransform cosmicLayer, saucer;
        private FlowCosmicBeam beam;
        private Action collectColor;
        private float cosmicTime, shipSize;
        private Vector2 hover;

        internal void BeginCosmic(int x, int y, int colorId, Action collect)
        {
            if (cosmicLayer == null)
            {
                var blocker = AddImage(gameScreen, "Cosmic Slime", Color.clear, false);
                blocker.raycastTarget = true;
                cosmicLayer = blocker.rectTransform;
                Stretch(cosmicLayer);
                var rays = NewRect("Gravity beam", cosmicLayer);
                Stretch(rays);
                rays.gameObject.AddComponent<CanvasRenderer>();
                beam = rays.gameObject.AddComponent<FlowCosmicBeam>();
                beam.raycastTarget = false;
                saucer = BoosterArt(cosmicLayer,"BattlePass/Ufo",.5f,.5f,.5f,.5f).rectTransform;
                saucer.pivot = new Vector2(.5f,.045f);
            }
            cosmicLayer.gameObject.SetActive(true);
            cosmicLayer.SetAsLastSibling();
            var grid = boardGrid.rect;
            shipSize = Mathf.Min(146, cosmicLayer.rect.width * .22f);
            saucer.sizeDelta = Vector2.one * shipSize;
            beam.Target = CellOnCanvas(x,y);
            beam.PixelSize = grid.width / board.Width;
            beam.Tint = DisplayColor(colorId);
            beam.Span = grid.size;
            beam.Center = cosmicLayer.InverseTransformPoint(boardGrid.TransformPoint(grid.center));
            hover = new Vector2(beam.Center.x + (beam.Target.x-beam.Center.x)*.32f,
                Mathf.Min(beam.Center.y + grid.height * .39f, cosmicLayer.rect.yMax-shipSize*1.65f));
            cosmicTime = 0;
            collectColor = collect;
            TickCosmic(0);
        }

        internal void CaptureCosmicPixel(int x, int y) => beam.AddPixel(CellOnCanvas(x,y));

        internal void TickCosmic(float delta)
        {
            cosmicTime += delta;
            if (cosmicTime >= .38f && collectColor != null)
            {
                var collect = collectColor;
                collectColor = null;
                collect();
            }
            float enter = Mathf.Pow(1-Mathf.Clamp01(cosmicTime/.32f),3);
            float leave = Mathf.Clamp01((cosmicTime-1.16f)/.29f);
            float swell = Mathf.SmoothStep(0,1,(cosmicTime-.63f)/.49f);
            var position = hover + new Vector2((cosmicLayer.rect.xMin-shipSize-hover.x)*enter,
                6*Mathf.Sin(12*cosmicTime)-shipSize*.4f*enter);
            position += new Vector2(cosmicLayer.rect.xMax+shipSize-hover.x,shipSize*.52f)* (leave*leave);
            saucer.anchoredPosition = position;
            saucer.localRotation = Quaternion.Euler(0,0,-18*enter+3*Mathf.Sin(cosmicTime*10)+15*leave);
            saucer.localScale = Vector3.one*(1+.16f*swell+.07f*Mathf.Sin(leave*Mathf.PI));
            beam.Draw(cosmicTime,position,hover);
            if (cosmicTime < 1.45f) return;
            ClearCosmic();
            UpdateAll();
        }

        private void ClearCosmic()
        {
            collectColor = null;
            if (cosmicLayer == null) return;
            beam.ResetPixels();
            cosmicLayer.gameObject.SetActive(false);
        }
    }

    // One UI mesh for the light cone, pixel stream and star trail.
    internal sealed class FlowCosmicBeam : MaskableGraphic
    {
        internal Vector2 Target, Center, Span;
        internal Color Tint;
        internal float PixelSize;
        private readonly List<(Vector2 start, float delay)> pixels = new List<(Vector2,float)>();
        private float time;
        private Vector2 emitter, origin;
        internal void ResetPixels() => pixels.Clear();
        internal void AddPixel(Vector2 point)
        {
            float distance = Vector2.Distance(point,Target) / Mathf.Max(1,Span.magnitude);
            pixels.Add((point,.38f + .39f*distance + .06f*Mathf.Repeat(pixels.Count*.618f,1)));
        }
        internal void Draw(float elapsed, Vector2 position, Vector2 hover)
        {
            time = elapsed;
            emitter = position;
            origin = hover;
            SetVerticesDirty();
        }

        private static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color bottom,Color top)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a,bottom,Vector2.zero);
            mesh.AddVert(b,bottom,Vector2.zero);
            mesh.AddVert(c,top,Vector2.zero);
            mesh.AddVert(d,top,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i,i+2,i+3);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float power = Mathf.SmoothStep(0,1,(time-.22f)/.16f)*(1-Mathf.SmoothStep(0,1,(time-1.04f)/.14f));
            if (power > 0)
            {
                var floor = Center - Vector2.up*Span.y*.54f;
                for (int i=0; i<3; i++)
                {
                    var width = Vector2.right * (Span.x*(.65f-i*.21f)*power);
                    var neck = Vector2.right * (23-i*6);
                    Quad(mesh,floor-width,floor+width,emitter+neck,emitter-neck,
                        new Color(.14f,.78f,1,.08f*power),new Color(.34f,1,1,.6f*power));
                }
            }
            // Stay below Unity UI's 65k vertex limit even on oversized boards.
            int stride = 1 + pixels.Count / 16000;
            for (int i=0; i<pixels.Count; i+=stride)
            {
                var pixel = pixels[i];
                float t = Mathf.Max(0,(time-pixel.delay)/.32f);
                if (t >= 1) continue;
                float phase = i*2.4f;
                float arc = Mathf.Sin(Mathf.PI*t);
                Vector2 p = Vector2.Lerp(pixel.start,emitter,t*t);
                p += new Vector2(37*Mathf.Sin(phase+7*t),24)*arc;
                if (t==0) p.x += PixelSize*.1f*Mathf.Sin(time*82+phase);
                float angle = t*(phase%3+3);
                float radius = PixelSize*.49f*(1-t*t);
                var x = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                var y = new Vector2(-x.y,x.x);
                Quad(mesh,p-x-y,p+x-y,p+x+y,p-x+y,Tint*.85f+new Color(0,0,0,.15f),Color.Lerp(Tint,Color.white,.23f));
            }
            if (time < 1.09f) return;
            for (int i=0;i<16;i++)
            {
                float age = (time-1.09f-i*.013f)/.17f;
                if (age <= 0 || age >= 1) continue;
                var point = Vector2.Lerp(origin,emitter,i/16f) + new Vector2(58*Mathf.Cos(i*2.4f),48*Mathf.Sin(i*2.4f))*age;
                float r = Mathf.Sin(age*Mathf.PI)*(i%3==0?21:10);
                var gold = new Color(1,.8f,.14f);
                for (int axis=0;axis<2;axis++)
                {
                    var x = Vector2.right*r*(axis==0?1:.23f);
                    var y = Vector2.up*r*(axis==0?.23f:1);
                    Quad(mesh,point-x,point+y,point+x,point-y,gold,Color.white);
                }
            }
        }
    }
}
