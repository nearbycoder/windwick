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
   float4 _Haze, _Wind, _Drive, _Mower, _Sun;
   struct Input {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
   struct Out {float4 pos:SV_POSITION; half3 rgb:COLOR; float dist:TEXCOORD0; SHADOW_COORDS(1)};
   Out vert(Input v) {
    Out o;
    float4 bed=tex2Dlod(_Beds,float4(v.uv,0,0));
    float state=bed.r;
    bool pile=v.color.a<.5;
    bool cut=state>.24;
    float3 p=v.vertex.xyz;
    float h=max(p.y,0);
    float2 delta=p.xz-_WorldSpaceCameraPos.xz;
    float len=length(delta);
    float2 ahead=_Drive.zw, offset=p.xz-_Drive.xy;
    float longitudinal=dot(ahead,offset), lateral=abs(dot(float2(ahead.y,-ahead.x),offset));
    // The body presses stems down in a narrow track. They spring back if
    // the operator rolls over them with the cutter disengaged.
    float ramp=smoothstep(1.80,2.12,longitudinal);
    float span=lerp(.44,_Mower.x+.045,smoothstep(1.04,1.19,longitudinal));
    float contact=(1-smoothstep(span,span+.14,lateral))*(1-ramp)*smoothstep(-.36,0,longitudinal);
    contact*=step(.1,_Mower.x);
    if(pile) {
        if(!cut || state>.75) p.y=-.5;
        else {
            float unfurl=1-smoothstep(.52,1,bed.g);
            p.y*=unfurl;
            p.y+=.086*sin(3.14159*unfurl);
        }
    } else if(cut) {
        float drop=smoothstep(.38,1,bed.g);
        p.y*=lerp(.06,1,drop*drop);
        p.xz+=ahead*h*drop*(1-drop)*1.18;
    } else {
        if(state>.08) p.y*=.48;
        float wave=sin(dot(p.xz,float2(.56,.83))+_Time.y*2.2);
        float ripple=sin(p.z*2.91-p.x*1.3+_Time.y*3.45);
        p.xz+=float2(.093+.123*wave+.031*ripple,.063*ripple)*h*h*_Wind.x;
        p.xz+=delta/max(.15,len)*max(0,.59-len)*h*.69;
    }
    p.y*=1-.954*contact;
    p.xz+=ahead*h*contact*.14;
    float tip=saturate(h*1.6);
    float patch=sin(dot(p.xz,float2(.86,.52))+sin(p.z*.73))*sin(p.z*1.39);
    o.rgb=v.color.rgb*(.80+.19*tip+.095*patch);
    o.rgb=lerp(o.rgb,dot(o.rgb,half3(.28,.56,.16)).xxx,.105);
    o.rgb+=half3(.064,.054,.031)*tip*tip;
    // Diffuse skylight is lost between dense roots and under the standing row.
    if(!pile && !cut) o.rgb*=.74+.26*smoothstep(.04,.45,h);
    if(pile) o.rgb=v.color.rgb*(.77+.38*saturate(h*7));
    else if(cut) {
        float direction=bed.a-.5;
        half3 closeCut=lerp(half3(.12,.36,.18),half3(.32,.59,.27),tip);
        closeCut*=.97+direction*.32+patch*.07;
        o.rgb=lerp(closeCut,o.rgb,smoothstep(.38,1,bed.g));
        o.rgb+=half3(.23,.17,.03)*bed.g;
    }
    o.dist=len*(1-_Overview);
    if(_Overview>.5) {
        if(cut) o.rgb=state<.75 ? half3(1,.91,.53) : half3(.13,.41,.31);
        else o.rgb*=1.20;
    }
    v.vertex.xyz=p;
    o.pos=UnityObjectToClipPos(v.vertex);
    TRANSFER_SHADOW(o)
    return o;
   }
   half4 frag(Out i):SV_Target {
    half shadow=SHADOW_ATTENUATION(i);
    half3 col=i.rgb*lerp(half3(.49,.65,.84),half3(1.035,1.02,.94),shadow);
    return half4(lerp(col,_Haze.rgb,saturate((i.dist-7)*.008)),1);
   }
   ENDCG
  }
 }
}
