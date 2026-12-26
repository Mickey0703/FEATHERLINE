Shader "FeatherLine/Gallery" {
 Properties { [MainColor] _BaseColor ("Colour",Color)=(1,1,1,1) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;};
 float4 _FeatherCrowd;
 V vert(float3 v:POSITION,float3 n:NORMAL,float4 seat:TEXCOORD1){
    float t=_FeatherCrowd.x, phase=seat.x;
    float reaction=smoothstep(.09,.86,_FeatherCrowd.y*(1+.42*sin(phase*4)));
    float high=saturate((v.y-seat.y)*2.35);
    float3 side=abs(seat.w)<.5?float3(1,0,0):float3(0,0,1);
    float3 front=abs(seat.w)<.5?float3(0,0,-sign(v.z)):float3(-seat.w,0,0);
    float lean=.016*sin(t*(1.38+.32*cos(phase))+phase)+reaction*.055;
    v+=high*(front*lean+side*(.014*sin(t+phase*3)));
    v.y+=high*(.006*sin(t*2+phase)+reaction*(.083+.027*sin(t*6+phase)));
    if(abs(seat.z)>.5){
        v.y+=reaction*.23;
        v-=side*seat.z*reaction*(.116+.044*sin(t*(15+sin(phase))+phase));
    }
    V o;o.pos=TransformObjectToHClip(v);o.n=TransformObjectToWorldNormal(n);o.p=TransformObjectToWorld(v);return o;}
 half4 _BaseColor;
 half4 frag(V i):SV_Target {
    float3 n=normalize(i.n);
    float3 view=normalize(_WorldSpaceCameraPos-i.p);
    float rim=pow(1-saturate(dot(n,view)),3);
    float s=i.p.x*.93+i.p.z*.73+i.p.y*.57;
    float stripe=pow(abs(sin(s)),6);
    float light=.058+.144*stripe;
    float wash=pow(saturate(.5+.5*cos(i.p.x*1.24+i.p.z*.77+i.p.y*.4)),8);
    light+=wash*.115;
    float key=saturate(dot(n,normalize(float3(0,8,-2)-i.p)));
    float3 fill=float3(.08,.24,.64)*saturate(n.y)*(.11+.27*stripe);
    float3 cloth=_BaseColor.rgb*((.11+key)*light+fill);
    float3 haze=float3(.0016,.004,.012)*saturate(.24+i.p.y*.16);
    return half4(haze+cloth+float3(.008,.021,.067)*rim*saturate(n.y)*(.27+stripe),1);
 }
 ENDHLSL
 }
 }
}
