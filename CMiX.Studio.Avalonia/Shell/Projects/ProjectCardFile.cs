// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// What one project file says about itself. The picture is a PNG, null when the file gives none.
public sealed record ProjectCardFile(DateTime SavedAt, byte[]? Picture);
