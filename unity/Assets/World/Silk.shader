Shader "Dispatch/Silk"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out { float4 pos:SV_POSITION; fixed4 tint:COLOR; };
            Out vert(appdata_full v) {
                Out o;
                float f = v.texcoord.x;
                float t = v.vertex.x*4 - _Time.y*4 + v.vertex.z;
                v.vertex.y += f*(sin(t)*.18+sin(t*.4)*.24);
                v.vertex.z += f*cos(t)*.23;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.tint = v.color * (.93 + .14*cos(t));
                return o;
            }
            fixed4 frag(Out i):SV_Target { return i.tint; }
            ENDCG
        }
    }
}
