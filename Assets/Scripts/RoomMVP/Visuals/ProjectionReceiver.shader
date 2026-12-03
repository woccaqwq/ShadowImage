Shader "RoomMVP/Projection Receiver"
{
    Properties { [HideInInspector] _Mask ("Projected geometry", Float) = 0 }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            float _Mask;
            float4 _Plane;
            float3 _Direction;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;

            };
            Varyings vert(appdata_base v)
            {
                Varyings output;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_Mask > .5)
                {
                    float distance = (_Plane.w - dot(world, _Plane.xyz)) / dot(_Direction, _Plane.xyz);
                    world += distance * _Direction - .002 * _Plane.xyz;
                }
                output.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                output.uv = v.texcoord.xy;

                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float2 f = (input.uv - .5) * float2(1.58, 1.45);
                float vignette = 1 - smoothstep(.48, .99, length(f));
                if (_Mask > .5) return fixed4(0, 0, 0, 1);
                float value = .028 + .74 * vignette;
                return fixed4(value, value, value * .99, 1);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
