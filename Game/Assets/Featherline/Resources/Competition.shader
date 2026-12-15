Shader "Featherline/Competition" {
 Properties {
 [MainTexture] _BaseMap("Kit",2D)="white"{}
 [MainColor] _BaseColor("Dye",Color)=(1,1,1,1)
 _Skin("Skin",Float)=0
 _Cull("Cull",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.w=TransformObjectToWorld(p);
    o.n=TransformObjectToWorldNormal(n);o.uv=uv;return o;
 }
 sampler2D _BaseMap;
 float4 _BaseColor;
 float _Skin;
 half4 frag(V i):SV_Target{
    float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
    Light key=GetMainLight(TransformWorldToShadowCoord(i.w+n*.008));
    float3 sun=key.direction;
    float3 albedo=tex2D(_BaseMap,i.uv).rgb*_BaseColor.rgb;
    float grazing=pow(1-saturate(dot(n,v)),3);
    float3 color=albedo*(float3(.43,.49,.615)+.14*n.y);
    float wrap=lerp(.08,.36,_Skin);
    color+=albedo*float3(1,.94,.85)*key.shadowAttenuation*saturate((dot(sun,n)+wrap)/(1+wrap))*.83;
    // Broad softboxes, warm key on the racket arm and a cool edge on the far shoulder.
    for(int j=0;j<2;j++){
        float side=j*2-1;
        float3 l=normalize(float3(side*5,5,side*3)-i.w);
        float3 h=normalize(l+v);
        float3 tint=j==0?float3(.72,.86,1):float3(1,.83,.69);
        float spec=pow(saturate(dot(h,n)),lerp(21,46,_Skin));
        color+=tint*(albedo*.39*saturate(dot(n,l)) + spec*lerp(.059,.23,_Skin)
                  + grazing*saturate(dot(n,l))*.24);
    }
    color+=float3(.045,.11,.091)*saturate(-n.y)*albedo;
    return half4(color,1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
