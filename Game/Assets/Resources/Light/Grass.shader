Shader "Windwick/Grass" {
 Properties { _Beds("Harvest",2D) = "black" {} }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   float _Overview;
   #include "AutoLight.cginc"
   sampler2D _Beds;
   float4 _Haze, _Wind;
   struct Input {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
   struct Out {float4 pos:SV_POSITION; half3 rgb:COLOR; float dist:TEXCOORD0; SHADOW_COORDS(1)};
   Out vert(Input v) {
    Out o;
    float state=tex2Dlod(_Beds,float4(v.uv,0,0)).r;
    bool pile=v.color.a<.5;
    bool cut=state>.24;
    float3 p=v.vertex.xyz;
    float h=max(p.y,0);
    float2 delta=p.xz-_WorldSpaceCameraPos.xz;
    float len=length(delta);
    if (pile) {
        if(state<.24 || state>.75) p.y=-.5;
        else p.y+=.015*sin(_Time.y*4+p.z*3);
    } else if(cut) {
        p.y*=.081;
    } else {
        if(state>.08) p.y*=.48;
        float wave=sin(dot(p.xz,float2(.88,.72))+_Time.y*2.6);
        p.xz+=float2(.105+.085*wave,.042*sin(p.z*3-_Time.y*2.4))*h*h*_Wind.x;
        p.xz+=delta/max(.15,len)*max(0,.68-len)*h;
    }
    o.rgb=v.color.rgb;
    if(!pile && cut) o.rgb=lerp(half3(.28,.51,.18),half3(.67,.81,.31),h);
    o.dist=len*(1-_Overview);
    if(_Overview>.5 && cut) o.rgb=state<.75 ? half3(1,.94,.72) : half3(.21,.51,.30);
    v.vertex.xyz=p;
    o.pos=UnityObjectToClipPos(v.vertex);
    TRANSFER_SHADOW(o)
    return o;
   }
   half4 frag(Out i):SV_Target {
    half shadow=SHADOW_ATTENUATION(i);
    half3 col=i.rgb*lerp(half3(.55,.68,.86),half3(1.035,1.018,.97),shadow);
    return half4(lerp(col,_Haze.rgb,saturate((i.dist-7)*.008)),1);
   }
   ENDCG
  }
 }
}
