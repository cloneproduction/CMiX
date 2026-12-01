/* The SDSL sketches of the uber TextureFX library, for uber-code.html. A sketch shows the shape of the code. It is not compiled yet.
   BASES and MIXINS are whole shaders. CORES holds only the body of a file: uber-code.html writes its first line from uber-data.js. */

var BASES = {
    CMiXFilterBase: { text: 'Layer 1. Every filter file inherits it. It works in composition space, so it is tile aware: it moves the input, calls the own core, blends, and mixes.', code: `shader CMiXFilterBase : FilterBase, BlendOperations, TileParams
{
    float4x4 Transform;                             // identity by default. A rotation or a scale is single machine.
    [EnumType("VL.Stride.Shaders.ShaderFX.SampleMode")]
    int SampleMode = 1;                             // Point, Linear, BSpline, CatmullRom
    [EnumType("VL.Stride.Effects.Common.BlendMode")]
    int BlendMode;                                  // the 41 modes
    bool ComputeAlpha = true;
    [Default(1.0f, 1.0f, 1.0f, 1.0f)]
    compose ComputeFloat4 Mix;                      // a weight per pixel and per channel: a value, or a mask of the same tile

    // cuv: the position on the whole composition, 0 to 1. The own core of each file.
    abstract float4 Core(float2 cuv, float4 src);

    // A filter gets tile UV. A source overrides this: ScreenTile gives it composition UV.
    float2 CompositionUV() { return TileToCompositionUV(streams.TexCoord); }

    // The integer composition texel of this pixel: the same bits on every machine. Hashes start here.
    int2 CompositionTexel() { return CompositionTexelIndex(streams.TexCoord, ViewSize); }

    // Reads a tile texture at a composition position. Clamp, never Wrap.
    float4 SampleComposition(Texture2D t, float2 cuv)
    {
        return SampleWithMode(t, CompositionToTileUV(cuv), SampleMode);
    }

    override float4 Filter(float4 tex0col)
    {
        float2 cuv = mul(float4(CompositionUV(), 0, 1), Transform).xy;
        float4 src = SampleComposition(Texture0, cuv);
        float4 fx  = Core(cuv, src);
        float4 b   = Blend(src, fx, 1, ComputeAlpha, BlendMode);
        return lerp(src, b, Mix.Compute());
    }
};` },
    CMiXSourceBase: { text: 'Layer 1 for the generators. ScreenTile, listed last, turns TexCoord into composition UV, so a generator computes any part of the composition. Its Transform works on tiles too.', code: `shader CMiXSourceBase : CMiXFilterBase, ScreenTile
{
    override float2 CompositionUV() { return streams.TexCoord; }

    override int2 CompositionTexel() { return int2(floor(streams.TexCoord * CompositionResolution)); }
};` },
    CMiXMixerBase: { text: 'Layer 1 for the mixers. The same as CMiXFilterBase, with input B and Fader. Input B must be the same tile.', code: `shader CMiXMixerBase : CMiXFilterBase, FaderTwoInputs
{
    abstract float4 CoreMix(float2 cuv, float4 a, float4 b);

    override float4 Core(float2 cuv, float4 src)
    {
        return CoreMix(cuv, src, ReadB(cuv));
    }
};` }
};

