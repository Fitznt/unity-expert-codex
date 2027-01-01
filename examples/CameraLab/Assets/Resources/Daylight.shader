Shader "Mountain/Daylight" {
 Properties { _Color("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct source {float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR;};
 struct vary {float4 p:SV_POSITION; float3 color:COLOR0; float3 pos:TEXCOORD0;};
 float4 _Color;
 vary vert(source v){
    vary o; o.p=UnityObjectToClipPos(v.vertex);
    float3 n=normalize(UnityObjectToWorldNormal(v.normal));
    float3 albedo=_Color.rgb*v.color.rgb;
    o.pos=mul(unity_ObjectToWorld,v.vertex).xyz;
    float facing=dot(n,float3(.41,.44,.8));
    float fill=saturate(dot(n,float3(.48,.8,-.35))*.5+.52);
    float3 bounce=lerp(float3(.55,.53,.65),float3(.93,.92,1.01),fill);
    float3 col=albedo*(bounce+max(0,facing)*float3(.59,.35,.1));
    col+=pow(max(0,facing),6)*float3(.14,.07,.02)+float3(.019,.024,.046);
    o.color=lerp(col,albedo,step(v.color.a,.15));
    return o;
 }
 float4 frag(vary i):SV_TARGET{
    float3 dir=i.pos-_WorldSpaceCameraPos;
    float depth=length(dir);
    float haze=saturate((depth-16)*.0032);
    float low=1-smoothstep(-5,23,i.pos.y);
    float3 fog=lerp(float3(.73,.59,.65),float3(1,.74,.57),low*.65);
    float3 col=lerp(i.color,fog,haze*.72);
    col+=float3(.16,.064,.019)*pow(saturate(dot(normalize(dir),normalize(float3(.195,.143,1)))),45)*saturate((depth-6)/120);
    return float4(col,1);
 }
 ENDCG
 }
 }
}
