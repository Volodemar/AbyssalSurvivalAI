#ifndef ABYSS_OCEAN
#define ABYSS_OCEAN
float Bands(float a)
{
    float t = _Time.y;
    float wide = .5 + .5*sin(a*16.8 + .33*sin(43*a+.21*t)+.18*t);
    float fan = .5 + .5*sin(a*62.7 + 1.7*sin(a*20-.25*t)+.36*t);
    float ray = .5 + .5*sin(a*162 + 1.2*sin(a*56+.3*t)-.21*t);
    float glint = .5 + .5*sin(a*352 + 2.4*sin(a*89-.23*t));
    return (.045 + wide*wide)*(.19 + .52*fan*fan + .32*ray*ray + .16*glint*glint);
}

half3 Water(float3 d)
{
    float up = saturate(d.y);
    float horizon = smoothstep(-.48,.63,d.y);
    float3 sun = normalize(float3(.51,.68,.56));
    float glow = saturate(dot(d,sun));
    float3 transverse = cross(sun,d);
    float a = atan2(transverse.z,transverse.x + .00001);
    float shaft = Bands(a + .013*sin(_Time.y*.17));
    float rays = 1-smoothstep(.86,.997,glow);
    float beam = lerp(.20,shaft,rays)*smoothstep(-.49,.63,d.y)*(.24+.84*glow*glow);
    half3 col = lerp(half3(.001,.021,.063),half3(.002,.193,.275),horizon);
    col += half3(.018,.19,.175)*(up*up + .56*glow*glow*glow);
    col += half3(.18,.48,.37)*beam;
    return col;
}

float _DiveLamp;

half3 Submerge(half3 color, float3 p)
{
    float3 v = p - _WorldSpaceCameraPos;
    float dist = length(v);
    float3 dir = v / max(dist,.001);
    float f = saturate((dist-5.0)/113.0);
    float haze = saturate(1.0 - (1.0-f)*(1.0-f)*(1.0-f));
    color *= lerp(half3(1,1,1),half3(.13,.78,.95),saturate((dist-4)*.019));
    float2 w=p.xz*.251327412 + p.y*float2(.19,.11);
    float pool=.5+.5*sin(w.x+sin(2*w.y)+sin(.37*_Time.y+w.x*3)*.26);
    color *= lerp(.75,1.17,pool);
    if (_DiveLamp > .5)
    {
        float focus = dot(dir, -UNITY_MATRIX_V[2].xyz);
        float beam = smoothstep(.815,.956,focus) * saturate(1.0-dist/19.0);
        color *= .24 + half3(2.4,2.1,1.58)*beam;
        color += half3(.073,.092,.075)*beam*beam;
    }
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
