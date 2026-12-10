// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.BaseControls
{
    public class DirectionXYZ : ControlBase
    {
        public DirectionXYZ(GenericValue<bool> directionX, 
                            GenericValue<bool> directionY, 
                            GenericValue<bool> directionZ)
        {
            DirectionX = directionX;
            DirectionY = directionY;
            DirectionZ = directionZ;
        }

        public GenericValue<bool> DirectionX { get; set; }
        public GenericValue<bool> DirectionY { get; set; }
        public GenericValue<bool> DirectionZ { get; set; }
    }
}
