Shader "Medusa/StationText" {
 Properties { _MainTex ("Font", 2D) = "white" {} }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 Data vert(appdata_full v) {
    Data o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.color=v.color;return o;
 }
 fixed4 frag(Data i):SV_Target {return fixed4(i.color.rgb,i.color.a*tex2D(_MainTex,i.uv).a);}
 ENDCG
 }
 }
}