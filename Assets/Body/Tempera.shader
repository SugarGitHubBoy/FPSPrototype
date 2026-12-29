Shader "Body/Tempera"
{
 Properties {
    _BaseColor("Pigment",Color)=(1,1,1,1)
    _Tile("Tile",Float)=0
    _Gloss("Varnish",Float)=0
    _Glow("Luminosity",Float)=0
    _Actor("Figure",Float)=0
 }
 SubShader {
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass{
    Tags{"LightMode"="UniversalForwardOnly"}
    HLSLPROGRAM
    #pragma vertex Vert
    #pragma fragment Frag
    #pragma target 3.5
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float _Tile, _Gloss, _Glow, _Actor;
    CBUFFER_END
    struct Vertex{float4 p:POSITION;float3 n:NORMAL;};
    struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 local:TEXCOORD1;float3 n:TEXCOORD2;float3 normal:TEXCOORD3;};
    V Vert(Vertex a){
        V o;
        o.w=TransformObjectToWorld(a.p.xyz);
        o.p=TransformWorldToHClip(o.w);
        o.local=a.p.xyz*float3(length(TransformObjectToWorldDir(float3(1,0,0),false)),length(TransformObjectToWorldDir(float3(0,1,0),false)),length(TransformObjectToWorldDir(float3(0,0,1),false)));
        o.n=TransformObjectToWorldNormal(a.n);
        o.normal=a.n;
        return o;
    }
    float grain(float2 p){
        float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
        a+=dot(a,a.yzx+33.33);
        return frac((a.x+a.y)*a.z);
    }
    float wash(float2 p){
        float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
        return lerp(lerp(grain(i),grain(i+float2(1,0)),f.x),lerp(grain(i+float2(0,1)),grain(i+1),f.x),f.y);
    }
    float4 _BodyBurst;
    float _BodyHurt, _BodySmear;
    // Layer impasto on broad fields before the dry brush. The coordinates
    // stay on each piece of the model, including skin and the moving gate.
    half4 Frag(V i):SV_Target {
        float3 w=i.w;
        float3 n=normalize(i.n), v=normalize(_WorldSpaceCameraPos-w);
        float3 k=abs(i.normal);
        float2 grid=k.y>max(k.x,k.z)?i.local.xz:k.x>k.z?i.local.zy:i.local.xy;
        float2 uv=lerp(grid,i.local.xy+float2(.7,-.41)*i.local.z,_Actor);
        uv*=lerp(.83,7.36,_Actor);
        float2 skew=uv+float2(.29,-.46)*uv.yx;
        float d=length(fwidth(uv));
        float distanceWS=length(w-_WorldSpaceCameraPos);
        float bed=wash(skew*1.74);
        float2 b=uv+float2(.16,.095)*bed;
        float fleck=wash(b*float2(6,11));
        float patch=wash(floor((skew+fleck*.048)*float2(7,4))*.97);

        float2 brush=lerp(skew, b.yx*float2(1,-1),step(.49,bed));
        float stria=wash(brush*float2(16,54)+fleck*1.63);
        float grainy=grain(floor(skew*322));
        float grainAA=saturate(1-d*9);
        float stroke=(bed-.5)*.49+(patch-.5)*.52+(fleck-.5)*.43;
        stroke+=((stria-.5)*.36+(grainy-.5)*.18)*grainAA;
        float paint=floor((stroke+1)*6.5)/6.5-.91;
        float3 pigment=_BaseColor.rgb;
        float3 navy=float3(.0033,.0033,.012);
        float3 cobalt=float3(.012,.026,.354);
        float3 warm=float3(.94,.748,.54);
        if(_Tile>0) {
            float2 tile=grid*_Tile*1.29+float2(.21,.56);
            float2 cell=floor(tile);
            float2 edge=.5-abs(frac(tile)-.5);
            float a=grain(cell);
            float l=min(edge.x,edge.y)+stroke*.035;
            float aa=min(.089,d*_Tile*.46);
            float seam=(1-smoothstep(.002,.011+aa,l))*saturate(1-d*_Tile*2.7);
            pigment=lerp(pigment,float3(.232,.129,.15),step(.936,a)*.57);
            pigment*=.79+a*.34;
            float chip=step(.49,-stroke+max(0,.15-l)*1.66);
            pigment=lerp(pigment,float3(.042,.034,.088),chip*.78);
            pigment*=1-.78*seam;
        }
        Light sun=GetMainLight(TransformWorldToShadowCoord(w));
        float key=dot(n,sun.direction)+stroke*.68;
        float shadow=sun.shadowAttenuation;
        float keyPlane=smoothstep(.04,.093,key);
        float band=w.z-.74*w.x-1.11*w.y;
        float edgeLight=step(13.5+stroke*.8,band)*step(band,26.6+stroke*.6);
        float beat=abs(frac((band+1)/3.15)-.5);
        float window=edgeLight*(1-.59*step(.47+stroke*.03,beat));
        float room=1-smoothstep(8,13,w.z);
        float stripe=w.x-.54*w.z-.76*w.y+1.23;
        float pool=lerp(window,step(abs(stripe+stroke*.16),1.26),room);
        float escape=smoothstep(34,48,w.z)*saturate(1-abs(w.x-16)*.14);
        pool=saturate(pool+escape);
        float3 c;
        float facing=saturate(dot(n,v));
        if(_Actor>.5){
            float brightness=dot(pigment,float3(.29,.62,.09));
            float under=step(-.41,key);
            float light=.16+.34*under+.32*keyPlane+.19*step(.59,key);
            float ambient=(.72+.29*pool)*lerp(.63,1,shadow);
            float3 base=pigment*light*ambient;
            base*=lerp(float3(.55,.53,.94),float3(1,.97,.94),saturate(under*.72+.35*pool));
            c=base*(.95+paint*1.19)+navy*.56;
            c+=float3(.017,.011,.036)*step(.083,paint)*(.61+under*.61);
            c=lerp(c,float3(.012,.009,.038),step(.35,-stroke)*.56);
            // Recover fractured ivory and the red/amber of the two irises.
            c+=pigment*smoothstep(.53,.69,brightness)*(.26+.21*keyPlane);
            float back=step(.36,dot(n,float3(.66,.32,-.57))+stroke*.83);
            float lip=1-smoothstep(.17,.55,facing+stroke*.24);
            c+=lip*back*(.45+.53*keyPlane)*float3(.17,.075,.05);
            c=lerp(c,navy*.46,(1-smoothstep(.18,.245,facing+stroke*.33))*.96);
        } else {
            float blue=step(pigment.r*2.7,pigment.b);
            float sunlit=pool*lerp(.07,1,shadow)*(.17+.86*keyPlane);
            float3 bounce=float3(.061,.049,.119)+float3(.113,.087,.089)*escape;
            float3 fill=pigment*float3(.19,.168,.346);
            float3 shade=fill+bounce*dot(pigment,float3(.22,.6,.18))*.76;
            shade+=float3(.003,.004,.024)*(.74+bed);
            float3 ground=lerp(shade,pigment*float3(1.37,1.214,1.075)+warm*.053,sunlit);
            ground*=clamp(1.0+paint*1.21,.26,1.74);
            if(blue>.5){
                float tide=wash(skew*.43);
                float stair=step(.48,tide+stroke*.48);
                float rose=step(.757,tide+stroke*.62);
                float3 lapis=lerp(float3(.006,.011,.122),cobalt,stair)*(.85+paint*1.19);
                float3 torn=lerp(float3(.17,.065,.185),float3(.38,.134,.099),step(.4,patch));
                lapis=lerp(lapis,torn,rose*(.33+.47*fleck));
                ground=lerp(ground,lapis,.73);
                ground+=float3(.051,.046,.09)*sunlit;
            }
            c=ground;
            c=lerp(c,float3(.158,.087,.14)*(.86+pool),step(.396,stroke)*.58);
            c+=float3(.005,.007,.038)*(1-pool)*step(.15,-stroke);
        }
        float shine=saturate(dot(normalize(v+sun.direction),n));
        c+=_Gloss*(step(.96,shine+stroke*.16)*.19+pow(shine,71)*.14)*warm;
        c+=_Glow*pigment*lerp(1,.68,_Actor)*(1+paint*.43);
        if(_BodySmear>.005 && distanceWS<.92 && _Actor>.5){
            float drip=wash((skew+fleck*.048)*float2(11.9,8.2));
            float pigmentDrop=step(.875-_BodySmear*.27,drip*.76+.14*stria+.25*patch);
            c=lerp(c,float3(.196,.002,.013)*(.32+fleck),pigmentDrop*_BodySmear*.87);
        }
        float3 dist=w-_BodyBurst.xyz;
        c+=_BodyBurst.w*float3(1,.236,.062)*saturate(.64+stroke)/(.58+dot(dist,dist)*5.6);
        // Amber dust near the opening, cobalt in the recesses.
        float haze=smoothstep(5,48,distanceWS);
        float shaft=saturate(1-abs(band-19.85)*.114);
        float3 air=lerp(float3(.036,.054,.302),float3(.586,.369,.317),saturate(shaft*.52+escape*.53));
        c=lerp(c,air,haze*.52);
        float2 screen=i.p.xy/_ScaledScreenParams.xy-.5;
        float corner=saturate(dot(screen,screen)*2);
        c*=1-.34*corner*corner;
        c+=_BodyHurt*float3(.78,.013,.008)*smoothstep(.15,.83,corner+stroke*.25);
        return half4(c,1);
    }
    ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
