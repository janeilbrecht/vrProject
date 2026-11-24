// Invisible: only writes depth. Used inside the rowing boats, so the (transparent) lake surface is not drawn inside the hull.
Shader "Ethics/DepthMask"
{
    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Pass
        {
            ColorMask 0
            ZWrite On
        }
    }
}
