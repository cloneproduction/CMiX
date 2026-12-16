// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class Dither : TextureFilterBase, IHasParts
    {
        public Dither(PartFactory parts) : base(parts)
        {
            Levels = parts.Modulatable<float>().Labeled(nameof(Levels));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            DitherAmount = parts.Modulatable<float>().Labeled(nameof(DitherAmount));
            DitherNoise = parts.Modulatable<float>().Labeled(nameof(DitherNoise));
            Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));

            // The order of the shader pins.
            Bindables = new() { Levels, Bias, DitherAmount, DitherNoise, Size, Softness, Offset.X, Offset.Y };
        }

        public ModulatableValue<float> Levels { get; }
        public ModulatableValue<float> Bias { get; }
        // The pin Dither has the name of the type, so the property carries one more word.
        public ModulatableValue<float> DitherAmount { get; }
        public ModulatableValue<float> DitherNoise { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableVector2 Offset { get; }
        public ModulatableValue<float> Size { get; }

        IEnumerable<ControlPart> IHasParts.Parts => new[] { new ControlPart(nameof(DitherModel.Dither), DitherAmount) };

        public override IControlModel ToModel() => (DitherModel)base.ToModel() with
        {
            Dither = (ModulatableValueModel<float>)DitherAmount.ToModel()
        };

        public override void FromModel(IControlModel model)
        {
            base.FromModel(model);
            LoadDither(model);
        }

        public override void ApplyFrom(IControlModel model)
        {
            base.ApplyFrom(model);
            LoadDither(model);
        }

        private void LoadDither(IControlModel model) => DitherAmount.FromModel(((DitherModel)model).Dither);
    }
}
