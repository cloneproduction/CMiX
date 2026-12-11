// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Emboss : TextureFilterBase
    {
        public Emboss(PartFactory parts) : base(parts)
        {
            HeightMapSelector = parts.Make<PrefabManager>();
            HeightSpace = parts.Value<TextureSpace>().Labeled(nameof(HeightSpace));
            HeightRead = parts.Value<Read>().Labeled(nameof(HeightRead));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Colored = parts.Modulatable<float>().Labeled(nameof(Colored));
            Direction = parts.Make<ModulatableVector3>().Labeled(nameof(Direction));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Sharpness = parts.Modulatable<float>().Labeled(nameof(Sharpness));

            // The order of the shader pins.
            Bindables = new() { Amount, Colored, Radius, Mip, Sharpness, Direction.X, Direction.Y, Direction.Z };

            RefuseLoops();
        }

        // The height map, Input 2 of the node. The input gives the height when it is empty.
        public PrefabManager HeightMapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { HeightMapSelector };

        public GenericValue<TextureSpace> HeightSpace { get; set; }
        public GenericValue<Read> HeightRead { get; set; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Colored { get; }
        public ModulatableVector3 Direction { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Sharpness { get; }

        [ObservableProperty]
        private bool heightIsExpanded;
    }
}
