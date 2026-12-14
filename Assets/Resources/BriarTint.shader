Shader "Briar/Glazed"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 detail : TEXCOORD0; };
            struct Data {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 n : TEXCOORD0;
                float3 view : TEXCOORD1;
                float4 grain : TEXCOORD3;
                SHADOW_COORDS(2)
            };
            fixed4 _Color;
            half4 _OrchardAir;
            Data vert(Attributes v) {
                Data o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.grain = float4(v.vertex.xyz,v.detail.x);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz);
                TRANSFER_SHADOW(o)
                return o;
            }
            fixed4 frag(Data i) : SV_Target {
                half3 n = normalize(i.n);
                half3 v = normalize(i.view);
                half3 l = _WorldSpaceLightPos0.xyz;
                half shade = saturate(dot(n,l)*0.68 + 0.32) * SHADOW_ATTENUATION(i);
                half glow = pow(1-saturate(dot(n,v)), 3.0) * saturate(0.65+n.y*0.5);
                half3 bounce = lerp(half3(.57,.48,.53),half3(.84,.89,.97),n.y*.5+.5);
                half3 air = lerp(half3(1,1,1),_OrchardAir.rgb,_OrchardAir.a);
                half3 key = min(_LightColor0.rgb,1.3);
                half3 rgb = i.color.rgb * (.86 * bounce * air + .47 * key * shade);
                if(i.grain.w>.5) {
                    // Local coordinates keep the rings attached when furniture rotates.
                    float3 p=i.grain.xyz;
                    float h=55*(p.y+p.z)+2.35*sin(5*p.x+7*p.z)+.6*sin(14*p.x+3*p.y);
                    float grain=sin(h)*.05+sin(2.74*h+.26*sin(11*p.x))*.033;
                    rgb*=.99+grain*saturate(1.3-fwidth(h)*.25);
                }
                // Restrained edge light keeps wood, ceramic and cloth from looking glazed.
                half edge = pow(1-saturate(dot(n,v)),2.65);
                half rim = smoothstep(-.32,.81,dot(n,l)) * edge;
                rgb += half3(1,.79,.51) * rim * .061 * key;
                rgb += .037 * air * glow + .039 * key * shade * pow(saturate(dot(n,normalize(l+v))),24);
                rgb = lerp(dot(rgb,half3(.2126,.7152,.0722)).xxx,rgb,.862);
                return fixed4(lerp(rgb, i.color.rgb, 1-i.color.a), 1);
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
            struct App { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Lit {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 world : TEXCOORD1;
                fixed4 color : COLOR;
                LIGHTING_COORDS(2,3)
            };
            Lit vert(App v) {
                Lit o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.color=v.color;
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }
            half4 frag(Lit i) : SV_Target {
                UNITY_LIGHT_ATTENUATION(atten, i, i.world);
                half3 l=normalize(UnityWorldSpaceLightDir(i.world));
                half3 v=normalize(UnityWorldSpaceViewDir(i.world));
                half3 n=normalize(i.n);
                half spec=pow(saturate(dot(n,normalize(l+v))),26);
                half3 color=(.18+.82*saturate(dot(n,l)))*i.color.rgb+.11*spec;
                return half4(color*atten*_LightColor0.rgb*i.color.a,0);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
