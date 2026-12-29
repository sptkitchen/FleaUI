// Inspect only this camera's colour and depth. Keep alpha and orientation.
Texture2D<float4> _AFMSource : register(t0);
Texture2D<float> _CameraDepthTexture : register(t1);
cbuffer PreviewData : register(b0) { float4 _AFMGrade; float4 _StudioDepth; }

float eye(float raw)
{
    float z = _StudioDepth.x * raw + _StudioDepth.y;
    return _StudioDepth.w > 0 ? z : rcp(max(z, 1e-6));
}

// Opposite neighbours cancel the slope of planar surfaces. Reject empty
// pixels and large depth jumps instead of outlining separate components.
float valley(int2 p, int2 step, float center)
{
    float a = _CameraDepthTexture.Load(int3(p - step, 0));
    float b = _CameraDepthTexture.Load(int3(p + step, 0));
    if (min(a,b) <= 0 || max(a,b) >= 1) return 0;
    float2 d = (center - float2(eye(a), eye(b))) / _StudioDepth.z;
    float near = 1 - smoothstep(.5, 1, max(abs(d.x), abs(d.y)));
    return near * smoothstep(.008, .15, d.x + d.y);
}

float contact(int2 p)
{
    uint w, h, dw, dh;
    _AFMSource.GetDimensions(w,h);
    _CameraDepthTexture.GetDimensions(dw,dh);
    if (w != dw || h != dh) return 0;
    float raw = _CameraDepthTexture.Load(int3(p, 0));
    if (raw <= 0 || raw >= 1) return 0;
    float z = eye(raw);
    int s = clamp(int(h / 200.0 + .5), 1, 9);
    int t = max(1, int(.7 * s));
    float c = .25 * (valley(p, int2(s,0), z) + valley(p, int2(0,s), z)
                   + valley(p, int2(t,t), z) + valley(p, int2(-t,t), z));
    // Give narrow joints more weight without widening the sampling kernel.
    return c * (1.55 - .55 * c);
}

float4 screen(uint id : SV_VertexID) : SV_Position
{
    return float4(id == 2 ? 3 : -1, id == 1 ? 3 : -1, 0, 1);
}

float4 whites(float4 position : SV_Position) : SV_Target
{
    float4 color = _AFMSource.Load(int3(position.xy, 0));
    // Work in display-like units for the knee. Zero lift below the midtones.
    float3 rgb = saturate(color.rgb);
    if (_AFMGrade.y > 0) rgb = sqrt(rgb);
    float low = min(rgb.r, min(rgb.g, rgb.b));
    float high = max(rgb.r, max(rgb.g, rgb.b));
    float luma = dot(rgb, float3(.2126, .7152, .0722));
    float neutral = 1 - smoothstep(.055, .38, high - low);
    float coverage = smoothstep(.0, .8, color.a);
    float lift = smoothstep(.32, .82, luma) * (.04 + .96 * neutral);
    // Retain some texture even at maximum white correction.
    float amount = lift * _AFMGrade.x * (1 - .10 * _AFMGrade.x * _AFMGrade.x) * coverage;
    float3 graded = lerp(rgb, 1, amount);
    // Apply one gain to all channels. The brightest approaches 1 smoothly
    // so increasing the boost never flattens a highlight to a white patch.
    float boost = 2.2 * _AFMGrade.w * smoothstep(.43, .77, luma) * coverage;
    float peak = lerp(high, 1, amount);
    graded *= (1 + boost) / (1 + peak * boost);
    if (_AFMGrade.y > 0) graded *= graded;
    float3 result = max(color.rgb, graded);
    [branch] if (_AFMGrade.z > 0 && color.a > .98)
    {
        float shadow = 1 - _AFMGrade.z * contact(int2(position.xy));
        result *= _AFMGrade.y > 0 ? shadow * shadow : shadow;
    }
    return float4(result, color.a);
}
