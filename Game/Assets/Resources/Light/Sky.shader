Shader "Windwick/Sky" {
 SubShader {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Out {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
   Out vert(float4 v:POSITION) {Out o; o.pos=UnityObjectToClipPos(v); o.dir=v.xyz; return o;}
   float4 _Sun,_Haze,_Zenith;
   half4 frag(Out i):SV_Target {
    float3 d=normalize(i.dir);
    float horizon=pow(saturate(d.y*1.3),.62);
    float3 sky=lerp(_Haze.rgb,_Zenith.rgb,horizon);
    float s=max(0,dot(d,_Sun.xyz));
    sky += float3(.95,.75,.35)*(.21*pow(s,6)+.45*pow(s,155)+smoothstep(.9977,.99795,s));
    return half4(sky,1);
   }
   ENDCG
  }
 }
}
