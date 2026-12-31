Shader "Flow/AlbumMissing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Card", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Pixel vert(Vertex v)
            {
                Pixel p;
                p.pos=UnityObjectToClipPos(v.pos);
                p.uv=v.uv;
                p.color=v.color*_Color;
                return p;
            }
            fixed4 frag(Pixel p):SV_Target
            {
                fixed4 tex=tex2D(_MainTex,p.uv);
                fixed gray=dot(tex.rgb,fixed3(.299,.587,.114));
                return fixed4(gray,gray,gray,tex.a)*p.color;
            }
            ENDCG
        }
    }
}
