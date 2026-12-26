Shader "FeatherLine/Competition" {
 Properties {
 [MainTexture] _BaseMap("Kit",2D)="white"{}
 [MainColor] _BaseColor("Dye",Color)=(1,1,1,1)
 _Names("Letters",2D)="black"{}
 _Kit("Kit color",Float)=0
 _Association("Country",Vector)=(2,7,13,0)
 _Length("Letters count",Float)=0
 _Letters("Name",Vector)=(0,0,0,0)
 _LettersB("Name 5-8",Vector)=(0,0,0,0)
 _LettersC("Name 9-10",Vector)=(0,0,0,0)
 _Skin("Skin",Float)=0
 _Jersey("Jersey",Float)=0
 _Detail("Fibre",2D)="gray"{}
 _Cull("Cull",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Cull [_Cull]
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.w=TransformObjectToWorld(p);
    o.n=TransformObjectToWorldNormal(n);o.uv=uv;return o;
 }
 sampler2D _BaseMap,_Detail,_Names;
 float4 _Association;
 float _Kit,_Length;float4 _Letters,_LettersB,_LettersC;
 float4 _BaseColor;
 float _Skin,_Jersey;
 float stitchLine(float t,float width){
    float w=max(fwidth(t),.0001);
    return 1-smoothstep(width-.45*w,width+.55*w,abs(t));
 }
 // Linear-light diffuse, rough specular and a textile grazing lobe.
 float3 direct(float3 n,float3 v,float3 l,float rough,float3 dye){
    float3 h=normalize(v+l);
    float nl=saturate(dot(n,l)),nv=saturate(dot(n,v));
    float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
    float a=rough*rough, a2=a*a;
    float den=nh*nh*(a2-1)+1;
    float D=a2/(PI*den*den+.0001);
    float k=(rough+1)*(rough+1)*.125;
    float V=.25/(lerp(nv,1,k)*lerp(nl,1,k));
    float F=lerp(.029,.036,_Skin)+.95*pow(1-vh,5);
    float3 diffusion=dye*lerp(nl,saturate((dot(n,l)+.23)/1.23),_Skin);
    float3 sheen=(1-_Skin)*(.043+.19*dye)*pow(1-nv,3);
    float3 warm=_Skin*float3(.065,.011,.004)*saturate(dot(-l,v))*saturate(.8-nv);
    return diffusion+(D*V*F+sheen)*nl+warm;
 }
 half4 frag(V i):SV_Target{
    float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
    float micro=0;
    if(_Jersey>0){
        float2 p=i.uv*float2(446,228);
        float amount=1-smoothstep(.26,1.1,length(fwidth(p)));
        micro=amount*(sin(6.283*p.x+1.4*sin(p.y*3.142))*.36+.18*cos(6.283*p.y));
    }
    else {
        float2 f=i.uv*float2(287,173);
        micro=sin(f.x*6.28)*sin(f.y*6.28)*.31*saturate(1-length(fwidth(f)));
    }
    float2 weave=i.uv*float2(775,340);
    float attenuation=saturate(1-max(fwidth(weave.x),fwidth(weave.y)));
    float threads=cos(weave.x*PI)*sin(weave.y*PI)*attenuation*(1-_Skin);
    float3 dye=tex2D(_BaseMap,i.uv).rgb*_BaseColor.rgb;
    if(_Jersey>1.5){
        float t=i.uv.y;
        dye=lerp(float3(.003,.011,.041),float3(.009,.048,.16),smoothstep(.29,.82,t));
        dye=lerp(dye,float3(.52,.92,.046),stitchLine(t-.889,.025));
        dye*=1-.56*stitchLine(t-.953,.012);
    } else if(_Jersey>0){
        float t=i.uv.y,u=abs(i.uv.x-.5),side=min(u,.5-u);
        float seam=side-(.179-.093*smoothstep(.58,1,t));
        float collar=t-.968;
        float edge=stitchLine(seam,.003);
        float band=stitchLine(t-.027,.002)+stitchLine(t-.038,.0015);
        float pattern=sin((side+.24*t)*243+2*sin(38*t));
        float logo=smoothstep(.124,.151,side);
        dye=lerp(dye,float3(.006,.039,.127)*(1+.28*pattern),logo*.62);
        dye=lerp(dye,float3(.003,.011,.041),smoothstep(-.002,.001,seam)*.89);
        dye=lerp(dye,float3(.12,.43,.76),edge*.58);
        dye*=1-.46*band;
        dye=lerp(dye,float3(.005,.016,.045),smoothstep(-.005,.002,collar));
        dye=lerp(dye,float3(.52,.93,.043),stitchLine(collar,.0056));
        // Printed chest insignia on the front panel only.
        if(i.uv.x>.89 && t>.52 && t<.78){
            float2 q=(i.uv-float2(.932,.667))*float2(1,.52);
            float b=q.x+.45*q.y;
            float mark=max(stitchLine(b,.0026),max(stitchLine(b+.009,.0026),stitchLine(b-.009,.0026)));
            dye=lerp(dye,float3(.65,.89,.13),mark*stitchLine(q.y,.013));
        }
        float sideFold=stitchLine(seam+.007,.002);
        dye*=1-.38*sideFold;
    }
    if(_Jersey>0){
        if(_Jersey<1.5 && _Length>0 && abs(i.uv.x-.5)<.084 && abs(i.uv.y-.727)<.055){
            float w=min(.044,.166/_Length);
            float gx=(i.uv.x-.5)/w+_Length*.5;
            int slot=clamp((int)floor(gx),0,9);
            float4 group=slot<4?_Letters:(slot<8?_LettersB:_LettersC);
            float gid=group[slot%4];
            float2 uv=(float2(fmod(gid,8),3-floor(gid/8))+float2(frac(gx),.5+(i.uv.y-.727)*9))/float2(8,4);
            float a=tex2D(_Names,uv).r*(gx>=0 && gx<_Length);
            dye=lerp(float3(.009,.043,.135)*(1+.12*micro),float3(.95,.98,1),a);
        }
        if(_Jersey<1.5 && _Association.w>.5 && abs(i.uv.x-.5)<.082 && abs(i.uv.y-.603)<.047){
            float gx=(i.uv.x-.5)/.036+1.5;
            float id=_Association[clamp((int)floor(gx),0,2)];
            float2 uv=(float2(fmod(id,8),3-floor(id/8))+float2(frac(gx),.5+(i.uv.y-.603)*11))/float2(8,4);
            dye=lerp(float3(.01,.042,.13),float3(.81,.9,1),tex2D(_Names,uv).r*(gx>=0 && gx<3));
        }
        if(_Kit>.5){
            float3 alt=_Kit<1.5?float3(dye.b,.63*dye.g,.29*dye.g+.024*dye.b):(_Kit<2.5?dye.rbg:float3(.62*dye.b,.62*dye.g,1.12*dye.b));
            dye=lerp(dye,alt,smoothstep(.001,.015,dye.b-dye.r));
        }
    }
    dye*=1+micro*.23+threads*.08;
    float rough=lerp(.68,.477,_Skin)+.11*micro;
    Light key=GetMainLight(TransformWorldToShadowCoord(i.w+n*.006));
    float3 light=dye*lerp(float3(.067,.12,.11),float3(.22,.32,.47),n.y*.5+.5);
    light+=direct(n,v,key.direction,rough,dye)*key.color*key.shadowAttenuation;
    [unroll] for(int j=0;j<2;j++){
        float sign=j*2-1;
        float3 l=normalize(float3(sign*4.15,7.45,-5.45)-i.w);
        float3 tint=j==0?float3(.52,.68,.99):float3(.95,.80,.69);
        light+=tint*direct(n,v,l,rough,dye)*.67;
        float3 rear=normalize(float3(sign*4.15,7.45,5.45)-i.w);
        light+=float3(.51,.68,1)*direct(n,v,rear,rough,dye)*.42;
        light+=float3(.38,.57,.91)*pow(1-saturate(dot(v,n)),3)*saturate(dot(n,rear))*.49;
    }
    return half4(light,1);
 }
 ENDHLSL
 }
 Pass {
    Name "MotionVectors"
    Tags { "LightMode"="MotionVectors" }
    Cull [_Cull]
    ColorMask RG
    HLSLPROGRAM
    #pragma target 3.5
    #pragma vertex CourtMotionVertex
    #pragma fragment CourtMotionFragment

    #include "CourtMotion.hlsl"
    ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
