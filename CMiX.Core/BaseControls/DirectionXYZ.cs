// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.BaseControls
{
    public class DirectionXYZ : ControlBase
    {
        public DirectionXYZ(PartFactory parts)
        {
            DirectionX = parts.Value<bool>();
            DirectionY = parts.Value<bool>();
            DirectionZ = parts.Value<bool>();
        }

        public GenericValue<bool> DirectionX { get; set; }
        public GenericValue<bool> DirectionY { get; set; }
        public GenericValue<bool> DirectionZ { get; set; }
    }
}
