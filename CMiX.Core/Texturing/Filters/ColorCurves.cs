// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Undo;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class ColorCurves : TextureFilterBase
    {
        private readonly TransactionManager _transactions;

        public ColorCurves(PartFactory parts, TransactionManager transactions) : base(parts)
        {
            _transactions = transactions;

            Master = parts.Value<Curve>().Labeled(nameof(Master));
            Red = parts.Value<Curve>().Labeled(nameof(Red));
            Green = parts.Value<Curve>().Labeled(nameof(Green));
            Blue = parts.Value<Curve>().Labeled(nameof(Blue));
            Alpha = parts.Value<Curve>().Labeled(nameof(Alpha));
        }

        public GenericValue<Curve> Master { get; set; }
        public GenericValue<Curve> Red { get; set; }
        public GenericValue<Curve> Green { get; set; }
        public GenericValue<Curve> Blue { get; set; }
        public GenericValue<Curve> Alpha { get; set; }

        // The channel that the view edits. It is view state: it makes no undo step and no message, and the project does not keep it.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SelectedCurve))]
        private ColorCurvesChannel channel;

        // The curve of Channel. It is a second path to one of the five values.
        public GenericValue<Curve> SelectedCurve => CurveOf(Channel);

        public GenericValue<Curve> CurveOf(ColorCurvesChannel curveChannel)
        {
            switch (curveChannel)
            {
                case ColorCurvesChannel.Red:
                    return Red;
                case ColorCurvesChannel.Green:
                    return Green;
                case ColorCurvesChannel.Blue:
                    return Blue;
                case ColorCurvesChannel.Alpha:
                    return Alpha;
                default:
                    return Master;
            }
        }

        // Resets the five curves as one undo step.
        [RelayCommand]
        private void ResetAll()
        {
            using (_transactions.Begin())
            {
                Master.Reset();
                Red.Reset();
                Green.Reset();
                Blue.Reset();
                Alpha.Reset();
            }
        }
    }
}
