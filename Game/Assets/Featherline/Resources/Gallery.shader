Shader "Featherline/Gallery" {
 Properties { [MainColor] _BaseColor ("Colour",Color)=(1,1,1,1) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;};
 V vert(float3 v:POSITION,float3 n:NORMAL){V o;o.pos=TransformObjectToHClip(v);o.n=TransformObjectToWorldNormal(n);o.p=TransformObjectToWorld(v);return o;}
 half4 _BaseColor;
 half4 frag(V i):SV_Target {
 float3 n=normalize(i.n);
 float edge=pow(1-saturate(dot(n,normalize(_WorldSpaceCameraPos-i.p))),3);
 float shaft=.35+.56*pow(abs(sin(dot(i.p,float3(.79,.37,.81)))),6);
 float light=.20+.66*saturate(dot(n,float3(.51,.76,-.4)));
 return half4(float3(.019,.028,.055)+shaft*(light*_BaseColor.rgb+float3(.056,.093,.16)*edge*max(0,n.y)),1);
 }
 ENDHLSL
 }
 }
}
