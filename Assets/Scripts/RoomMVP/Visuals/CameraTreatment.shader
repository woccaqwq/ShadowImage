Shader "RoomMVP/Camera Treatment"
{
    Properties { _MainTex ("Room", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Exposure, _Blur;
            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 stepSize = _MainTex_TexelSize.xy * _Blur;
                fixed3 color = tex2D(_MainTex, input.uv).rgb * .28;
                color += tex2D(_MainTex, input.uv + float2(stepSize.x, 0)).rgb * .12;
                color += tex2D(_MainTex, input.uv - float2(stepSize.x, 0)).rgb * .12;
                color += tex2D(_MainTex, input.uv + float2(0, stepSize.y)).rgb * .12;
                color += tex2D(_MainTex, input.uv - float2(0, stepSize.y)).rgb * .12;
                color += tex2D(_MainTex, input.uv + stepSize).rgb * .06;
                color += tex2D(_MainTex, input.uv - stepSize).rgb * .06;
                color += tex2D(_MainTex, input.uv + float2(stepSize.x, -stepSize.y)).rgb * .06;
                color += tex2D(_MainTex, input.uv + float2(-stepSize.x, stepSize.y)).rgb * .06;
                return fixed4(color * _Exposure, 1);
            }
            ENDCG
        }
    }
}
