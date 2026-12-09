// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class UndistortOpenCV : TextureFilterBase
    {
        public UndistortOpenCV(PrefabService prefabService,
                               ModulatableVector2 focalLength,
                               ModulatableVector2 opticalCenter,
                               ModulatableVector3 radialCoefficients,
                               ModulatableVector2 tangentialCoefficients,
                               GenericValue<PixelCenter> pixelCenter,
                               Blend blend,
                               Transform2D transform2D,
                               GenericValue<SampleMode> sampleMode,
                               SamplerState samplerState,
                               ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            FocalLength = focalLength;
            OpticalCenter = opticalCenter;
            RadialCoefficients = radialCoefficients;
            TangentialCoefficients = tangentialCoefficients;
            PixelCenter = pixelCenter;
            Bindables = new List<ModulatableValue<float>>
            {
                focalLength.X, focalLength.Y,
                opticalCenter.X, opticalCenter.Y,
                radialCoefficients.X, radialCoefficients.Y, radialCoefficients.Z,
                tangentialCoefficients.X, tangentialCoefficients.Y
            };
            Integers = new() { new EnumPin<PixelCenter>(PixelCenter.Labeled(nameof(PixelCenter))) };
            FocalLength.Labeled(nameof(FocalLength));
            OpticalCenter.Labeled(nameof(OpticalCenter));
            RadialCoefficients.Labeled(nameof(RadialCoefficients));
            TangentialCoefficients.Labeled(nameof(TangentialCoefficients));
        }

        public ModulatableVector2 FocalLength { get; }
        public ModulatableVector2 OpticalCenter { get; }
        public ModulatableVector3 RadialCoefficients { get; }
        public ModulatableVector2 TangentialCoefficients { get; }
        public GenericValue<PixelCenter> PixelCenter { get; set; }

        public override IControlModel ToModel()
        {
            var model = new UndistortOpenCVModel
            {
                FocalLength = (ModulatableVector2Model)FocalLength.ToModel(),
                OpticalCenter = (ModulatableVector2Model)OpticalCenter.ToModel(),
                RadialCoefficients = (ModulatableVector3Model)RadialCoefficients.ToModel(),
                TangentialCoefficients = (ModulatableVector2Model)TangentialCoefficients.ToModel(),
                PixelCenter = (GenericValueModel<PixelCenter>)PixelCenter.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (UndistortOpenCVModel)model;
            LoadBaseModel(m);
            FocalLength.FromModel(m.FocalLength);
            OpticalCenter.FromModel(m.OpticalCenter);
            RadialCoefficients.FromModel(m.RadialCoefficients);
            TangentialCoefficients.FromModel(m.TangentialCoefficients);
            PixelCenter.FromModel(m.PixelCenter);
        }
    }
}
