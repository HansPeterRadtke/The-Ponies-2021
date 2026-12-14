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
                float4 world : TEXCOORD1;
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
                o.world = float4(mul(unity_ObjectToWorld,v.vertex).xyz,v.detail.y);
                TRANSFER_SHADOW(o)
                return o;
            }
            fixed4 frag(Data i) : SV_Target {
                // The pony meshes carry a flag in the second texture coordinate.
                // Blend the geometric face normal with a little vertex light for moving joints.
                half3 n=normalize(i.n);
                float3 face=cross(ddy(i.world.xyz),ddx(i.world.xyz));
                face*=rsqrt(max(dot(face,face),1e-18));
                face=dot(n,face)<0?-face:face;
                half figure=i.world.w;
                n=normalize(lerp(n,face,.78*figure));
                half3 air = lerp(half3(1,1,1),_OrchardAir.rgb,_OrchardAir.a);
                half3 key=min(_LightColor0.rgb,1.12);
                half light=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.68+.32);
                half cast=SHADOW_ATTENUATION(i);
                half ramp=lerp(light,floor(light*5+.5)/5,.62);
                half3 ambient=lerp(half3(.39,.355,.39),half3(.765,.79,.83),n.y*.5+.5);
                half3 surface=ambient*air+.42*key*ramp*cast;
                // Keep the character dyes saturated in daylight and readable in a room.
                half level=dot(air,half3(.27,.58,.15));
                half value=saturate(.79+.099*n.y+.20*ramp*cast+.042*n.x);
                half3 pigment=value*lerp(air,level.xxx,.57);
                half3 rgb=i.color.rgb*lerp(surface,pigment,figure);
                if(i.grain.w>.5) {
                    // Local coordinates keep the rings attached when furniture rotates.
                    float3 p=i.grain.xyz;
                    float h=55*(p.y+p.z)+2.35*sin(5*p.x+7*p.z)+.6*sin(14*p.x+3*p.y);
                    float grain=sin(h)*.05+sin(2.74*h+.26*sin(11*p.x))*.033;
                    rgb*=.99+grain*saturate(1.3-fwidth(h)*.25);
                }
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
                half3 n=normalize(i.n);
                half3 color=(.12+.71*saturate(dot(n,l)))*i.color.rgb;
                return half4(color*atten*_LightColor0.rgb*i.color.a,0);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
