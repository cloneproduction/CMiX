// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Prefabs
{
    // Gives every part of an item its ID. The ID comes from the ID of the owner and the name of the part, so each peer computes the same one.
    public static class ItemIds
    {
        public static void Assign(IControl owner)
        {
            // A list gives its hide value an ID itself, and each of its items has its own ID.
            if (owner is PrefabManager) return;

            foreach (var part in PartsOf(owner))
                Assign(part.Control, DerivedId.Of(owner.ID, part.Name));
        }

        private static void Assign(IControl control, Guid id)
        {
            if (control is PrefabManager list)
                list.ManagerData.ID = id;
            else
                control.ID = id;

            Assign(control);
        }

        private static IEnumerable<ControlPart> PartsOf(IControl control)
        {
            var parts = ModelMapper.PartsOf(control);
            return control is IHasParts owner ? parts.Concat(owner.Parts) : parts;
        }
    }
}