var MIXINS = {
    color: `// No pins. Linear in, linear out: a perceptual step encodes at its start and decodes at its end.
shader ColorSpaceMath : ColorUtility
{
    float3 ToPerceptual(float3 c) { return LinearToSRgbPrecise(c); }
    float3 ToLinear(float3 c)     { return SRgbToLinearPrecise(c); }
    float  Luma(float3 c)         { return dot(c, float3(0.2126, 0.7152, 0.0722)); }   // Rec.709

    float3 RgbToHsv(float3 c)
    {
        float4 k = float4(0, -1.0 / 3.0, 2.0 / 3.0, -1);
        float4 p = c.g < c.b ? float4(c.bg, k.wz) : float4(c.gb, k.xy);
        float4 q = c.r < p.x ? float4(p.xyw, c.r) : float4(c.r, p.yzx);
        float d = q.x - min(q.w, q.y);
        return float3(abs(q.z + (q.w - q.y) / (6 * d + 1e-10)), d / (q.x + 1e-10), q.x);
    }

    float3 HsvToRgb(float3 c)
    {
        float3 p = abs(frac(c.xxx + float3(1, 2.0 / 3.0, 1.0 / 3.0)) * 6 - 3);
        return c.z * lerp(1, saturate(p - 1), c.y);
    }

    float3 RgbToOklab(float3 linearRgb) { /* the two matrices of Oklab */ }
    float3 OklabToRgb(float3 lab)       { /* the two inverse matrices */ }
};`,
    channel: `shader ValueRead : ColorSpaceMath
{
    [EnumType("VL.Addons.Uber.Read")]
    int Read;    // Luma, Red, Green, Blue, Alpha, Hue, Saturation, Value, Lightness, Cyan, Magenta, Yellow, Black, Oklab L

    float ReadValue(float4 c)
    {
        float3 p = ToPerceptual(c.rgb);
        float3 hsv = RgbToHsv(p);
        float hi = max(p.r, max(p.g, p.b)), lo = min(p.r, min(p.g, p.b)), k = 1 - hi;
        switch (Read)
        {
            case 1:  return p.r;
            case 2:  return p.g;
            case 3:  return p.b;
            case 4:  return c.a;
            case 5:  return hsv.x;
            case 6:  return hsv.y;
            case 7:  return hsv.z;
            case 8:  return (hi + lo) / 2;
            case 9:  return (1 - p.r - k) / max(1 - k, 1e-5);
            case 10: return (1 - p.g - k) / max(1 - k, 1e-5);
            case 11: return (1 - p.b - k) / max(1 - k, 1e-5);
            case 12: return k;
            case 13: return RgbToOklab(c.rgb).x;
            default: return Luma(p);
        }
    }
};`,
    band: `shader BandSelect
{
    [Default(0.0f)] compose ComputeFloat Low;
    [Default(1.0f)] compose ComputeFloat High;
    [Default(0.0f)] compose ComputeFloat Softness;

    float Edge(float a, float b, float v) { return b > a ? smoothstep(a, b, v) : step(a, v); }

    // Low to High is fully selected. Softness grows outward. Low above High wraps, for hue.
    float Band(float v)
    {
        float low = Low.Compute(), high = High.Compute(), soft = Softness.Compute();
        float rise = Edge(low - soft, low, v);
        float fall = 1 - Edge(high, high + soft, v);
        return low <= high ? rise * fall : max(rise, fall);
    }
};`,
    gradient: `shader GradientLookup : Texturing
{
    Texture2D GradientTexture;                      // a strip of colors, 1 pixel high. VL builds it from 2, 3 or N colors.
    [Default(1.0f)] compose ComputeFloat Cycles;
    [Default(0.0f)] compose ComputeFloat Phase;

    // 0 stays 0. A whole number above 0 gives 1, so Cycles 1 and Phase 0 keep the last color at 1.
    float Repeat(float t) { return t <= 0 ? 0 : t - ceil(t) + 1; }

    float4 LookupGradient(float t)
    {
        return LookupGradientSoft(t, 0);
    }

    float4 LookupGradientSoft(float t, float blur)
    {
        float u = Repeat(t * Cycles.Compute() + Phase.Compute());
        return GradientTexture.SampleLevel(LinearClampSampler, float2(u, 0.5), blur * 8);
    }
};`,
    shape: `shader ShapeDistance
{
    [Default(4.0f)] compose ComputeFloat Sides;      // 3 and more, rounded
    [Default(0.0f)] compose ComputeFloat Star;       // 0 a polygon, toward 1 a star
    [Default(0.0f)] compose ComputeFloat Roundness;  // 1 a circle
    [Default(1.0f)] compose ComputeFloat Aspect;
    [Default(0.0f)] compose ComputeFloat Rotation;   // in cycles

    float Wrap(float x, float m) { return x - m * floor(x / m); }

    // The distance of p to the shape: below 1 is inside, 1 is the edge. p is relative to the cell, so it is the same on every tile.
    float Shape(float2 p)
    {
        float a = Rotation.Compute() * 6.2831853;
        float2 r = float2(p.x * cos(a) + p.y * sin(a), -p.x * sin(a) + p.y * cos(a));
        r.x /= Aspect.Compute();
        float len = length(r), n = max(3, round(Sides.Compute())), sector = 6.2831853 / n;
        float f = Wrap(atan2(r.y, r.x) + sector / 2, sector) - sector / 2;
        float inset = min(Star.Compute(), 0.95) * (1 - abs(f) / (sector / 2));
        float poly = len * cos(f) / (1 - inset);
        return lerp(poly, len, Roundness.Compute());
    }
};`,
    lattice: `shader LatticeCells
{
    [Default(16.0f)] compose ComputeFloat Size;          // in composition texels
    [Default(0.0f)]  compose ComputeFloat Stagger;       // 0.5: hex or brick
    [Default(1.0f)]  compose ComputeFloat RowHeight;     // 0.866: hex
    [Default(0.0f)]  compose ComputeFloat GridRotation;  // turns ctex before the search, and the center after

    struct LatticeHit { float2 Center; float2 Local; };

    // The nearest cell center of ctex, and ctex seen from that center. ctex is in composition texels,
    // so the grid starts at the composition origin and every machine draws the same grid.
    LatticeHit Cell(float2 ctex)
    {
        float s = Size.Compute(), rh = s * RowHeight.Compute(), best = 1e9;
        LatticeHit hit = (LatticeHit)0;
        float j0 = floor(ctex.y / rh);
        for (int dj = 0; dj <= 1; dj++)
        for (int di = 0; di <= 1; di++)
        {
            float j = j0 + dj, off = frac(j * Stagger.Compute()) * s;
            float i = floor((ctex.x - off) / s) + di;
            float2 c = float2(i * s + off, j * rh);
            float d = distance(ctex, c);
            if (d < best) { best = d; hit.Center = c; hit.Local = ctex - c; }
        }
        return hit;
    }
};`,
    taps: `shader KernelReduce : Texturing, TileParams
{
    [Default(4.0f)] compose ComputeFloat Radius;     // in composition texels: the pad reach
    int Samples = 16;
    [Default(0.0f)] compose ComputeFloat Reduce;     // -1 min, 0 average, 1 max

    abstract float2 KernelOffset(int i, int count); // each file places the points of its kernel: a disk, a line, a path

    // A power mean of the kernel points. Reduce 0 gives the power 1, the average. Toward -1 and 1 it goes to the min and the max.
    float4 ReduceKernel(Texture2D t, float2 cuv)
    {
        float2 uv = CompositionToTileUV(cuv);              // the kernel reads the tile texture
        float r = Reduce.Compute();
        float p = r >= 0 ? exp2(6 * r) : 2 - exp2(-6 * r);
        p = abs(p) < 1e-3 ? 1e-3 : p;
        float4 sum = 0;
        for (int i = 0; i < Samples; i++)
        {
            float2 at = uv + KernelOffset(i, Samples) * Radius.Compute() * Texture0TexelSize;
            sum += pow(max(t.SampleLevel(LinearSampler, at, 0), 1e-5), p);
        }
        return pow(sum / Samples, 1 / p);
    }
};`,
    noise: `shader NoiseHash
{
    [Default(0.0f)] compose ComputeFloat Seed;
    [Default(0.0f)] compose ComputeFloat Time;      // the shared time pin, never a local clock

    // An integer hash: the same bits on every machine. Seed it with CompositionTexel() or a cell index.
    float Hash(int2 p)
    {
        uint h = uint(p.x) * 1597334677u ^ uint(p.y) * 3812015801u ^ uint(Seed.Compute() * 65536);
        h = (h ^ (h >> 16)) * 2246822519u;
        return float(h ^ (h >> 13)) / 4294967295.0;
    }

    // p in composition space, for example cuv * Scale. The cell corners are integer, so they hash the same everywhere.
    float ValueNoise(float2 p)
    {
        p += Time.Compute();
        float2 f = frac(p), u = f * f * (3 - 2 * f);
        int2 i = int2(floor(p));
        return lerp(lerp(Hash(i), Hash(i + int2(1, 0)), u.x),
                    lerp(Hash(i + int2(0, 1)), Hash(i + 1), u.x), u.y);
    }
};`,
    polar: `shader PolarCoords : TileParams
{
    [Default(0.5f, 0.5f)] compose ComputeFloat2 Center;   // in composition UV, never the tile center

    // x: the angle in cycles, 0 to 1. y: the distance to Center, with the aspect of the composition.
    float2 ToPolar(float2 cuv)
    {
        float aspect = CompositionResolution.x / CompositionResolution.y;
        float2 d = (cuv - Center.Compute()) * float2(aspect, 1);
        return float2(frac(atan2(d.y, d.x) / 6.2831853), length(d));
    }

    float2 FromPolar(float2 p)
    {
        float aspect = CompositionResolution.x / CompositionResolution.y;
        float a = p.x * 6.2831853;
        return Center.Compute() + p.y * float2(cos(a) / aspect, sin(a));
    }
};`,
    fader: `shader FaderTwoInputs : Texturing, TileParams
{
    [Default(0.0f)] compose ComputeFloat Fader;     // 0 shows A, 1 shows B

    float4 ReadB(float2 cuv)
    {
        return Texture1.SampleLevel(LinearSampler, CompositionToTileUV(cuv), 0);   // input B: the same tile as input A
    }
};`
};

