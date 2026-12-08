// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // Holds the presets that ship with CMiX, keyed by the model type.
    public class FactoryPresets
    {
        private readonly Dictionary<Type, IReadOnlyList<Preset>> _presets;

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
                [typeof(ShiftRGBModel)] = ShiftRGBPresets.All(),
                [typeof(LEDPanelModel)] = LEDPanelPresets.All(),
                [typeof(ShadowModel)] = ShadowPresets.All(),
                [typeof(DitherModel)] = DitherPresets.All(),
                [typeof(AsciiModel)] = AsciiPresets.All(),
                [typeof(KeyingModel)] = KeyingPresets.All(),
                [typeof(ConvertColorModel)] = ConvertColorPresets.All(),
                [typeof(ConvertColorSpaceModel)] = ConvertColorSpacePresets.All(),
                [typeof(ToneMappingModel)] = ToneMappingPresets.All(),
                [typeof(ToneMappingChannelModel)] = ToneMappingChannelPresets.All(),
                [typeof(ToneMappingDragoModel)] = ToneMappingDragoPresets.All(),
                [typeof(ToneMappingFilmicU2Model)] = ToneMappingFilmicU2Presets.All(),
                [typeof(PhotoFilmModel)] = PhotoFilmPresets.All(),
                [typeof(LomographModel)] = LomographPresets.All(),
                [typeof(ColorWaveShaperModel)] = ColorWaveShaperPresets.All(),
                [typeof(SiftHSVModel)] = SiftHSVPresets.All(),
                [typeof(ColorMatrixModel)] = ColorMatrixPresets.All(),
                [typeof(MapColor2DModel)] = MapColor2DPresets.All(),
                [typeof(ScanlineModel)] = ScanlinePresets.All(),
                [typeof(TransformColorChannelModel)] = TransformColorChannelPresets.All(),
                [typeof(GrainModel)] = GrainPresets.All(),
                [typeof(ColorEncoderLUTZModel)] = ColorEncoderLUTZPresets.All(),
                [typeof(BackgroundSubtractionModel)] = BackgroundSubtractionPresets.All(),
                [typeof(HatchFromTextureModel)] = HatchFromTexturePresets.All(),
                [typeof(MirrorModel)] = MirrorPresets.All(),
                [typeof(TunnelsModel)] = TunnelsPresets.All(),
                [typeof(MuffyModel)] = MuffyPresets.All(),
                [typeof(UndistortOpenCVModel)] = UndistortOpenCVPresets.All(),
                [typeof(DrosteModel)] = DrostePresets.All(),
                [typeof(LegoModel)] = LegoPresets.All(),
                [typeof(CRTModel)] = CRTPresets.All(),
                [typeof(AnaglyphModel)] = AnaglyphPresets.All(),
                [typeof(SpreadModel)] = SpreadPresets.All(),
                [typeof(BlurGlowModel)] = BlurGlowPresets.All(),
                [typeof(BlurNoiseModel)] = BlurNoisePresets.All(),
                [typeof(BarrelBlurChromaModel)] = BarrelBlurChromaPresets.All(),
                [typeof(MotionModel)] = MotionPresets.All(),
                [typeof(KuwaharaSquareModel)] = KuwaharaSquarePresets.All(),
                [typeof(RemoveGrainModel)] = RemoveGrainPresets.All(),
                [typeof(ConvolutionModel)] = ConvolutionPresets.All(),
                [typeof(SharpenModel)] = SharpenPresets.All(),
                [typeof(NormalMapModel)] = NormalMapPresets.All(),
                [typeof(EmbossModel)] = EmbossPresets.All(),
                [typeof(MetallicaModel)] = MetallicaPresets.All(),
                [typeof(FrostModel)] = FrostPresets.All(),
                [typeof(CartoonModel)] = CartoonPresets.All(),
            };
        }

        public IReadOnlyCollection<Type> ModelTypes => _presets.Keys;

        public IReadOnlyList<Preset> For(Type modelType)
        {
            if (_presets.TryGetValue(modelType, out var presets))
                return presets;
            return Array.Empty<Preset>();
        }
    }
}
