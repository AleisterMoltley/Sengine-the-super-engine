Shader "Sengine/Wildlife Studio" {
 Properties { _Tint ("Tint", Color) = (1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float3 normal:TEXCOORD0;float4 tint:COLOR;float3 view:TEXCOORD1;float4 rest:TEXCOORD2;};
 float4 _Tint;
 V vert(appdata_full v){
 V o;o.rest=v.texcoord1;o.pos=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);
 o.tint=v.color*_Tint;o.view=WorldSpaceViewDir(v.vertex);return o;
 }
 float hash(float3 a){
    a=frac(a*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);
 }
 float grain(float3 p){
    float3 cell=floor(p),u=frac(p);u=u*u*(3-2*u);
    float4 a=float4(hash(cell),hash(cell+float3(1,0,0)),hash(cell+float3(0,1,0)),hash(cell+float3(1,1,0)));
    cell.z+=1;
    float4 b=float4(hash(cell),hash(cell+float3(1,0,0)),hash(cell+float3(0,1,0)),hash(cell+float3(1,1,0)));
    float4 c=lerp(a,b,u.z);float2 d=lerp(c.xz,c.yw,u.x);
    return lerp(d.x,d.y,u.y)-.5;
 }
 float4 frag(V i):SV_Target{
 float3 n=normalize(i.normal+1e-6);float3 v=normalize(i.view);
 if(dot(n,v)<0)n=-n;
 float3 l=normalize(float3(-.5,.9,.45));
 float k=saturate(dot(n,l));float rim=pow(1-saturate(dot(n,v)),3);
 float3 col=i.tint.rgb*(.54+.49*k+.09*n.y)+rim*float3(.12,.15,.19)+.047*pow(saturate(dot(n,normalize(l+v))),18);
 float3 p=i.rest.xyz;
 float species=i.rest.w;
 if(species>2.5 && species<5.5){
    float pores=grain(p*410)+.52*grain(p*154)+.29*grain(p*62);
    float ridges=grain(p*float3(61,464,85));
    col=col*(1+.23*pores+.085*ridges)+.008*pores;
 }else if(species<8.5){
    col*=1+.135*grain(p*float3(385,120,320))+.06*grain(p*87);
 }else{
    col+=.122*pow(saturate(dot(n,normalize(l+v))),48)+.09*rim*float3(.43,.75,.93);
 }
 #ifndef UNITY_COLORSPACE_GAMMA
 col=GammaToLinearSpace(col);
 #endif
 return float4(col,1);
 }
 ENDCG
 }
 }
}
