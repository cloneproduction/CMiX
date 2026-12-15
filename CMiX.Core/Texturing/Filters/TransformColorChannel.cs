// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class TransformColorChannel : TextureFilterBase
    {
        public TransformColorChannel(PartFactory parts) : base(parts)
        {
            Space = parts.Value<ColorSpace>().Labeled(nameof(Space));
            Transform0 = parts.Make<Transform2D>();
            Transform1 = parts.Make<Transform2D>();
            Transform2 = parts.Make<Transform2D>();
            Transform3 = parts.Make<Transform2D>();
        }

        public override void FromModel(IControlModel model)
        {
            foreach (var transform in new[] { Transform0, Transform1, Transform2, Transform3 })
                Modulators.AddOutsidePins(transform.Modulatables);
            base.FromModel(model);
        }

        public GenericValue<ColorSpace> Space { get; set; }

        // Each transform moves the read of one component of Space. Transform3 moves the alpha, or the black in CMYK.
        public Transform2D Transform0 { get; set; }
        public Transform2D Transform1 { get; set; }
        public Transform2D Transform2 { get; set; }
        public Transform2D Transform3 { get; set; }

        [ObservableProperty]
        private bool transform0IsExpanded;

        [ObservableProperty]
        private bool transform1IsExpanded;

        [ObservableProperty]
        private bool transform2IsExpanded;

        [ObservableProperty]
        private bool transform3IsExpanded;
    }
}
