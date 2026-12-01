/* The data of the uber TextureFX pages: the every-file layer, the shared parts, the standard lists and the 35 uber shaders.
   uber-overview.html, uber-shared.html and uber-code.html read it. Change the data here only. */
var EVERY = { name: 'Every file', color: 'var(--Grey600)', pins: 'Transform, Sample Mode, Blend Mode, Mix, Compute Alpha',
    job: 'Each file moves its input, and blends its result with the original, in the same pass. Mix is one weight per pixel and per channel: a value or a mask texture. The CMiX card shows it as Opacity, Channels and Mask.',
    today: 'Today a move is one more Transform node and one more read. A mask needs a Blend node and one more pass.' };

var PARTS = {
    channel:  { mixin: 'ValueRead', name: 'Read', color: 'var(--CategoryComposable0)', pins: 'Read', job: 'Reads one value from a pixel: luma, a color channel, hue, saturation and the others.' },
    band:     { mixin: 'BandSelect', name: 'Band', color: 'var(--CategoryComposable1)', pins: 'Low, High, Softness', job: 'Selects a soft band of values. Low above High wraps, for hue.' },
    gradient: { mixin: 'GradientLookup', name: 'Gradient lookup', color: 'var(--CategoryComposable2)', pins: 'Gradient, Cycles, Phase', job: 'Turns a value into a color, from one gradient texture.' },
    color:    { mixin: 'ColorSpaceMath', name: 'Color math', color: 'var(--CategoryComposable3)', pins: 'no pins', job: 'sRGB encode and decode, Rec.709 luma, HSV, Oklab. The same color math in every file.' },
    shape:    { mixin: 'ShapeDistance', name: 'Shape', color: 'var(--CategoryComposable4)', pins: 'Sides, Star, Roundness, Aspect, Rotation', job: 'Any shape from numbers: square, circle, polygon, star, line.' },
    lattice:  { mixin: 'LatticeCells', name: 'Grid of cells', color: 'var(--CategoryComposable5)', pins: 'Size, Stagger, Row Height, Grid Rotation', job: 'Cuts the image into cells: square, hex, brick or any grid between.' },
    taps:     { mixin: 'KernelReduce', name: 'Kernel', color: 'var(--CategoryCamera)', pins: 'Radius, Samples, Reduce', job: 'Reads many pixels around one and makes one result: average, min or max.' },
    noise:    { mixin: 'NoiseHash', name: 'Noise', color: 'var(--CategoryLight)', pins: 'Seed, Time', job: 'Random values and noise that move in time.' },
    polar:    { mixin: 'PolarCoords', name: 'Center', color: 'var(--CategoryModifier)', pins: 'Center', job: 'An angle and a distance around one Center point.' },
    fader:    { mixin: 'FaderTwoInputs', name: 'Two inputs', color: 'var(--CategoryModulator)', pins: 'Fader', job: 'Goes from input A to input B.' }
};

var LISTS = {
    Read:        { values: 'Luma, Red, Green, Blue, Alpha, Hue, Saturation, Value, Lightness, Cyan, Magenta, Yellow, Black, Oklab L', count: 14,
                   today: 'AdjustementWeight of ColorGrading (19 values), the lists of SetAlpha (13), DisplaceChannel (15), Keying_Channel (6), Pulse, ValueMap. Six lists for one idea.' },
    'Blend Mode':  { values: 'the 41 modes of VL.Stride: Normal, Multiply, Screen, Overlay, Add, Difference, Hue, Color and the others', count: 41,
                   today: 'Only Blend and a few shaders, often as a plain number with no names.' },
    'Alpha Blend': { values: 'Normal, Multiply, Subtract, Screen, Add, Darken, Lighten, Difference', count: 8,
                   today: 'The Combine number of SetAlpha (6 values).' },
    'Color Space': { values: 'RGB, HSV, HSL, CMYK, Oklab', count: 5,
                   today: 'TransformColorSpace, DisplaceColorSpace, Common.ColorSpace: three lists for one idea.' },
    'Sample Mode': { values: 'Point, Linear, BSpline, CatmullRom', count: 4, today: 'ResizeInterpolationType of Transform only.' },
    Orientation: { values: 'Horizontal, Vertical', count: 2, today: 'The Horizontal and isHorizontal switches of Gradient, Slide, Morph, Mixer_Drip.' }
};

