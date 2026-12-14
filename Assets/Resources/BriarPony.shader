Shader "Briar/Storybook"
{
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            // Flat colour stays in the same display colour space as the wardrobe.
            half4 _OrchardAir;
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 stroke : TEXCOORD0; };
            struct Output { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; fixed4 color : COLOR; };
            Output vert(Input v) {
                Output o;
                o.normal=UnityObjectToWorldNormal(v.normal);
                float3 p=UnityObjectToViewPos(v.vertex);
                float3 n=mul((float3x3)UNITY_MATRIX_V,o.normal);
                float unit=unity_OrthoParams.y/_ScreenParams.y;
                float width=clamp(.009+unit*.68,.009,.021)*v.stroke.x;
                p.xy+=width*n.xy;
                p.z-=width*1.52;
                o.pos=mul(UNITY_MATRIX_P,float4(p,1));
                half3 ink=v.color.rgb*half3(.66,.546,.544)+half3(.024,.012,.062);
                o.color=lerp(v.color,fixed4(ink,0),v.stroke.x);
                return o;
            }
            fixed4 frag(Output i) : SV_Target {
                half3 air=lerp(half3(1,1,1),_OrchardAir.rgb,_OrchardAir.a);
                // Only dusk, rain and night tint the base paint. The lower planes
                // have one narrow band of cooler shade, like a painted cel.
                half twilight=saturate((.812h-air.g)*3.1h);
                half3 light=lerp(half3(1,1,1),lerp(air,half3(.94,.94,1),.18),twilight);
                half3 n=normalize(i.normal);
                half below=1-smoothstep(-.41h,-.35h,n.y+.195h*n.x);
                half3 shade=lerp(half3(1,1,1),half3(.835,.816,.899),below*i.color.a);
                return fixed4(i.color.rgb*shade*light,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
