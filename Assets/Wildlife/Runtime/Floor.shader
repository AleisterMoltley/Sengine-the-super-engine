Shader "Sengine/Wildlife Ground" {
 Properties { _Tint ("Tint", Color) = (.28,.34,.39,1) }
 SubShader { Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct P { float4 pos:SV_POSITION;float3 world:TEXCOORD0; };
 float4 _Tint,_Centre,_Feet[4];
 P vert(float4 p:POSITION){P o;o.pos=UnityObjectToClipPos(p);o.world=mul(unity_ObjectToWorld,p).xyz;return o;}
 float4 frag(P p):SV_Target{
 float scale=max(.001,_Centre.w);
 float2 off=(p.world.xz-_Centre.xz)/scale;
 float2 grid=abs(frac(p.world.xz/scale*2+.5)-.5);
 float3 c=_Tint.rgb*(.91+.1*exp(-dot(off,off)));
 c+=.026*(1-smoothstep(.001,.009,min(grid.x,grid.y)));
 c*=1-.38*exp(-dot(off*float2(3.8,2),off*float2(3.8,2)));
 for(int i=0;i<4;i++){
 float3 d=(p.world-_Feet[i].xyz)/scale;
 c*=1-_Feet[i].w*.54*exp(-dot(d,d)*70);
 }
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return float4(c,1);
 }
 ENDCG
 } }
}
