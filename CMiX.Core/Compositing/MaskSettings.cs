// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Texturing;

namespace CMiX.Core.Compositing
{
    public class MaskSettings : ControlBase, IMaskable
    {
        public MaskSettings(GenericValue<bool> isMask,
                            GenericValue<MaskChannel> maskChannel,
                            GenericValue<MaskMode> maskMode,
                            GenericValue<bool> invert)
        {
            IsMask = isMask;
            MaskChannel = maskChannel;
            MaskMode = maskMode;
            Invert = invert;
        }

        public GenericValue<bool> Invert { get; set; }
        public GenericValue<bool> IsMask { get; set; }
        public GenericValue<MaskMode> MaskMode { get; set; }
        public GenericValue<MaskChannel> MaskChannel { get; set; }
    }
}
