Shader "Sengine/Wildlife Habitat" {
 Properties { _Kind ("Surface",Float)=0 _Scale ("Length",Float)=1 _Clock ("Seconds",Float)=0 _Wake ("Wake",Vector)=(0,0,0,0) }
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct P{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
 P vert(appdata_base p){P o;o.pos=UnityObjectToClipPos(p.vertex);o.w=mul(unity_ObjectToWorld,p.vertex).xyz;o.n=UnityObjectToWorldNormal(p.normal);return o;}
 float _Scale,_Kind,_Clock;float4 _Wake;
 float hash(float2 v){float3 p=frac(v.xyx*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
 float noise(float2 v){float2 a=floor(v),b=frac(v);b=b*b*(3-2*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
 float4 frag(P i):SV_Target{
 float3 p=i.w/_Scale,col;float t=_Clock;
 if(_Kind>2.5){
 float q=noise(p.xz*32)*.12+noise(p.xz*5)*.11+noise(p.xz*128)*.056;
 col=(_Kind>3.5?float3(.63,.70,.74):float3(.11,.18,.092))+q;
 float2 off=p.xz-_Wake.xy;
 col*=1-.56*exp(-dot(off*float2(4,1.6),off*float2(4,1.6)))*saturate(1-_Wake.z);
 }else if(_Kind<1.5){
 float2 bark=_Kind<.5?p.zy:p.xz;
 bark.x+=p.x*.67+.043*noise(bark*4);
 float k=noise(bark*float2(61,5))*.54+noise(bark*float2(187,21))*.3+noise(bark*460)*.16;
 col=lerp(float3(.14,.099,.085),float3(.61,.46,.32),k)*(.62+.52*saturate(dot(normalize(i.n),normalize(float3(-.72,.8,-.4)))));
 }else{
 float x=p.z,y=p.y;
 float wave=.012*sin(14*x-t*3)+.008*sin(25*x+t*2)+.005*noise(float2(x*56,t));
 float h=y-wave;
 float3 sky=lerp(float3(.65,.805,.85),float3(.19,.39,.55),saturate(y*.94));
 sky+=.049*noise(float2(x*3+t*.09,y*8));
 float3 sea=lerp(float3(.054,.144,.233),float3(.11,.49,.59),exp(min(0,h*1.94)));
 sea+=.052*noise(float2(21*x-7*y+t,3*y))*exp(min(0,h));
 sea+=.09*exp(-abs(h)*22)*noise(float2(x*60,t));
 col=h>0?sky:sea;
 col+=.24*exp(-abs(h)*240);
 for(int j=0;j<2;j++){
 float age=j==0?_Wake.y:_Wake.w,dx=x-(j==0?_Wake.x:_Wake.z);
 if(age>0&&age<1.45){
 float r=abs(dx),progress=saturate(age*.84);
 float plume=4*progress*(1-progress)*(.43+.15*j)*exp(-pow(abs(r-.4*progress)/(.15+.3*progress),2));
 float f=noise(float2(dx*38,h*31-age*7))*.6+noise(float2(dx*112,h*88-age*12))*.4;
 float foam=saturate((plume*f-abs(h))*41)*smoothstep(.15,.67,f);
 col=lerp(col,float3(.87,.968,1),foam*(1-progress));
 }}
 }
 #ifndef UNITY_COLORSPACE_GAMMA
 col=GammaToLinearSpace(col);
 #endif
 return float4(col,1);
 }
 ENDCG
 } }
}
