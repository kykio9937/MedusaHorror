Shader "Medusa/SkyportSign" {
 Properties { _MainTex ("Font", 2D) = "white" {} }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   sampler2D _MainTex;
   V vert(appdata_full v) {
    V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; o.color=v.color; return o;
   }
   fixed4 frag(V i):SV_Target { i.color.a*=tex2D(_MainTex,i.uv).a; return i.color; }
   ENDCG
  }
 }
}
