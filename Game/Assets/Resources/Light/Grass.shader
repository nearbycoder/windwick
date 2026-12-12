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
   #pragma multi_compile_instancing
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   float _Overview;
   float4 _Lens,_LightCycle;
   #include "AutoLight.cginc"
   sampler2D _Beds;
   float4 _MeadowSize,_Offshore;
   half4 _Tip0,_Tip1,_Tip2,_Root0,_Root1,_Root2;
   float4 _Haze, _Wind, _Drive, _Mower, _Sun;
   struct Input {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float4 pos:SV_POSITION; half3 rgb:COLOR; float dist:TEXCOORD0; SHADOW_COORDS(1)};
   Out vert(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    UNITY_INITIALIZE_OUTPUT(Out,o);
    float3 origin=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
    float2 center=origin.xz+v.uv;
    float2 uv=center/_MeadowSize.xy+float2(.5,0);
    if(_Offshore.z>0) uv=(center-_Offshore.xy)*_Offshore.z;
    float4 bed=tex2Dlod(_Beds,float4(uv,0,0));
    float state=bed.r;
    bool pile=v.color.a<.25;
    bool cut=state>.24;
    if(bed.b<.23 || any(uv<0) || any(uv>=1) || (pile && (!cut || state>.75))) {
        o.pos=float4(2,2,2,1);
        return o;
    }
    float3 p=v.vertex.xyz+origin;
    float patch=sin(dot(center,float2(.86,.52))+sin(center.y*.73))*sin(center.y*1.39);
    bool gold=bed.b>.875;
    bool special=bed.b>.625;
    half3 base=v.color.rgb;
    if(!pile) p.y*=1.025+.125*patch+(gold ? .1 : 0);
    if(v.color.a>.75) {
        half3 top=gold ? _Tip2.rgb : special ? _Tip1.rgb : _Tip0.rgb;
        half3 root=gold ? _Root2.rgb : special ? _Root1.rgb : _Root0.rgb;
        base=lerp(root,top,saturate(p.y*1.51+.035))*base.r*(1.04+.067*patch);
    } else if(pile) {
        if(gold) base=half3(1,base.g*.82,.26);
        else if(special) base=half3(base.r*.72,base.g,base.g*.72);
    }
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
        float unfurl=1-smoothstep(.52,1,bed.g);
        p.y*=unfurl;
        p.y+=.086*sin(3.14159*unfurl);
    } else if(cut) {
        float drop=smoothstep(.38,1,bed.g);
        p.y*=lerp(.078,1,drop*drop);
        float lay=bed.a-.5;
        p.xz+=float2(.034,.065)*lay*h*(1-drop);
        base*=1+.34*lay*(1-drop);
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
    o.rgb=base*(.80+.19*tip+.095*patch);
    o.rgb=lerp(o.rgb,dot(o.rgb,half3(.28,.56,.16)).xxx,.105);
    o.rgb+=half3(.064,.054,.031)*tip*tip;
    // Diffuse skylight is lost between dense roots and under the standing row.
    if(!pile && !cut) o.rgb*=.74+.26*smoothstep(.04,.45,h);
    if(pile) o.rgb=base*(.77+.38*saturate(h*7));
    else if(cut) {
        float direction=bed.a-.5;
        half3 closeCut=lerp(half3(.12,.36,.18),half3(.32,.59,.27),tip);
        closeCut*=.97+direction*.32+patch*.07;
        o.rgb=lerp(closeCut,o.rgb,smoothstep(.38,1,bed.g));
        o.rgb+=half3(.23,.17,.03)*bed.g;
    }
    // A soft light on the blade tips follows both edges of the fitted deck.
    // This is a visual guide only, fading out several metres ahead.
    if(_Mower.w>.5 && _Mower.x>.1 && !pile && !cut) {
        half guide=1-smoothstep(.035,.154,abs(lateral-_Mower.x));
        guide*=smoothstep(1.91,2.21,longitudinal)*(1-smoothstep(3.4,5.2,longitudinal));
        o.rgb=lerp(o.rgb,half3(.85,1,.82),guide*tip*.65);
    }
    o.rgb*=lerp(float3(1,1,1),float3(.72,.79,.94),_LightCycle.x);
    o.rgb*=lerp(float3(1,1,1),float3(1.12,.96,.84),_LightCycle.y);
    o.dist=len*(1-_Overview);
    if(_Overview>.5) {
        if(cut) o.rgb=state<.75 ? half3(1,.91,.53) : half3(.13,.41,.31);
        else o.rgb*=1.20;
    }
    // Order membership is encoded 18 steps below each of the three crop
    // codes in the same texel. A lens changes only the presentation.
    if(_Lens.x>.5 || _Lens.y>.5 || _Lens.z>.5) {
        float plot=(gold ? 255.0 : special ? 192.0 : 129.0)-bed.b*255;
        float match=_Lens.x>.5 ? saturate((plot-8)*.25) :
            _Lens.y>.5 ? (pile ? 1.0 : 0.0) : (_Lens.z>1.5 ? (gold ? 1.0 : 0.0) : (special && !gold ? 1.0 : 0.0));
        if(cut && !pile) match=0;
        float3 color=_Lens.x>.5 ? float3(1,.36,.14) : _Lens.y>.5 ? float3(1,.88,.22) : float3(.23,1,.96);
        float blend=_Overview>.5 ? .92 : (pile ? .8 : tip*.75);
        o.rgb=lerp(o.rgb*lerp(_Overview>.5 ? .48 : .86,1.0,match),color,match*blend);
    }
    v.vertex.xyz=p-origin;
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
