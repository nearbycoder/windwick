Shader "Windwick/Coast" {
 Properties { _Color ("Tint",Color)=(1,1,1,1) _Tool ("Enamel",Float)=0 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float _Overview, _Atlas;
   sampler2D _Harvest;
   float4 _MeadowSize;
   #include "AutoLight.cginc"
   struct Input {float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; fixed3 rgb:COLOR; SHADOW_COORDS(2)};
   half4 _Color;
   half _Tool;
   float4 _Sun;
   float4 _Haze;
   Out vert(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.rgb=v.color.rgb*_Color.rgb;
    TRANSFER_SHADOW(o)
    return o;
   }
   half4 frag(Out i, fixed facing:VFACE):SV_Target {
    half3 n=normalize(i.n)*(facing>0 ? 1 : -1);
    float3 ray=_WorldSpaceCameraPos.xyz-i.world;
    float dist=length(ray);
    half3 v=normalize(ray);
    half shadow=lerp(SHADOW_ATTENUATION(i),1,_Tool);
    half lit=saturate(dot(n,_Sun.xyz)*.75+.32)*shadow;
    half sky=saturate(n.y*.46+.52);
    half3 ambient=lerp(half3(.56,.46,.49),half3(.73,.84,.93),sky);
    half3 rgb=i.rgb*(ambient + half3(.46,.35,.205)*lit);
    half3 h=normalize(v+_Sun.xyz);
    half spec=pow(saturate(dot(n,h)),36.0);
    half edge=pow(1-saturate(dot(n,v)),3.0);
    rgb+=half3(1,.88,.64)*lit*spec*(.07+_Tool*.38)+half3(.3,.48,.52)*edge*sky*(.12+_Tool*.25);
    if(_Overview>.5 && _Atlas<.5 && abs(i.world.y)<.012) {
        float2 bed=i.world.xz/_MeadowSize.xy+float2(.5,0);
        if(all(bed>=0) && all(bed<=1)) {
            float state=tex2Dlod(_Harvest,float4(bed,0,0)).r;
            half stripe=.025*sin(i.world.z*3.65);
            if(state>.75) rgb=half3(.18,.46,.32)+stripe;
            else if(state>.25) rgb=half3(.92,.82,.46);
        }
    }
    float fog=1-exp(-max(0.0,dist-9)*.0093);
    return half4(lerp(rgb,_Haze.rgb,saturate(fog)*(1-_Overview)),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
