Shader "Medusa/FortressShield"
{
    Properties { _Color ("Color", Color) = (0.15,0.65,1,0.3) _Impact ("Impact", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 vertex:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
            fixed4 _Color;float _Impact;
            v2f vert(appdata_base v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float rim=pow(1-abs(dot(normalize(_WorldSpaceCameraPos-i.world),normalize(i.normal))),3);
                float band=pow(saturate(sin(i.world.y*1.1-_Time.y*1.4)),18)*0.07;
                return fixed4(lerp(_Color.rgb,float3(1,.35,.12),_Impact),saturate(.025+rim*_Color.a+band+_Impact*.2));
            }
            ENDCG
        }
    }
}
