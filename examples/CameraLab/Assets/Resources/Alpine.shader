Shader "Mountain/Alpine" {
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background"}
 Pass {
 Cull Off ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct vary {float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
 vary vert(float4 vertex:POSITION){
    vary o; o.pos=UnityObjectToClipPos(vertex);
    o.w=mul(unity_ObjectToWorld,vertex).xyz; return o;
 }
 float rand(float2 p){return frac(sin(dot(p,float2(26.52,37.44)))*3390.43);}
 float noise(float2 p){float2 cell=floor(p);float2 f=frac(p);f=f*f*(3-2*f);return lerp(lerp(rand(cell),rand(cell+float2(1,0)),f.x),lerp(rand(cell+float2(0,1)),rand(cell+1),f.x),f.y);}
 float4 frag(vary i):SV_TARGET {
    float3 ray=normalize(i.w-_WorldSpaceCameraPos);
    float2 uv=float2(atan2(ray.x,ray.z),ray.y);
    float2 sun=uv-float2(.29,.144);
    float d=length(sun);
    float3 sky=lerp(float3(1,.796,.57),float3(.975,.417,.381),smoothstep(.01,.20,ray.y));
    sky=lerp(sky,float3(.254,.259,.47),smoothstep(.165,.455,ray.y));
    float2 cc=uv*float2(6,43);
    float c=noise(cc)+.39*noise(cc*2.7)+.18*noise(cc*6);
    float cloud=smoothstep(.864,.903,c)*smoothstep(.06,.22,ray.y);
    sky=lerp(sky,lerp(float3(1,.70,.54),float3(.64,.36,.48),smoothstep(.91,1.19,c)),cloud*.72);
    sky+=float3(.3,.18,.02)*exp(-d*7.);
    sky=lerp(sky,float3(1,.935,.638),1-smoothstep(.058,.0592,d));
    return float4(sky,1);
 }
 ENDCG
 }
 }
}
