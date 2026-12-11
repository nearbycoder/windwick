Shader "Windwick/Sea" {
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Overview, _Atlas;
   float4 _Haze, _Sun;
   struct Out {float4 pos:SV_POSITION; float3 world:TEXCOORD0;};
   Out vert(float4 v:POSITION) {
    Out o; o.pos=UnityObjectToClipPos(v); o.world=mul(unity_ObjectToWorld,v).xyz; return o;
   }
   half4 frag(Out i):SV_Target {
    if(_Atlas>.5) {
        float2 v=i.world.xz*.006;
        float f=sin(v.y+sin(v.x*1.38))*.11+sin(2.3*v.x-v.y)*.08;
        float ripple=sin(33*v.y+3*sin(6*v.x+v.y)+_Time.y);
        return half4(lerp(float3(.04,.32,.54),float3(.08,.66,.69),.54+f+.033*ripple),1);
    }
    float3 d=i.world-_WorldSpaceCameraPos;
    float dist=lerp(length(d),44+11*sin(i.world.z*.085+i.world.x*.058),_Overview);
    float2 p=i.world.xz*lerp(1,.52,_Overview);
    float t=_Time.y;
    float a=sin(2.6*p.y+.7*p.x+t*1.3)+.4*sin(1.44*p.x-1.55*p.y+t*1.65);
    float b=sin(p.x*.75+a+sin(p.y+t*.5))+sin(p.y*6+a-t);
    float3 rgb=lerp(float3(.08,.73,.71),float3(.085,.46,.68),smoothstep(8,66,dist));
    rgb+=(.034*a+.035*b)*(1-.53*_Overview);
    rgb+=smoothstep(1.84,1.994,b)*saturate(1-dist*.012)*(.6-.29*_Overview);
    rgb+=pow(saturate(dot(normalize(d),reflect(-_Sun.xyz,float3(0,1,0)))),24)*.28;
    return half4(lerp(rgb,_Haze.rgb,smoothstep(35,155,dist)),1);
   }
   ENDCG
  }
 }
}
