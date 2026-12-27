// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMiX.Core.Compositing;

namespace CMiX.Core.Persistence;

// Fingerprints a Project's current state so two processes can check they hold the same
// project without transmitting the whole thing.
// The preview item is not in the fingerprint: a selection in the tree does not change the project.
public static class ProjectStateHash
{
    public static string Compute(Project project)
    {
        return Compute((ProjectModel)project.ToModel());
    }

    public static string Compute(ProjectModel model)
    {
        var json = JsonSerializer.Serialize(model with { PreviewItem = new() }, ProjectSerializer.Options);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }
}