// parts: keys of PARTS. lists: keys of LISTS besides Blend Mode and Sample Mode, which every file has.
var FAMILIES = [
    ['Color', [
        ['Threshold', 'Threshold, Pulse, Shadows, Midtones, Highlights, Keying_Luma, Keying_Channel', ['channel', 'band', 'gradient', 'color'], ['Read'],
            ['any of the 14 Read values, not one fixed channel', 'a band that wraps: the reds of the hue circle', 'any colors from the Gradient', 'changes the alpha only: a key'], 'uber-range.html'],
        ['GradientMap', 'GradientMap, Wave_Display, TriColor, Colorize, MapColor, Colorama', ['channel', 'gradient', 'color'], ['Read'],
            ['Cycles: contour lines and bands', 'Phase turns any gradient, not only the Colorama spectrum', 'any of the 14 Read values'], 'uber-map.html'],
        ['SetAlpha', 'SetAlpha, UnPremultiply, Premultiply (new)', ['channel', 'color'], ['Read', 'Alpha Blend'],
            ['8 Alpha Blend modes: cut a hole, join two mattes', 'Premultiply as a number: -1, 0, 1 and between', 'alpha from any channel of any texture'], 'uber-alpha.html'],
        ['Keying', 'Keying_Chroma, ThresholdDiscard', ['band', 'color'], [],
            ['Luma Weight: from color only to brightness only', 'keep one color and remove the rest', 'a soft edge that never makes the key color half transparent'], 'uber-key.html'],
        ['ColorGrading', 'ColorGrading, HSCB, Vibrance, Levels, Bias, Clamp, Invert', ['color'], [],
            ['all steps in one pass, in a fixed order', 'Lift, Gamma and Gain as colors', 'Exposure in linear light, the rest perceptual', 'Invert as an amount'], 'uber-grade.html'],
        ['Quantize', 'Posterize, Quantize, Dither, NoiseDithering', ['color', 'noise'], ['Color Space'],
            ['Bias: from floor to round to ceil', 'Dither Noise: from Bayer to noise and between', 'Offset moves both dither patterns']],
        ['ColorMatrix', 'ColorMatrix, TransformColor', ['color'], ['Color Space'], ['Oklab as a color space']],
        ['ConvertColor', 'ConvertColor, ConvertColorSpace', ['color'], [], ['one list of conversions']],
        ['ToneMapping', 'Reinhard, Reinhard_Modified, Exponential, Logarithmic', ['color'], [], ['Reinhard is Modified with a high White Level']],
        ['ToneMappingChannel', 'ToneMapping_Linear, ToneMapping_Filmic_ALU', ['color'], [], ['the same Exposure and Max Value']]
    ]],
    ['Cell', [
        ['Mosaic', 'Tiles, Dots, Halftone (5), LumaDots, ThermalPrinter, CrossStitch, Crochet, Hexagonize, OldGlass, Hatch (4), Mosaic', ['channel', 'shape', 'lattice'], ['Read'],
            ['any polygon: Sides 3, 5, 6, 8', 'stars, rounded shapes, lines, ellipses', 'shape rotation and aspect', 'brick, hex and every grid between: Stagger, Row Height', 'Grid Rotation', 'Size By any channel, and inverted', 'Pixelate: from each pixel to one color per cell', 'Repeat: each cell shows a copy of the image, as the old Mosaic', 'Mirror: every second copy is flipped'], 'uber-cell.html'],
        ['Glyph', 'ASCII, Halftone (textured)', ['channel', 'lattice'], ['Read'], ['Colorize: from gray to cell color']]
    ]],
    ['Warp', [
        ['Transform', 'Transform, TransformSRT, Translate, Rotate, Scale, AddonCrop', [], [], ['not needed after another uber shader: every file has Transform']],
        ['Warp_Radial', 'Twirl, Magnify, PolarToCartesian, Muffy', ['polar'], [], ['twirl, magnify, polar and rings together, around one Center']],
        ['Displace', 'Displace, Displace_Normal, Displace_Height, DisplaceWarp, DistortFlow, DisplaceChannel, ShiftRGB, Anaglyph', ['channel', 'taps'], ['Read'],
            ['all displace sources at once, each with its amount']],
        ['Warp_Wave', 'Wave_Warp, DistortSin', ['noise'], [], ['Sharpness: from sine to square', 'Skew: from triangle to saw', 'Noise on the wave']]
    ]],
    ['Blur and kernel', [
        ['Blur', 'AddonBlur (3 passes), BlurNoMips, BlurMips, BlurMax (3 passes), Dilate, Erode', ['taps'], [], ['Reduce: from min to average to max and between']],
        ['Blur_Path', 'BlurDirectional, BlurRadial, Blur_Radial_3D, Glow_Radial, BarrelBlurChroma, BlurFlow, Blur_Noise', ['taps', 'noise', 'polar'], [],
            ['direction, zoom, spin, barrel, flow and noise together']],
        ['Spread', 'CircleSpread, LinearSpread, RandomSpread', ['taps', 'noise', 'polar'], [], ['Curve: from line to circle', 'Jitter: from even to random']],
        ['Edge', 'Edge, Charcoal', ['gradient', 'taps'], [], ['any colors from the Gradient']],
        ['Convolution', 'Convolution, HighPass', ['taps'], [], ['HighPass is a preset of Convolution']],
        ['Sharpen', 'Sharpen, UnsharpMask', ['color', 'taps'], [], ['one set of pins']],
        ['NormalMap', 'NormalMap, NormalGlow', ['taps'], [], ['one set of pins']],
        ['Kuwahara', 'Kuwahara, Kuwahara_Papari, Kuwahara_PolynomalWeighting', ['taps'], [], ['Sectors: any number', 'Sharpness']]
    ]],
    ['Generator', [
        ['Noise', 'Noise, Grain_Source', ['gradient', 'noise'], [], ['any colors from the Gradient', 'moves with Transform', 'Grain as a noise type, with Scale and Offset']],
        ['Fbm', 'Lava, BubbleNoise', ['gradient', 'noise'], [], ['Octaves as a number']],
        ['Voronoi', 'Voronoi_Border, Voronoi_Dots, Voronoi_Inside', ['gradient', 'lattice', 'noise'], [], ['Edge: from point to border and between']],
        ['Grid', 'Square, Hex', ['gradient', 'shape', 'lattice'], [], ['brick and every grid between', 'any shape in the cells']],
        ['Gradient', 'Gradient, AddonHalo, AddonHalo_Gradient', ['gradient', 'polar'], ['Orientation'], ['Radial: from linear to ring and between']],
        ['Rectangle', 'Rectangle_Glow, Pillow', ['gradient', 'shape'], [], ['any shape, not only a rectangle']]
    ]],
    ['Mixer', [
        ['Blend', 'Blend, Lerp', ['fader'], [], ['one node for both']],
        ['Wipe', 'Blind, Circle_Reveal, Dissolve', ['fader', 'band', 'shape', 'noise'], ['Orientation'], ['any generator as the wipe shape']],
        ['Mixer_Radial', 'Ripple, BandedSwirl', ['fader', 'polar'], [], ['a number from one formula to the other']],
        ['Mixer_Chromatic', 'FlyEye, Wave_Scrawler', ['fader'], [], ['a number from one formula to the other']],
        ['Mixer_Drip', 'DropFade, Leaking', ['fader', 'noise'], ['Orientation'], ['a number from one formula to the other']]
    ]]
];

// One object per uber shader, in the order of the families.
var UBER_SHADERS = [];
FAMILIES.forEach(function (f) { f[1].forEach(function (s) { UBER_SHADERS.push({ family: f[0], name: s[0], old: s[1], parts: s[2], lists: s[3], gains: s[4], page: s[5] }); }); });
