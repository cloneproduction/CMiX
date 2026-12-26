// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Persistence;
using CMiX.Core.Texturing;
using CMiX.Foundation;
using Xunit;

namespace CMiX.Core.Tests.Texturing;

public class DiffuseTextureModelTests
{
    [Fact]
    public void Deserialize_AKeyOfTextureFilterManager_LoadsTheModel()
    {
        var node = JsonSerializer.SerializeToNode<IControlModel>(new DiffuseTextureModel(), ProjectSerializer.Options)!.AsObject();
        node["TextureFilterManager"] = JsonSerializer.SerializeToNode(new DiffuseTextureModel().TextureManager, ProjectSerializer.Options);
        var json = node.ToJsonString();

        Assert.IsType<DiffuseTextureModel>(JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options));
        Assert.IsType<DiffuseTextureModel>(JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options));
    }
}
