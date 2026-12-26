// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Foundation.Tests.BaseControls;

// The label of a plain vector and of its parts.
public class VectorLabelTests
{
    private static T Create<T>() where T : class =>
        new ServiceCollection()
            .AddSingleton(TimeProvider.System)
            .AddSingleton<ChangeOrigins>()
            .AddSingleton<UndoManager>()
            .AddSingleton<ControlMessenger>()
            .AddSingleton<TransactionManager>()
            .AddSingleton<ControlRegistry>()
            .AddSingleton<IValueSync, ValueSync>()
            .AddSingleton<PartFactory>()
            .AddTransient(typeof(GenericValue<>))
            .AddTransient<T>()
            .BuildServiceProvider()
            .GetRequiredService<T>();

    [Fact]
    public void Labeled_OfAVector2_LabelsTheVectorAndItsParts()
    {
        var vector = Create<Vector2>().Labeled("CellSize");

        Assert.Equal("Cell Size", vector.Label);
        Assert.Equal(["Cell Size X", "Cell Size Y"], new[] { vector.X.Label, vector.Y.Label });
    }

    [Fact]
    public void Labeled_OfAVector3_LabelsTheVectorAndItsParts()
    {
        var vector = Create<Vector3>().Labeled("CellSize");

        Assert.Equal("Cell Size", vector.Label);
        Assert.Equal(["Cell Size X", "Cell Size Y", "Cell Size Z"], new[] { vector.X.Label, vector.Y.Label, vector.Z.Label });
    }

    [Fact]
    public void Labeled_OfAnInteger2_LabelsTheVectorAndItsParts()
    {
        var vector = Create<Integer2>().Labeled("CellSize");

        Assert.Equal("Cell Size", vector.Label);
        Assert.Equal(["Cell Size X", "Cell Size Y"], new[] { vector.X.Label, vector.Y.Label });
    }

    [Fact]
    public void Label_OfAVector3WithNoName_IsEmpty()
    {
        var vector = Create<Vector3>();

        Assert.Equal(string.Empty, vector.Label);
        Assert.Equal(["X", "Y", "Z"], new[] { vector.X.Label, vector.Y.Label, vector.Z.Label });
    }
}
