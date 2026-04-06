Shader "UI/SpotlightMask"
{
    Properties
    {
        _Color ("Overlay Color", Color) = (0,0,0,0.75)
        _HoleCenter ("Hole Center (0..1)", Vector) = (0.5,0.5,0,0)

        // Rectangle half-size in normalized screen UV.
        // Example: (0.15, 0.08) means width=0.30 of screen, height=0.16 of screen.
        _HoleHalfSize ("Hole Half Size (0..1)", Vector) = (0.15,0.08,0,0)

        _Softness ("Edge Softness", Float) = 0.02
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float4 _HoleCenter;
            float4 _HoleHalfSize;
            float _Softness;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // i.uv is 0..1 across the overlay rect
                float2 d = i.uv - _HoleCenter.xy;

                // Keep rectangle shape consistent on screens with non-1 aspect.
                // We scale X in the same way as the old circle shader.
                float aspect = _ScreenParams.x / _ScreenParams.y;
                d.x *= aspect;

                // Also scale the rectangle half-width by aspect so it matches the same UV interpretation.
                float2 halfSize = _HoleHalfSize.xy;
                halfSize.x *= aspect;

                // Signed distance to axis-aligned rectangle centered at origin
                float2 q = abs(d) - halfSize;

                // Outside distance (>=0 outside, 0 inside/edge) for soft mask
                float outsideDist = length(max(q, 0.0));

                // alphaMask: 0 inside hole, 1 outside hole, with soft edge
                float edge0 = 0.0;
                float edge1 = max(_Softness, 1e-5);
                float alphaMask = smoothstep(edge0, edge1, outsideDist);

                fixed4 col = _Color;
                col.a *= alphaMask;
                return col;
            }
            ENDCG
        }
    }
}