#ifndef PR_COMMON_INCLUDED
#define PR_COMMON_INCLUDED

// Shared lighting for Planet Resort. The planet sits at the world origin and never rotates: the sun
// direction moves instead, so "time of day" at any point is simply dot(up, sunDir). All lighting is
// evaluated per vertex; fragments only interpolate, which keeps fill-rate cost minimal on phones.

float4 _PR_SunDir;        // xyz: unit vector from planet centre toward the sun
float4 _PR_SunColor;
float4 _PR_AmbientDay;
float4 _PR_AmbientNight;
float4 _PR_Atmosphere;    // rgb: haze colour, a: haze strength
float4 _PR_WaterShallow;
float4 _PR_WaterDeep;
float4 _PR_Foam;
float4 _PR_Wind;          // xyz: wind direction, w: strength
float _PR_Time;
float _PR_Radius;
float _PR_Rain;           // 0..1 global overcast dimming near the storm (kept subtle)

// 0 at night, 1 in full daylight, with a soft terminator.
inline float PR_Day(float3 worldPos)
{
    float sunUp = dot(normalize(worldPos), _PR_SunDir.xyz);
    return smoothstep(-0.18, 0.22, sunUp);
}

inline float3 PR_SunTint(float3 worldPos)
{
    // Warm, low sun near the terminator; neutral overhead.
    float sunUp = dot(normalize(worldPos), _PR_SunDir.xyz);
    float golden = 1.0 - smoothstep(0.0, 0.45, sunUp);
    return lerp(_PR_SunColor.rgb, float3(1.0, 0.56, 0.30), golden * 0.75);
}

// Diffuse lighting with wrap, hemisphere ambient and night-time emissive glow.
inline float3 PR_Shade(float3 worldPos, float3 worldNormal, float3 albedo, float emissive)
{
    float3 up = normalize(worldPos);
    float day = PR_Day(worldPos);
    float ndl = saturate(dot(worldNormal, _PR_SunDir.xyz) * 0.62 + 0.38);
    float hemi = dot(worldNormal, up) * 0.5 + 0.5;
    float3 ambient = lerp(_PR_AmbientNight.rgb, _PR_AmbientDay.rgb, day) * (0.72 + 0.28 * hemi);
    float3 lit = albedo * (ambient + PR_SunTint(worldPos) * (ndl * day));
    // Lights come on as the sun goes down.
    float glow = emissive * (1.0 - smoothstep(0.25, 0.7, day));
    lit = lerp(lit, albedo * 1.35 + 0.12, glow);
    return lit;
}

// Aerial perspective: surfaces seen at a grazing angle pick up the atmosphere colour.
inline float3 PR_Haze(float3 color, float3 worldPos)
{
    float3 up = normalize(worldPos);
    float3 viewDir = normalize(_WorldSpaceCameraPos - worldPos);
    float rim = 1.0 - saturate(dot(up, viewDir));
    float day = PR_Day(worldPos);
    float amount = rim * rim * rim * _PR_Atmosphere.a;
    float3 haze = lerp(_PR_AmbientNight.rgb * 0.8, _PR_Atmosphere.rgb, day);
    return lerp(color, haze, saturate(amount));
}

#endif
