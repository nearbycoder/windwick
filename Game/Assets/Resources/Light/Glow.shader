Shader "Windwick/Glow" {
 Properties { _Color ("Tint",Color)=(1,.84,.26,.6) }
 SubShader {Tags {"Queue"="Transparent"} Blend SrcAlpha One ZWrite Off
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half4 _Color;
   struct Out {float4 pos:SV_POSITION; float edge:TEXCOORD0;};
   Out vert(float4 v:POSITION) {Out o; o.pos=UnityObjectToClipPos(v);
    o.edge=saturate(dot(normalize(v.xyz),normalize(ObjSpaceViewDir(v))));return o;}
   half4 frag(Out i):SV_Target { return half4(_Color.rgb,pow(i.edge,3)*_Color.a); }
  ENDCG }
 }
}
