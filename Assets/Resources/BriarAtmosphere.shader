Shader "Briar/Atmosphere" {
    SubShader {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass {
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct App { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Data { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Data vert(App v) {
                Data o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.color=v.color;
                o.uv=v.uv;
                return o;
            }
            half4 frag(Data i) : SV_Target {
                half r=saturate(1-dot(i.uv,i.uv));
                // Premultiplied contact shadows use opacity. Light scatter is additive.
                half f=r*r;
                if(i.color.a<.001) f*=f;
                return i.color*f;
            }
            ENDCG
        }
    }
}
