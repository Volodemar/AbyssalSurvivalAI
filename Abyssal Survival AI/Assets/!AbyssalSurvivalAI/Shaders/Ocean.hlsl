#ifndef ABYSS_OCEAN
#define ABYSS_OCEAN
float SunShafts(float3 d)
{
    float l = dot(d.xz, float2(.89, .456));
    float a = (l + .29 * d.y) / (1.22 - .65 * d.y);
    float t = _Time.y;
    float wave = sin(17.0*a + .14*t + .35*sin(41.0*a))*.5 + .5;
    float comb = sin(123.0*a + sin(a*23.0+.19*t)*2.1 + .3*t)*.5 + .5;
    float thin = sin(290.0*a - .4*t + 1.8*cos(53.0*a))*.5 + .5;
    return wave*wave*(.34+.31*comb*comb+.12*thin)*smoothstep(-.32,.72,d.y);
}

half3 Water(float3 d)
{
    float up = saturate(d.y);
    float beam = SunShafts(d);
    half3 col = lerp(half3(.001,.043,.115),half3(.005,.195,.303),smoothstep(-.35,.49,d.y));
    col = lerp(col,half3(.20,.80,.85),pow(up,2.4));
    float3 sun = normalize(float3(.29,.92,.3));
    col += half3(.43,.64,.59)*pow(saturate(dot(d,sun)),24);
    col += half3(.12,.33,.31)*beam;
    return col;
}

half3 Submerge(half3 color, float3 p)
{
    float3 v = p - _WorldSpaceCameraPos;
    float dist = length(v);
    float3 dir = v / max(dist,.001);
    float f = saturate((dist-5.0)/113.0);
    float haze = saturate(1.0 - (1.0-f)*(1.0-f)*(1.0-f));
    color *= lerp(half3(1,1,1),half3(.13,.78,.95),saturate((dist-4)*.019));
    return lerp(color,Water(dir),haze);
}

float Caustic(float2 world)
{
    float2 uv = world * .62831853;
    float t = _Time.y * .52;
    uv += float2(sin(uv.y + t),cos(uv.x-t))*.45;
    float a=sin(uv.x*3+sin(uv.y*2+t)+t)+sin(uv.y*4+cos(uv.x*3-t))+sin(uv.x*2-uv.y*3+t);
    float b=cos(uv.y*3+sin(uv.x*4+t*.6))+sin(uv.x*3-uv.y*2-t);
    float light = saturate(1.0 - abs(a)*.67) * saturate(1.0-abs(b)*.6);
    return light*light + .28*saturate(1-abs(a)*2.7);
}
#endif
