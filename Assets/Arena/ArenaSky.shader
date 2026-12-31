// Night sky: a glowing horizon, stars and a big moon.
Shader "RigatoniKart/Arena Sky"
{
    Properties
    {
        _Zenith ("Top", Color) = (0.02, 0.03, 0.12, 1)
        _Middle ("Middle", Color) = (0.16, 0.09, 0.34, 1)
        _Horizon ("Horizon", Color) = (0.85, 0.32, 0.38, 1)
        _Moon ("Moon", Color) = (1, 0.93, 0.75, 1)
        _MoonDirection ("Moon direction", Vector) = (-0.35, 0.55, 0.75, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Zenith, _Middle, _Horizon, _Moon;
            float4 _MoonDirection;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = saturate(d.y);
                float3 c = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(0.0, 0.3, h));
                c = lerp(c, _Zenith.rgb, smoothstep(0.2, 0.8, h));

                float3 cell = floor(d * 130.0);
                float star = hash(cell);
                float dist = length(frac(d * 130.0) - 0.5);
                float twinkle = 0.7 + 0.3 * sin(_Time.y * 2.0 + star * 900.0);
                c += step(0.988, star) * smoothstep(0.45, 0.05, dist) * twinkle * smoothstep(0.08, 0.35, h);

                float moon = dot(d, normalize(_MoonDirection.xyz));
                c += _Moon.rgb * (smoothstep(0.9945, 0.9952, moon) + 0.35 * pow(saturate(moon), 90.0));
                return fixed4(c, 1);
            }
            ENDHLSL
        }
    }
}
