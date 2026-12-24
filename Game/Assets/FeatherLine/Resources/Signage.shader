Shader "FeatherLine/Signage" {
 Properties {[MainTexture] _BaseMap("Artwork",2D)="white"{}}
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _BaseMap_ST;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.uv=uv*_BaseMap_ST.xy+_BaseMap_ST.zw;return o;
 }
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 half4 frag(V i):SV_Target{
    float2 dx=ddx(i.uv),dy=ddy(i.uv);
    // Filter over the elongated pixel footprint on receding sideboards.
    float2 major=dot(dx,dx)>dot(dy,dy)?dx:dy;
    half3 col=0;
    [unroll]for(int k=0;k<3;k++)
       col+=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,i.uv+major*((k-1)*.39),dx*1.23,dy*1.23).rgb;
    float2 inset=min(i.uv,1-i.uv)/max(fwidth(i.uv),.00001);
    return half4(col*.292*saturate(min(inset.x,inset.y)),1);
 }
 ENDHLSL
 }
 }
}
