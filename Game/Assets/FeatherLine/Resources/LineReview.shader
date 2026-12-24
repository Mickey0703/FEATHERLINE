Shader "FeatherLine/LineReview" {
 Properties { [PerRendererData] _MainTex ("UI",2D)="white"{} }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
 Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _View, _Track, _Call;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float alpha:TEXCOORD1;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR){
    V o;o.pos=UnityObjectToClipPos(p);o.uv=uv;o.alpha=c.a;return o;
 }
 float mask(float distanceToEdge,float px){
    return saturate(.5-distanceToEdge/px);
 }
 fixed4 frag(V i):SV_Target{
    float2 local=(i.uv-.5)*float2(1,.5625)*_View.z;
    float2 p=local+_View.xy;
    float px=max(fwidth(p.x),.00001);
    float2 d=_Call.xy-abs(p);
    float2 stripe=abs(d-.02)-.02;
    float inside=mask(-min(d.x,d.y),px);
    float3 court=lerp(float3(.006,.066,.071),float3(.008,.207,.166),inside);
    float2 grid=abs(frac(p*10+.5)-.5)*.1;
    court+=.012*mask(min(grid.x,grid.y)-px*.32,px);
    court=lerp(court,float3(.85,.96,.94),mask(min(stripe.x,stripe.y),px));
    court*=1-.43*dot(i.uv-.5,i.uv-.5);
    float2 v=_Track.zw-_Track.xy;
    float t=saturate(dot(p-_Track.xy,v)/max(dot(v,v),.000001));
    float r=length(p-_Track.xy-v*t);
    float unit=_View.z/336;
    float trail=t*(1-.78*_View.w);
    court=lerp(court,float3(.006,.032,.04),trail*mask(r-3*unit,px));
    court=lerp(court,float3(.93,1,.23),trail*mask(r-1.65*unit,px));
    float radius=length(p-_Track.zw);
    float3 accent=lerp(float3(.17,.93,1),float3(1,.20,.07),_Call.z*step(1,_Call.w));
    float ring=abs(radius-(12+13*_View.w)*unit);
    court=lerp(court,accent,mask(ring-unit,px)*(1-_View.w));
    float dotSize=lerp(6,3.6,_Call.w)*unit;
    court=lerp(court,float3(.002,.008,.023),mask(radius-dotSize-2*unit,px));
    court=lerp(court,lerp(float3(1,1,.6),accent,step(1,_Call.w)),mask(radius-dotSize,px));
    #ifdef UNITY_COLORSPACE_GAMMA
    court=LinearToGammaSpace(court);
    #endif
    return fixed4(court,i.alpha);
 }
 ENDCG
 }
 }
}
