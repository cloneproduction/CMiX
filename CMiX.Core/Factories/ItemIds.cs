// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Factories
{
    // Gives every part of an item its ID, and every list in it its owner. The ID comes from the ID of the owner and the name of the part, so each peer computes the same one.
    public static class ItemIds
    {
        public static void Assign(IControl item) => AssignParts(item, item);

        private static void AssignParts(IControl control, IControl item)
        {
            foreach (var part in PartsOf(control))
            {
                part.Control.ID = DerivedId.Of(control.ID, part.Name);

                // A list gives its hide value an ID itself. Each item of a list has its own ID.
                if (part.Control is PrefabManager list)
                    list.Collection.Owner = item;
                else
                    AssignParts(part.Control, item);
            }
        }

        private static IEnumerable<ControlPart> PartsOf(IControl control)
        {
            var parts = ModelMapper.PartsOf(control);
            return control is IHasParts owner ? parts.Concat(owner.Parts) : parts;
        }
    }
}
