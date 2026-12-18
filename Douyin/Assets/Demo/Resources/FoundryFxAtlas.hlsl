#ifndef NIGHTSHIFT_FX_ATLAS
#define NIGHTSHIFT_FX_ATLAS
TEXTURE2D(_FxAtlas);
SAMPLER(sampler_FxAtlas);

half3 FoundryInk(float tile, float2 uv)
{
    tile = floor(tile + .5);
    float row = floor(tile * .25);
    float column = tile - 4 * row;
    // Inset the sampling area by two texels to protect adjacent masks.
    float2 texel = (saturate(uv) * 124 + 2) * (1.0 / 512.0);
    return SAMPLE_TEXTURE2D(_FxAtlas, sampler_FxAtlas,
        float2(column, 3 - row) * .25 + texel).rgb;
}
#endif

