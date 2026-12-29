Shader "Prototype/DryBrush"
{
    Properties { _BaseColor("Gouache", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct Vertex { float4 pos : POSITION; float3 norm : NORMAL; };
            struct Interp { float4 pos : SV_POSITION; float3 local : TEXCOORD0; float3 normal : TEXCOORD1; };
            Interp Vert(Vertex i)
            {
                Interp o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.local = i.pos.xyz * float3(length(TransformObjectToWorldDir(float3(1,0,0),false)),
                    length(TransformObjectToWorldDir(float3(0,1,0),false)), length(TransformObjectToWorldDir(float3(0,0,1),false)));
                o.normal = TransformObjectToWorldNormal(i.norm);
                return o;
            }
            float randomCell(float2 p)
            {
                float3 a = frac(p.xyx * float3(.1031,.1030,.0973));
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }
            float brush(float2 uv)
            {
                float2 p = floor(uv);
                float2 f = frac(uv);
                f = f*f*(3-2*f);
                return lerp(lerp(randomCell(p),randomCell(p+float2(1,0)),f.x),
                    lerp(randomCell(p+float2(0,1)),randomCell(p+1),f.x),f.y);
            }
            half4 Frag(Interp i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float2 uv = float2(i.local.x + .64*i.local.z, i.local.y - .83*i.local.z);
                uv.y += .32 * uv.x;
                float coarse = brush(uv*float2(2.8,6.1));
                float2 grainUV = uv*float2(12,86);
                float attenuation = saturate(1-length(fwidth(grainUV))*.46);
                float stroke = lerp(.5,brush(grainUV + coarse*3),attenuation);
                float light = dot(n,normalize(float3(-.6,.72,-.41))) + .38*(coarse-.5) + .28*(stroke-.5);
                float band = .35 + .34*smoothstep(-.17,-.1,light) + .39*smoothstep(.43,.50,light);
                float3 color = _BaseColor.rgb * band * (.69 + .38*coarse + .25*stroke);
                color += float3(.003,.002,.013)*(1-saturate(light));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
