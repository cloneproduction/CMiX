// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ColorMatrix: the old ColorMatrix, TransformColor and the 16 modes of the old Invert.
    public static class ColorMatrixPresets
    {
        private const float Third = 1f / 3f;

        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("ColorMatrix", new ColorMatrixModel()),
            Factory("TransformColor", new ColorMatrixModel { Clip = NoClip() }),
            Factory("Invert RGB", new ColorMatrixModel
            {
                Row0 = Row(-1f, 0f, 0f, 0f), Row1 = Row(0f, -1f, 0f, 0f), Row2 = Row(0f, 0f, -1f, 0f),
                Offset = Row(1f, 1f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Red", new ColorMatrixModel
            {
                Row0 = Row(-1f, 0f, 0f, 0f), Offset = Row(1f, 0f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Green", new ColorMatrixModel
            {
                Row1 = Row(0f, -1f, 0f, 0f), Offset = Row(0f, 1f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Blue", new ColorMatrixModel
            {
                Row2 = Row(0f, 0f, -1f, 0f), Offset = Row(0f, 0f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Red Green", new ColorMatrixModel
            {
                Row0 = Row(-1f, 0f, 0f, 0f), Row1 = Row(0f, -1f, 0f, 0f), Offset = Row(1f, 1f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Red Blue", new ColorMatrixModel
            {
                Row0 = Row(-1f, 0f, 0f, 0f), Row2 = Row(0f, 0f, -1f, 0f), Offset = Row(1f, 0f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Green Blue", new ColorMatrixModel
            {
                Row1 = Row(0f, -1f, 0f, 0f), Row2 = Row(0f, 0f, -1f, 0f), Offset = Row(0f, 1f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Value", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSV), Row2 = Row(0f, 0f, -1f, 0f), Offset = Row(0f, 0f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Lightness", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSL), Row2 = Row(0f, 0f, -1f, 0f), Offset = Row(0f, 0f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Saturation", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSL), Row1 = Row(0f, -1f, 0f, 0f), Offset = Row(0f, 1f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Hue", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.HSV), Offset = Row(0.5f, 0f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("RGB Shift", new ColorMatrixModel
            {
                Row0 = Row(Third, -2f * Third, -2f * Third, 0f),
                Row1 = Row(-2f * Third, Third, -2f * Third, 0f),
                Row2 = Row(-2f * Third, -2f * Third, Third, 0f),
                Offset = Row(1f, 1f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Cyan", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Row0 = Row(-1f, 0f, 0f, 0f), Offset = Row(1f, 0f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Magenta", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Row1 = Row(0f, -1f, 0f, 0f), Offset = Row(0f, 1f, 0f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Yellow", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Row2 = Row(0f, 0f, -1f, 0f), Offset = Row(0f, 0f, 1f, 0f), Clip = NoClip(),
            }),
            Factory("Invert Black", new ColorMatrixModel
            {
                Space = SpaceOf(ColorSpace.CMYK), Row3 = Row(0f, 0f, 0f, -1f), Offset = Row(0f, 0f, 0f, 1f), Clip = NoClip(),
            }),
        };

        private static ModulatableVector4Model Row(float x, float y, float z, float w) =>
            ModulatableVector4Model.Of(x, y, z, w);

        private static GenericValueModel<ColorSpace> SpaceOf(ColorSpace value) => new(value);

        private static ModulatableValueModel<float> NoClip() => ModulatableValueModel<float>.Of("Clip", 0f);

        private static Preset Factory(string name, ColorMatrixModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
