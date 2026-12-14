Shader "Briar/Meadow" {
    Properties {
        _MainTex ("Ground", 2D) = "white" {}
        _Brook ("Water", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct App {
                float4 vertex : POSITION;
            };
            struct Data {
                float4 pos : SV_POSITION;
                float2 ground : TEXCOORD0;
                SHADOW_COORDS(1)
            };
            sampler2D _MainTex;
            half _Brook;
            half _BriarRain;
            half4 _OrchardAir;
            Data vert(App v) {
                Data o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ground=mul(unity_ObjectToWorld,v.vertex).xz;
                TRANSFER_SHADOW(o)
                return o;
            }
            float hash(float2 p) {
                float3 p3=frac(p.xyx*float3(.1031,.103,.0973));
                p3+=dot(p3,p3.yzx+33.33);
                return frac((p3.x+p3.y)*p3.z);
            }
            float cloud(float2 p) {
                float2 q=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),
                    lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
            }
            fixed4 frag(Data i) : SV_Target {
                float2 p=i.ground;
                float t=_Time.y;
                float shade=SHADOW_ATTENUATION(i);
                float fleck=tex2D(_MainTex,p).g;
                float variation=cloud(p*.57)+.38*cloud(p*2.7)+.21*cloud(p*5.4);
                half3 col;
                if(_Brook>.5) {
                    float wave=sin(p.x*7+p.y*8+t*1.6)+.45*sin(14*p.y-t*2+p.x*9);
                    float bend=cloud(p*2.5+t*float2(.37,.1))-.5;
                    float2 eddy=frac(p*.68)-.5;
                    float ring=frac(t*.52+hash(floor(p*.68)));
                    float ripple=abs(length(eddy)-.42*ring);
                    col=lerp(half3(.066,.37,.45),half3(.26,.78,.70),saturate(.167*wave+.66*variation+bend*.84));
                    col+=half3(.39,.47,.45)*smoothstep(1.09,1.31,wave+bend);
                    col+=.43*(1-smoothstep(.002,.021,ripple))*(1-ring);
                } else if(_Brook<-.5) {
                    col=tex2D(_MainTex,p).rgb*(.9+.11*variation);
                } else {
                    float mix=saturate(.68*variation+.75*(fleck-.75)-.086);
                    col=lerp(half3(.25,.448,.195),half3(.472,.675,.268),mix);
                    float2 cell=p*5;
                    float seed=hash(floor(cell));
                    float2 q=frac(cell)-.5;
                    q.y-=abs(q.x)*.58;
                    float blade=(1-smoothstep(.025,.16,abs(q.y)))*(1-smoothstep(.07,.34,abs(q.x)));
                    col+=half3(.059,.062,.015)*blade*step(.85,seed);
                    // Vary the blade density at a smaller scale than the cloud shadows.
                    col*=.902+.157*hash(floor(p*32))+.047*hash(floor(p*57));
                    // A mown lawn shows the lot's tile cadence without obscuring the turf.
                    float2 tile=floor(p);
                    col*=.972+.044*fmod(abs(tile.x+tile.y),2)+.013*hash(tile);
                }
                float drift=cloud(p*.135+t*float2(.021,.012))+.36*cloud(p*.24-t*.008);
                col*=lerp(1.026,.939,smoothstep(.43,1.1,drift));
                float2 drops=p*1.9;
                float age=frac(t*1.6+hash(floor(drops)));
                float band=abs(length(frac(drops)-.5)-age*.4);
                half ripple=(1-smoothstep(.003,.051,band))*(1-age)*step(.68,hash(floor(drops)+7));
                col=lerp(col,col*half3(.72,.86,1.06)+half3(.23,.36,.38)*ripple,_BriarRain);
                half3 air=lerp(1,_OrchardAir.rgb,_OrchardAir.a);
                return fixed4(col*(.64*air+.31*min(_LightColor0.rgb,1.26)*shade),1);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct App { float4 vertex:POSITION; };
            struct Data { float4 pos:SV_POSITION; float3 world:TEXCOORD0; LIGHTING_COORDS(1,2) };
            Data vert(App v) {
                Data o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }
            half4 frag(Data i):SV_Target {
                UNITY_LIGHT_ATTENUATION(atten, i, i.world);
                float angle=saturate(normalize(UnityWorldSpaceLightDir(i.world)).y);
                return half4(half3(.36,.5,.18)*_LightColor0.rgb*atten*(.2+.8*angle),0);
            }
            ENDCG
        }
    }
}
