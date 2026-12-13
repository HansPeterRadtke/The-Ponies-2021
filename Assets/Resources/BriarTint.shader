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
            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Data {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 n : TEXCOORD0;
                float3 view : TEXCOORD1;
                SHADOW_COORDS(2)
            };
            fixed4 _Color;
            Data vert(Attributes v) {
                Data o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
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
                half3 rgb = i.color.rgb * (bounce + .34 * min(_LightColor0.rgb,1.3) * shade);
                rgb += .075 * glow + .06 * shade * pow(saturate(dot(n,normalize(l+v))),20);
                return fixed4(lerp(rgb, i.color.rgb, 1-i.color.a), 1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
