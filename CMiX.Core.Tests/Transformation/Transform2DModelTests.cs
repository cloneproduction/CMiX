// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Transformation;
using Xunit;

namespace CMiX.Core.Tests.Transformation;

public class Transform2DModelTests
{
    private const string SavedText = """
        {
          "Translate": { "X": { "Value": { "Value": 0.3 } }, "Y": { "Value": { "Value": 0.4 } } },
          "Rotate": { "Value": { "Value": 0.25 } }
        }
        """;

    [Fact]
    public void Deserialize_TheKeysTranslateAndRotate_LoadsOffsetAndRotation()
    {
        var model = JsonSerializer.Deserialize<Transform2DModel>(SavedText, ProjectSerializer.Options)!;

        Assert.Equal(0.3f, model.Offset.X.Value.Value);
        Assert.Equal(0.4f, model.Offset.Y.Value.Value);
        Assert.Equal(0.25f, model.Rotation.Value.Value);
    }

    [Fact]
    public void Serialize_AModel_WritesTheKeysTranslateAndRotate()
    {
        var model = new Transform2DModel
        {
            Offset = ModulatableVector2Model.Of(0.3f, 0.4f),
            Rotation = ModulatableValueModel<float>.Of(0.25f),
        };

        var json = JsonSerializer.SerializeToNode(model, ProjectSerializer.Options)!.AsObject();

        Assert.Equal(0.3f, (float)json["Translate"]!["X"]!["Value"]!["Value"]!);
        Assert.Equal(0.4f, (float)json["Translate"]!["Y"]!["Value"]!["Value"]!);
        Assert.Equal(0.25f, (float)json["Rotate"]!["Value"]!["Value"]!);
        Assert.False(json.ContainsKey("Offset"));
        Assert.False(json.ContainsKey("Rotation"));
    }
}
