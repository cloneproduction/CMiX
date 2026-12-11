// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Tunnels : TextureFilterBase
    {
        public Tunnels(PartFactory parts) : base(parts)
        {
            Kind = parts.Value<TunnelKind>().Labeled(nameof(Kind));
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Distance = parts.Modulatable<float>().Labeled(nameof(Distance));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
            Offset = parts.Modulatable<float>().Labeled(nameof(Offset));
            FogDistance = parts.Modulatable<float>().Labeled(nameof(FogDistance));
            FogColor = parts.Value<string>().Labeled(nameof(FogColor));

            // The order of the shader pins.
            Bindables = new() { Amount, Angle, Distance, Phase, Offset, FogDistance, Center.X, Center.Y };
            Colors = new() { FogColor };
        }

        public GenericValue<TunnelKind> Kind { get; set; }
        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Distance { get; }
        public ModulatableValue<float> Phase { get; }
        public ModulatableValue<float> Offset { get; }
        public ModulatableValue<float> FogDistance { get; }
        public GenericValue<string> FogColor { get; set; }

        [ObservableProperty]
        private bool fogIsExpanded;
    }
}
