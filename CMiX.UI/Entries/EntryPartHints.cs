// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.UI.KeyHints;

namespace CMiX.UI.Entries
{
    // The key hints of each part of an entry. EntryContent writes them on its parts.
    public sealed class EntryPartHints
    {
        public EntryPartHints(IReadOnlyList<KeyHint> disclosure, IReadOnlyList<KeyHint> kindIcon, IReadOnlyList<KeyHint> name, IReadOnlyList<KeyHint> empty)
        {
            Disclosure = disclosure;
            KindIcon = kindIcon;
            Name = name;
            Empty = empty;
        }

        public IReadOnlyList<KeyHint> Disclosure { get; }

        public IReadOnlyList<KeyHint> KindIcon { get; }

        public IReadOnlyList<KeyHint> Name { get; }

        public IReadOnlyList<KeyHint> Empty { get; }

        public IReadOnlyList<KeyHint> Of(EntryPart part)
        {
            if (part == EntryPart.Disclosure)
                return Disclosure;
            if (part == EntryPart.KindIcon)
                return KindIcon;
            if (part == EntryPart.Name)
                return Name;
            return Empty;
        }
    }
}
