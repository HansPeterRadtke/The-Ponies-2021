Shader "Briar/Neighborhood" {
    Properties {
        _Water ("River", Float) = 0
        _Rock ("Canyon rock", Float) = 0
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
            struct App { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Data { float4 pos : SV_POSITION; float2 ground : TEXCOORD0; SHADOW_COORDS(1)
                float3 world : TEXCOORD2; half3 normal : TEXCOORD3; fixed4 color : COLOR0; };
            half _Water,_Rock;
            Data vert(App v) {
                Data o;o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.ground=o.world.xz;
                o.normal=UnityObjectToWorldNormal(v.normal);o.color=v.color;
                TRANSFER_SHADOW(o);return o;
            }
            float hash(float2 p) {
                float3 q=frac(p.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p) {
                float2 q=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),
                    lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
            }
            fixed4 frag(Data i) : SV_Target {
                float2 p=i.ground;
                float grain=hash(floor(p*47));
                half3 col;
                if(_Rock>.5) {
                    // Irregular mineral patches and vertical weathering share
                    // world coordinates across adjoining faceted rock pieces.
                    float stone=.62*noise(p*2.7+i.world.yy*.8)+
                        .38*noise(float2(p.x+p.y,i.world.y)*7);
                    float stain=noise(float2((p.x-p.y)*3.2,i.world.y*.9));
                    float crack=smoothstep(.88,.99,noise(float2(p.x+p.y,i.world.y*.3)*4));
                    col=i.color.rgb*(.82+.25*stone);
                    col=lerp(col,half3(.33,.31,.26),.17*smoothstep(.55,.9,stain));
                    col*=1-.14*crack;
                    col*=.73+.27*saturate(dot(normalize(i.normal),normalize(half3(-.6,.8,-.4))));
                } else if(_Water>.5) {
                    float ripple=sin(p.x*37+p.y*23+noise(p*4)*7);
                    float fleck=smoothstep(.71,.99,grain)*smoothstep(.72,.96,ripple);
                    col=lerp(half3(.16,.19,.30),half3(.31,.36,.48),noise(p*3));
                    col+=fleck*.18;
                } else {
                    float hills=.64*noise(p*.14)+.25*noise(p*.62)+.11*noise(p*2.7);
                    col=lerp(half3(.27,.40,.13),half3(.47,.58,.23),hills);
                    col*=.94+.10*grain;
                }
                float shadow=SHADOW_ATTENUATION(i);
                return fixed4(col*(.72+.28*shadow),1);
            }
            ENDCG
        }
    }
}
