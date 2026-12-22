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
    float3 view=normalize(_WorldSpaceCameraPos-i.p);
    float rim=pow(1-saturate(dot(n,view)),3);
    float s=i.p.x*.93+i.p.z*.73+i.p.y*.57;
    float stripe=pow(abs(sin(s)),6);
    float light=.032+.113*stripe;
    float key=saturate(dot(n,normalize(float3(0,8,-2)-i.p)));
    float3 fill=float3(.08,.24,.64)*saturate(n.y)*(.11+.27*stripe);
    float3 cloth=_BaseColor.rgb*((.11+key)*light+fill);
    float3 haze=float3(.0012,.003,.008)*saturate(.24+i.p.y*.16);
    return half4(haze+cloth+float3(.008,.021,.067)*rim*saturate(n.y)*(.27+stripe),1);
 }
 ENDHLSL
 }
 }
}
