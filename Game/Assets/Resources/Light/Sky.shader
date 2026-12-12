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
   float4 _Sun,_Haze,_Zenith,_LightCycle;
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
    float twilight=_LightCycle.x;
    sky*=lerp(float3(1,1,1),float3(.76,.83,.98),twilight*cover);
    if(twilight>.12 && d.y>.03) {
        float2 grid=d.xz/(d.y+1.22)*314;
        float2 tile=floor(grid);
        float3 h=frac(tile.xyx*float3(.1099,.1023,.1169));
        h+=dot(h,h.yzx+31.71);
        float2 offset=frac((h.xx+h.yz)*h.zy);
        float star=1-smoothstep(.008,.125,length(frac(grid)-(.2+.6*offset)));
        sky+=star*saturate((offset.x-.95)*20)*twilight*(1-cover)*smoothstep(.03,.44,d.y);
    }
    return half4(sky,1);
   }
   ENDCG
  }
 }
}
