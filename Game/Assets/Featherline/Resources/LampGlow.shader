Shader "Featherline/LightScatter" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent"}
 Pass {
 ZWrite Off
 Cull Off
 Blend One One
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 pos:SV_POSITION;float2 q:TEXCOORD0;};
 V vert(float3 p:POSITION){
    V o;o.pos=TransformObjectToHClip(p);o.q=p.xy*2;return o;
 }
 half4 frag(V i):SV_Target{
    // Scatter around the bank of emitters, occluded by foreground objects.
    float2 uv=i.q;
    float2 dist=float2(max(abs(uv.x)-.21,0)*1.42,uv.y);
    float halo=exp2(-6*dot(dist,dist))*.019+exp2(-38*dot(dist,dist))*.074;
    return half4(float3(.53,.74,1)*halo*saturate(1-dot(uv,uv)),0);
 }
 ENDHLSL
 }
 }
}
