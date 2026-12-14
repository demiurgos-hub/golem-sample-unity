Shader "Dispatch/Cumulus"
{
    SubShader
    {
        Tags { "Queue"="Background" }
        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float4 tint:COLOR;};
            Out vert(appdata_full v) {
                Out o;
                v.vertex.x += .44*sin(_Time.y*.29 + v.vertex.z*.18);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.n=v.normal;
                o.tint=v.color;
                return o;
            }
            fixed4 frag(Out i):SV_Target {
                float light=saturate(dot(normalize(i.n),normalize(float3(-.6,.7,-.3))));
                return fixed4(lerp(float3(.57,.76,.88),float3(1,.964,.867),smoothstep(.03,1,light*.96)) * i.tint.rgb,1);
            }
            ENDCG
        }
    }
}
