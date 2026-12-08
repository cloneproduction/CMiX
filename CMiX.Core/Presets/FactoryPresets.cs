// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // Holds the presets that ship with CMiX, keyed by the model type.
    public class FactoryPresets
    {
        private readonly Dictionary<Type, IReadOnlyList<Preset>> _presets;
        private readonly ConcurrentDictionary<Type, IReadOnlyList<Preset>> _defaults;

        public FactoryPresets()
        {
            _presets = new Dictionary<Type, IReadOnlyList<Preset>>
            {
                [typeof(MosaicModel)] = MosaicPresets.All(),
                [typeof(WaveModel)] = WavePresets.All(),
                [typeof(LensModel)] = LensPresets.All(),
                [typeof(PolarToCartesianModel)] = PolarToCartesianPresets.All(),
                [typeof(CartesianToPolarModel)] = CartesianToPolarPresets.All(),
                [typeof(GradientMapModel)] = GradientMapPresets.All(),
                [typeof(ColorGradingModel)] = ColorGradingPresets.All(),
                [typeof(TransformTextureModel)] = TransformTexturePresets.All(),
                [typeof(DisplaceModel)] = DisplacePresets.All(),
                [typeof(KaleidoscopeModel)] = KaleidoscopePresets.All(),
                [typeof(EdgeModel)] = EdgePresets.All(),
                [typeof(ThresholdModel)] = ThresholdPresets.All(),
                [typeof(BlurModel)] = BlurPresets.All(),
                [typeof(KuwaharaModel)] = KuwaharaPresets.All(),
                [typeof(SetAlphaModel)] = SetAlphaPresets.All(),
                [typeof(ShadowModel)] = ShadowPresets.All(),
                [typeof(DitherModel)] = DitherPresets.All(),
                [typeof(AsciiModel)] = AsciiPresets.All(),
                [typeof(KeyingModel)] = KeyingPresets.All(),
                [typeof(ConvertColorModel)] = ConvertColorPresets.All(),
                [typeof(ToneMappingModel)] = ToneMappingPresets.All(),
                [typeof(ToneMappingChannelModel)] = ToneMappingChannelPresets.All(),
                [typeof(ToneMappingDragoModel)] = ToneMappingDragoPresets.All(),
                [typeof(ToneMappingFilmicU2Model)] = ToneMappingFilmicU2Presets.All(),
                [typeof(ColorMatrixModel)] = ColorMatrixPresets.All(),
                [typeof(MapColor2DModel)] = MapColor2DPresets.All(),
                [typeof(ColorEncoderLUTZModel)] = ColorEncoderLUTZPresets.All(),
                [typeof(HatchFromTextureModel)] = HatchFromTexturePresets.All(),
                [typeof(UndistortOpenCVModel)] = UndistortOpenCVPresets.All(),
                [typeof(SpreadModel)] = SpreadPresets.All(),
                [typeof(BlurNoiseModel)] = BlurNoisePresets.All(),
                [typeof(MotionModel)] = MotionPresets.All(),
                [typeof(KuwaharaSquareModel)] = KuwaharaSquarePresets.All(),
                [typeof(ConvolutionModel)] = ConvolutionPresets.All(),
                [typeof(SharpenModel)] = SharpenPresets.All(),
                [typeof(NormalMapModel)] = NormalMapPresets.All(),
            };
            _defaults = new ConcurrentDictionary<Type, IReadOnlyList<Preset>>();
        }

        public IReadOnlyCollection<Type> ModelTypes => _presets.Keys;

        public IReadOnlyList<Preset> For(Type modelType)
        {
            if (_presets.TryGetValue(modelType, out var presets))
                return presets;
            // A filter type with no list has one preset, its defaults, named after the filter.
            if (typeof(ITextureFilterModel).IsAssignableFrom(modelType))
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
