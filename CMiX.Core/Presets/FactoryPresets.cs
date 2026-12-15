// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Presets
{
    // Holds the presets that ship with CMiX, keyed by the model type.
    public class FactoryPresets
    {
        // The shader types with a list of their own.
        private static readonly Dictionary<Type, Func<IReadOnlyList<Preset>>> Lists = new()
        {
            [typeof(MosaicModel)] = MosaicPresets.All,
            [typeof(WaveModel)] = WavePresets.All,
            [typeof(LensModel)] = LensPresets.All,
            [typeof(PolarToCartesianModel)] = PolarToCartesianPresets.All,
            [typeof(CartesianToPolarModel)] = CartesianToPolarPresets.All,
            [typeof(GradientMapModel)] = GradientMapPresets.All,
            [typeof(ColorCurvesModel)] = ColorCurvesPresets.All,
            [typeof(ColorGradingModel)] = ColorGradingPresets.All,
            [typeof(TransformTextureModel)] = TransformTexturePresets.All,
            [typeof(DisplaceModel)] = DisplacePresets.All,
            [typeof(KaleidoscopeModel)] = KaleidoscopePresets.All,
            [typeof(EdgeModel)] = EdgePresets.All,
            [typeof(ThresholdModel)] = ThresholdPresets.All,
            [typeof(BlurModel)] = BlurPresets.All,
            [typeof(KuwaharaModel)] = KuwaharaPresets.All,
            [typeof(SetAlphaModel)] = SetAlphaPresets.All,
            [typeof(ShadowModel)] = ShadowPresets.All,
            [typeof(HeightShadowsModel)] = HeightShadowsPresets.All,
            [typeof(DitherModel)] = DitherPresets.All,
            [typeof(AsciiModel)] = AsciiPresets.All,
            [typeof(KeyingModel)] = KeyingPresets.All,
            [typeof(ConvertColorModel)] = ConvertColorPresets.All,
            [typeof(ToneMappingModel)] = ToneMappingPresets.All,
            [typeof(ToneMappingChannelModel)] = ToneMappingChannelPresets.All,
            [typeof(ToneMappingDragoModel)] = ToneMappingDragoPresets.All,
            [typeof(ToneMappingFilmicU2Model)] = ToneMappingFilmicU2Presets.All,
            [typeof(ColorMatrixModel)] = ColorMatrixPresets.All,
            [typeof(MapColor2DModel)] = MapColor2DPresets.All,
            [typeof(ColorEncoderLUTZModel)] = ColorEncoderLUTZPresets.All,
            [typeof(HatchFromTextureModel)] = HatchFromTexturePresets.All,
            [typeof(UndistortOpenCVModel)] = UndistortOpenCVPresets.All,
            [typeof(SpreadingModel)] = SpreadingPresets.All,
            [typeof(BlurNoiseModel)] = BlurNoisePresets.All,
            [typeof(MotionModel)] = MotionPresets.All,
            [typeof(KuwaharaSquareModel)] = KuwaharaSquarePresets.All,
            [typeof(ConvolutionModel)] = ConvolutionPresets.All,
            [typeof(SharpenModel)] = SharpenPresets.All,
            [typeof(NormalMapModel)] = NormalMapPresets.All,
            [typeof(NoiseModel)] = NoisePresets.All,
            [typeof(FbmModel)] = FbmPresets.All,
            [typeof(VoronoiModel)] = VoronoiPresets.All,
            [typeof(WhiteNoiseModel)] = WhiteNoisePresets.All,
            [typeof(ElectricityModel)] = ElectricityPresets.All,
            [typeof(MandelbrotModel)] = MandelbrotPresets.All,
            [typeof(SolidColorModel)] = SolidColorPresets.All,
            [typeof(RectangleModel)] = RectanglePresets.All,
            [typeof(GradientModel)] = GradientPresets.All,
            [typeof(GridPatternModel)] = GridPatternPresets.All,
        };

        // Each list is built on its first read.
        private readonly ConcurrentDictionary<Type, IReadOnlyList<Preset>> _presets = new();

        // Every shader type has at least one preset.
        public IReadOnlyList<Preset> For(Type modelType) => _presets.GetOrAdd(modelType, Build);

        private static IReadOnlyList<Preset> Build(Type modelType)
        {
            if (Lists.TryGetValue(modelType, out var list))
                return list();

            return DefaultPresets(modelType);
        }

        // One preset with the defaults of the shader, named after it.
        private static IReadOnlyList<Preset> DefaultPresets(Type modelType)
        {
            var name = modelType.Name;
            if (name.EndsWith("Model", StringComparison.Ordinal))
                name = name.Substring(0, name.Length - "Model".Length);
            var model = (TextureShaderModel)Activator.CreateInstance(modelType);
            return new[] { Preset.Named(name, model) };
        }
    }
}
