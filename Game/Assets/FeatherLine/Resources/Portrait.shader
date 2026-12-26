Shader "FeatherLine/Portrait" {
 Properties {
    [MainTexture] _BaseMap("Surface",2D)="white"{}
    _Tint("Skin tint",Color)=(1,1,1,1)
 _Kind("Layer",Float)=0
    _Cull("Cull",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Cull [_Cull]
 AlphaToMask On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o;o.local=p;o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(n);o.uv=uv;return o;
 }
 sampler2D _BaseMap;
 float _Kind;
 float4 _Tint;
 float pore(float2 uv){
    float2 p=frac(uv*float2(.1031,.11369));
    p+=dot(p,p.yx+19.19);
    return frac((p.x+p.y)*p.x)-.5;
 }
 float3 skinLight(float3 n,float3 l,float3 v,float3 base,float rough){
    float3 h=normalize(l+v);
    float3 width=float3(.42,.26,.17);
    float3 wrap=saturate((dot(n,l)+width)/(1+width));
    float nh=saturate(dot(n,h));
    float fresnel=.028+.23*pow(1-saturate(dot(h,v)),5);
    float spec=lerp(.41*pow(nh,23),1.4*pow(nh,90),rough);
    return base*wrap+spec*fresnel*saturate(dot(n,l)*2);
 }
 half4 frag(V i):SV_Target{
    float4 tex=tex2D(_BaseMap,i.uv);
    float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
    Light key=GetMainLight(TransformWorldToShadowCoord(i.w+n*.003));
    float3 l=normalize(float3(-3.6,5,-4.8)-i.w);
    float3 fill=normalize(float3(4.15,6.7,4.5)-i.w);
    float shadow=lerp(.62,1,key.shadowAttenuation);
    if(_Kind>1.5){
        float alpha=saturate((tex.a-.24)*3);
        clip(alpha-.05);
        if(dot(n,v)<0)n=-n;
        float3 fibre=normalize(float3(.32,.86,.39)+n*.26);
        float3 h=normalize(fill+v);
        float strand=pow(saturate(1-pow(abs(dot(fibre,h)),2)),18);
        float3 brown=tex.rgb*float3(.29,.242,.205)+float3(.011,.009,.009);
        float sheen=pow(saturate(1-abs(dot(fibre,normalize(v+l)))),5);
        float rim=pow(1-saturate(dot(n,v)),3);
        float3 light=brown*(.41+.62*saturate(dot(l,n))+.58*saturate(dot(fill,n)));
        light+=float3(.032,.044,.071)*(strand+sheen*.46)*saturate(n.y+.36);
        light+=rim*float3(.06,.081,.12)*saturate(dot(n,fill));
        return half4(light,alpha);
    }
    if(_Kind>.5){
        clip(tex.a-.19);
        float glint=pow(saturate(dot(n,normalize(fill+v))),112);
        return half4(tex.rgb*(.35+.65*saturate(dot(n,fill)))+glint*.37,1);
    }
    float2 p=i.uv*7200;
    float grain=pore(floor(p))*saturate(1-length(fwidth(p))*.22);
    float3 skin=tex.rgb*_Tint.rgb*float3(.72,.61,.56)*(1+.088*grain);
    float gloss=.45+.28*grain+.17*saturate(n.y);
    float3 c=skin*lerp(float3(.105,.116,.105),float3(.22,.26,.34),n.y*.5+.5);
    c+=skinLight(n,key.direction,v,skin,gloss)*key.color*shadow*.69;
    c+=skinLight(n,l,v,skin,gloss)*float3(.57,.64,.74);
    c+=skinLight(n,fill,v,skin,gloss)*float3(.71,.65,.58);
    c+=float3(.16,.074,.042)*pow(1-saturate(dot(v,n)),4)*saturate(dot(-key.direction,v));
    return half4(c,1);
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
    #define COURT_PORTRAIT 1
    #include "CourtMotion.hlsl"
    ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
