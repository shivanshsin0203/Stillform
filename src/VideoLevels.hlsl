// fxc /T ps_2_0 /E main /Fo VideoLevels.ps VideoLevels.hlsl
// Applied only when a neutral H.264 reference decodes to studio-range RGB.
sampler2D video : register(s0);
float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    float4 color = tex2D(video, uv);
    color.rgb = clamp((color.rgb - color.a * (16.0 / 255.0)) * (255.0 / 219.0), 0.0, color.a);
    return color;
}
