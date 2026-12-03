Shader "RoomMVP/Outline"
{
    Properties { _Color ("Color", Color) = (1,.75,.25,1) }
    SubShader
    {
        Tags { "Queue"="Geometry+5" }
        Pass
        {
            Cull Front
            Color [_Color]
        }
    }
}
