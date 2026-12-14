Shader "Dispatch/Enamel"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            struct Out {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 p : TEXCOORD1;
                fixed4 paint : COLOR;
                SHADOW_COORDS(2)
            };
            Out vert(appdata_full v) {
                Out o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.p = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.paint = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }
            fixed4 frag(Out i) : SV_Target {
                float3 n = normalize(i.n);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 view = UNITY_MATRIX_V[2].xyz;
                float3 p = i.p;
                float2 q = p.xz * .65 + float2(-.37,.11) * _Time.y;
                float sky = .5*sin(q.x+sin(q.y))+.35*sin(q.y*1.7+q.x*.4)+.15*sin(3*q.x+q.y*2);
                float shade = SHADOW_ATTENUATION(i) * (1-.32*smoothstep(.22,.72,sky));
                float light = saturate(dot(n,l)*.86+.17)*shade;
                float3 ambient = lerp(float3(.39,.38,.48),float3(.62,.69,.8),n.y*.5+.5);
                float3 c = i.paint.rgb * (ambient + light*float3(.56,.45,.28));
                float rim = pow(1-saturate(dot(n,view)),3);
                c += (float3(.13,.21,.23)*rim + pow(saturate(dot(n,normalize(l+view))),34)*.48*shade) * i.paint.a;
                c += float3(.075,.055,.022)*light*rim;
                // Speckled mineral glaze, deliberately subtle at gameplay scale.
                c += (frac(sin(dot(floor(p.xz*82),float2(12.9898,78.233)))*43758.5453)-.5)* .013;
                float haze = saturate((-p.y-1.6)*.092);
                return fixed4(lerp(c,float3(.72,.86,.89),haze),1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
