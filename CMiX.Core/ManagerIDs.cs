// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core
{
    // The one fixed ID. Every other ID of the project comes from it, or from the ID of an item.
    public static class ManagerIDs
    {
        public static readonly Guid Project = Guid.Parse("11223344-5566-7788-99AA-BBCCDDEEFF01");

        // The engine patch finds the project with this name.
        public static readonly Guid CompositionManager = Project;
    }
}
