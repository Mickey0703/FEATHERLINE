#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
struct CourtMotionInput {
    float3 p:POSITION;
    float2 uv:TEXCOORD0;
    float4 previous:TEXCOORD3;
};
struct CourtMotionOutput {
    float4 pos:SV_POSITION;
    float4 current:TEXCOORD0;
    float4 old:TEXCOORD1;
    float2 uv:TEXCOORD2;
};
CourtMotionOutput CourtMotionVertex(CourtMotionInput i){
    CourtMotionOutput o;
    float4 world=mul(UNITY_MATRIX_M,float4(i.p,1));
    o.pos=TransformWorldToHClip(world.xyz);
    o.current=mul(_NonJitteredViewProjMatrix,world);
    float3 p=i.previous.w>1.5?i.previous.xyz:i.p;
    o.old=mul(_PrevViewProjMatrix,mul(UNITY_PREV_MATRIX_M,float4(p,1)));
    o.uv=i.uv;
    return o;
}
#ifdef COURT_PORTRAIT
sampler2D _BaseMap;
float _Kind;
#endif
float4 CourtMotionFragment(CourtMotionOutput i):SV_Target{
#ifdef COURT_PORTRAIT
    if(_Kind>.5)clip(tex2D(_BaseMap,i.uv).a-(_Kind>1.5?.25667:.19));
#endif
    return float4(CalcNdcMotionVectorFromCsPositions(i.current,i.old),0,0);
}
