// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // Holds the presets that ship with CMiX, keyed by the model type.
    public class FactoryPresets
    {
        // Each list is built on its first read.
        private readonly Dictionary<Type, Lazy<IReadOnlyList<Preset>>> _presets;
        private readonly ConcurrentDictionary<Type, IReadOnlyList<Preset>> _defaults;

        public FactoryPresets()
        {
            _presets = new Dictionary<Type, Lazy<IReadOnlyList<Preset>>>
            {
                [typeof(MosaicModel)] = new(MosaicPresets.All),
                [typeof(WaveModel)] = new(WavePresets.All),
                [typeof(LensModel)] = new(LensPresets.All),
                [typeof(PolarToCartesianModel)] = new(PolarToCartesianPresets.All),
                [typeof(CartesianToPolarModel)] = new(CartesianToPolarPresets.All),
                [typeof(GradientMapModel)] = new(GradientMapPresets.All),
                [typeof(ColorGradingModel)] = new(ColorGradingPresets.All),
                [typeof(TransformTextureModel)] = new(TransformTexturePresets.All),
                [typeof(DisplaceModel)] = new(DisplacePresets.All),
                [typeof(KaleidoscopeModel)] = new(KaleidoscopePresets.All),
                [typeof(EdgeModel)] = new(EdgePresets.All),
                [typeof(ThresholdModel)] = new(ThresholdPresets.All),
                [typeof(BlurModel)] = new(BlurPresets.All),
                [typeof(KuwaharaModel)] = new(KuwaharaPresets.All),
                [typeof(SetAlphaModel)] = new(SetAlphaPresets.All),
                [typeof(ShadowModel)] = new(ShadowPresets.All),
                [typeof(DitherModel)] = new(DitherPresets.All),
                [typeof(AsciiModel)] = new(AsciiPresets.All),
                [typeof(KeyingModel)] = new(KeyingPresets.All),
                [typeof(ConvertColorModel)] = new(ConvertColorPresets.All),
                [typeof(ToneMappingModel)] = new(ToneMappingPresets.All),
                [typeof(ToneMappingChannelModel)] = new(ToneMappingChannelPresets.All),
                [typeof(ToneMappingDragoModel)] = new(ToneMappingDragoPresets.All),
                [typeof(ToneMappingFilmicU2Model)] = new(ToneMappingFilmicU2Presets.All),
                [typeof(ColorMatrixModel)] = new(ColorMatrixPresets.All),
                [typeof(MapColor2DModel)] = new(MapColor2DPresets.All),
                [typeof(ColorEncoderLUTZModel)] = new(ColorEncoderLUTZPresets.All),
                [typeof(HatchFromTextureModel)] = new(HatchFromTexturePresets.All),
                [typeof(UndistortOpenCVModel)] = new(UndistortOpenCVPresets.All),
                [typeof(SpreadModel)] = new(SpreadPresets.All),
                [typeof(BlurNoiseModel)] = new(BlurNoisePresets.All),
                [typeof(MotionModel)] = new(MotionPresets.All),
                [typeof(KuwaharaSquareModel)] = new(KuwaharaSquarePresets.All),
                [typeof(ConvolutionModel)] = new(ConvolutionPresets.All),
                [typeof(SharpenModel)] = new(SharpenPresets.All),
                [typeof(NormalMapModel)] = new(NormalMapPresets.All),
            };
            _defaults = new ConcurrentDictionary<Type, IReadOnlyList<Preset>>();
        }

        public IReadOnlyCollection<Type> ModelTypesWithAList => _presets.Keys;

        public IReadOnlyList<Preset> For(Type modelType)
        {
            if (_presets.TryGetValue(modelType, out var presets))
                return presets.Value;
            // A concrete filter type with no list has one preset, its defaults, named after the filter.
            if (typeof(ITextureFilterModel).IsAssignableFrom(modelType) && !modelType.IsAbstract)
                return _defaults.GetOrAdd(modelType, DefaultPresets);
            return Array.Empty<Preset>();
        }

        private static IReadOnlyList<Preset> DefaultPresets(Type modelType)
        {
            var name = modelType.Name;
            if (name.EndsWith("Model", StringComparison.Ordinal))
                name = name.Substring(0, name.Length - "Model".Length);
            var model = (ITextureFilterModel)Activator.CreateInstance(modelType);
            return new[] { Preset.Named(name, model) };
        }
    }
}
