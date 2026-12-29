Shader "Body/Vapour" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
  Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off Cull Off
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
  struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
  Output vert(Input i){
    Output o;o.pos=TransformObjectToHClip(i.vertex.xyz);o.uv=i.uv;o.col=i.col;return o;
  }
  half4 frag(Output i):SV_Target {
    float x=i.uv.x,y=2*i.uv.y-1;
    float curl=sin(x*22-_Time.y*6+y*1.1)*.21;
    float edge=saturate(1-abs(y+curl));
    float streak=sin(y*14+x*7+curl*7);
    return half4(i.col.rgb,i.col.a*edge*edge*(.76+.24*streak));
  }
  ENDHLSL
 }
 }
}
