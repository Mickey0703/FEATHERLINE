Shader "Featherline/Mat" {
 Properties { _Grain ("Surface",2D)="white"{} }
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
 struct V { float4 pos:SV_POSITION; float3 w:TEXCOORD0; };
 V vert(float3 p:POSITION){V o;o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);return o;}
 sampler2D _Grain;
 float4 _Feet[4];
 half4 frag(V i):SV_Target {
 float2 p=i.w.xz;
 float grain=tex2D(_Grain,p*.78).r-.5;
 float wear=tex2D(_Grain,p*.153).r-.5;
 float seam=1-smoothstep(.001,.004+fwidth(p.x),abs(frac(p.x/1.42)-.5));
 float3 v=normalize(_WorldSpaceCameraPos-i.w);
 float shine=0;
 for(int j=0;j<3;j++){
 float2 q=abs(p-v.xz*(2.2/max(.16,v.y)))-float2(3.25,j*3.7);
 shine+=exp(-dot(q*q,float2(.64,.22)));
 }
 float ao=1;
 for(int k=0;k<4;k++){
 float3 d=i.w-_Feet[k].xyz;
 ao*=1-.76*exp(-dot(d*d,float3(117,52,48)))-.23*exp(-dot(d*d,float3(6,10,6)));
 }
 Light key=GetMainLight(TransformWorldToShadowCoord(i.w));
 float wash=1.04-.36*pow(abs(p.x)/3.55,4)-.14*pow(abs(p.y)/7.25,4)+.045*cos(p.y*1.62);
 float3 color=float3(.038,.483,.361)*(wash+grain*.35+wear*.088-.056*seam);
 color+=float3(.72,.9,1)*(.019+.105*shine)*(1+grain*.93+wear*.08);
 float lane=exp(-pow(abs(abs(p.x)-2.56)*4.7,2));
 color+=float3(.035,.04,.053)*lane*(.46+grain);
 float edge=smoothstep(3.15,3.55,abs(p.x));
 color*=1-.19*edge;
 float2 logo=float2(abs(p.x)-2.1,abs(p.y)-6.31);
 if(abs(logo.y)<.138 && abs(logo.x)<.35){
    float mark=logo.x-.48*logo.y;
    if(abs(mark)<.269 && frac(mark/.18+.5)<.64)color=lerp(color,1,.8);
 }
 return half4(color*ao*(.66+.34*key.shadowAttenuation),1);
 }
 ENDHLSL
 }
 }
}
