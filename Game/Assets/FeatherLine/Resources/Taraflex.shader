Shader "FeatherLine/Mat" {
 Properties { _Extra ("Secondary shadows",Float)=1
 _Tone ("Court pigment",Vector)=(.002,.19,.101,0)
 _Event ("Tour",Float)=0
 _Crest ("Event artwork",2D)="black"{}
 _Grain ("Emboss",2D)="gray"{} }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V {float4 pos:SV_POSITION; float3 w:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);return o;}
 sampler2D _Grain,_Crest;
 float4 _Tone;
 float _Event;
 float4 _FeatherFeet[4],_FeatherBody[4];
 float _Extra;
 // Integrate an approximate penumbra from the opposite bank using animated joint positions.
 float spread(float2 p,float3 a,float3 b,float radius){
    float2 axis=float2(.72,-.49);
    float2 start=a.xz+axis*a.y;
    float2 ab=b.xz+axis*b.y-start;
    float u=saturate(dot(p-start,ab)/max(.0001,dot(ab,ab)));
    float h=lerp(a.y,b.y,u);
    float2 d=p-start-ab*u;
    float width=radius+.11*h;
    return exp2(-2*dot(d,d)/max(.0001,width*width))*saturate(1.15-h*.42);
 }

 // Six overhead banks illuminate the rubber. The reflection broadens at grazing angles.
 float2 bank(float3 p,float3 v,float3 n,float rough,float x,float z){
    float3 d=float3(x,7.45,z)-p;
    float r2=dot(d,d);
    float3 l=d*rsqrt(r2);
    float3 h=normalize(l+v);
    float nh=saturate(dot(n,h));
    float a2=rough*rough;
    float den=1-(1-a2)*nh*nh;
    float spec=a2/(den*den+.00001);
    float edge=1-saturate(dot(v,h));
    float f=.036+.964*edge*edge*edge*edge*edge;
    float lux=saturate(l.y)*83/r2;
    return float2(lux,lux*f*spec*.25);
 }
 half4 frag(V i):SV_Target{
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float2 p=i.w.xz;
    float2 grain=float2(tex2D(_Grain,p*1.26).r,tex2D(_Grain,p.yx*1.14+.34).r)-.5;
    float wear=tex2D(_Grain,p*.21).r-.5;
    float lane=exp2(-6*pow(abs(abs(p.x)-1.6),2));
    float rough=.29-.05*lane+.09*wear+.054*grain.y;
    float3 n=normalize(float3(grain.x*.21,1,grain.y*.21));
    float2 energy=0;
    [unroll] for(int j=-1;j<=1;j++){
        energy+=bank(i.w,v,n,rough,-4.15,5.45*j).xy;
        energy+=bank(i.w,v,n,rough, 4.15,5.45*j).xy;
    }
    float ao=1;
    [unroll] for(int k=0;k<4;k++){
        float3 d=i.w-_FeatherFeet[k].xyz;
        ao*=1-.75*exp(-dot(d*d,float3(110,66,40)))-.18*exp(-dot(d*d,float3(7,14,6)));
    }
    if(_Extra>.5){
        [unroll] for(int m=0;m<4;m+=2){
            float3 hips=_FeatherBody[m].xyz;
            float2 offset=p-hips.xz;
            if(hips.y>0 && dot(offset,offset)<6.25){
                float legs=max(spread(p,_FeatherFeet[m].xyz,hips,.137),spread(p,_FeatherFeet[m+1].xyz,hips,.137));
                float chest=spread(p,hips,_FeatherBody[m+1].xyz,.236);
                ao*=1-.255*max(legs,chest);
            }
        }
    }
    Light key=GetMainLight(TransformWorldToShadowCoord(i.w));
    float seam=1-smoothstep(0,.002+fwidth(p.x),abs(frac(p.x/1.42)-.5));
    float edge=1-.52*smoothstep(2.5,3.65,abs(p.x))-.26*smoothstep(5.8,7.5,abs(p.y));
    float pool=.92+.08*cos(1.15*p.y);
    // Short, broken traces of sole rubber accumulate near the two recovery zones.
    float2 tile=p*float2(3,3.5);
    float2 seed=frac(sin(float2(dot(floor(tile),float2(15,23)),dot(floor(tile),float2(61,26))))*781.49);
    float2 q=frac(tile)-.5;
    float2 dir=float2(cos(seed.x*6.28),sin(seed.x*6.28));
    float2 track=float2(dot(dir,q),dot(float2(-dir.y,dir.x),q));
    float scuff=(1-smoothstep(.02,.09,abs(track.y+track.x*track.x*.36)))*(1-smoothstep(.12,.45,abs(track.x)));
    scuff*=saturate((seed.y-.76)*4)*saturate(1-abs(abs(p.y)-3.6)*.34)*saturate(1-length(fwidth(tile))*7);
    float3 base=_Tone.rgb*(1+.29*grain.x+.17*wear-.095*seam-.12*scuff);
    float2 logo=float2(abs(p.x)-2.1,abs(p.y)-6.31);
    float mark=logo.x-.48*logo.y;
    if(_Event>.5){
        float2 emblem=float2(p.x-sign(p.x)*2.1,p.y-sign(p.y)*6.31);
        if(max(abs(emblem.x),abs(emblem.y))<.31){
            float2 uv=(emblem/.62+.5)*float2(672,672)+float2(1360,32);
            float mask=smoothstep(.22,.88,tex2D(_Crest,uv/float2(2048,1024)).r);
            base=lerp(base,.72,mask);
        }
    }else if(abs(logo.y)<.138 && abs(mark)<.269 && frac(mark/.18+.5)<.64)base=.73;
    float3 col=base*(.19+energy.x*.178)*pool+float3(.73,.90,1)*energy.y*.52;
    // Long luminous strips over the sides produce a grazing reflection along the apron.
    float2 reflected=p-v.xz*(1.9/max(.15,v.y));
    float bar=abs(abs(reflected.x)-4.25);
    float strip=exp2(-bar*bar*.95)*(.71+.29*cos(reflected.y*2.1));
    col+=float3(.068,.080,.10)*strip*(1+.88*grain.x+.33*wear);
    col+=scuff*.009;
    col+=float3(.002,.005,.011)*(1-saturate(v.y));
    return half4(col*edge*ao*lerp(.62,1,key.shadowAttenuation),1);
 }
 ENDHLSL
 }
 }
}
