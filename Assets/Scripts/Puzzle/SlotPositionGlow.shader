Shader "Puzzle/SlotPositionGlow" {
 Properties { _Color ("Glow Color", Color) = (1,.65,.15,1) }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Blend SrcAlpha One
 ZWrite Off
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
 struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
 fixed4 _Color;
 v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
 fixed4 frag(v2f i):SV_Target {float r=length((i.uv-.5)*2);float halo=pow(saturate(1-r),3);float core=1-smoothstep(0,.2,r);return fixed4(_Color.rgb,saturate(halo*.45+core*.55)*_Color.a);}
 ENDCG
 }
 }
}
