Shader "FeatherLine/Weave" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 ZWrite Off
 Cull Off
 Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION;float2 p:TEXCOORD0;};
 V vert(float3 v:POSITION){V o;o.pos=TransformObjectToHClip(v);o.p=TransformObjectToWorld(v).xy;return o;}
 half4 frag(V i):SV_Target {
 float2 p=i.p;p.y-=.026*pow(abs(p.x)/3.05,2);
 clip(1.49-p.y);
 p/=.021;
 float2 w=max(.0001,fwidth(p));
 float2 a=lerp(saturate((.032+w*.5-abs(frac(p)-.5))/w),.064,smoothstep(.36,1,w));
 return half4(.002,.003,.005,1.18*(a.x+a.y-a.x*a.y));
 }
 ENDHLSL
 }
 }
}
