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
   sampler2D _Fields;
   float4 _Sun,_Haze,_Zenith;
   half4 frag(Out i):SV_Target {
    float3 d=normalize(i.dir);
    float horizon=pow(saturate(d.y*1.3),.62);
    float3 sky=lerp(_Haze.rgb,_Zenith.rgb,horizon);
    float s=max(0,dot(d,_Sun.xyz));
    float2 uv=d.xz*(.235/max(.075,d.y)) + float2(.0017,-.00044)*_Time.y;
    float4 clouds=tex2D(_Fields,uv);
    float bank=clouds.r+.27*(clouds.g-.5)+.076*(clouds.a-.5);
    float light=tex2D(_Fields,uv+.013*_Sun.xz).r;
    float cover=smoothstep(.48,.71,bank)*smoothstep(.015,.21,d.y);
    half3 base=lerp(half3(.45,.54,.62),_Haze.rgb,.5);
    half3 cumulus=lerp(base,half3(1,.99,.95),saturate(1.31-1.13*light+1.04*(bank-light)));
    sky=lerp(sky,cumulus,cover*.92);
    sky+=float3(.98,.79,.52)*(.18*pow(s,6)+(.49*pow(s,155)+smoothstep(.99926,.99935,s))*(1-.93*cover));
    return half4(sky,1);
   }
   ENDCG
  }
 }
}
