// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Compositing
{
    // A value that is also an item of a palette, so it takes its name, hidden and solo itself.
    public class Color : GenericValue<string>, IPrefab
    {
        public Color(IValueSync sync,
                     ControlRegistry registry,
                     GenericValue<string> name,
                     GenericValue<bool> hidden,
                     GenericValue<bool> solo)
            : base(sync, registry)
        {
            Name = name;
            Hidden = hidden;
            Solo = solo;
            Solo.IsMomentary = true;
        }

        public GenericValue<string> Name { get; }
        public GenericValue<bool> Hidden { get; }
        public GenericValue<bool> Solo { get; }

        public override IControlModel ToModel() => ModelMapper.Save(this);

        public override void FromModel(IControlModel model) => ModelMapper.Load(this, model);
    }
}
