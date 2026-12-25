// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Filters;

// The values that every ToneMapping filter holds. Each filter lists them in the order of its own shader pins.
[FilterCategory(FilterCategory.Color)]
public abstract class ToneMappingBase : TextureFilterBase
{
    protected ToneMappingBase(PartFactory parts) : base(parts)
    {
        Exposure = parts.Modulatable<float>().Labeled(nameof(Exposure));
        KeyValue = parts.Modulatable<float>().Labeled(nameof(KeyValue));
        AverageLuminance = parts.Modulatable<float>().Labeled(nameof(AverageLuminance));
        MaxValue = parts.Modulatable<float>().Labeled(nameof(MaxValue));
        Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
    }

    public ModulatableValue<float> Exposure { get; }
    public ModulatableValue<float> KeyValue { get; }
    public ModulatableValue<float> AverageLuminance { get; }
    public ModulatableValue<float> MaxValue { get; }
    public ModulatableValue<float> Amount { get; }
}
