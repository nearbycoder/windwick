Shader "Windwick/Beam" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Blend SrcAlpha One
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Out {float4 pos:SV_POSITION; half3 local:TEXCOORD0; half3 eye:TEXCOORD1;};
   Out vert(float4 v:POSITION) {
    Out o;
    o.pos=UnityObjectToClipPos(v);
    o.local=v.xyz;
    o.eye=ObjSpaceViewDir(v);
    return o;
   }
   half4 frag(Out i):SV_Target {
    half3 n=normalize(half3(normalize(i.local.xy),-.105));
    half rim=abs(dot(n,normalize(i.eye)));
    half fade=saturate(1-i.local.z/42);
    return half4(1,.88,.51,(.05+.20*rim)*fade*fade);
   }
   ENDCG
  }
 }
}
