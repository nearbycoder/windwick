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
   sampler2D _Fields;
   float4 _Haze, _Sun, _Zenith, _LightCycle;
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
    // Cross-swell and short ripples move independently. Let the mip chain
    // soften specular detail at grazing angles instead of sparkling at range.
    float2 wind=float2(.013,.008)*t;
    float4 swell=tex2D(_Fields,p*.032+wind);
    float4 chop=tex2D(_Fields,float2(p.x*.061-p.y*.043,p.y*.063+p.x*.025)-wind*1.7+swell.r*.037);
    float4 ripple=tex2D(_Fields,p*.175+wind*2.5+chop.rg*.026);
    float2 slope=.23*(swell.gb-.5)+.29*(chop.rb-.5)+.21*(ripple.gb-.5);
    float3 n=normalize(float3(slope.x,1,slope.y));
    float3 ray=normalize(d);
    float3 bounce=reflect(ray,n);
    float facing=saturate(dot(-ray,n));
    float fresnel=.075+.82*pow(1-facing,4);
    float3 sky=lerp(_Haze.rgb,_Zenith.rgb,saturate(bounce.y*.94));
    float3 deep=lerp(float3(.09,.56,.54),float3(.026,.235,.339),smoothstep(4,63,dist));
    deep+=float3(.052,.145,.124)*(swell.r-.4)+.085*(chop.b-.5);
    float3 rgb=lerp(deep,sky,fresnel);
    float sun=saturate(dot(bounce,_Sun.xyz));
    float foam=smoothstep(.84,.984,chop.b*.55+swell.g*.45)*(.34+ripple.a);
    rgb+=float3(1,.958,.88)*(.18*pow(sun,32)+2.2*pow(sun,490)+foam*(1-smoothstep(12,50,dist)));
    rgb*=lerp(float3(1,1,1),float3(.58,.65,.82),_LightCycle.x*(1-_Overview));
    rgb+=float3(.18,.046,.006)*_LightCycle.y*pow(sun,11);
    return half4(lerp(rgb,_Haze.rgb,smoothstep(47,201,dist)),1);
   }
   ENDCG
  }
 }
}
