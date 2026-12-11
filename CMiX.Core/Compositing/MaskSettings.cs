// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Texturing;

namespace CMiX.Core.Compositing
{
    public class MaskSettings : ControlBase
    {
        public MaskSettings(PartFactory parts)
        {
            IsMask = parts.Value<bool>();
            MaskChannel = parts.Value<MaskChannel>();
            MaskMode = parts.Value<MaskMode>();
            Invert = parts.Value<bool>();
        }

        public GenericValue<bool> Invert { get; set; }
        public GenericValue<bool> IsMask { get; set; }
        public GenericValue<MaskMode> MaskMode { get; set; }
        public GenericValue<MaskChannel> MaskChannel { get; set; }
    }
}