var CORES = {
    Threshold: `    bool Invert;

    override float4 Core(float2 cuv, float4 src)
    {
        float m = Band(ReadValue(src));
        if (Invert) m = 1 - m;
        return LookupGradient(m);
    }`,
    GradientMap: `    [Default(0.0f)] compose ComputeFloat Low;
    [Default(1.0f)] compose ComputeFloat High;
    [Default(0.0f)] compose ComputeFloat Softness;   // blurs the gradient

    override float4 Core(float2 cuv, float4 src)
    {
        float t = saturate((ReadValue(src) - Low.Compute()) / max(High.Compute() - Low.Compute(), 1e-5));
        return LookupGradientSoft(t, Softness.Compute());
    }`,
    SetAlpha: `    Texture2D AlphaFromTexture;      // Alpha From: the same tile, or a shared static texture. The node binds white when nothing is connected.
    [EnumType("VL.Addons.Uber.AlphaBlend")]
    int AlphaBlend;                  // Normal, Multiply, Subtract, Screen, Add, Darken, Lighten, Difference
    bool Invert;
    [Default(0.0f)] compose ComputeFloat Premultiply;   // 1 premultiplies, 0 straight, -1 unpremultiplies

    float BlendAlpha(float a, float s)
    {
        switch (AlphaBlend)
        {
            case 1:  return a * s;
            case 2:  return a - s;
            case 3:  return a + s - a * s;
            case 4:  return a + s;
            case 5:  return min(a, s);
            case 6:  return max(a, s);
            case 7:  return abs(a - s);
            default: return s;
        }
    }

    override float4 Core(float2 cuv, float4 src)
    {
        float s = ReadValue(SampleComposition(AlphaFromTexture, cuv));
        if (Invert) s = 1 - s;
        float a = saturate(BlendAlpha(src.a, s));
        float w = a > 0 ? pow(a, Premultiply.Compute()) : 0;
        return float4(src.rgb * w, a);
    }`,
    Keying: `    [Color] [Default(0.23f, 0.69f, 0.26f, 1.0f)]
    compose ComputeColor KeyColor;
    [Default(0.2f)] compose ComputeFloat LumaWeight;    // 0 compares the color only, 1 the brightness only

    float3 YCbCr(float3 c)
    {
        float y = Luma(c);
        return float3(y, (c.b - y) / 1.8556, (c.r - y) / 1.5748);
    }

    override float4 Core(float2 cuv, float4 src)
    {
        float3 d = YCbCr(ToPerceptual(src.rgb)) - YCbCr(ToPerceptual(KeyColor.Compute().rgb));
        float w = LumaWeight.Compute();
        float distance = sqrt(w * d.x * d.x + (1 - w) * dot(d.yz, d.yz));
        return float4(src.rgb, 1 - Band(distance));     // Channels A on the card: only the alpha changes
    }`,
    ColorGrading: `    [Default(0.0f)] compose ComputeFloat Exposure;      // in stops, in linear light
    [Default(0.0f)] compose ComputeFloat InLow;
    [Default(1.0f)] compose ComputeFloat InHigh;
    [Default(1.0f)] compose ComputeFloat Gamma;
    [Default(0.0f)] compose ComputeFloat OutLow;
    [Default(1.0f)] compose ComputeFloat OutHigh;
    [Color] [Default(0.5f, 0.5f, 0.5f, 1.0f)] compose ComputeColor Lift;        // grey is neutral
    [Color] [Default(0.5f, 0.5f, 0.5f, 1.0f)] compose ComputeColor GammaColor;
    [Color] [Default(0.5f, 0.5f, 0.5f, 1.0f)] compose ComputeColor Gain;
    [Default(1.0f)] compose ComputeFloat Contrast;
    [Default(0.5f)] compose ComputeFloat Pivot;
    [Default(0.0f)] compose ComputeFloat Hue;           // in cycles
    [Default(1.0f)] compose ComputeFloat Saturation;
    [Default(0.0f)] compose ComputeFloat Vibrance;
    [Default(0.0f)] compose ComputeFloat Invert;

    override float4 Core(float2 cuv, float4 src)
    {
        float3 c = ToPerceptual(src.rgb * exp2(Exposure.Compute()));   // Exposure in linear light, the rest perceptual
        c = saturate((c - InLow.Compute()) / max(InHigh.Compute() - InLow.Compute(), 1e-5));
        c = lerp(OutLow.Compute(), OutHigh.Compute(), pow(c, 1 / Gamma.Compute()));
        float3 lift = ToPerceptual(Lift.Compute().rgb) - 0.5;
        float3 gain = ToPerceptual(Gain.Compute().rgb) * 2;
        float3 gamma = ToPerceptual(GammaColor.Compute().rgb) * 2;
        c = pow(max(c * gain + lift * (1 - c), 0), 1 / gamma);
        c = (c - Pivot.Compute()) * Contrast.Compute() + Pivot.Compute();
        float3 hsv = RgbToHsv(saturate(c));
        c = HsvToRgb(float3(frac(hsv.x + Hue.Compute()), hsv.yz));
        c = lerp(Luma(c), c, Saturation.Compute());
        float s = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
        c = lerp(Luma(c), c, 1 + Vibrance.Compute() * (1 - saturate(s)));
        c = lerp(c, 1 - c, Invert.Compute());
        return float4(ToLinear(c), src.a);
    }`,
    Mosaic: `    [Default(1.0f)]  compose ComputeFloat Fill;        // the size of the shape in its cell
    [Default(0.05f)] compose ComputeFloat Softness;
    [Default(0.0f)]  compose ComputeFloat Response;    // 1 by the Read value, 0 fixed, -1 inverted
    [Color] [Default(0.0f, 0.0f, 0.0f, 1.0f)]
    compose ComputeColor Outside;
    [Default(1.0f)]  compose ComputeFloat Pixelate;    // 1 one color per cell, 0 the color of each pixel: the Hatch shaders
    [Default(0.0f)]  compose ComputeFloat Repeat;      // 1 each cell shows a copy of the image: the old Mosaic. Single machine.
    [Default(1.0f)]  compose ComputeFloat RepeatScale; // 1 the whole image fits one cell
    bool Mirror;                                       // every second cell is flipped: its shape and its copy

    override float4 Core(float2 cuv, float4 src)
    {
        float2 ctex = cuv * CompositionResolution;                 // composition texels
        LatticeHit hit = Cell(ctex);
        float2 local = hit.Local / Size.Compute();                 // -0.5 to 0.5 in the cell
        float2 index = round(hit.Center / Size.Compute());
        if (Mirror) local *= 1 - 2 * fmod(abs(index), 2);
        float2 copyCuv = 0.5 + local / RepeatScale.Compute();      // single machine: the copy reads the center of the composition
        float2 at = lerp(lerp(cuv, copyCuv, Repeat.Compute()), hit.Center / CompositionResolution, Pixelate.Compute());
        float4 color = SampleComposition(Texture0, at);            // one read: the place moves, not the color
        float v = ReadValue(color), r = Response.Compute();
        float k = Fill.Compute() * (r >= 0 ? 1 + (v - 1) * r : 1 + v * r);
        float d = Shape(local * 2 / max(k, 1e-4));
        float inside = 1 - smoothstep(1 - Softness.Compute(), 1 + Softness.Compute(), d);
        return lerp(Outside.Compute(), color, inside);
    }`
};
