Shader "Windwick/Coast" {
 Properties { _Color ("Tint",Color)=(1,1,1,1) _Tool ("Enamel",Float)=0 _Lawn ("Turf",Float)=0 _Paint ("Mower paint",Color)=(0,0,0,0) }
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
   sampler2D _Harvest, _Fields;
   float4 _MeadowSize;
   #include "AutoLight.cginc"
   struct Input {float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; fixed3 rgb:COLOR; float3 local:TEXCOORD3; SHADOW_COORDS(2)};
   float4 _Color, _Paint;
   half _Tool, _Lawn;
   float4 _Drive,_Mower,_Lens;
   float4 _Sun, _LightCycle;
   float4 _Haze;
   Out vert(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.local=v.vertex.xyz;
    // Match the four petrol enamel swatches in the Blender packs. Leave
    // neutral hardware, rubber, yellow guards and the dial face untouched.
    // Full precision avoids invalid min-precision comparison bytecode on
    // Metal, Vulkan and GLES. Use a continuous edge at the color threshold.
    float3 enamel=v.color.rgb;
    float match=min(enamel.g-enamel.r-.16,enamel.b-enamel.r-.15);
    float mask=saturate(256.0*min(match,.045-abs(enamel.g-enamel.b))+.5);
    o.rgb=lerp(enamel,_Paint.rgb*(enamel.g*2.06),_Paint.a*mask)*_Color.rgb;
    TRANSFER_SHADOW(o)
    return o;
   }
   float grain(float2 p) {
    float3 w=frac(float3(p.xyx)*float3(.101,.117,.107));
    w+=dot(w,w.yzx+33.33);
    return frac((w.x+w.y)*w.z);
   }
   half4 frag(Out i, fixed facing:VFACE):SV_Target {
    half3 n=normalize(i.n)*(facing>0 ? 1 : -1);
    float3 ray=_WorldSpaceCameraPos.xyz-i.world;
    float dist=length(ray);
    half3 v=normalize(ray);
    half shadow=lerp(SHADOW_ATTENUATION(i),1,_Tool*.24);
    half lit=saturate(dot(n,_Sun.xyz)*.75+.32)*shadow;
    half sky=saturate(n.y*.46+.52);
    half3 ambient=lerp(half3(.43,.395,.42),half3(.68,.77,.85),sky);
    half3 rgb=i.rgb*(ambient + half3(.51,.41,.275)*lit);
    half3 h=normalize(v+_Sun.xyz);
    half spec=pow(saturate(dot(n,h)),lerp(28.0,58.0,_Tool));
    half edge=pow(1-saturate(dot(n,v)),3.0);
    rgb+=half3(1,.88,.64)*lit*spec*(.09+_Tool*.41)+half3(.3,.48,.52)*edge*sky*(.09+_Tool*.18);
    // Object-space variation stays fixed to moving parts, hulls and buildings.
    float2 plane=i.local.xz+i.local.y*float2(.47,.76);
    half4 patina=tex2D(_Fields,plane*.336);
    float fade=1-smoothstep(12,55,dist);
    rgb*=1+dot(patina-.5,half4(.09,.089,.052,.17))*fade*(1-.67*_Tool);
    if(_Tool<.5) {
        float luma=dot(rgb,half3(.26,.60,.14));
        rgb=lerp(rgb,luma.xxx,.128);
        if(_Lawn<.5) rgb*=lerp(.78,1,smoothstep(.0,.39,i.world.y));
    }
    if(_Lawn>.5 && abs(i.world.y)<.012) {
        float2 q=i.world.xz;
        float4 dirt=tex2D(_Fields,q*.118);
        float2 bed=(q+.084*(dirt.ga-.5))/_MeadowSize.xy+float2(.5,0);
        float4 cover=tex2Dlod(_Harvest,float4(saturate(bed),0,0));
        half planted=saturate(cover.b*2)*step(0,min(bed.x,bed.y))*step(max(bed.x,bed.y),1);
        half cut=smoothstep(.17,.50,cover.r);
        float broad=sin(q.x*.92+sin(q.y*1.6))*sin(q.y*1.2-q.x*.21);
        float seed=grain(floor(q*float2(86,53)+sin(q.yx*57)));
        float freckle=(seed-.5)*(1-smoothstep(6,21,dist));
        rgb*=.84+.069*broad+.135*freckle+.30*(dirt.r-.5)+.21*(dirt.g-.5);
        // Wheel wear between pier and loading apron, with a broken gravel verge.
        float lane=abs(q.x)+.31*(dirt.g-.5);
        float lead=(1-smoothstep(.64,1.52,lane))*smoothstep(1.15,2.25,-q.y);
        float apron=(1-smoothstep(1.15,2.05,abs(q.y+2.68)+.39*(dirt.g-.5)))*(1-smoothstep(1.7,3,abs(q.x+1.25)));
        float yard=max(lead,apron);
        half3 gravel=half3(.59,.513,.409)*(.97+.37*(dirt.g-.5)+.39*freckle);
        rgb=lerp(rgb,gravel,saturate(yard*(.85+dirt.a*.3)));
        half3 bank=rgb;
        if(planted>.001) {
            float groom=cover.a-.5;
            half3 turf=lerp(rgb,half3(.195,.495,.245),.80);
            turf+=half3(.045,.034,.017)*broad+half3(.14,.13,.03)*cover.g;
            half3 root=rgb*half3(.32,.55,.57);
            rgb=lerp(root,turf*(.97+groom*.34+freckle*.12),cut);
            if(_Overview>.5) {
                // A blend between uncut and pressed grass is not a pile.
                // Read the nearest actual bed before drawing the chart key.
                float2 cells=_MeadowSize.xy/.43;
                float2 sampleUV=(floor(bed*cells)+.5)/cells;
                float4 record=tex2Dlod(_Harvest,float4(saturate(sampleUV),0,0));
                float code=record.b*255;
                bool gold=code>220;
                bool special=code>160 && !gold;
                bool loose=record.r>.25 && record.r<.75;
                bool available=record.r<.75;
                bool plot=(gold ? 255 : special ? 192 : 129)-code>8;
                bool match=(_Lens.x>.5 && plot && available) || (_Lens.y>.5 && loose) ||
                    (_Lens.z>.5 && available && (_Lens.z>1.5 ? gold : special));
                if(loose) rgb=half3(.99,.82,.34);
                else if(cut>.5) rgb=half3(.12,.40,.31)+groom*.10;
                else rgb=lerp(rgb,i.rgb,.65);
                if(code>60 && dot(_Lens.xyz,float3(1,1,1))>.5)
                    rgb=match ? (_Lens.x>.5 ? half3(1,.36,.14) : _Lens.y>.5 ? half3(1,.88,.22) : half3(.23,1,.96)) : rgb*.56;
            }
            rgb=lerp(bank,rgb,smoothstep(.02,.84,planted));
        }
        if(_Mower.x>0) {
            float2 local=q-_Drive.xy;
            float2 a=float2(abs(dot(local,float2(_Drive.w,-_Drive.z))),dot(local,_Drive.zw));
            half width=lerp(.36,_Mower.x,smoothstep(1,1.23,a.y));
            float occlusion=(1-smoothstep(width-.13,width+.2,a.x))*(1-smoothstep(.47,.81,abs(a.y-1.2)));
            rgb*=1-.46*occlusion;
        }
    }
    // A broad sky reflection on upward-facing painted steel.
    if(_Tool>.5) {
        half skyLine=smoothstep(.02,.45,reflect(-v,n).y);
        rgb=rgb*(.95+.05*skyLine)+half3(.04,.078,.096)*skyLine*(.26+.74*edge);
    }
    rgb*=lerp(float3(1,1,1),float3(.66,.74,.91),_LightCycle.x);
    rgb*=lerp(float3(1,1,1),float3(1.14,.96,.83),_LightCycle.y);
    float fog=1-exp(-max(0.0,dist-9)*.0093);
    return half4(lerp(rgb,_Haze.rgb,saturate(fog)*(1-_Overview)),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
