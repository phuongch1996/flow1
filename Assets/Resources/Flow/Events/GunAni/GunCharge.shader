Shader "Flow/GunCharge" {
 Properties { _FillAmount ("Charge", Range(0,1)) = 1 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Overlay" }
  Pass {
   Cull Off ZTest Always ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _FillAmount;
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   V vert(appdata_base v) {
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    return o;
   }
   fixed4 frag(V i):SV_Target {
    float2 p=abs(i.uv-.5)*float2(14.4,1);
    clip(.5-length(float2(max(p.x-6.7,0),p.y)));
    fixed3 c=i.uv.x<_FillAmount ? fixed3(.19,.957,.74) : fixed3(.153,.224,.337);
    return fixed4(GammaToLinearSpace(c),1);
   }
   ENDCG
  }
 }
}
