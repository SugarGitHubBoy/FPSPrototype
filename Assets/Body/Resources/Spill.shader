Shader "Body/Spill"
{
   SubShader {
    Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10"}
    Pass {
        Tags{"LightMode"="UniversalForwardOnly"}
        Offset -1, -2
        Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        struct Input{float4 p:POSITION;half4 color:COLOR;};
        struct Out{float4 p:SV_POSITION;float3 w:TEXCOORD0;half4 color:COLOR;};
        Out vert(Input a) {
            Out o;
            o.w=TransformObjectToWorld(a.p.xyz);
            o.p=TransformWorldToHClip(o.w);
            o.color=a.color;
            return o;
        }
        float hash(float2 p){
            float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        half4 frag(Out a):SV_Target {
            float2 uv=a.w.xz+a.w.y*float2(.21,1);
            float wet=hash(floor(uv*float2(21,101)));
            float grain=hash(floor(uv*236));
            float3 c=a.color.rgb*(.54+.33*wet+.25*grain);
            c+=float3(.37,.13,.076)*step(.976,wet)*step(.089,c.r);
            return half4(lerp(c,float3(.026,.013,.088),smoothstep(8,40,distance(a.w,_WorldSpaceCameraPos))*.61),1);
        }
        ENDHLSL
    }
   }
}
