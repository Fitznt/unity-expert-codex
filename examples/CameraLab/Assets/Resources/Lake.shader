Shader "Mountain/Lake" {
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct vary {float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
 vary vert(float4 vertex:POSITION){vary o;o.pos=UnityObjectToClipPos(vertex);o.w=mul(unity_ObjectToWorld,vertex).xyz;return o;}
 float4 frag(vary i):SV_TARGET{
   float3 look=i.w-_WorldSpaceCameraPos;
   float3 ray=normalize(look);
   float2 p=floor(float2(dot(i.w.xz,float2(.897,-.44))*.87,dot(i.w.xz,float2(.44,.897))*5));
   float r=frac(sin(dot(p,float2(75.947,29.011)))*2141.01);
   float sea=saturate((length(look)-17)*.008);
   float3 water=lerp(float3(.114,.334,.414),float3(.76,.67,.67),pow(sea,.65));
   float d=abs(atan2(ray.x,ray.z)-.29);
   float glint=saturate(1-d*(7.5-r*3))+r*.24;
   water+=float3(.035,.044,.063)*floor(r*3)+float3(.6,.274,.098)*glint*glint;
   water=lerp(water,float3(1,.896,.692),step(1.05,glint)*.82);
   return float4(water,1);
 }
 ENDCG
 }
 }
}
