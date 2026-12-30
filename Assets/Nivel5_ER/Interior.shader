Shader "EETAC/Interior"
{
 Properties { _MainTex ("Materials", 2D) = "white" {} _Bake ("Llum", 2D) = "gray" {}
  [PerRendererData] _Monitor ("Monitor RX", 2D) = "black" {}
  [PerRendererData] _Actiu ("Monitor actiu", Float) = 0
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct InputData { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float4 color : COLOR; };
   struct Interp { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
   sampler2D _MainTex, _Bake, _Monitor;
   float _Actiu;
   Interp vert(InputData v){
     Interp o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=float4(v.uv,v.uv2);o.color=v.color;return o;
   }
   fixed4 frag(Interp i) : SV_Target {
     // Atles de 4096 px. Manté la capçalera impresa del receptor.
     float2 rx = (i.uv.xy * 4096.0 - float2(1,1857)) / float2(1022,574);
     if (_Actiu > 0.5 && all(rx >= 0) && rx.x <= 1 && rx.y <= .81)
       return tex2D(_Monitor,rx);
     float3 paper=tex2D(_MainTex,i.uv.xy).rgb;
     float3 light=tex2D(_Bake,i.uv.zw).rgb;
     #ifdef UNITY_COLORSPACE_GAMMA
       float3 c=paper * i.color.rgb * light * 2.0;
     #else
       float3 c=GammaToLinearSpace(LinearToGammaSpace(paper)*i.color.rgb*LinearToGammaSpace(light)*2.0);
     #endif
     return fixed4(c,1);
   }
   ENDCG
  }
 }
}
